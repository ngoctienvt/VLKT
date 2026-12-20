using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>
/// Ported boss skills replayed against their JASS trace (Fixtures/boss-trace-parity.json, written by
/// tools/jass-analyzer/adapters/vlkt-boss-trace-fixtures.mjs). Same scenario on both sides: boss at the
/// origin, three heroes 400 wc3 away at WC3 angles 0°/120°/240°, cast at the first hero.
/// Rolls use their upper bound, as in the trace. Checked per hero: hit count, hit times (±1 tick of 0.03125 s), damage share of FE per hit,
/// and where the boss and the heroes end up.
/// </summary>
public sealed class BossTraceParityTests
{
    private const double Wc3 = 1.0 / 64;
    private const double Tick = 0.03125;
    private const double BossAttack = 100;
    private static readonly string FixturePath = Path.Combine(TestPaths.RepoRoot, "game", "Core.Tests", "Fixtures", "boss-trace-parity.json");

    public static IEnumerable<object[]> Functions()
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(FixturePath));
        foreach (var f in doc.RootElement.GetProperty("functions").EnumerateArray())
            yield return new object[] { f.GetProperty("fn").GetString()! };
    }

    private static JsonElement Entry(string fn)
    {
        var doc = JsonDocument.Parse(File.ReadAllText(FixturePath));
        return doc.RootElement.GetProperty("functions").EnumerateArray().Single(f => f.GetProperty("fn").GetString() == fn);
    }

    /// <summary>
    /// Every roll at its upper bound, like the trace's `--rng max`: chance rolls
    /// (`roll * 100 &lt; pct`) never succeed, so no crit, dodge or proc, and hits are deterministic.
    /// </summary>
    private sealed class UpperBoundRandom : Random
    {
        private const double Max = 1 - 1e-9;
        protected override double Sample() => Max;
        public override double NextDouble() => Max;
        public override int Next() => int.MaxValue - 1;
        public override int Next(int maxValue) => Math.Max(0, maxValue - 1);
        public override int Next(int minValue, int maxValue) => Math.Max(minValue, maxValue - 1);
    }

    /// <summary>WC3 (x, y) in wc3 units to Core (X, Z) in metres: Z is flipped.</summary>
    private static (double X, double Z) ToCore(double x, double y) => (x * Wc3, -y * Wc3);

    [Theory, MemberData(nameof(Functions))]
    public void PortedBossSkillMatchesItsJassTrace(string fn)
    {
        var entry = Entry(fn);
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var kit = MobSkillCatalog.For(entry.GetProperty("unitId").GetString()!)!;
        var skill = entry.GetProperty("slot").GetString() switch
        {
            "instant" => kit.Instant, "line" => kit.Line, "point" => kit.Point, _ => kit.Attack
        };
        Assert.NotNull(skill);
        double fePerCoef = 0.051 * entry.GetProperty("feCoef").GetDouble() * BossAttack;

        var boss = new CombatEntity { Id = "caster", Team = 1, IsBoss = true, CurrentHp = 100, BaseStats = new CombatStats { MaxHp = 100, NgoaiCong = BossAttack, NoiKich = BossAttack, BaoKich = 0 } };
        var heroes = new[] { 0.0, 120, 240 }.Select((deg, i) =>
        {
            double rad = deg * Math.PI / 180;
            var (x, z) = ToCore(400 * Math.Cos(rad), 400 * Math.Sin(rad));
            return new CombatEntity { Id = $"target{i + 1}", X = x, Z = z, CurrentHp = 1e9, BaseStats = new CombatStats { MaxHp = 1e9, NgoaiPhong = 0, NoiPhong = 0, NeTranh = 0 } };
        }).ToArray();
        var world = new CombatWorld(kit.All().ToDictionary(s => s.Id), new UpperBoundRandom()) { EntitySource = () => heroes.Prepend(boss) };
        var hits = new Dictionary<string, List<(double At, double Coef)>>();
        world.OnStrike += r =>
        {
            foreach (var h in r.Hits.Where(h => h.Damage > 0))
                (hits.TryGetValue(h.VictimId, out var l) ? l : hits[h.VictimId] = new()).Add((world.Time, h.Damage / fePerCoef));
        };

        Assert.True(world.TryMobCast(boss, skill!, heroes[0]));
        CombatTestKit.Run(world, boss, heroes, 8.0, Tick);

        var expected = entry.GetProperty("hits");
        Assert.Equal(expected.EnumerateObject().Select(p => p.Name).OrderBy(n => n), hits.Keys.OrderBy(n => n));
        foreach (var target in expected.EnumerateObject())
        {
            var want = target.Value.EnumerateArray().Select(a => (At: a[0].GetDouble(), Coef: a[1].GetDouble())).ToList();
            var got = hits[target.Name];
            Assert.True(want.Count == got.Count, $"{fn} {target.Name}: {got.Count} hits, JASS {want.Count}");
            for (int k = 0; k < want.Count; k++)
            {
                Assert.InRange(got[k].At, want[k].At - Tick - 1e-6, want[k].At + Tick + 1e-6);
                Assert.Equal(want[k].Coef, got[k].Coef, 2);
            }
        }
        foreach (var move in entry.GetProperty("moves").EnumerateObject())
        {
            var unit = move.Name == "caster" ? boss : heroes.Single(h => h.Id == move.Name);
            var (x, z) = ToCore(move.Value[0].GetDouble(), move.Value[1].GetDouble());
            Assert.True(Math.Abs(unit.X - x) < 0.05 && Math.Abs(unit.Z - z) < 0.05,
                $"{fn} {move.Name}: Core ({unit.X:F3}, {unit.Z:F3}) vs JASS ({x:F3}, {z:F3})");
        }
    }
}
