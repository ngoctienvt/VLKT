using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>
/// Chiêu phái so với chính JASS gốc chạy trong sandbox: giờ đánh, sát thương từng đòn và những ai trúng.
/// Ghi lại dữ liệu: node tools/jass-analyzer/adapters/vlkt-hero-trace-fixtures.mjs [id...]
/// </summary>
public class HeroTraceParityTests
{
    private const double Attack = 1000, Hp = 1e9, Step = 1 / 32.0, RecordedSeconds = 24;
    /// <summary>Hai flaj: gồng và hẹn giờ của Core làm tròn lệch tối đa chừng đó.</summary>
    private const double TimeTolerance = 0.0626;
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
    private static readonly JsonElement Fixture = JsonDocument.Parse(File.ReadAllText(
        Path.Combine(TestPaths.RepoRoot, "game", "Core.Tests", "Fixtures", "hero-trace-parity.json"))).RootElement;

    /// <summary>Mọi lần lăn ra mức cao nhất: không phụ hiệu, không bạo kích, như trace --rng max.</summary>
    private sealed class HighestRoll : Random
    {
        private const double Max = 1 - 1e-9;
        protected override double Sample() => Max;
        public override double NextDouble() => Max;
        public override int Next() => int.MaxValue - 1;
        public override int Next(int maxValue) => Math.Max(0, maxValue - 1);
        public override int Next(int minValue, int maxValue) => Math.Max(minValue, maxValue - 1);
    }

    public static IEnumerable<object[]> Skills() => Fixture.GetProperty("skills").EnumerateObject().Select(p => new object[] { p.Name });

    [Theory]
    [MemberData(nameof(Skills))]
    public void HitTimesAndDamage_MatchTheOriginalScript(string id)
    {
        var expected = Fixture.GetProperty("skills").GetProperty(id);
        foreach (var (level, key) in new[] { (1, "l1"), (10, "l10") })
        {
            var want = Hits(expected.GetProperty(key));
            var got = Simulate(id, level, new[] { Point(Fixture.GetProperty("aim")) }, want.Count == 0 ? 2 : Math.Min(want[^1].T + 1.2, RecordedSeconds + Step))[0];
            string text = $"{id} cấp {level}: gốc {Show(want)} / bản làm lại {Show(got)}";
            Assert.True(want.Count == got.Count, text);
            for (int i = 0; i < want.Count; i++)
            {
                Assert.True(Math.Abs(want[i].T - got[i].T) <= TimeTolerance, text);
                Assert.True(Math.Abs(want[i].Share - got[i].Share) <= 0.004 * want[i].Share + 1e-4, text);
            }
        }
    }

    [Theory]
    [MemberData(nameof(Skills))]
    public void StruckEnemies_MatchTheOriginalScript(string id)
    {
        var expected = Fixture.GetProperty("skills").GetProperty(id);
        var spots = Fixture.GetProperty("grid").EnumerateArray().Select(Point).ToArray();
        var hits = Simulate(id, 1, spots, expected.GetProperty("gridEnd").GetDouble() + 0.2);
        if (expected.TryGetProperty("gridFirst", out var first))
        {
            var times = hits.SelectMany(h => h).Select(h => h.T).ToArray();
            Assert.Equal(first.GetDouble(), times.Min(), 3);
            Assert.Equal(expected.GetProperty("gridEnd").GetDouble(), times.Max(), 3);
        }
        var got = Enumerable.Range(0, spots.Length).Where(i => hits[i].Count > 0);
        Assert.Equal(expected.GetProperty("gridStruck").EnumerateArray().Select(x => x.GetInt32()), got);
    }

    private static (double X, double Z) Point(JsonElement wc3) => (wc3[0].GetDouble() / 64, -wc3[1].GetDouble() / 64);

    private static List<(double T, double Share)> Hits(JsonElement list)
        => list.EnumerateArray().Select(h => (h[0].GetDouble(), h[1].GetDouble())).ToList();

    private static string Show(List<(double T, double Share)> hits) => string.Join(" ", hits.Take(12).Select(h => $"{h.T:0.###}s×{h.Share:0.###}"));

