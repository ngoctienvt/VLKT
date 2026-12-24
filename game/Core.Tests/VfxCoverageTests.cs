using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>
/// Game không có hình dự phòng: thiếu hình thì chỉ hiện số sát thương. Các test này gọi tên mọi chiêu chủ động, thú và boss chưa có hình riêng.
/// Bị động không cần hình.
/// </summary>
public class VfxCoverageTests
{
    private static readonly ContentDatabase Content = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
    private static readonly VfxOverrideSet Art = VfxOverrideSet.Load(Path.Combine(TestPaths.RepoRoot, "vfx-custom"));

    private static IEnumerable<SkillDefinition> ActiveSkills => Content.Skills.Values
        .Where(s => s.Vfx.Archetype is not ("" or "NoVisual") && !s.Id.EndsWith("_c"));

    private static bool HasEntry(IEnumerable<string> keys, string skillId) => keys.Any(k => k.StartsWith(skillId + "#"));

    private static bool HasBuffArt(BuffDefinition? buff) => buff != null
        && (Art.Buffs.ContainsKey(buff.Id) || buff.EnemyAuraBuff is { } aura && Art.Buffs.ContainsKey(aura.Id));

    private static bool HasArt(SkillDefinition s) =>
        s.Vfx.Steps.Count > 0 || s.Vfx.Channel != null
        || new[] { s.Vfx.CastModel, s.Vfx.ImpactModel, s.Vfx.BuffModel, s.Vfx.TrapModel, s.Vfx.MissileModel }.Any(m => m != "")
        || HasEntry(Art.Adds.Keys, s.Id) || Art.Events.Keys.Any(k => k.StartsWith(s.Id + ":"))
        || s.Effects.Any(e => HasBuffArt(e.Buff));

    /// <summary>Đòn gây sát thương của chiêu có gì vẽ ở chỗ trúng (bước hiệu ứng, model trúng, bước thêm) hay không.</summary>
    private static bool ShowsHits(SkillDefinition s) =>
        s.Vfx.Steps.Count > 0 || s.Vfx.Channel != null || s.Vfx.ImpactModel != "" || HasEntry(Art.Adds.Keys, s.Id);

    private static bool DealsDamage(SkillDefinition s) => s.Effects.Any(e => e.Enabled && (e.StatScale > 0 || e.FlatBase > 0)
        && (e.Kind is SkillEffectKind.Damage or SkillEffectKind.AoE or SkillEffectKind.Projectile || e.Kind == SkillEffectKind.Dash && e.DashDamages));

    private static void AssertNone(IEnumerable<string> missing, string what)
    {
        var list = missing.ToList();
        Assert.True(list.Count == 0, $"{list.Count} {what}: {string.Join(", ", list)}");
    }

    [Fact]
    public void Mob_hit_keeps_the_host_action_and_direction_across_serialization()
    {
        var mob = new CombatEntity { Id = "boss", UnitTypeId = "n04D", X = -3, Z = 4, ActionSeq = 11 };
        var target = new CombatEntity { Id = "victim", X = 2, Z = -1 };
        var hit = MobHitDto.From(mob, target, true);
        var received = CombatNetEvents.Deserialize<MobHitDto>(CombatNetEvents.Serialize(hit));
        Assert.Equal(new MobHitDto("boss", "n04D", "victim", 2, -1, true, 11, -3, 4), received);
        var legacy = CombatNetEvents.Serialize(new { MobId = mob.Id, UnitId = mob.UnitTypeId, VictimId = target.Id, target.X, target.Z, Crit = false });
        Assert.Null(CombatNetEvents.Deserialize<MobHitDto>(legacy)!.SourceX);
    }

