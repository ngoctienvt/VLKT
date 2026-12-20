using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Đòn đánh của boss (map gốc tUknf, ability 'OikO'): gọi hàm riêng mỗi lần vung đòn, FE = 0,051 × k × công kích gốc.</summary>
public sealed class MobAttackSkillTests
{
    private static MobSkillKitDef Kit(string unitId)
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        return MobSkillCatalog.For(unitId)!;
    }

    private static CombatEntity Boss(string id = "boss") => new()
    {
        Id = id, Name = id, Team = 1, IsBoss = true, CurrentHp = 1000,
        BaseStats = new CombatStats { MaxHp = 1000, NgoaiCong = 1000, TocChay = 3, TocDanh = 100, ChinhXac = 10 }
    };

    private static CombatEntity Hero(double x = 2) => new()
    {
        Id = "hero", Name = "hero", IsPlayer = true, Team = 0, X = x, CurrentHp = 1e9,
        BaseStats = new CombatStats { MaxHp = 1e9, NeTranh = 0, NgoaiPhong = 0, NoiPhong = 0 }
    };

    private static CombatWorld World(MobSkillKitDef kit, List<CombatEntity> all, int seed = 3)
        => new(kit.All().ToDictionary(s => s.Id), new Random(seed)) { EntitySource = () => all };

    [Theory]
    [InlineData("n08V")]
    [InlineData("n0CB")]
    [InlineData("n0DQ")]
    [InlineData("n0E0")]
    [InlineData("n0FD")]
    public void TruyTamBurstsOnFirstContactThenAtRangeWhenClear(string id)
    {
        var kit = Kit(id);
        var skill = kit.Attack!;
        Assert.Equal(0.255, Assert.Single(skill.Effects).ScaleAt(1), 8);
        var boss = Boss();
        var hero = Hero(4);
        var side = CombatTestKit.Dummy("side", 3.28125, 1.5, team: 0);
        var world = World(kit, new() { boss, hero, side });
        CastEventDto? cast = null;
        world.OnCast += r => cast = CombatNetEvents.Deserialize<CastEventDto>(CombatNetEvents.Serialize(CombatNetEvents.ToDto(r)));
        var bursts = new List<StrikeRecord>();
        world.OnStrike += bursts.Add;
        Assert.True(world.TryMobAttackProc(boss, skill, hero));
        var origins = cast!.Geometry!.MissileOrigins!;
        Assert.Equal(2, origins.Count);
        Assert.Equal(30.0 / 64, double.Hypot(origins[1].X, origins[1].Z), 8);
        for (int i = 0; i < 7; i++) world.Tick(1.0 / 32);
        var first = Assert.Single(bursts);
        Assert.Equal(3.28125, first.X);
        Assert.Equal(2, first.Hits.Count);
        hero.X = side.X = 100;
        for (int i = 7; i < 39; i++) world.Tick(1.0 / 32);
        Assert.Single(bursts);
        world.Tick(1.0 / 32);
        Assert.Equal(2, bursts.Count);
        Assert.Empty(bursts[1].Hits);
        Assert.Equal(origins[1].X + 900.0 / 64, bursts[1].X, 8);
        Assert.Equal(origins[1].Z, bursts[1].Z, 8);
    }

    [Theory]
    [InlineData("n032 n03S n071 n0BV n0E1", 16)]
    [InlineData("n0DH", 40)]
    public void HamNhacRepeatsAtFixedOffsetAfterDash(string ids, int coefficient)
    {
        foreach (string id in ids.Split(' '))
        {
            var kit = Kit(id);
            var skill = kit.Point!;
            var eff = skill.Effects[1];
            Assert.Equal(0.051 * coefficient, eff.ScaleAt(1), 8);
            Assert.Equal(7, Assert.Single(eff.Procs).Chance(1));
            Assert.Null(eff.CaoCap);
            var boss = Boss();
            var hero = Hero(16);
            var world = World(kit, new() { boss, hero });
            var ticks = new List<double>();
            world.OnStrike += r =>
            {
                Assert.Equal(16.875, r.X, 6);
                Assert.Single(r.Hits);
                Assert.Equal(SkillCastSpec.ClipState("Attack", 3), boss.AnimState);
                ticks.Add(world.Time * 32);
            };
            Assert.True(world.TryMobCast(boss, skill, hero));
            world.Tick(20.0 / 32);
            Assert.Equal(15.625, boss.X, 6);
            boss.X = 0;
            for (int i = 0; i < 40; i++) world.Tick(1.0 / 32);
            Assert.Equal(new double[] { 27, 34, 41, 48, 55 }, ticks);
        }
    }

    [Theory]
    [InlineData("n0AZ n0BV n0CC n0DH n0FC", 5)]
    [InlineData("n0EY", 16)]
    public void BaVuongBossRepeatsAtOriginalPoint(string ids, int coefficient)
    {
        foreach (var id in ids.Split(' '))
        {
            var kit = Kit(id);
            var skill = kit.Attack!;
            var eff = Assert.Single(skill.Effects);
            Assert.Equal(0.051 * coefficient, eff.ScaleAt(1), 8);
            Assert.Equal(7, Assert.Single(eff.Procs).Chance(1));
            var boss = Boss();
            var hero = Hero(3);
            var world = World(kit, new() { boss, hero });
            var damage = new List<double>();
            world.OnStrike += r => damage.AddRange(r.Hits.Select(h => h.Damage));
            Assert.True(world.TryMobAttackProc(boss, skill, hero));
            hero.X += 1.562;
            world.Tick(6.0 / 32);
            Assert.Empty(damage);
            world.Tick(1.0 / 32);
            Assert.Single(damage);
            world.Tick(7.0 / 32);
            Assert.Equal(2, damage.Count);
            Assert.True(damage[0] > 0);
            Assert.Equal(damage[0] * 0.5, damage[1], 6);
        }
    }

    [Fact]
    public void VoDangSwingReachesFarTargetThreeTimesWithoutPlayerDoubleDamage()
    {
        foreach (string id in "n06I n06J n075 n0CA n0E8 n0ET n0FF".Split(' '))
        {
            var kit = Kit(id);
            var skill = kit.Attack!;
            var eff = Assert.Single(skill.Effects);
            Assert.Empty(eff.Procs);
            Assert.Equal(0.255, eff.ScaleAt(1), 8);
            var boss = Boss();
            var hero = Hero(14);
            var world = World(kit, new() { boss, hero });
            var hits = new List<double>();
            world.OnStrike += r => hits.AddRange(r.Hits.Select(_ => world.Time));
            Assert.True(world.TryMobAttackProc(boss, skill, hero));
            for (int i = 0; i < 48; i++) world.Tick(1.0 / 32);
            Assert.Equal(3, hits.Count);
            Assert.Equal(0.25, hits[1] - hits[0]);
            Assert.Equal(0.25, hits[2] - hits[1]);
        }
    }

    [Theory]
    [InlineData("n02M n03H n03X n0AY", 16)]
    [InlineData("n0BV n0CC n0DH", 32)]
    public void TuyQuyenPushesAlongFacingNotRadially(string ids, int coefficient)
    {
        foreach (string id in ids.Split(' '))
        {
            var kit = Kit(id);
            var skill = kit.Instant!;
            var eff = Assert.Single(skill.Effects);
            Assert.Equal(0.051 * coefficient, eff.ScaleAt(1), 8);
            Assert.Contains(eff.HitBuffs, b => b.Control == ControlStatus.Knockdown && b.Duration == 2 && b.ControlRatePct == 30);
            var boss = Boss();
            boss.FacingDeg = 0;
            var hero = Hero(0);
            hero.Z = 5;
            var world = World(kit, new() { boss, hero });
            Assert.True(world.TryMobCast(boss, skill, hero));
            world.Tick(0.25);
            Assert.Equal(2.34375, hero.X, 6);
            Assert.Equal(5, hero.Z, 6);
        }
    }

    [Theory]
    [InlineData("n06G n074 n07W n07Z n085 n0BB", 16)]
    [InlineData("n0C4", 50)]
    [InlineData("n0C8 n0DD n0DN", 32)]
    public void DaoHaiBossUsesPointRangeAndStopsChannelAtLanding(string ids, int coefficient)
    {
        foreach (var id in ids.Split(' '))
        {
            var kit = Kit(id);
            var skill = kit.Point!;
            var eff = Assert.Single(skill.Effects);
            Assert.Equal(0.051 * coefficient, eff.ScaleAt(1), 8);
            Assert.True(eff.ScaleOnBaseAttack);
            Assert.Equal(7, Assert.Single(eff.Procs).Chance(1));
            Assert.Equal(100, eff.StopOrderPct);
            Assert.Equal(0, eff.StopOrderPerLevel);
            Assert.Equal(skill.Range, eff.DashDistance);
            Assert.Equal("DGT_slide.mdl", skill.Vfx.CastModel);
            Assert.Equal("DGT_effect16.mdl", skill.Vfx.ImpactModel);
            var boss = Boss();
            var hero = Hero(16);
            var world = World(kit, new() { boss, hero });
            var stopped = new List<CombatEntity>();
            world.OnStopOrder += stopped.Add;
            var channel = CombatTestKit.Skill("channel", CombatTestKit.Dmg(SkillShape.SelfCircle));
            channel.Cast = new SkillCastSpec { ChannelSeconds = 3, Gated = true };
            hero.FreeCasting = true;
            hero.SkillLevels[channel.Id] = boss.SkillLevels[skill.Id] = 1;
            Assert.True(world.TryCast(hero, channel, null, 0, 0, out _, out var err), err);
            Assert.True(world.TryCast(boss, skill, hero, hero.X, 0, out var cast, out err), err);
            Assert.Equal(20.0 / 32, cast!.DashSeconds);
            world.Tick(19.0 / 32);
            Assert.True(world.IsChanneling(hero));
            world.Tick(1.0 / 32);
            Assert.False(world.IsChanneling(hero));
            Assert.Same(hero, Assert.Single(stopped));
            Assert.Equal(15.625, boss.X, 6);
            Assert.True(hero.CurrentHp < 1e9);
        }
    }

    [Theory]
    [InlineData("n039 n04A n04D n04O n04Q n07O n08E n07P", DamageKind.Internal, 5, "", "")]
    [InlineData("n06W", DamageKind.Physical, 5, "AncientProtectorMissile.mdl", "origin")]
    [InlineData("n04U n07Z n0FA", DamageKind.Physical, 10, "GyroCopterMissile.mdl", "chest")]
    public void DirectSwingOnlyHitsSelectedVictim(string ids, DamageKind kind, int coef, string model, string anchor)
    {
        foreach (var id in ids.Split(' '))
        {
            var kit = Kit(id);
            var attack = kit.Attack!;
            var e = Assert.Single(attack.Effects);
            Assert.Equal((kind, SkillShape.Single, 0.051 * coef), (e.DamageKind, e.Shape, e.StatScale));
            Assert.True(e.IgnoreRage && e.ScaleOnBaseAttack);
            if (model == "")
            {
                Assert.Equal("NoVisual", attack.Vfx.Archetype);
                Assert.Empty(attack.Vfx.Steps);
            }
            else
            {
                var fx = Assert.Single(attack.Vfx.Steps);
                Assert.Equal(("hit", model, anchor), (fx.Kind, fx.Model, fx.Anchor));
            }
            var boss = Boss(); var hero = Hero(); var other = Hero(); other.Id = "bystander";
            var world = World(kit, new List<CombatEntity> { boss, hero, other });
            var strikes = new List<StrikeRecord>();
            world.OnStrike += strikes.Add;
            Assert.True(world.TryMobAttackProc(boss, attack, hero));
            Assert.Equal(hero.Id, Assert.Single(Assert.Single(strikes).Hits).VictimId);
        }
    }

    [Theory]
    [InlineData("n04X", 5, DamageKind.Physical, 5, 10, 15)]
    [InlineData("n07Q", 5, DamageKind.Physical, 6, 12, 18)]
    [InlineData("n0BE", 5, DamageKind.Physical, 1, 6)]
    [InlineData("n0BF", 5, DamageKind.Physical, 8)]
    [InlineData("n0EX", 8, DamageKind.Physical, 8, 16)]
    [InlineData("n03S", 5, DamageKind.Internal, 8, 16, 24)]
    public void SectSwingMatchesJassTimerTicks(string id, int coef, DamageKind kind, params int[] ticks)
    {
        var kit = Kit(id);
        var skill = kit.Attack!;
        var boss = Boss(); var hero = Hero();
        var world = World(kit, new List<CombatEntity> { boss, hero });
        var times = new List<double>();
        world.OnStrike += r => { if (r.Hits.Count > 0) times.Add(world.Time); };
        Assert.True(world.TryMobAttackProc(boss, skill, hero));
        for (int i = 0; i < 32; ++i) world.Tick(1.0 / 32);
        Assert.Equal(ticks.Select(n => n / 32.0), times);
        Assert.All(skill.Effects, e => {
            Assert.Equal(kind, e.DamageKind);
            Assert.True(e.IgnoreRage && e.ScaleOnBaseAttack);
            Assert.Equal(0, e.StatScalePerLevel);
            Assert.All(e.Procs, p => Assert.Equal(7, p.Chance(1)));
        });
        Assert.Equal(0.051 * coef, skill.Effects[0].StatScale, 9);
        if (id == "n04X") Assert.Equal(0.051 * coef * 1.5, skill.Effects[1].StatScale, 9);
    }

    [Theory]
    [InlineData("n081", SkillShape.TargetCircle, 200, "EFF_Slam.mdx")]
    [InlineData("n08C", SkillShape.TargetCircle, 200, "EFF_Slam.mdx")]
    [InlineData("n0B4", SkillShape.SelfCircle, 400, "DGT_effect12.mdl")]
    [InlineData("n03A", SkillShape.SelfCircle, 300, "AncientProtectorMissile.mdl")]
    public void PhysicalSwingUsesMapAreaAndStun(string id, SkillShape shape, int radius, string model)
    {
        var skill = Kit(id).Attack!;
        Assert.Equal(model, skill.Vfx.Steps.Single().Model);
        Assert.All(skill.Effects, e => {
            Assert.Equal(DamageKind.Physical, e.DamageKind);
            Assert.Equal(shape, e.Shape);
            Assert.Equal(radius / 64.0, e.Radius, 9);
            Assert.True(e.IgnoreRage && e.ScaleOnBaseAttack);
            Assert.Equal(0.051 * (id == "n03A" ? 10 : 5), e.StatScale, 9);
        });
        if (id == "n0B4") Assert.Empty(skill.Effects[0].HitBuffs);
        else {
            var b = Assert.Single(skill.Effects[0].HitBuffs);
            Assert.Equal((ControlStatus.Stun, 50.0, 1.0), (b.Control, b.ControlRatePct, b.Duration));
        }
    }

    [Fact]
    public void ZlxSecondPulseStaysAtSwingOriginWithoutStunningAgain()
    {
        var kit = Kit("n03A");
        var boss = Boss(); var hero = Hero();
        var world = World(kit, new List<CombatEntity> { boss, hero });
        var times = new List<double>();
        world.OnStrike += r => { if (r.Hits.Count > 0) times.Add(world.Time); };
        Assert.Empty(kit.Attack!.Effects[1].HitBuffs);
        Assert.True(world.TryMobAttackProc(boss, kit.Attack, hero));
        boss.X = 20;
        CombatTestKit.Run(world, boss, new[] { hero }, 0.6);
        Assert.Equal(2, times.Count);
        Assert.Equal(0, times[0]);
        Assert.InRange(times[1], 0.4999, 0.55);
    }

    [Theory]
    [InlineData("n06M", 16)]
    [InlineData("n08B", 5)]
    [InlineData("n0DU", 10)]
    public void ZhwKitMatchesJass(string unitId, int feCoef)
    {
        var atk = Kit(unitId).Attack!;
        var e = atk.Effects[0];
        Assert.Equal(0.051 * feCoef, e.StatScale, 9);
        Assert.True(e.ScaleOnBaseAttack);
        Assert.True(e.IgnoreRage);
        Assert.Equal(DamageKind.Internal, e.DamageKind);
        Assert.Equal(SkillShape.TargetCircle, e.Shape);
        Assert.Equal(250.0 / 64, e.Radius, 9);
        Assert.Equal((0.5, 3, 0.5), (e.Delay, e.Waves, e.WaveInterval));
        Assert.Equal(0, atk.Cooldown);
        var wounded = e.HitBuffs.Single(b => b.Control == ControlStatus.Wounded);
        var root = e.HitBuffs.Single(b => b.Control == ControlStatus.Root);
        Assert.Equal((100.0, 2.0), (wounded.ControlRatePct, wounded.Duration));
        Assert.Equal((25.0, 1.5), (root.ControlRatePct, root.Duration));
        Assert.StartsWith("jass:zHW", atk.Sources["fn"]);
        Assert.Contains("tUknf", atk.Sources["feCoef"]);
    }

    [Fact]
    public void SeventeenUnitsUseZhw()
    {
        Kit("n06M");
        var ids = new[] { "n06M", "n06N", "n08B", "n04M", "n0B7", "n0B8", "n0BI", "n0BS", "n0DZ", "n0DU", "n08D", "n0BY", "n0DT", "n0E9", "n0EV", "n0F3", "n0FB" };
        Assert.All(ids, id => Assert.Equal("boss_" + id + "_attack", MobSkillCatalog.For(id)!.Attack!.Id));
    }

    [Fact]
    public void ZhwHitsThreeTimesEveryHalfSecondAtSwingPoint()
    {
        var kit = Kit("n06M");
        var boss = Boss();
        var hero = Hero();
        var all = new List<CombatEntity> { boss, hero };
        var world = World(kit, all);
        var times = new List<double>();
        world.OnStrike += r => { if (r.Hits.Count > 0) times.Add(world.Time); };
        Assert.True(world.TryMobAttackProc(boss, kit.Attack!, hero));
        hero.X = 2 + 250.0 / 64 + 0.5; // rời vùng sau lúc vung: tâm cố định tại chỗ cũ
        CombatTestKit.Run(world, boss, new[] { hero }, 0.9);
        Assert.Empty(times);
        hero.X = 2;
        CombatTestKit.Run(world, boss, new[] { hero }, 1.0);
        Assert.Equal(2, times.Count);
        Assert.All(times, t => Assert.True(t >= 0.99 - 1e-9));
    }

    [Fact]
    public void AttackProcIgnoresRage()
    {
        var kit = Kit("n06M");
        double Dealt(bool enraged)
        {
            var boss = Boss();
            boss.Enraged = enraged;
            var hero = Hero();
            var all = new List<CombatEntity> { boss, hero };
            var world = World(kit, all, seed: 11);
            double sum = 0;
            world.OnStrike += r => sum += r.Hits.Sum(h => h.Damage);
            world.TryMobAttackProc(boss, kit.Attack!, hero);
            CombatTestKit.Run(world, boss, new[] { hero }, 0.6);
            return sum;
        }
        double normal = Dealt(false);
        Assert.True(normal > 0);
        Assert.Equal(normal, Dealt(true), 6);
    }

    [Fact]
    public void HitBuffsRollTheirOwnChance()
    {
        var eff = CombatTestKit.Dmg(SkillShape.TargetCircle, 3, 0.01);
        eff.IgnoreDodge = true;
        eff.HitBuffs.Add(new BuffDefinition { Id = "r", IsDebuff = true, Duration = 1, Control = ControlStatus.Root, ControlRatePct = 25 });
        eff.HitBuffs.Add(new BuffDefinition { Id = "w", IsDebuff = true, Duration = 1, Control = ControlStatus.Wounded });
        var skill = CombatTestKit.Skill("hb", eff);
        skill.Cooldown = 0;
        var (world, hero, dummies) = CombatTestKit.Setup(skill);
        var front = dummies.Single(d => d.Id == "front");
        int rooted = 0, wounded = 0;
        world.OnBuff += b =>
        {
            if (b.EntityId != front.Id) return;
            if (b.BuffId == "r") rooted++;
            if (b.BuffId == "w") wounded++;
        };
        for (int i = 0; i < 400; i++)
        {
            front.Buffs.Remove("r"); front.Buffs.Remove("w"); // đang dính đúng loại thì không làm mới
            world.TryCast(hero, skill, front, front.X, front.Z, out _, out _);
        }
        Assert.Equal(400, wounded);
        Assert.InRange(rooted, 70, 130);
    }

    [Fact]
    public void BossSwingFiresAttackProcEverySwingAndKeepsAttackAnim()
    {
        var kit = Kit("n06M");
        var boss = Boss();
        var hero = Hero();
        var all = new List<CombatEntity> { boss, hero };
        var world = World(kit, all);
        int procs = 0;
        var ai = new MobAiController { AttackRange = 3, Skills = new MobSkillBrain(kit) };
        bool Proc(CombatEntity m, SkillDefinition s, CombatEntity t) { procs++; return world.TryMobAttackProc(m, s, t); }
        ai.Update(boss, new[] { hero }, 0.05, new Random(1), attackProc: Proc);
        Assert.Equal(1, procs);
        Assert.Equal("Attack", boss.AnimState);
        for (int i = 0; i < 60; i++) { boss.Tick(0.05); ai.Update(boss, new[] { hero }, 0.05, new Random(1), attackProc: Proc); }
        Assert.True(procs >= 2);
        Assert.Equal(0, boss.SkillCooldowns.GetValueOrDefault(kit.Attack!.Id));
    }

    [Fact]
    public void Zi2FiresThreeWaterMissilesThatDrainManaAndMayRoot()
    {
        var e = Kit("n054").Attack!.Effects[0];
        Assert.Equal(new[] { 0.0, 15, -15 }, e.BranchAnglesDeg);
        Assert.Equal(15.0, e.TravelSpeed, 9);
        Assert.Equal(50.0 / 64, e.MissileStartOffset, 9);
        Assert.Equal(950.0 / 64, e.Length, 9);
        Assert.Equal(ElementType.Thuy, e.Element);
        Assert.Equal(0.1, e.TargetManaLossPct, 9);
        Assert.Equal((15.0, ControlStatus.Root, 2.0), (e.HitBuffs[0].ControlRatePct, e.HitBuffs[0].Control, e.HitBuffs[0].Duration));
        Assert.Equal(0.051 * 4, e.StatScale, 9);
    }

    [Fact]
    public void Z26SlowsWithEffectChamNumbers()
    {
        var e = Kit("n04W").Attack!.Effects[0];
        Assert.Equal(7.5, e.TravelSpeed, 9);
        var slow = e.HitBuffs.Single();
        Assert.Equal((50.0, ControlStatus.Slow, 2.0), (slow.ControlRatePct, slow.Control, slow.Duration));
        Assert.Contains(slow.Modifiers, m => m.Stat == StatKey.TocChayPct && Math.Abs(m.Value + 0.9) < 1e-9);
        Assert.Contains(slow.Modifiers, m => m.Stat == StatKey.TocDanhPct && Math.Abs(m.Value + 0.75) < 1e-9);
    }

    [Fact]
    public void ZbuReusesThienLoiPhuWithBossDamage()
    {
        var atk = Kit("n0BG").Attack!;
        var e = atk.Effects[0];
        var sect = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir).Skills["con_lon_03"].Effects[0];
        Assert.Equal((sect.Radius, sect.Waves, sect.WaveInterval, sect.Quang), (e.Radius, e.Waves, e.WaveInterval, e.Quang));
        Assert.Equal(0.051 * 5, e.ScaleAt(1), 9);
        Assert.Empty(e.Procs);
        Assert.Equal(0.2, e.Delay, 9);
        Assert.True(e.ScaleOnBaseAttack && e.IgnoreRage);
    }

    [Fact]
    public void MissileStartOffsetShiftsReachAndManaLossApplies()
    {
        var eff = CombatTestKit.Dmg(SkillShape.Line, scale: 0.01);
        eff.Kind = SkillEffectKind.Projectile; eff.IgnoreDodge = true;
        eff.TravelSpeed = 10; eff.MissileStartOffset = 5; eff.Length = 9; eff.LineWidth = 1; eff.TargetManaLossPct = 0.1;
        var (world, hero, dummies) = CombatTestKit.Setup(CombatTestKit.Skill("m", eff));
        var front = dummies.Single(d => d.Id == "front"); // x = 4: chạm khi tâm đạn tới 4.5 − 5 < 0 → nhịp đầu
        front.CurrentMp = 100;
        var hit = new List<string>();
        world.OnStrike += r => hit.AddRange(r.Hits.Select(h => h.VictimId));
        world.TryCast(hero, world.Catalog["m"], null, 20, 0, out _, out _);
        CombatTestKit.Run(world, hero, dummies, 1.0);
        Assert.Contains("front", hit);
        Assert.DoesNotContain("front_far", hit); // x = 12 > 9
        Assert.Equal(90, front.CurrentMp, 6);
    }

    [Fact]
    public void FixedElementOverridesCasterElement()
    {
        var eff = CombatTestKit.Dmg(SkillShape.TargetCircle, 3, 1.0);
        eff.IgnoreDodge = true;
        double Dealt(ElementType? el)
        {
            eff.Element = el;
            var (world, hero, dummies) = CombatTestKit.Setup(CombatTestKit.Skill("el", eff));
            hero.BaseStats.Element = ElementType.Hoa;
            var front = dummies.Single(d => d.Id == "front");
            front.BaseStats.Element = ElementType.Kim;
            world.TryCast(hero, world.Catalog["el"], front, front.X, front.Z, out var r, out _);
            return r!.ImmediateStrikes.SelectMany(x => x.Hits).Single(h => h.VictimId == "front").Damage;
        }
        Assert.NotEqual(Dealt(null), Dealt(ElementType.Thuy), 3);
        Assert.Equal(Dealt(ElementType.Hoa), Dealt(null), 6);
    }

    [Fact]
    public void DodgedHitKeepsHpAndManaButStillTakesDebuffs()
    {
        var eff = CombatTestKit.Dmg(SkillShape.TargetCircle, 3, 0.01);
        eff.TargetManaLossPct = 0.5;
        eff.HitBuffs.Add(new BuffDefinition { Id = "w", IsDebuff = true, Duration = 1, Control = ControlStatus.Wounded });
        eff.HitBuffs.Add(new BuffDefinition { Id = "good", IsDebuff = false, Duration = 1 });
        var skill = CombatTestKit.Skill("dg", eff);
        skill.Cooldown = 0;
        var (world, hero, dummies) = CombatTestKit.Setup(skill);
        var front = dummies.Single(d => d.Id == "front");
        front.IsStaticDummy = false;
        front.BaseStats.NeTranh = 1e6;
        int dodged = 0, landed = 0;
        for (int i = 0; i < 300; i++)
        {
            front.Buffs.Remove("w"); front.Buffs.Remove("good");
            front.CurrentMp = 100;
            world.TryCast(hero, skill, front, front.X, front.Z, out var r, out _);
            var hit = r!.ImmediateStrikes.SelectMany(x => x.Hits).Single(x => x.VictimId == "front");
            Assert.Contains(front.Buffs.ActiveBuffs, b => b.Def.Id == "w");
            if (hit.IsDodged)
            {
                dodged++;
                Assert.Equal(100, front.CurrentMp, 6);
                Assert.DoesNotContain(front.Buffs.ActiveBuffs, b => b.Def.Id == "good");
            }
            else { landed++; Assert.Equal(50, front.CurrentMp, 6); }
        }
        Assert.True(dodged > 0);
    }
}