    private static CombatEntity Hero(string id, int level, (double X, double Z) aim)
    {
        var hero = new CombatEntity
        {
            Id = "hero", IsPlayer = true, Team = 0, Level = 1, ChuyenSinh = 4, CurrentHp = Hp, CurrentMp = Hp, FreeCasting = true,
            SkillCatalog = Db.Skills, NoKhi = 10, FacingDeg = Math.Atan2(-aim.Z, aim.X) * 180 / Math.PI,
            BaseStats = new CombatStats { MaxHp = Hp, MaxMp = Hp, NgoaiCong = Attack, NoiKich = Attack, BaoKich = 0, NeTranh = 0, IsMounted = id.StartsWith("duong_gia") }
        };
        // Trace: Sức mạnh / Nội công / Gân cốt 100, Thân pháp 0 (Core cộng sẵn 10 mỗi loại); công kích hiệu lực đúng 1000.
        hero.Potentials.SucManh = hero.Potentials.NoiCong = hero.Potentials.GanCot = 90;
        hero.Potentials.ThanPhap = -10;
        var st = hero.GetEffectiveStats();
        hero.BaseStats.NgoaiCong -= st.NgoaiCong - Attack;
        hero.BaseStats.NoiKich -= st.NoiKich - Attack;
        hero.SkillLevels[id] = level;
        return hero;
    }

    /// <summary>Máu mất ở từng nhịp của mỗi mục tiêu, tính theo phần công kích.</summary>
    private static List<(double T, double Share)>[] Simulate(string id, int level, (double X, double Z)[] spots, double seconds)
    {
        var skill = Db.Skills[id];
        var hero = Hero(id, level, spots[0]);
        // Mục tiêu hệ Quang không bị hệ nào khắc; riêng Kim Cang Phục Ma chỉ đánh hệ Âm.
        var element = skill.Effects.Any(e => e.OnlyTargetElement == ElementType.AmHe || e.OnlyVsElement == ElementType.AmHe) ? ElementType.AmHe : ElementType.QuangHe;
        var foes = spots.Select((p, i) => new CombatEntity
        {
            Id = "e" + i, Team = 1, X = p.X, Z = p.Z, CurrentHp = Hp, BaseStats = new CombatStats { Element = element, MaxHp = Hp, NgoaiPhong = 0, NoiPhong = 0, NeTranh = 0 }
        }).ToList();
        var world = new CombatWorld(Db.Skills, new HighestRoll()) { EntitySource = () => foes.Prepend(hero), Sink = { Difficulty = CombatTestKit.Unscaled } };
        world.Register(hero);
        foreach (var f in foes) world.Register(f);
        foreach (var combo in skill.RequiresComboFrom) hero.ComboWindows[combo] = (0, 1e9);

        var taken = new double[foes.Count];
        // UnitDamageTarget records input to the damage system, before victim debuffs.
        var kind = skill.Effects.FirstOrDefault(e => e.StatScale > 0 && e.Kind != SkillEffectKind.ApplyBuff)?.DamageKind;
        var hits = foes.Select(_ => new List<(double, double)>()).ToArray();
        void Collect()
        {
            for (int k = 0; k < foes.Count; k++)
            {
                double loss = Hp - foes[k].CurrentHp;
                foes[k].CurrentHp = Hp;
                if (loss > 1e-6) hits[k].Add((world.Time, loss / Attack / (1 + taken[k])));
            }
        }

        if (id is "thieu_lam_vt_02" or "thieu_lam_vt_12")
        {
            // The JASS event starts with the enabling ability already active and effective attack 1000.
            hero.Buffs.Apply(skill.Effects[0].Buff!.CloneDefinition(), hero.Id);
            world.OnHeroBasicAttackSwing(hero, foes[0]);
        }
        else
        {
            bool cast = world.TryCast(hero, skill, skill.Cast?.Targeting == SkillTargeting.Unit ? foes[0] : null, foes[0].X, foes[0].Z, out _, out var error);
            Assert.True(cast, $"{id}: {error}");
        }
        Collect();
        for (double t = 0; t < seconds; t += Step)
        {
            hero.Tick(Step);
            if (foes.Count == 1)
            {
                var stats = foes[0].GetEffectiveStats();
                taken[0] = kind == DamageKind.Physical ? stats.TakeExtraNgoaiPct : stats.TakeExtraNoiPct;
            }
            world.Tick(Step);
            foreach (var f in foes) f.Tick(Step);
            Collect();
        }
        return hits;
    }
}