    [Fact]
    public void All_boss_art_resolves_on_actual_steps_and_keeps_warning_models()
    {
        var art = VfxOverrideSet.Load(Path.Combine(TestPaths.RepoRoot, "vfx-custom"));
        // ApplyTo rewrites model references. Keep the shared combat catalog untouched.
        var kits = JsonSerializer.Deserialize<List<MobSkillKitDef>>(
            File.ReadAllText(Path.Combine(TestPaths.ContentDir, "mob-skills.json")),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true,
                Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() } })!.ToDictionary(k => k.UnitId);
        var bosses = Content.Sandbox!.Units.Values.Where(u => u.IsBoss).ToArray();
        Assert.NotEmpty(bosses);
        Assert.Equal(bosses.Length, bosses.Select(b => art.Events[b.UnitId + ":attack"])
            .Select(entry => (entry.Preset, entry.Tint)).Distinct().Count());
        art.ApplyTo(kits.Values.SelectMany(k => k.All()));
        foreach (var boss in bosses)
        {
            var kit = kits.GetValueOrDefault(boss.UnitId);
            var attack = art.Events[boss.UnitId + ":attack"];
            Assert.Equal("preset", attack.Kind);
            Assert.StartsWith("pet_", attack.Preset);
            Assert.NotEqual("pet_venom", attack.Preset); // Body aura, not a strike.
            Assert.Matches("^[0-9a-fA-F]{6}$", attack.Tint);
            if (kit == null) continue;
            foreach (var skill in kit.All())
            {
                if (skill.Vfx.Archetype == "NoVisual") continue;
                if (skill.Effects.FirstOrDefault()?.DashStep > 0 && skill.Vfx.CastModel != "")
                {
                    Assert.Contains(skill.Id + ":landing", art.Events.Keys);
                    continue;
                }
                if (skill.Effects.Any(e => e.ScatterImpactDelay > 0))
                {
                    var strike = art.Events[skill.Id + ":impact"];
                    Assert.Equal(skill.Effects[0].Radius, strike.Scale * 3.125);
                    // Only caster-relative scatter dispatches a separate OnGroundWarning.
                    if (skill.Effects[0].FollowCaster)
                        Assert.Contains(skill.Vfx.Steps, step => step.MatchesWave(0, 0));
                    else
                        Assert.Contains(skill.Vfx.Steps, step => step.Kind == "scatter");
                }
                var steps = skill.Vfx.Steps.Where(s => s.Model.StartsWith("@" + skill.Id + "#")).ToArray();
                Assert.True(steps.Length > 0, skill.Id);
                foreach (var step in steps)
                {
                    var effect = art.Resolve(step.Model, true, out string original);
                    Assert.NotNull(effect);
                    Assert.Equal("preset", effect.Kind);
                    // Native fields use a world-space radius and must not be scaled again.
                    if (effect.Preset.EndsWith("_field") || effect.Preset.StartsWith("formation_"))
                        Assert.Equal(1d, effect.Scale);
                    Assert.DoesNotContain(original, new[] { "BossCastPoint.mdl", "BossCastLine.mdl" });
                    if (step.Kind is "wave" or "pulse" or "launch" or "homing" or "advance")
                        Assert.InRange(step.EffectIndex, 0, skill.Effects.Count - 1);
                }
            }
        }
        var sample = kits["n05S"].Line!;
        var launch = Assert.Single(sample.Vfx.Steps, s => s.Kind == "launch");
        Assert.Equal("crescent_tide", art.Resolve(launch.Model, true, out _)!.Preset);
        Assert.Null(art.Resolve(launch.Model, false, out string fallback));
        Assert.Equal("NMD_tuyykhuc.mdl", fallback);
        Assert.Equal(3.125, sample.Effects[0].LineWidth);
        Assert.Equal(new double[] { 0, -45, 45 }, sample.Effects[0].BranchAnglesDeg);
    }

    [Theory]
    [InlineData("n08B", "fire_orbit")]
    [InlineData("n0DZ", "fire_orbit")]
    [InlineData("n07Q", "wind_orbit")]
    [InlineData("n0F3", "wind_orbit")]
    public void Orbits_preserve_the_two_authored_tracks_and_damage_radii(string unit, string preset)
    {
        var skill = Content.Skills[$"boss_{unit}_instant"];
        var rings = skill.Vfx.Steps.Where(s => s.Kind == "ring").ToArray();
        Assert.Equal(new[] { 6.25, 12.5 }, rings.Select(s => s.Radius));
        for (int i = 0; i < rings.Length; i++)
        {
            var ring = rings[i];
            Assert.Equal(preset, Art.Steps[VfxOverrideSet.StepKey(skill.Id, skill.Vfx.Steps.IndexOf(ring))].Preset);
            Assert.Equal(2, ring.Count);
            Assert.Equal(256, ring.Repeat);
            Assert.Equal(8, ring.Every * ring.Repeat);
            Assert.Equal(5, ring.RotationStepDeg);
            var pulse = Art.Adds[skill.Id + "#+pulse" + i];
            Assert.Equal(i, pulse.EffectIndex);
            Assert.Equal(skill.Effects[i].Radius, pulse.Scale * 3.125);
        }
    }

    [Theory]
    [InlineData("n03A", "falling_stone", "shale_break", 0.3)]
    [InlineData("n08A", "falling_ice", "ice_fault", 0.5)]
    [InlineData("n0DM", "eruption_water", "river_jaws", 0.3)]
    public void Delayed_scatter_has_separate_warning_and_strike_art(string unit, string warning, string impact, double delay)
    {
        string id = $"boss_{unit}_instant";
        var effect = Content.Skills[id].Effects[0];
        Assert.Equal(delay, effect.ScatterImpactDelay);
        Assert.Equal(warning, Art.Steps[id + "#1"].Preset);
        Assert.Equal(impact, Art.Events[id + ":impact"].Preset);
        Assert.Equal(effect.Radius, Art.Events[id + ":impact"].Scale * 3.125);
    }

    [Fact]
    public void Every_active_skill_has_its_own_visual()
    {
        Assert.True(ActiveSkills.Count() > 150);
        AssertNone(ActiveSkills.Where(s => !HasArt(s)).Select(s => $"{s.Id} {s.Name}"), "chiêu chủ động chưa có hình");
    }

    [Fact]
    public void Every_active_skill_that_deals_damage_shows_its_hits() =>
        AssertNone(ActiveSkills.Where(s => DealsDamage(s) && !ShowsHits(s)).Select(s => $"{s.Id} {s.Name}"), "chiêu gây sát thương không có hình chỗ trúng");

    [Fact]
    public void Every_pet_has_its_own_basic_attack_visual() =>
        AssertNone(CuongThiAttacks.ByUnit.Keys.Where(u => !Art.Events.ContainsKey(u + ":attack")), "thú chưa có hình đòn đánh");

    [Fact]
    public void Every_summoning_skill_shows_the_arrival() =>
        AssertNone(ActiveSkills.Where(s => s.Effects.Any(e => e.Kind is SkillEffectKind.Summon or SkillEffectKind.SummonPet or SkillEffectKind.RaiseCorpse) && !Art.Events.ContainsKey(s.Id + ":created")).Select(s => $"{s.Id} {s.Name}"),
            "chiêu triệu hồi không có hình lúc thú hiện ra");

    /// <summary>Đòn đánh thường của quái (đã vẽ theo loại quái) là thứ duy nhất được đánh dấu không vẽ.</summary>
    [Fact]
    public void Only_monster_basic_attacks_are_marked_as_having_no_visual() =>
        AssertNone(Content.Skills.Values.Where(s => s.Vfx.Archetype == "NoVisual" && !(s.Id.StartsWith("boss_") && s.Id.EndsWith("_attack"))).Select(s => $"{s.Id} {s.Name}"),
            "chiêu bị đánh dấu không vẽ");

    [Fact]
    public void Every_branch_weapon_has_a_basic_attack_hit() =>
        AssertNone(Content.Sects.Values.SelectMany(s => s.Branches.Where(b => HeroStrikes.For(Content, s.Id, b.Id) == null).Select(b => $"{s.Id}:{b.Id} ({b.WeaponType})")),
            "nhánh chưa có vết trúng đòn đánh thường");

    /// <summary>Mã trong overrides.json phải trỏ tới chiêu có thật, gõ sai mã là hình không bao giờ hiện.</summary>
    [Fact]
    public void Override_keys_point_at_existing_skills() =>
        AssertNone(Art.Steps.Keys.Concat(Art.Adds.Keys).Where(k => !Content.Skills.ContainsKey(k.Split('#')[0])), "khoá overrides không khớp chiêu nào");
}
