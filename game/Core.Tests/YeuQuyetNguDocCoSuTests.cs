using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Ngũ Độc Cổ Sư (B2 = 13): yếu quyết trong hàm chiêu và Cổ Mẫu (cao cấp: c2 = 5).</summary>
public class YeuQuyetNguDocCoSuTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);

    private static MatTichMods Equip(params (int idx, bool cc)[] eq)
    {
        var p = new ProgressionState { MatTichTier = 2, MatTichLevel = 100 };
        foreach (var (idx, cc) in eq)
        {
            p.Repeatable.YeuQuyet.Add(idx);
            if (cc) p.YeuQuyetCaoCap.Add(idx);
            Assert.Equal("", YeuQuyetRules.Equip(p, idx));
        }
        return YeuQuyetRules.Compute(p, 13);
    }

    private static (CombatWorld w, CombatEntity hero, CombatEntity mob, List<CombatEntity> all) World(MatTichMods m)
    {
        var hero = CombatTestKit.Caster();
        hero.SectId = "ngu_doc"; hero.Branch = "co_su";
        hero.CurrentMp = 1e6; hero.Potentials.NoiCong = 90; hero.FreeCasting = true;
        hero.MatTich = m;
        var mob = CombatTestKit.Dummy("m", 3, 0);
        mob.ChuyenSinh = hero.ChuyenSinh;
        var all = new List<CombatEntity> { hero, mob };
        var w = new CombatWorld(Db.Skills, new Random(2)) { EntitySource = () => all };
        w.Register(hero); w.Register(mob);
        return (w, hero, mob, all);
    }

    private static void Cast(CombatWorld w, CombatEntity hero, string id, CombatEntity? target, SkillDefinition? sk = null)
    {
        hero.SkillLevels[id] = 1;
        hero.SkillCooldowns.Clear();
        Assert.True(w.TryCast(hero, sk ?? Db.Skills[id], target, target?.X ?? hero.X, target?.Z ?? hero.Z, out _, out var err), err);
    }

    private static SkillDefinition Mod(string id, MatTichMods m) => MatTichSkillMods.Apply(Db.Skills[id], m, () => 0);

    [Fact]
    public void ClonedValues_MatchJass()
    {
        var m = Equip((3, false), (11, false), (5, true), (10, true), (12, true));  // ô 4, 12 W9; ô 6, 11, 13 cao cấp
        int qd12 = m.Qd(12), qd4 = m.Qd(4);
        Assert.Equal(1.5 * (1 - 0.01 * (qd12 + qd4)), Mod("ngu_doc_cs_04", m).Cast!.ChannelSeconds, 9);
        Assert.Equal(1.5 * (1 - 0.01 * qd12), Mod("ngu_doc_cs_09", m).Cast!.ChannelSeconds, 9);
        Assert.Equal(2 * (1 - 0.01 * qd12), Mod("ngu_doc_cs_10", m).Cast!.ChannelSeconds, 9);
        Assert.Equal(2, Db.Skills["ngu_doc_cs_10"].Cast!.ChannelSeconds, 9);
        var s6 = Mod("ngu_doc_cs_06", m);
        Assert.Equal(120 / 64.0 * 1.65, s6.Effects[0].Radius, 9);
        Assert.Equal(1.75 * 1.35, s6.Effects[0].StatScale, 9);
        var s11 = Mod("ngu_doc_cs_11", m);
        Assert.Equal(21, s11.Effects[0].HitBuffs[0].Duration, 9);
        Assert.All(s11.Effects[0].ConditionalHitBuffs, c => Assert.Equal(21, c.TargetBuff.Duration, 9));
        Assert.Equal(10, s11.Effects[1].Waves);                       // nhịp mỗi 2s tới 21s
        Assert.Equal(21, s11.Effects[2].Delay, 9);
        var s13 = Mod("ngu_doc_cs_13", m);
        Assert.Equal(7 * 1.6, s13.Effects[0].StatScale, 9);
        Assert.Equal(100 * 1.6, s13.Effects[0].OnHit[0].StatScale, 9);
    }

    [Fact]
    public void DocCo_UoLongerTicks_W9DoubleChance()
    {
        var m = Equip((2, true));                                       // ô 3: qd 20, qo 6
        var s3 = Mod("ngu_doc_cs_03", m);
        Assert.Equal(21, s3.Effects[0].HitBuffs[0].Duration, 9);
        Assert.Equal(21, s3.Effects[1].Waves);
        Assert.Equal(20, s3.Effects[1].HitMultChancePct, 9);
        Assert.Equal(2, s3.Effects[1].HitMult, 9);
        var (w, hero, mob, all) = World(m);
        int hits = 0;
        w.OnStrike += r => hits += r.Hits.Count(h => h.VictimId == "m" && h.Damage > 0);
        Cast(w, hero, "ngu_doc_cs_03", mob);
        CombatTestKit.Run(w, hero, all.Skip(1), 30);
        Assert.Equal(21, hits);
    }

    [Fact]
    public void HuongCo_BonusRoll_ArmorTimes1Point2_UoNegate()
    {
        var m = Equip((4, true));                                       // ô 5: qd 24, qo 8
        var s5 = Mod("ngu_doc_cs_05", m);
        Assert.Equal(24, s5.Effects[0].BuffOwnStatModsBonusChancePct, 9);
        Assert.Equal(8, s5.Effects[0].Buff!.DamageNegateChancePct, 9);
        var (w, hero, _, all) = World(Equip());
        double armor = hero.GetEffectiveStats().NgoaiPhong;
        s5.Effects[0].BuffOwnStatModsBonusChancePct = 100;
        Cast(w, hero, "ngu_doc_cs_05", null, s5);
        CombatTestKit.Run(w, hero, all.Skip(1), 2);
        double add = Math.Floor(Math.Floor(0.12 * armor) * 1.2);
        Assert.Equal(armor + add, hero.GetEffectiveStats().NgoaiPhong, 6);
    }

    [Fact]
    public void ThiCo_W9LongerAndAccuracy_UoRandomControlEvery2s()
    {
        var m = Equip((6, true));                                       // ô 7: qd 30, qo 85
        var (w, hero, mob, all) = World(m);
        double e6 = mob.GetEffectiveStats().ChinhXac;
        Cast(w, hero, "ngu_doc_cs_07", mob);
        CombatTestKit.Run(w, hero, all.Skip(1), 2);
        var tc = mob.Buffs.ActiveBuffs.Single(b => b.Def.Id == "thi_co");
        Assert.Equal(39, tc.Def.Duration, 6);
        Assert.Equal(85, tc.Def.TickRandomControlRatePct, 9);
        Assert.Equal(e6 + Math.Floor(0.3 * e6), mob.GetEffectiveStats().ChinhXac, 6);
        var seen = new HashSet<string>();
        for (int i = 0; i < 40; i++)
        {
            CombatTestKit.Run(w, hero, all.Skip(1), 0.5, 0.05);
            foreach (var b in mob.Buffs.ActiveBuffs.Where(b => b.Def.Control != ControlStatus.None)) seen.Add(b.Def.Id);
        }
        Assert.NotEmpty(seen);
        Assert.All(seen, id => Assert.StartsWith("ct_", id));
    }

    [Fact]
    public void YeuCo_W9HealsEvery5s_UoMoreCharges()
    {
        var m = Equip((7, true));                                       // ô 8: qd 6, qo 12
        var (w, hero, _, all) = World(m);
        Cast(w, hero, "ngu_doc_cs_08", null);
        CombatTestKit.Run(w, hero, all.Skip(1), 1.6, 0.01);
        var b = hero.Buffs.ActiveBuffs.Single(x => x.Def.Id == "yeu_co");
        Assert.Equal(13 + 2 + 12, b.Def.ControlCharges);
        double max = hero.GetEffectiveStats().MaxHp;
        hero.CurrentHp = 1000;
        CombatTestKit.Run(w, hero, all.Skip(1), 5.0, 0.01);
        Assert.Equal(1000 + 0.06 * max, hero.CurrentHp, 6);
    }

    [Fact]
    public void TamCo_UoTargetTakesExtraPoison()
    {
        var m = Equip((10, true));                                      // ô 11: qo 25
        var (w, hero, mob, all) = World(m);
        Cast(w, hero, "ngu_doc_cs_11", mob);
        CombatTestKit.Run(w, hero, all.Skip(1), 2);
        Assert.Equal(0.25, mob.GetEffectiveStats().TakeExtraPoisonPct, 9);
    }

    [Fact]
    public void CoMau_KingBreed_AndKeepLoss_AndInterval()
    {
        var st = new CoMauState { Doc = 100, Huyet = 100, Linh = 100, Sa = 100, Hunger = 50 };
        var say = new List<string>();
        CoMauRules.Breed(st, new Random(1), say, kingBreed: true);
        Assert.Equal(400 / 32 + 4 + 4, st.Count(CoKind.Co));
        foreach (var k in new[] { CoKind.Doc, CoKind.Huong, CoKind.Thi, CoKind.Yeu, CoKind.Tam, CoKind.Huyen }) Assert.Equal(4, st.Count(k));
        Assert.Equal(1, st.Count(CoKind.Linh));
        Assert.Equal(1, st.Count(CoKind.VoAnh));
        Assert.Equal("Cổ Mẫu đã sinh ra 4 Độc Cổ, Hương Cổ, Thi Cổ, Yêu Cổ, Tàm Cổ, Huyễn Cổ", say[0]);

        var st2 = new CoMauState { Doc = 80, Huyet = 80, Linh = 80, Sa = 70, Hunger = 50 };
        CoMauRules.Breed(st2, new Random(1), new List<string>(), kingBreed: true);
        Assert.Equal(310 / 32 + 4 + 2, st2.Count(CoKind.Co));
        Assert.Equal(15, new[] { CoKind.Doc, CoKind.Huong, CoKind.Thi, CoKind.Yeu, CoKind.Tam, CoKind.Huyen }.Sum(k => st2.Count(k)));
        Assert.Equal(5, st2.Count(CoKind.Doc) + st2.Count(CoKind.Huong));

        var st3 = new CoMauState { Doc = 5, Hunger = 50 };
        CoMauRules.FeedOne(st3, 12, 100, new Random(1));              // Đuôi Thỏ: Độc −1 bị giữ
        Assert.Equal(5, st3.Doc);
        Assert.Equal(1, st3.Linh);

        var m = Equip((1, true), (2, true));                            // ô 2 uO qo 100; ô 3 qd 20
        var hero = CombatTestKit.Caster();
        hero.SectId = "ngu_doc"; hero.Branch = "co_su"; hero.MatTich = m;
        hero.SkillLevels["ngu_doc_cs_02"] = 1;
        Assert.Equal(67 - 20, CoMauRules.IntervalFor(hero, Db.Skills));
        Assert.True(CoMauRules.KingBreed(hero));
        Assert.Equal(100, CoMauRules.KeepLossChancePct(hero), 9);
    }
}
