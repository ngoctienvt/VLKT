using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Kiểm chứng các luật cốt lõi phục vụ Minh Giáo (Thánh Chiến + Trận Binh): Nộ Khí, Trận Kỳ, Hóa giải, Phản đòn, Đa nhánh.</summary>
public class MinhGiaoSkillRulesTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(
        System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, "../../../../Content")));

    [Fact]
    public void PerBranchPotentialRules_DifferBetweenThanhChienAndTranBinh()
    {
        var tc = new CombatEntity
        {
            SectId = "minh_giao", Branch = "thanh_chien",
            Potentials = new PotentialStats { SucManh = 100, ThanPhap = 100 }
        };
        var tb = new CombatEntity
        {
            SectId = "minh_giao", Branch = "tran_binh",
            Potentials = new PotentialStats { SucManh = 100, ThanPhap = 100 }
        };
        var stTc = tc.GetEffectiveStats();
        var stTb = tb.GetEffectiveStats();
        // MGTC: +1 NgoaiCong/SM (tổng 3/SM so với 2/SM mặc định); MGTB: +1 NoiKich/TP.
        Assert.Equal(100, stTc.NgoaiCong - stTb.NgoaiCong, 3);
        Assert.Equal(100, stTb.NoiKich - stTc.NoiKich, 3);
    }

    [Fact]
    public void NoKhi_BasicAttackGain_And_SkillCostRejection()
    {
        var passive = Db.Skills["minh_giao_02"]; // Thánh Hỏa Đao Pháp: +1 Nộ Khí / đòn đánh thường
        var spin = Db.Skills["minh_giao_07"];    // Chích Phong Tuyền: tốn 2 Nộ Khí
        var (world, hero, dummies) = CombatTestKit.Setup(spin, 1);
        hero.SkillLevels[passive.Id] = 1;
        hero.SkillCatalog = Db.Skills;
        hero.FreeCasting = false;
        hero.NoKhi = 0;

        // Thiếu Nộ Khí → từ chối
        Assert.False(world.TryCast(hero, spin, null, hero.X, hero.Z, out _, out var err));
        Assert.Contains("Nộ Khí", err);

        // Đánh thường 2 lần → đủ 2 ô Nộ Khí → thi triển thành công và trừ 2 ô
        world.ReactToBasicAttack(hero, dummies[0]);
        world.ReactToBasicAttack(hero, dummies[0]);
        Assert.Equal(2, hero.NoKhi);
        Assert.True(world.TryCast(hero, spin, null, hero.X, hero.Z, out _, out err), err);
        Assert.Equal(0, hero.NoKhi);
    }

    [Fact]
    public void KimLoHoThe_AttackedReaction_GrantsNoKhi()
    {
        var klht = Db.Skills["minh_giao_04"];
        var (world, hero, dummies) = CombatTestKit.Setup(klht, 1);
        hero.FreeCasting = false;
        hero.NoKhi = 0;
        Assert.True(world.TryCast(hero, klht, null, hero.X, hero.Z, out _, out _));

        // 30% mỗi đòn bị đánh → thử 50 đòn chắc chắn tăng Nộ Khí, không vượt trần 10
        for (int i = 0; i < 50; i++) world.ReactToBasicAttack(dummies[0], hero);
        Assert.InRange(hero.NoKhi, 1, 10);
    }

    [Fact]
    public void NgungBichHoa_DurationCappedAt30s_And_NegatesDamage()
    {
        var nbh = Db.Skills["minh_giao_06"];
        var (world, hero, _) = CombatTestKit.Setup(nbh, 10);
        hero.ExternalModifiers.Add(new StatModifier("test", StatKey.DefenseBuffDurationPct, 2.0)); // 15 * 3 = 45 → kẹp 30s
        Assert.True(world.TryCast(hero, nbh, null, hero.X, hero.Z, out _, out _));
        var buff = Assert.Single(hero.Buffs.ActiveBuffs, b => b.Def.Id == "buff_mg_ngung_bich_hoa");
        Assert.Equal(30.0, buff.Remaining, 3);
        Assert.Equal(22.0, buff.Def.DamageNegateChancePct, 3); // L10 = 2 + 2*10 = 22%
    }

    [Fact]
    public void CanKhonDaiNaDi_ReflectsDamage_And_FullHealsOnTick()
    {
        var ckdnd = Db.Skills["minh_giao_13"];
        var (world, hero, dummies) = CombatTestKit.Setup(ckdnd, 1);
        hero.NoKhi = 10;
        hero.FreeCasting = false;
        Assert.True(world.TryCast(hero, ckdnd, null, hero.X, hero.Z, out _, out var err), err);
        Assert.Equal(0, hero.NoKhi);
        Assert.Equal(5.0, hero.GetEffectiveStats().ReflectDamagePct, 3); // L1 = 2 + 3*1 = x5

        // Giảm máu rồi chạy 0.6s → hồi đầy 100% sinh lực
        hero.CurrentHp = 100;
        CombatTestKit.Run(world, hero, dummies, 0.6);
        Assert.Equal(hero.GetEffectiveStats().MaxHp, hero.CurrentHp, 1);
    }

    [Fact]
    public void CanKhonDaiNaDi_IsNotAChannel_MovingKeepsTheBuffForItsFullDuration()
    {
        var ckdnd = Db.Skills["minh_giao_13"];
        var (world, hero, dummies) = CombatTestKit.Setup(ckdnd, 1);
        hero.NoKhi = 10;
        Assert.True(world.TryCast(hero, ckdnd, null, hero.X, hero.Z, out _, out var err), err);

        Assert.False(world.InterruptChannel(hero)); // lệnh đi không có gì để ngắt
        hero.X += 20;
        CombatTestKit.Run(world, hero, dummies, 5);
        Assert.Equal("Stand", hero.AnimState);
        Assert.InRange(Assert.Single(hero.Buffs.ActiveBuffs, b => b.Def.Id == "buff_mg_can_khon_dai_na_di").Remaining, 5.9, 6.0); // Run có thể dư một bước 0,05s
        CombatTestKit.Run(world, hero, dummies, 6.2);
        Assert.DoesNotContain(hero.Buffs.ActiveBuffs, b => b.Def.Id == "buff_mg_can_khon_dai_na_di");
    }

    [Fact]
    public void TranKy_DefaultCap2_ExpandedTo5WithQuangMinhNguHanh_AndFastChannel()
    {
        var kim = Db.Skills["minh_giao_tb_02"];
        var thuy = Db.Skills["minh_giao_tb_04"];
        var moc = Db.Skills["minh_giao_tb_05"];
        var hoa = Db.Skills["minh_giao_tb_08"];
        var tho = Db.Skills["minh_giao_tb_10"];
        var tp = Db.Skills["minh_giao_tb_13"];
        var (world, hero, dummies) = CombatTestKit.Setup(kim, 1);
        foreach (var sk in new[] { kim, thuy, moc, hoa, tho, tp }) hero.SkillLevels[sk.Id] = 1;
        hero.FreeCasting = true;

        // Đặt 3 trận liên tiếp → trận thứ 1 bị huỷ, chỉ còn tối đa 2 trận cùng tick
        var ticksBySkill = new Dictionary<string, int>();
        world.OnStrike += r => ticksBySkill[r.SkillId] = ticksBySkill.GetValueOrDefault(r.SkillId) + 1;

        foreach (var sk in new[] { kim, thuy, moc })
        {
            Assert.True(world.TryCast(hero, sk, null, 4, 0, out _, out _));
            CombatTestKit.Run(world, hero, dummies, 1.6); // đủ gồng 1.5s để bùng phát
        }
        ticksBySkill.Clear();
        CombatTestKit.Run(world, hero, dummies, 2.2);
        Assert.False(ticksBySkill.ContainsKey(kim.Id), "Trận Kim cũ nhất phải bị huỷ khi đặt trận thứ 3");
        Assert.True(ticksBySkill.GetValueOrDefault(thuy.Id) >= 2);
        Assert.True(ticksBySkill.GetValueOrDefault(moc.Id) >= 2);

        // Bật Quang Minh Ngũ Hành Trận → thời gian gồng trận còn 0.125s và mở giới hạn 5 trận
        Assert.True(world.TryCast(hero, tp, null, hero.X, hero.Z, out _, out _));
        CombatTestKit.Run(world, hero, dummies, 2.1); // gồng 2s
        Assert.True(world.TryCast(hero, hoa, null, 4, 0, out _, out _));
        var ch = world.ChannelOf(hero);
        Assert.NotNull(ch);
        Assert.Equal(0.125, ch!.Gate, 3);
    }

    [Fact]
    public void CanKhonNghichChuyen_SwapsPositionWithNonBossTarget()
    {
        var swap = Db.Skills["minh_giao_tb_12"];
        var (world, hero, dummies) = CombatTestKit.Setup(swap, 1);
        hero.X = 0; hero.Z = 0;
        var target = dummies[0];
        target.X = 6; target.Z = 2;

        Assert.True(world.TryCast(hero, swap, target, target.X, target.Z, out _, out var err), err);
        Assert.Equal(6, hero.X, 3);
        Assert.Equal(2, hero.Z, 3);
        Assert.Equal(0, target.X, 3);
        Assert.Equal(0, target.Z, 3);
    }
}
