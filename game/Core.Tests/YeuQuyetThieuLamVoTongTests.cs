using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Yếu quyết Thiếu Lâm Võ Tông trong hàm chiêu (B2 = 1, mật tịch cao cấp: c2 = 5).</summary>
public class YeuQuyetThieuLamVoTongTests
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
        return YeuQuyetRules.Compute(p, 1);
    }

    private static (CombatWorld w, CombatEntity hero, CombatEntity mob, List<CombatEntity> all) World()
    {
        var hero = CombatTestKit.Caster();
        hero.SectId = "thieu_lam"; hero.Branch = "vo_tong"; hero.CurrentMp = 1e6; hero.FreeCasting = true;
        var mob = CombatTestKit.Dummy("m", 2, 0);
        var all = new List<CombatEntity> { hero, mob };
        var w = new CombatWorld(Db.Skills, new Random(5)) { EntitySource = () => all };
        w.Register(hero); w.Register(mob);
        return (w, hero, mob, all);
    }

    [Fact]
    public void ThatBaoChieuQuyet_RaisesTuKhiCap()
    {
        var hero = new CombatEntity { MatTich = Equip((1, false)) };
        hero.AddNoKhi(20);
        Assert.Equal(15, hero.NoKhi);   // 10 + qd (0 + 5 × 1)
    }

    [Fact]
    public void VoAnhQuyet_WidensKicks_AndShortensInterval()
    {
        // zng: To = 380 + 30 × qd, VHE = .17 − .01 × qd → R2I(.10 / flaj) = 3 nhịp; qd = 2 + 5 = 7.
        var sk = MatTichSkillMods.Apply(Db.Skills["thieu_lam_vt_10"], Equip((9, false)), () => 0);
        Assert.Equal((380 + 210) / 64.0, sk.Effects[0].Radius, 9);
        Assert.Equal((380 + 210) / 128.0, sk.Effects[2].CenterForward, 9);
        Assert.Equal(0.09375, sk.Effects[0].WaveInterval, 9);
        Assert.Equal(4 * 0.09375, sk.Effects[1].Delay, 9);
        Assert.Equal(7 * 0.09375, sk.Effects[2].Delay, 9);
        var bare = Db.Skills["thieu_lam_vt_10"];
        Assert.Equal(380 / 64.0, bare.Effects[0].Radius, 9);
        Assert.Equal(0.15625, bare.Effects[0].WaveInterval, 9);
    }

    [Fact]
    public void LaHanQuyenQuyetCaoCap_LowersTargetNoiPhong_ByItsOwnValue()
    {
        var (w, hero, mob, all) = World();
        hero.MatTich = Equip((2, true));
        hero.SkillLevels["thieu_lam_vt_03"] = 1;
        hero.NoKhi = 5;
        mob.BaseStats.NoiPhong = 205;
        double np = mob.GetEffectiveStats().NoiPhong;
        Assert.True(w.TryCast(hero, Db.Skills["thieu_lam_vt_03"], mob, mob.X, mob.Z, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 0.5);
        // qo = 10 + 5 × 2 = 20 → z8A(−R2I(.2 × E2)).
        Assert.Equal(205 - 41, mob.GetEffectiveStats().NoiPhong, 6);
    }

    [Fact]
    public void NhuLaiChuongQuyetCaoCap_FinalPalmFiresWhenInterrupted()
    {
        var (w, hero, mob, all) = World();
        hero.SkillLevels["thieu_lam_vt_13"] = 1;
        Assert.True(w.TryCast(hero, Db.Skills["thieu_lam_vt_13"], mob, mob.X, mob.Z, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 0.2);
        w.InterruptChannel(hero);
        double hpNoYq = mob.CurrentHp;
        CombatTestKit.Run(w, hero, all.Skip(1), 4);
        Assert.Equal(hpNoYq, mob.CurrentHp);     // không yếu quyết: ngắt là dừng hẳn

        hero.MatTich = Equip((12, true));
        mob.CurrentHp = 1_000_000;
        Assert.True(w.TryCast(hero, Db.Skills["thieu_lam_vt_13"], mob, mob.X, mob.Z, out _, out err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 0.2);
        double before = mob.CurrentHp;
        w.InterruptChannel(hero);
        Assert.True(mob.CurrentHp < before);     // Vạn Phật Triều Tôn phát ngay
        double after = mob.CurrentHp;
        CombatTestKit.Run(w, hero, all.Skip(1), 4);
        Assert.Equal(after, mob.CurrentHp);
    }
}
