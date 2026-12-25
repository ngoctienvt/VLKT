using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Kiểm tra dữ liệu thật trong game/Content và mô phỏng từng chiêu của các phái đã chuyển sang dữ liệu truy vết JASS.</summary>
public class SkillDataAndSimulationTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
    public static readonly string[] TracedSects = { "con_lon", "duong_mon", "ngu_doc", "thieu_lam", "nga_my", "thuy_yen", "vo_dang", "minh_giao", "cai_bang", "duong_gia" };

    [Theory]
    [InlineData(1, 60)]
    [InlineData(5, 100)]
    [InlineData(10, 150)]
    public void DuongGiaAnhHungKhi_DurationScalesWithSkillLevel(int level, double expectedDuration)
    {
        var skill = Db.Skills["duong_gia_10"];
        var effect = Assert.Single(skill.Effects);
        Assert.Equal(50, effect.BuffDurationBase);
        Assert.Equal(10, effect.BuffDurationPerLevel);

        var (world, hero, _) = CombatTestKit.Setup(skill, level);
        Assert.True(world.TryCast(hero, skill, null, 0, 0, out var result, out var error), error);

        var buff = Assert.Single(result!.Buffs, b => b.EntityId == hero.Id && b.BuffId == "buff_dgt_anh_hung_khi");
        Assert.Equal(expectedDuration, buff.Duration);
        Assert.Equal(expectedDuration, hero.Buffs.ActiveBuffs.Single(b => b.Def.Id == buff.BuffId).Remaining);
    }

    [Theory]
    [InlineData(0.1, 1)]
    [InlineData(4, 5)]
    [InlineData(40, 10)]
    public void DaoHaiRequiresMountAndStrikesOnLastStep(double distance, int steps)
    {
        var skill = Db.Skills["duong_gia_09"];
        var (world, hero, _) = CombatTestKit.Setup(skill);
        double mp = hero.CurrentMp;
        Assert.False(world.TryCast(hero, skill, null, distance, 0, out _, out var reason));
        Assert.Contains("cưỡi ngựa", reason);
        Assert.Equal(mp, hero.CurrentMp);
        hero.BaseStats.IsMounted = true;
        int strikes = 0;
        world.OnStrike += _ => strikes++;
        Assert.True(world.TryCast(hero, skill, null, distance, 0, out var cast, out var error), error);
        Assert.Equal(steps / 32.0, cast!.DashSeconds);
        world.Tick((steps - 0.5) / 32.0);
        Assert.Equal((steps - 1) * 0.78125, hero.X, 6);
        Assert.Equal(0, strikes);
        world.Tick(0.5 / 32.0);
        Assert.Equal(steps * 0.78125, hero.X, 6);
        Assert.Equal(1, strikes);
    }

    [Fact]
    public void DaoHaiHitsLandingCircleAndAddsFifteenPointsPerVictim()
    {
        var skill = Db.Skills["duong_gia_09"];
        var (world, hero, targets) = CombatTestKit.Setup(skill, 5);
        hero.BaseStats.IsMounted = true;
        targets.Single(t => t.Id == "diag").IsBoss = true;
        targets.Single(t => t.Id == "diag").BaseStats.ControlImmunePct = 100; // không phụ thuộc 10% boss dính đẩy lùi
        var hits = new List<HitEntry>();
        world.OnStrike += r => hits.AddRange(r.Hits);
        Assert.True(world.TryCast(hero, skill, null, 4, 0, out _, out var error), error);
        world.Tick(5.0 / 32);
        Assert.Equal(new[] { "front", "diag" }, hits.Select(h => h.VictimId));
        double initial = world.IsDisplaced(targets[0]) ? 1.7 : 1;
        Assert.Equal((initial + 0.15) / initial, hits[1].Damage / hits[0].Damage, 6);
        Assert.False(world.IsDisplaced(targets.Single(t => t.Id == "diag")));
    }

    [Theory]
    [InlineData(false, 5, 0)]
    [InlineData(true, 1, 0.55)]
    [InlineData(true, 10, 1)]
    public void BaVuongSecondStrikeRequiresActiveThongTy(bool active, int level, double ratio)
    {
        var skill = Db.Skills["cai_bang_ty_03"];
        var support = Db.Skills["cai_bang_ty_05"];
        var (world, hero, targets) = CombatTestKit.Setup(skill);
        hero.SkillLevels[support.Id] = level;
        if (active) hero.Buffs.Apply(support.Effects[0].Buff!, hero.Id);
        var damage = new List<double>();
        // Each VrK rolls crit independently. Compare pre-crit damage between waves.
        double crit = JassCombatCurves.CritMultiplier(hero.GetEffectiveStats().StBaoKichPct,
            targets[0].GetEffectiveStats().GiamStBaoKichPct);
        world.OnStrike += r => damage.AddRange(r.Hits.Select(h => h.IsCrit ? h.Damage / crit : h.Damage));
        Assert.True(world.TryCast(hero, skill, targets[0], 4, 0, out _, out var error), error);
        world.Tick(7.0 / 32);
        Assert.Single(damage);
        world.Tick(7.0 / 32);
        Assert.Equal(active ? 2 : 1, damage.Count);
        if (active) Assert.Equal(damage[0] * ratio, damage[1], 6);
    }

    [Fact]
    public void HamNhacShortDashUsesActualLandingTime()
    {
        var skill = Db.Skills["cai_bang_ty_14"];
        var (world, hero, targets) = CombatTestKit.Setup(skill);
        hero.FreeCasting = true;
        var strikes = new List<StrikeRecord>();
        world.OnStrike += strikes.Add;
        Assert.True(world.TryCast(hero, skill, null, 4, 0, out var cast, out var error), error);
        Assert.Equal(5.0 / 32, cast!.DashSeconds);
        world.Tick(11.0 / 32);
        Assert.Empty(strikes);
        world.Tick(1.0 / 32);
        var strike = Assert.Single(strikes);
        Assert.Equal(5.15625, strike.X, 6);
        Assert.Equal(targets[0].Id, Assert.Single(strike.Hits).VictimId);
    }

    [Theory]
    [InlineData("duong_mon_04")]
    [InlineData("duong_mon_12")]
    public void CoatingRequiresLearnedPassiveAndStacksWithSnapshotDamage(string id)
    {
        Assert.Equal(10, Db.Skills[id].Effects[0].CoatingChancePct);
        var effect = CombatTestKit.Dmg(SkillShape.TargetCircle, 1, 0.1);
        effect.CoatingChancePct = 100;
        effect.Waves = 2;
        var skill = CombatTestKit.Skill("coating-test", effect);
        var (world, hero, targets) = CombatTestKit.Setup(skill);
        var victim = targets[0];
        hero.FreeCasting = true;
        hero.BaseStats.DocSat = 40;
        hero.ExternalModifiers.Add(new StatModifier("gear", StatKey.NoiCong, 5));
        var ticks = new List<HitEntry>();
        world.OnStrike += r => { if (r.EffectIndex < 0) ticks.AddRange(r.Hits); };
        Assert.True(world.TryCast(hero, skill, victim, 4, 0, out _, out _));
        Assert.Equal(0, world.PendingCount);
        hero.SkillLevels["duong_mon_06"] = 2;
        Assert.True(world.TryCast(hero, skill, victim, 4, 0, out _, out _));
        Assert.Equal(6, world.PendingCount);
        hero.BaseStats.DocSat = 500;
        hero.BaseStats.TiLeDocSatPct = 0.5;
        victim.BaseStats.KhangDocPct = 0.25;
        victim.X = 50;
        world.Tick(0.9);
        Assert.Empty(ticks);
        for (int t = 1; t <= 3; t++)
        {
            world.Tick(t == 1 ? 0.1 : 1);
            Assert.Equal(2 * t, ticks.Count);
        }
        Assert.All(ticks, h => Assert.Equal(((JassCombatCurves.StartingPotential + 5) * 11 + 40) * 1.5 / 1.25, h.Damage, 6));
    }

    [Fact]
    public void DaoHaiDebugMountCanBeEquippedAfterStartingOnFoot()
    {
        var skill = Db.Skills["duong_gia_09"];
        var hero = CombatTestKit.Caster();
        var bag = new Inventory();
        Assert.True(DebugLoadout.ApplyDebugLevel100(hero, bag, new ProgressionState(), Db,
            skill.SectId, skill.Branch, out var summary), summary);
        var world = new CombatWorld(Db.Skills, new Random(1));
        Assert.False(world.TryCast(hero, skill, null, 4, 0, out _, out var reason));
        Assert.Contains("cưỡi ngựa", reason);
        var mount = Assert.Single(bag.Bag, item => item.ItemId == DebugLoadout.MountItemId);
        Assert.True(bag.TryEquip(mount.InstanceId, hero, Db.Items, out var error), error);
        Assert.Equal(mount.InstanceId, bag.Equipped[EquipSlot.Mount].InstanceId);
        hero.BaseStats.IsMounted = bag.Equipped.ContainsKey(EquipSlot.Mount);
        Assert.True(world.TryCast(hero, skill, null, 4, 0, out var cast, out error), error);
        Assert.True(cast!.Dashed);
    }

    public static IEnumerable<object[]> TracedSkills() =>
        Db.Skills.Values.Where(s => TracedSects.Contains(s.SectId) && s.Slot > 0).OrderBy(s => s.Id).Select(s => new object[] { s.Id });

    [Fact]
    public void ConLon_HasTranPhaiAtSlot13_WithOriginalRequirements()
    {
        var tp = Db.Skills["con_lon_13"];
        Assert.True(tp.IsTranPhai);
        Assert.Equal("Z", tp.Hotkey);
        Assert.Equal(4, tp.RequiredChuyenSinh);
        Assert.Equal(40, tp.RequiredLevelBase);
        Assert.Equal(5, tp.RequiredLevelStep);
        Assert.Equal(8, tp.SkillPointCost);
        Assert.Null(tp.PrereqSkillId);
        Assert.Equal(600, tp.ManaCost, 3);
        Assert.Equal(700, tp.ManaAtLevel(2), 3);
        Assert.Equal(120, tp.Cooldown);
    }

    [Fact]
    public void ConLon_ActiveHotkeysAreUniqueAndMatchOriginal()
    {
        var keys = Db.Skills.Values.Where(s => s.SectId == "con_lon" && !s.IsPassive).ToDictionary(s => s.Hotkey, s => s.Slot);
        Assert.Equal(new Dictionary<string, int> { ["Q"] = 3, ["W"] = 5, ["T"] = 6, ["E"] = 7, ["R"] = 8, ["D"] = 10, ["F"] = 11, ["G"] = 12, ["Z"] = 13, ["X"] = 14 }
            .Concat(keys.Where(k => k.Key == "C")).OrderBy(k => k.Key), keys.OrderBy(k => k.Key));
    }

    [Fact]
    public void EverySect_HasTranPhaiAtSlot13_AndUniqueActiveHotkeys()
    {
        foreach (var sectId in TracedSects)
        {
            var sect = Db.Sects[sectId];
            foreach (var branch in sect.Branches)
            {
                var sk = branch.SkillIds.Where(Db.Skills.ContainsKey).Select(id => Db.Skills[id]).ToList();
                var tp = Assert.Single(sk, s => s.IsTranPhai);
                Assert.Equal(13, tp.Slot);
                Assert.Equal(4, tp.RequiredChuyenSinh);
                var keys = sk.Where(s => !s.IsPassive).Select(s => s.Hotkey).ToList();
                Assert.All(keys, k => Assert.False(string.IsNullOrEmpty(k), $"{sectId}:{branch.Id}"));
                Assert.Equal(keys.Count, keys.Distinct().Count());
                foreach (var s in sk.Where(s => s.PrereqSkillId != null))
                    Assert.True(Db.Skills.ContainsKey(s.PrereqSkillId!), $"{s.Id} prereq");
            }
        }
    }

    [Theory, MemberData(nameof(TracedSkills))]
    public void TracedSkill_DataIsComplete(string id)
    {
        var s = Db.Skills[id];
        Assert.False(string.IsNullOrWhiteSpace(s.Name));
        Assert.False(string.IsNullOrWhiteSpace(s.Description));
        Assert.NotEmpty(s.Sources);
        if (s.IsPassive)
        {
            // Passive phải có chỉ số mô hình hoá, hoặc nói rõ phần chưa mô hình hoá trong nguồn.
            Assert.True(s.PassiveMods.Count > 0 || s.TagDamageBonus != null || s.Aura != null || s.CoMauBreeder != null || s.TaLinh != null || s.PetMods.Count > 0 || s.ReactiveBuff != null || s.BasicAttackProc != null || s.PeriodicSelfHeal != null || s.Sources.ContainsKey("unmodeled") || s.Sources.ContainsKey("note"), s.Id);
            return;
        }
        Assert.NotEmpty(s.Effects);
        Assert.False(string.IsNullOrEmpty(s.Vfx.Archetype));
        Assert.True(s.Cooldown >= 0);
        foreach (var e in s.Effects) Assert.NotEmpty(e.Sources);
    }

    [Theory, MemberData(nameof(TracedSkills))]
    public void TracedSkill_CastProducesEffect(string id)
    {
        var s = Db.Skills[id];
        if (s.IsPassive) return;
        if (s.RequiresPet.Length > 0) return; // chiêu chỉ định Cương Thi của mình: xem CuongThiTests
        if (s.Effects.Any(e => e.CopyBuff != null)) return; // học trộm buff cần chiêu nguồn trong catalog: xem CaiBangSkillTests
        var (world, hero, dummies) = CombatTestKit.Setup(s, 5);
        hero.FreeCasting = true;
        hero.BaseStats.IsMounted = s.Cast?.RequiresMount == true;
        var near = dummies.First(d => d.Id == "left"); // kéo một hình nộm sát người để chiêu quanh người bán kính nhỏ vẫn có mục tiêu
        near.X = 1.5; near.Z = 0.5;
        if (s.Effects.Any(e => e.MatchLastZoneElement)) hero.LastZoneElement = ElementType.Thuy;
        foreach (var from in s.RequiresComboFrom) hero.ComboWindows[from] = (0, 1e9); // chiêu nối chuỗi: giả lập đã ra chiêu dẫn
        foreach (var req in s.TargetRequirements) if (req.ElementIs is { } must) dummies[0].BaseStats.Element = must; // chiêu chỉ dùng lên hệ nhất định
        foreach (var only in s.Effects.Select(e => e.OnlyTargetElement).OfType<ElementType>()) foreach (var d in dummies) d.BaseStats.Element = only;
        var ok = world.TryCast(hero, s, s.Cast?.Targeting == SkillTargeting.Ally ? null : dummies[0], 4, 0, out var res, out var err);
        Assert.True(ok, err);
        CombatTestKit.Run(world, hero, dummies, 12);
        bool producesDamage = s.Effects.Where((e, i) => e.Enabled && !s.IsProcOnlyEffect(i)).Any(e =>
            (e.Kind is SkillEffectKind.AoE or SkillEffectKind.Projectile or SkillEffectKind.Damage
                && (e.StatScale > 0 || e.StatScalePerLevel > 0 || e.FlatBase > 0 || e.FlatPerLevel > 0))
            || e.OnEnd.Any(k => k.StatScale > 0 || k.FlatBase > 0)
            || e.OnHit.Any(k => k.StatScale > 0 || k.FlatBase > 0));
        if (producesDamage)
        {
            double dealt = dummies.Sum(d => 1_000_000 - d.CurrentHp);
            Assert.True(dealt > 0, $"{id} không gây sát thương");
        }
        else
        {
            bool anyControlOrDebuff = dummies.Any(d => d.Buffs.ActiveBuffs.Count > 0) || s.Effects.Any(e => e.HitBuffs.Count > 0 || (e.Buff != null && e.Buff.IsDebuff));
            Assert.True(res!.Buffs.Count > 0 || res.Summons.Count > 0 || res.Traps.Count > 0 || res.Dashed || res.Heals.Count > 0 || anyControlOrDebuff
                || s.Effects.Any(e => e.Kind is SkillEffectKind.RaiseCorpse or SkillEffectKind.SealCorpse), // hồi sinh thi thể: xem CuongThiTests
                $"{id} không có hiệu lực");
        }
    }

    [Fact]
    public void ConLon_CuongLoiPhu_HitsRandomPointsWithOriginalDamage()
    {
        var s = Db.Skills["con_lon_05"];
        var e = s.Effects[0];
        Assert.Equal(9, e.Waves);
        Assert.Equal(6.0, e.ScaleAt(1), 3);       // 600% ở cấp 1
        Assert.Equal(2.58, e.Radius, 2);
        Assert.Equal(40 + 20 * 1.0, s.ManaAtLevel(1), 3);
        Assert.Equal(80, s.ManaAtLevel(2), 3);
    }

    [Fact]
    public void ConLon_PassiveStatsMatchDescription()
    {
        Assert.Equal(1000, Db.Skills["con_lon_01"].PassiveMods[0].At(1));
        Assert.Equal(0.17, Db.Skills["con_lon_02"].TagDamageBonus!.At(1), 3);
        Assert.Equal(1200, Db.Skills["con_lon_09"].PassiveMods[0].At(1));
    }
}

