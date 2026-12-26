using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Yếu quyết có tham số zoN viết dạng $hex / hằng Fh: số liệu, câu mô tả và hiệu lực trong chiêu (cao cấp: c2 = 5).</summary>
public class YeuQuyetHexNumberTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);

    private static MatTichMods Equip(int b2, int idx, bool cc)
    {
        var p = new ProgressionState { MatTichTier = 2, MatTichLevel = 100 };
        p.Repeatable.YeuQuyet.Add(idx);
        if (cc) p.YeuQuyetCaoCap.Add(idx);
        Assert.Equal("", YeuQuyetRules.Equip(p, idx));
        return YeuQuyetRules.Compute(p, b2);
    }

    private static (CombatWorld w, CombatEntity hero) World(string skill, MatTichMods? m, double kp, params CombatEntity[] others)
    {
        var hero = CombatTestKit.Caster();
        hero.CurrentMp = 1e6; hero.FreeCasting = true; hero.BaseStats.IsMounted = skill.StartsWith("duong_gia"); hero.BaseStats.TiLePhatDongPhuPct = kp;
        hero.SkillCatalog = Db.Skills; hero.SkillLevels[skill] = 1;
        if (m != null) hero.MatTich = m;
        var all = others.Prepend(hero).ToList();
        var w = new CombatWorld(Db.Skills, new Random(5)) { EntitySource = () => all };
        foreach (var e in all) w.Register(e);
        return (w, hero);
    }

    private static void Cast(CombatWorld w, CombatEntity hero, string skill, double x, IEnumerable<CombatEntity> others, double seconds)
    {
        Assert.True(w.TryCast(hero, Db.Skills[skill], null, x, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, others, seconds);
    }

    [Theory]
    [InlineData(3, 1, 100, 50, 10, 4)] [InlineData(3, 4, 11, 5, 160, 40)] [InlineData(3, 9, 3, 2, 150, 50)]
    [InlineData(4, 3, 25, 15, 249, 150)] [InlineData(5, 4, 12, 4, 125, 75)] [InlineData(5, 9, 7, 2, 2000, 2000)]
    [InlineData(7, 11, 2000, 1000, 10, 15)] [InlineData(8, 10, 10, 4, 100, 50)] [InlineData(9, 1, 5, 2, 100, 50)]
    [InlineData(10, 1, 10, 8, 100, 50)] [InlineData(11, 1, 10, 6, 100, 50)] [InlineData(12, 2, 1000, 300, 10, 2)]
    [InlineData(14, 1, 200, 60, 10, 3)] [InlineData(14, 6, 10, 2, 1600, 600)] [InlineData(18, 2, 0, 10, 0, 200)]
    [InlineData(19, 11, 0, 20, 0, 160)]
    public void Numbers_MatchJass(int b2, int idx, double qm, double qB, double q1, double qX)
    {
        var r = YeuQuyetRules.Row(b2, idx)!;
        Assert.Equal((qm, qB, q1, qX), (r.QdBase, r.QdPer, r.QoBase, r.QoPer));
    }

    [Fact]
    public void EveryRow_ShowsANonZeroValueInItsText()
    {
        foreach (var (b2, rows) in YeuQuyetData.ByB2)
            foreach (var r in rows)
            {
                Assert.True(r.Qd(5) != 0 || r.Qo(5) != 0, $"{b2}: {r.Name}");
                Assert.True(r.Effect(5).Any(char.IsDigit) && r.CaoCapEffect(5).Any(char.IsLetterOrDigit), $"{b2}: {r.Name}");
            }
    }

    [Fact]
    public void InertRows_AreExactlyTheSixDeadInTheOriginalMap()
    {
        var inert = from b2 in YeuQuyetData.ByB2.Keys from r in YeuQuyetData.ByB2[b2] from cc in new[] { false, true }
                    where YeuQuyetRules.IsInert(b2, r.Index, cc) orderby b2, r.Index select $"{r.Name}:{cc}";
        Assert.Equal(["Bích Thương Quyết:True", "Thiên Cân Quyết:False", "Dẫn Hồn Chú Quyết:False", "Vô Thiên Quyết:False",
            "Thiên Lại Quyết:False", "Nghiệp Hỏa Trận Quyết:True"], inert);
    }

    [Fact]
    public void Text_HasUnitAndSentence()
    {
        Assert.Equal("Lực tấn công bút pháp tăng 50%", YeuQuyetRules.Row(18, 2)!.Effect(5));
        Assert.Equal("Điểm chính xác tăng 1000", YeuQuyetRules.Row(18, 2)!.CaoCapEffect(5));
        Assert.Contains("350", YeuQuyetRules.Row(3, 1)!.Effect(5));
    }

    [Fact]
    public void CaiBangChuong_WidensThreeSkills()
    {
        var m = Equip(10, 1, false);        // qd = 10 + 8 × 5 = 50
        SkillEffectDef E(string id) => MatTichSkillMods.Apply(Db.Skills[id], m, () => 0).Effects[0];
        Assert.Equal(1.5625 * 1.5, E("cai_bang_ty_03").Radius, 6);
        Assert.Equal(5.625 * 1.5, E("cai_bang_ty_07").LineWidth, 6);
        Assert.Equal(3.125 * 1.5, E("cai_bang_ty_10").Radius, 6);
    }

    [Fact]
    public void BatDiet_AddsDamageReductionAndFlatHp()
    {
        const string id = "nga_my_10";
        var (w0, h0) = World(id, null, -1);
        double hp = h0.GetEffectiveStats().MaxHp, red = h0.GetEffectiveStats().GiamStPhaiChiuPct;
        Cast(w0, h0, id, 0, [], 3);
        Assert.Equal(hp * 1.16, h0.GetEffectiveStats().MaxHp, 3);
        var (w, h) = World(id, Equip(5, 9, true), -1);
        double hpM = h.GetEffectiveStats().MaxHp;
        Cast(w, h, id, 0, [], 3);
        Assert.Equal(red + 0.17, h.GetEffectiveStats().GiamStPhaiChiuPct, 6);      // qd = 7 + 2 × 5
        Assert.Equal((hpM + 12000) * 1.16, h.GetEffectiveStats().MaxHp, 3);        // qo = 2000 + 2000 × 5
    }

    [Fact]
    public void BacDau_AlliesGetHalf_QdRaisesShare_UoNegatesEverySeventhHit()
    {
        const string id = "vo_dang_tg_11";
        var ally = CombatTestKit.Dummy("ally", 2, 0, 0);
        var b0 = ally.GetEffectiveStats();
        var (w, h) = World(id, null, -1, ally);
        var c0 = h.GetEffectiveStats();
        Cast(w, h, id, 0, [ally], 3);
        Assert.Equal(c0.TangStNgoaiPct + 0.18, h.GetEffectiveStats().TangStNgoaiPct, 6);
        Assert.Equal(b0.TangStNgoaiPct + 0.09, ally.GetEffectiveStats().TangStNgoaiPct, 6);
        Assert.Equal(b0.TocDoXuatChieuPct + 0.05, ally.GetEffectiveStats().TocDoXuatChieuPct, 6);
        Assert.Equal(b0.TiLePhatDongPhuPct + 0.02, ally.GetEffectiveStats().TiLePhatDongPhuPct, 6);   // floor(5 × .5)

        var ally2 = CombatTestKit.Dummy("ally", 2, 0, 0);
        var (w2, h2) = World(id, Equip(8, 10, true), -1, ally2);    // qd = 10 + 4 × 5 = 30, qo = 100 + 50 × 5 = 350
        double acc = h2.GetEffectiveStats().ChinhXac, accA = ally2.GetEffectiveStats().ChinhXac;
        Cast(w2, h2, id, 0, [ally2], 3);
        Assert.Equal(b0.TangStNgoaiPct + 0.18 * 0.8, ally2.GetEffectiveStats().TangStNgoaiPct, 6);
        Assert.Equal(b0.TiLePhatDongPhuPct + 0.04, ally2.GetEffectiveStats().TiLePhatDongPhuPct, 6);
        Assert.Equal(acc + 350, h2.GetEffectiveStats().ChinhXac, 6);
        Assert.Equal(accA + 280, ally2.GetEffectiveStats().ChinhXac, 6);
        foreach (var e in new[] { h2, ally2 })
            Assert.Equal([100, 100, 100, 100, 100, 100, 0, 100], Enumerable.Range(0, 8).Select(_ => DamageNegateRules.Apply(e, 100, new Random(1))));
    }

    [Fact]
    public void NhienMoc_TargetTakesMorePhysicalAndCasterHealsPerTarget()
    {
        const string id = "thieu_lam_07";
        CombatEntity[] mobs = [CombatTestKit.Dummy("a", 5, 0), CombatTestKit.Dummy("b", 6, 0)];
        var (w, h) = World(id, Equip(14, 6, true), -1, mobs);
        h.BaseStats.MaxHp = 100_000; h.CurrentHp = 1000;
        Cast(w, h, id, 5, mobs, 1);
        Assert.All(mobs, x => Assert.Equal(0.20, x.GetEffectiveStats().TakeExtraNgoaiPct, 6));    // qd = 10 + 2 × 5
        Assert.Equal(1000 + 2 * 4600, h.CurrentHp, 0);                                             // qo = 1600 + 600 × 5

        CombatEntity[] plain = [CombatTestKit.Dummy("a", 5, 0)];
        var (w0, h0) = World(id, null, -1, plain);
        Cast(w0, h0, id, 5, plain, 1);
        Assert.DoesNotContain(plain[0].Buffs.ActiveBuffs, x => x.Def.Id == "tltg_nhien_moc_og");
    }

    [Fact]
    public void KhiHoaDuLong_ImmunityChanceOnlyWhileBuffIsUp()
    {
        const string id = "minh_giao_12";
        var (_, h) = World(id, Equip(19, 11, false), 0);
        Assert.Equal(0, h.GetEffectiveStats().SealImmunePct, 6);
        ReactiveBuffRules.OnAttacked(h);
        var st = h.GetEffectiveStats();
        Assert.Equal((100.0, 100.0), (st.SealImmunePct, st.ConfuseImmunePct));                     // qd = 0 + 20 × 5
        Assert.Equal(0.12, st.VoCuPct, 6);
    }

    [Fact]
    public void HoiLong_W9Pierces_UoRaisesCritForThreeSeconds()
    {
        const string id = "duong_gia_ck_04";      // bắn ra sau lưng: ngắm −x thì tên bay về +x
        CombatEntity[] Mobs() => [CombatTestKit.Dummy("a", 5, 0), CombatTestKit.Dummy("near", 5, 1.7), CombatTestKit.Dummy("far", 12, 0)];
        var m0 = Mobs();
        var (w0, h0) = World(id, null, -1, m0);
        Cast(w0, h0, id, -10, m0, 1.5);
        Assert.True(m0[0].CurrentHp < 1e6); Assert.Equal(1e6, m0[2].CurrentHp);

        var m = Mobs();
        var (w, h) = World(id, Equip(4, 3, true), -1, m);                                          // qd = 25 + 15 × 5 = 100: luôn xuyên
        double crit = h.GetEffectiveStats().BaoKich;
        Cast(w, h, id, -10, m, 1.5);
        Assert.True(m[0].CurrentHp < 1e6 && m[2].CurrentHp < 1e6);
        Assert.Equal(crit + 999, h.GetEffectiveStats().BaoKich, 6);                                // qo = 249 + 150 × 5
        CombatTestKit.Run(w, h, m, 2);
        Assert.Equal(crit, h.GetEffectiveStats().BaoKich, 6);
    }

    [Fact]
    public void HoiLong_PierceKeepsLongHoiDauProc()
    {
        const string id = "duong_gia_ck_04";      // bắn ra sau lưng: ngắm −x thì tên bay về +x
        CombatEntity[] m = [CombatTestKit.Dummy("a", 5, 0), CombatTestKit.Dummy("far", 12, 0)];
        var (w, h) = World(id, Equip(4, 3, false), 1, m);
        Cast(w, h, id, -10, m, 1.5);
        Assert.All(m, x => Assert.Contains(x.Buffs.ActiveBuffs, b => b.Def.Id == "dot_dgc_hoi_long"));
    }

    [Fact]
    public void CaSa_W9RaisesDamageBySeventyPercent()
    {
        const string id = "thieu_lam_tt_08";
        double Loss(MatTichMods? m)
        {
            CombatEntity[] mob = [CombatTestKit.Dummy("a", 5, 0)];
            var (w, h) = World(id, m, -1, mob);
            Cast(w, h, id, 10, mob, 2);
            return 1e6 - mob[0].CurrentHp;
        }
        double plain = Loss(null);
        Assert.True(plain > 0);
        Assert.Equal(1.7, Loss(Equip(2, 7, false)) / plain, 6);       // qd = 20 + 10 × 5
    }

    [Fact]
    public void VoCucPhongLoi_HalfArmorCompensation_QdAddsForAm_QoMultiplies()
    {
        const string id = "con_lon_13";
        double Loss(MatTichMods? m, double noiPhong, ElementType el)
        {
            var mob = CombatTestKit.Dummy("a", 3, 0, hp: 1e9);
            mob.BaseStats.NoiPhong = noiPhong; mob.BaseStats.Element = el;
            var (w, h) = World(id, m, -1, mob);
            h.CurrentMp = 1e6;
            Cast(w, h, id, 0, [mob], 3);
            return 1e9 - mob.CurrentHp;
        }
        double open = Loss(null, 0, ElementType.AmHe);
        Assert.True(open > 0);
        // Bù 1 + .5 × phòng/100, trần 3, rồi chia (1 + phòng/100).
        Assert.Equal(1.5 / 2, Loss(null, 100, ElementType.AmHe) / open, 6);
        Assert.Equal(3.0 / 11, Loss(null, 1000, ElementType.AmHe) / open, 6);
        var w9 = Equip(15, 12, false);                                 // qd = 70
        Assert.Equal((1.5 + 0.7) / 2, Loss(w9, 100, ElementType.AmHe) / open, 6);
        Assert.Equal((3 + 0.7) / 11, Loss(w9, 1000, ElementType.AmHe) / open, 6);
        Assert.Equal(1, Loss(w9, 100, ElementType.VoHe) / Loss(null, 100, ElementType.VoHe), 6);
        Assert.Equal(1.6, Loss(Equip(15, 12, true), 100, ElementType.VoHe) / Loss(null, 100, ElementType.VoHe), 6);   // qo = 60
    }

    [Theory]
    [InlineData("nga_my_tg_02")] [InlineData("nga_my_tg_04")] [InlineData("nga_my_tg_06")] [InlineData("nga_my_tg_09")]
    [InlineData("nga_my_tg_11")] [InlineData("nga_my_tg_12")] [InlineData("nga_my_tg_13")]
    public void KhucNghe_RaisesDefenseOnlyWhilePlaying(string id)
    {
        var (w, h) = World(id, Equip(6, 2, false), -1);                // qd = 35
        h.BaseStats.NoiPhong = 101; h.BaseStats.NgoaiPhong = 201;
        var s0 = h.GetEffectiveStats();
        Cast(w, h, id, 5, [], 1);
        Assert.True(h.IsChanneling);
        Assert.Equal(s0.NoiPhong + Math.Floor(0.35 * s0.NoiPhong), h.GetEffectiveStats().NoiPhong, 6);
        Assert.Equal(s0.NgoaiPhong + Math.Floor(0.35 * s0.NgoaiPhong), h.GetEffectiveStats().NgoaiPhong, 6);
        CombatTestKit.Run(w, h, [], 25);
        Assert.False(h.IsChanneling);
        Assert.Equal((s0.NoiPhong, s0.NgoaiPhong), (h.GetEffectiveStats().NoiPhong, h.GetEffectiveStats().NgoaiPhong));

        var (w0, h0) = World(id, null, -1);
        Cast(w0, h0, id, 5, [], 1);
        Assert.DoesNotContain(h0.Buffs.ActiveBuffs, b => b.Def.Id == "nmd_khuc_nghe");
    }

    [Fact]
    public void ThanhHoaDaoPhap_RaisesNoKhiCapByFive()
    {
        var h = CombatTestKit.Caster();
        h.AddNoKhi(99);
        Assert.Equal(10, h.NoKhi);
        h.MatTich = Equip(19, 1, false);                               // qd = 5
        h.AddNoKhi(99);
        Assert.Equal(15, h.NoKhi);
    }
}
