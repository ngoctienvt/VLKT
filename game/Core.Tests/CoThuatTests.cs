using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Cổ thuật Ngũ Độc Cổ Sư theo JASS: zns Độc Cổ, zEQ Hương Cổ, zoX Thi Cổ, zn0 Yêu Cổ, zEs Huyễn Cổ, zBV Tàm Cổ.</summary>
public class CoThuatTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);

    private static (CombatWorld w, CombatEntity hero, CombatEntity mob, List<CombatEntity> all, List<HitEntry> hits) World()
    {
        var hero = CombatTestKit.Caster();
        hero.SectId = "ngu_doc"; hero.Branch = "co_su";
        hero.CurrentMp = 1e6; hero.Potentials.NoiCong = 90; hero.FreeCasting = true;
        var mob = CombatTestKit.Dummy("m", 3, 0);
        mob.ChuyenSinh = hero.ChuyenSinh;
        var all = new List<CombatEntity> { hero, mob };
        var w = new CombatWorld(Db.Skills, new Random(2)) { EntitySource = () => all, Sink = { Difficulty = CombatTestKit.Unscaled } };
        w.Register(hero); w.Register(mob);
        var hits = new List<HitEntry>();
        w.OnStrike += r => hits.AddRange(r.Hits);
        return (w, hero, mob, all, hits);
    }

    private static void Cast(CombatWorld w, CombatEntity hero, string id, CombatEntity? target)
    {
        hero.SkillLevels[id] = 1;
        Assert.True(w.TryCast(hero, Db.Skills[id], target, target?.X ?? hero.X, target?.Z ?? hero.Z, out _, out var err), err);
    }

    private static double Nc(CombatEntity hero) => 90 + JassCombatCurves.StartingPotential;
    private static double PoisonTick(CombatEntity hero, double coef) => coef * Nc(hero) + hero.GetEffectiveStats().DocSat;
    private static bool Has(CombatEntity e, string id) => e.Buffs.ActiveBuffs.Any(b => b.Def.Id == id);

    [Fact]
    public void DocCo_SingleTarget_FifteenTicks_RecastReplacesOldLoop()
    {
        var (w, hero, mob, all, hits) = World();
        var other = CombatTestKit.Dummy("o", 3.5, 0); all.Add(other); w.Register(other);
        Cast(w, hero, "ngu_doc_cs_03", mob);
        CombatTestKit.Run(w, hero, all.Skip(1), 20);
        double tick = PoisonTick(hero, 15);
        Assert.Equal(15, hits.Count(h => h.VictimId == "m" && Math.Abs(h.Damage - tick) < 1e-6));
        Assert.DoesNotContain(hits, h => h.VictimId == "o" && h.Damage > 0);

        hits.Clear();
        Cast(w, hero, "ngu_doc_cs_03", mob);
        CombatTestKit.Run(w, hero, all.Skip(1), 4.25);
        Cast(w, hero, "ngu_doc_cs_03", mob);
        CombatTestKit.Run(w, hero, all.Skip(1), 20);
        // Lần đầu kịp 4 nhịp (2.5, 3.5, 4.5, 5.5s) trước khi lần sau gắn lại dấu lúc 5.75s, rồi lần sau đủ 15 nhịp.
        Assert.Equal(19, hits.Count(h => h.VictimId == "m" && Math.Abs(h.Damage - tick) < 1e-6));
    }

    [Fact]
    public void HuongCo_RaisesOwnArmor_RemovesOtherDefensiveCo()
    {
        var (w, hero, mob, all, _) = World();
        Cast(w, hero, "ngu_doc_cs_08", null);
        CombatTestKit.Run(w, hero, all.Skip(1), 2);
        Assert.True(Has(hero, "yeu_co"));
        var before = hero.GetEffectiveStats();
        Cast(w, hero, "ngu_doc_cs_05", null);
        CombatTestKit.Run(w, hero, all.Skip(1), 2);
        Assert.False(Has(hero, "yeu_co"));
        var after = hero.GetEffectiveStats();
        Assert.Equal(before.NgoaiPhong + Math.Floor(0.12 * before.NgoaiPhong), after.NgoaiPhong, 6);
        Assert.Equal(before.NoiPhong + Math.Floor(0.12 * before.NoiPhong), after.NoiPhong, 6);
    }

    [Fact]
    public void HuongCo_AttackerRooted_FifteenTimesFifteenPercent()
    {
        var holder = CombatTestKit.Caster();
        var b = Db.Skills["ngu_doc_cs_05"].Effects[0].Buff!;
        holder.Buffs.Apply(b, holder.Id);
        var rng = new Random(11);
        int roots = 0;
        const int n = 20000;
        for (int i = 0; i < n; i++)
        {
            var atk = CombatTestKit.Dummy("a" + i, 1, 0);
            var r = AttackedReactionRules.OnAttacked(atk, holder, rng);
            if (r != null) { Assert.Equal(ControlStatus.Root, r.Control); Assert.Equal(2, r.Duration, 6); roots++; }
        }
        // 15% lần lăn của zXwa8 rồi zz5 lăn tiếp 15%: ~2.25%.
        Assert.InRange(roots, (int)(n * 0.0225 * 0.8), (int)(n * 0.0225 * 1.2));
    }

    [Fact]
    public void YeuCo_AbsorbsFifteenControls_ThenExpires()
    {
        var (w, hero, mob, all, _) = World();
        Cast(w, hero, "ngu_doc_cs_08", null);
        CombatTestKit.Run(w, hero, all.Skip(1), 2);
        Assert.Equal(15, hero.Buffs.ActiveBuffs.Single(x => x.Def.Id == "yeu_co").Charges);
        var stun = new BuffDefinition { Id = "s", IsDebuff = true, Duration = 1, Control = ControlStatus.Stun };
        var rng = new Random(1);
        for (int i = 0; i < 15; i++) Assert.Null(ControlResistRules.Resolve(hero, stun, rng));
        Assert.False(Has(hero, "yeu_co"));
        Assert.NotNull(ControlResistRules.Resolve(hero, stun, rng));
    }

    [Fact]
    public void HuyenCo_NegatesDamage_RaisesInternalAttack_RemovesHuongCo()
    {
        var (w, hero, mob, all, _) = World();
        Cast(w, hero, "ngu_doc_cs_05", null);
        CombatTestKit.Run(w, hero, all.Skip(1), 2);
        var before = hero.GetEffectiveStats();
        hero.Buffs.Remove("huong_co");
        before = hero.GetEffectiveStats();
        Cast(w, hero, "ngu_doc_cs_05", null);
        CombatTestKit.Run(w, hero, all.Skip(1), 2);
        Cast(w, hero, "ngu_doc_cs_10", null);
        CombatTestKit.Run(w, hero, all.Skip(1), 2.1);           // zd6 gồng 2s rồi pvoe mới phát
        Assert.False(Has(hero, "huong_co"));
        var st = hero.GetEffectiveStats();
        Assert.Equal(0.99, st.MienDichPct, 6);
        Assert.Equal(0.99, st.PoisonTakenReducePct, 6);
        Assert.Equal(before.NoiKich + Math.Floor(0.15 * before.NoiKich), st.NoiKich, 6);
    }

    [Fact]
    public void ThiCo_TargetDealingDamage_TakesFlatReflect()
    {
        var (w, hero, mob, all, _) = World();
        w.Sink.Difficulty = GameDifficulty.HiepKhach;   // phản đòn dùng hệ số thật
        Cast(w, hero, "ngu_doc_cs_07", mob);
        CombatTestKit.Run(w, hero, all.Skip(1), 2);
        Assert.True(Has(mob, "thi_co"));
        double flat = 20 * Nc(hero) * hero.GetTagDamageMultiplier(Db.Skills["ngu_doc_cs_07"].Tags);
        double hp = mob.CurrentHp;
        mob.DamageSink!.Apply(mob, hero, 100, "");
        Assert.Equal(hp - flat * CombatDamageSink.ReflectHeroFactor, mob.CurrentHp, 6);

        // Mục tiêu cao hơn đúng 1 cấp chuyển sinh: một nửa.
        mob.Buffs.Remove("thi_co");
        mob.ChuyenSinh = hero.ChuyenSinh + 1;
        Cast(w, hero, "ngu_doc_cs_07", mob);
        CombatTestKit.Run(w, hero, all.Skip(1), 2);
        hp = mob.CurrentHp;
        var pet = CombatTestKit.Dummy("p", 3, 1, team: 0);
        mob.DamageSink!.Apply(mob, pet, 100, "");
        Assert.Equal(hp - flat * 0.5, mob.CurrentHp, 6);
    }

    [Fact]
    public void TamCo_ResonanceByDocAndThiCo_PoisonEvery2s_ExplodesAt12s()
    {
        var (w, hero, mob, all, hits) = World();
        var near = CombatTestKit.Dummy("n", 3, 4); all.Add(near); w.Register(near);
        Cast(w, hero, "ngu_doc_cs_03", mob);
        CombatTestKit.Run(w, hero, all.Skip(1), 2);
        Cast(w, hero, "ngu_doc_cs_07", mob);
        CombatTestKit.Run(w, hero, all.Skip(1), 2);
        hits.Clear();
        Cast(w, hero, "ngu_doc_cs_11", mob);
        CombatTestKit.Run(w, hero, all.Skip(1), 2);
        Assert.True(Has(mob, "tam_co"));
        Assert.True(Has(mob, "tam_co_dt"));
        Assert.False(Has(mob, "tam_co_t"));
        Assert.False(Has(hero, "tam_co_caster"));
        Assert.Equal(0.2, mob.GetEffectiveStats().ReduceNoiDmgOutPct, 6);
        CombatTestKit.Run(w, hero, all.Skip(1), 13);
        double tick = PoisonTick(hero, 40);
        Assert.Equal(6, hits.Count(h => h.VictimId == "m" && Math.Abs(h.Damage - tick) < 1e-6));
        // Nổ r=300wc3 trúng cả kẻ địch đứng cạnh (4m < 4.6875m).
        Assert.Single(hits, h => h.VictimId == "n" && h.Damage > 0);
        // Không thi triển lên mục tiêu đang có Tàm Cổ.
        Cast(w, hero, "ngu_doc_cs_11", mob);
        CombatTestKit.Run(w, hero, all.Skip(1), 2);
        Assert.False(w.TryCast(hero, Db.Skills["ngu_doc_cs_11"], mob, mob.X, mob.Z, out _, out _));
    }

    [Fact]
    public void TamCo_OnlyThiCo_SlowsTargetAttack_AndCasterCastSpeed_ExplodesEarlyOnDeath()
    {
        var (w, hero, mob, all, hits) = World();
        var near = CombatTestKit.Dummy("n", 3, 4); all.Add(near); w.Register(near);
        Cast(w, hero, "ngu_doc_cs_07", mob);
        CombatTestKit.Run(w, hero, all.Skip(1), 2);
        Cast(w, hero, "ngu_doc_cs_11", mob);
        CombatTestKit.Run(w, hero, all.Skip(1), 2);
        Assert.True(Has(mob, "tam_co_t"));
        Assert.True(Has(hero, "tam_co_caster"));
        Assert.Equal(-0.25, hero.GetEffectiveStats().TocDoXuatChieuPct, 6);
        hits.Clear();
        mob.CurrentHp = 0;
        CombatTestKit.Run(w, hero, all.Skip(1), 0.2);
        Assert.Single(hits, h => h.VictimId == "n" && h.Damage > 0);
    }
}