public class SkillIdMigrationTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);

    [Fact]
    public void OldConLonIds_MapToSlotIds_KeepingHighestLevel()
    {
        var lv = new Dictionary<string, int> { ["con_lon_w"] = 7, ["con_lon_c"] = 1, ["con_lon_t"] = 3, ["con_lon_05"] = 9 };
        int n = SkillIdMigration.Migrate(lv, Db.Skills);
        Assert.Equal(2, n);
        Assert.Equal(9, lv["con_lon_05"] == 9 ? 9 : 0);
        Assert.Equal(7, lv["con_lon_02"]);
        Assert.Equal(3, lv["con_lon_09"]);
        Assert.Equal(1, lv["con_lon_c"]);
        Assert.DoesNotContain("con_lon_w", lv.Keys);
    }

    [Fact]
    public void RealSaves_AreNotCorruptedByMigration()
    {
        foreach (var dir in System.IO.Directory.GetDirectories(TestPaths.SavesDir))
        {
            var path = System.IO.Path.Combine(dir, "character.json");
            if (!System.IO.File.Exists(path)) continue;
            var save = System.Text.Json.JsonSerializer.Deserialize<CharacterSaveData>(System.IO.File.ReadAllText(path))!;
            var before = save.SkillLevels.Count;
            SkillIdMigration.Migrate(save.SkillLevels, Db.Skills);
            Assert.Equal(before, save.SkillLevels.Count);
            Assert.All(save.SkillLevels.Keys, k => Assert.True(Db.Skills.ContainsKey(k), $"{dir}: {k} không tồn tại sau migrate"));
        }
    }

    [Fact]
    public void EverySkill_HasValidCastTargetingAndEffectParameters()
    {
        var validTargeting = new HashSet<string>(StringComparer.Ordinal)
            { SkillTargeting.Point, SkillTargeting.Facing, SkillTargeting.Self, SkillTargeting.Unit, SkillTargeting.Ally };
        var bad = new List<string>();
        foreach (var s in Db.Skills.Values)
        {
            if (s.Cast != null && !string.IsNullOrEmpty(s.Cast.Targeting) && !validTargeting.Contains(s.Cast.Targeting))
                bad.Add($"{s.Id}: cast.targeting='{s.Cast.Targeting}' không hợp lệ");
            for (int i = 0; i < s.Effects.Count; i++)
            {
                var e = s.Effects[i];
                if (e.Kind == SkillEffectKind.ApplyBuff)
                {
                    if (e.Buff == null) { if (e.RemoveTargetBuffIds.Count == 0 && e.CopyBuff == null) bad.Add($"{s.Id}.effects[{i}]: ApplyBuff thiếu buff"); }
                    else if (!e.Buff.IsDebuff && e.TargetTeam == TargetTeam.Enemy) bad.Add($"{s.Id}.effects[{i}]: buff có lợi nhắm Enemy");
                    else if (e.Buff.IsDebuff && e.TargetTeam == TargetTeam.Self) bad.Add($"{s.Id}.effects[{i}]: debuff nhắm Self");
                }
                if (e.Kind == SkillEffectKind.Heal)
                {
                    if (e.TargetTeam == TargetTeam.Enemy) bad.Add($"{s.Id}.effects[{i}]: Heal nhắm Enemy");
                    // Hiệu ứng tắt sẵn chỉ bật và nhận giá trị qua yếu quyết (MatTichModDef).
                    if (e.Enabled && e.FlatBase == 0 && e.HealScaleBase == 0 && e.HealScalePerLevel == 0 && e.HealPctMaxHp == 0)
                        bad.Add($"{s.Id}.effects[{i}]: Heal = 0");
                }
                // Ven có thể nhảy thẳng đứng tại chỗ, vẫn phải có độ cao và thời gian hợp lệ.
                bool verticalJump = e.DashJumpHeight > 0 && e.DashSeconds > 0 && e.DashSpeed == 0;
                if (e.Kind == SkillEffectKind.Dash && e.DashDistance == 0 && !e.SwapWithTarget && !verticalJump)
                    bad.Add($"{s.Id}.effects[{i}]: Dash có dashDistance=0");
                if (e.Kind == SkillEffectKind.AoE && e.Shape is SkillShape.TargetCircle or SkillShape.SelfCircle && e.Radius <= 0)
                    bad.Add($"{s.Id}.effects[{i}]: AoE bán kính <= 0");
                if (e.Kind == SkillEffectKind.Projectile && e.Shape == SkillShape.Line && (e.Length <= 0 || e.LineWidth <= 0))
                    bad.Add($"{s.Id}.effects[{i}]: Projectile thiếu length/lineWidth");
            }
        }
        Assert.True(bad.Count == 0, string.Join("\n", bad));
    }
}
 