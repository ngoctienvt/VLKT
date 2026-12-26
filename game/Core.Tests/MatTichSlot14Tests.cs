using System;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Kiểm chứng kỹ năng ô 14 (Mật Tịch Cao Cấp) cho toàn bộ 19 nhánh phái theo JASS oJ0mi và từng handler gốc.</summary>
public class MatTichSlot14Tests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(
        System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, "../../../../Content")));

    [Fact]
    public void EverySectBranch_HasSlot14MatTichSkill()
    {
        foreach (var sect in Db.Sects.Values)
        {
            foreach (var branch in sect.Branches)
            {
                var mtSkills = branch.SkillIds
                    .Select(id => Db.Skills[id])
                    .Where(s => s.Slot == 14)
                    .ToList();
                var mt = Assert.Single(mtSkills);
                Assert.True(mt.IsMatTich, $"{sect.Id}/{branch.Id}: {mt.Id} phải đánh dấu IsMatTich");
                if (mt.IsPassive) Assert.Equal("", mt.Hotkey);
                else Assert.Equal("X", mt.Hotkey);
            }
        }
    }

    [Fact]
    public void MatTichSkill_CannotBeLearnedBySkillPoints_AndScalesByJassFormula()
    {
        var hero = new CombatEntity { Level = 100, ChuyenSinh = 10, SkillPoints = 99 };
        var cl14 = Db.Skills["con_lon_14"];
        Assert.False(hero.CanLearnSkill(cl14, out var reason));
        Assert.Contains("Mật Tịch", reason);

        var prog = new ProgressionState { MatTichTier = 1, MatTichLevel = 0 };
        Assert.Equal(0, prog.MatTichSkillLevel);
        prog.MatTichLevel = 10;
        Assert.Equal(1, prog.MatTichSkillLevel);
        prog.MatTichLevel = 59;
        Assert.Equal(5, prog.MatTichSkillLevel);
        prog.MatTichLevel = 100;
        Assert.Equal(10, prog.MatTichSkillLevel);
        // Đột phá Mật Tịch Cao Cấp (qL == 2): cấp kỹ năng ô 14 luôn là 10 dù qV reset về 1
        prog.MatTichTier = 2;
        prog.MatTichLevel = 1;
        Assert.Equal(10, prog.MatTichSkillLevel);
    }

    [Fact]
    public void ConLon_Slot14_GrantsHasteInternalDmgAndChannelControlImmunity()
    {
        var cl14 = Db.Skills["con_lon_14"];
        var (world, hero, _) = CombatTestKit.Setup(cl14, 10);
        Assert.True(world.TryCast(hero, cl14, null, hero.X, hero.Z, out _, out var err), err);

        var buff = Assert.Single(hero.Buffs.ActiveBuffs, b => b.Def.Id == "buff_clts_cuu_thien");
        Assert.Equal(24.0, buff.Remaining, 3); // 14 + 10
        Assert.True(buff.Def.ControlImmuneWhileChanneling);

        var st = hero.GetEffectiveStats();
        Assert.True(st.TocDoXuatChieuPct >= 3.0 - 1e-6);
        Assert.True(st.TangStNoiPct >= 0.36 - 1e-6); // 16 + 2*10 = 36%

        // Khi đang gồng (IsChanneling = true), SBP miễn choáng (fT +100)
        hero.IsChanneling = true;
        var stun = new BuffDefinition { Id = "stun_test", Name = "Choáng", IsDebuff = true, Duration = 3.0, Control = ControlStatus.Stun };
        var resolved = ControlResistRules.Resolve(hero, stun, new Random(1));
        Assert.Null(resolved);
    }

    [Fact]
    public void DuongGiaThuong_Slot14_ResetsThreeSkillCooldownsAndBuffsDefense()
    {
        var dgt14 = Db.Skills["duong_gia_14"];
        var (world, hero, _) = CombatTestKit.Setup(dgt14, 10);
        hero.BaseStats.NgoaiPhong = 100;
        hero.BaseStats.NoiPhong = 100;
        hero.SkillCooldowns["duong_gia_04"] = 12;
        hero.SkillCooldowns["duong_gia_09"] = 15;
        hero.SkillCooldowns["duong_gia_11"] = 20;

        Assert.True(world.TryCast(hero, dgt14, null, hero.X, hero.Z, out _, out var err), err);
        Assert.False(hero.SkillCooldowns.ContainsKey("duong_gia_04"));
        Assert.False(hero.SkillCooldowns.ContainsKey("duong_gia_09"));
        Assert.False(hero.SkillCooldowns.ContainsKey("duong_gia_11"));

        var st = hero.GetEffectiveStats();
        // Lv10: flat (25+50=75) + own (8+20=28% of 100 = 28) => +103
        Assert.True(st.NgoaiPhong >= 203.0 - 1e-3, $"NgoaiPhong={st.NgoaiPhong}");
        Assert.True(st.NoiPhong >= 203.0 - 1e-3, $"NoiPhong={st.NoiPhong}");
    }

    [Fact]
    public void MinhGiaoThanhChien_Slot14_TicksHealPctAndNoKhiEverySecond()
    {
        var mgtc14 = Db.Skills["minh_giao_14"];
        var (world, hero, _) = CombatTestKit.Setup(mgtc14, 10);
        hero.NoKhi = 0;
        var maxHp = hero.GetEffectiveStats().MaxHp;
        hero.CurrentHp = maxHp * 0.2;

        Assert.True(world.TryCast(hero, mgtc14, null, hero.X, hero.Z, out _, out var err), err);
        var buff = Assert.Single(hero.Buffs.ActiveBuffs, b => b.Def.Id == "buff_mgtc_hoi_phong");
        Assert.Equal(19.0, buff.Remaining, 3); // 9 + 10

        hero.Tick(1.05);
        Assert.Equal(1, hero.NoKhi);
        Assert.True(hero.CurrentHp > maxHp * 0.34, $"Expected +15% MaxHp heal on tick, got {hero.CurrentHp}/{maxHp}");
    }

    [Fact]
    public void VoDangBut_Slot14_FixedWgScale_ThanPhapCrit_AndCaoCapNgoaiCong()
    {
        var hero = new CombatEntity
        {
            SectId = "vo_dang", Branch = "tuc_gia", IsPlayer = true,
            Potentials = new PotentialStats { ThanPhap = 70 }, // +10 starting = 80 TP
            SkillCatalog = Db.Skills
        };
        hero.SkillLevels["vo_dang_tg_14"] = 10;
        var stBase = hero.GetEffectiveStats();
        Assert.Equal(14.0, stBase.BoQuaNeTranhPct, 3); // 4 + 10 = 14 (thang 0-100)
        // BaoKich: 80 + 20*10 = 280 + floor(80 / (18 - 10)) = 280 + 10 = 290
        Assert.Equal(290.0, stBase.BaoKich, 3);

        // Kích hoạt tầng Cao Cấp rl=10: +(0.10 + 0.05*10) * 80 = +48 Ngoại công
        hero.MatTichTier = 2;
        hero.MatTichCaoCapLevel = 10;
        var stRl = hero.GetEffectiveStats();
        Assert.Equal(48.0, stRl.NgoaiCong - stBase.NgoaiCong, 3);
    }

    [Fact]
    public void ThieuLamThienTong_Slot14_ExactFourControlImmunity_AndCaoCapPotentials()
    {
        var tltt14 = Db.Skills["thieu_lam_tt_14"];
        var (world, hero, _) = CombatTestKit.Setup(tltt14, 10);
        hero.MatTichTier = 2;
        hero.MatTichCaoCapLevel = 10;
        var before = hero.GetEffectiveStats();

        Assert.True(world.TryCast(hero, tltt14, null, hero.X, hero.Z, out _, out var err), err);
        var rng = new Random(1);
        // Miễn Choáng, Hỗn loạn, Tê liệt, Phong bế
        foreach (var ctl in new[] { ControlStatus.Stun, ControlStatus.Confuse, ControlStatus.Root, ControlStatus.Seal })
        {
            var debuff = new BuffDefinition { Id = "c_" + ctl, Name = ctl.ToString(), IsDebuff = true, Duration = 3, Control = ctl };
            Assert.Null(ControlResistRules.Resolve(hero, debuff, rng));
        }
        // KHÔNG miễn Làm chậm (Slow) — đúng JASS a8/f5/af/WL
        var slow = new BuffDefinition { Id = "c_slow", Name = "Slow", IsDebuff = true, Duration = 3, Control = ControlStatus.Slow };
        Assert.NotNull(ControlResistRules.Resolve(hero, slow, rng));

        // Cao Cấp rl=10: +330 cả 4 tiềm năng → MaxHp tăng ít nhất 330*30 = 9900
        var after = hero.GetEffectiveStats();
        Assert.True(after.MaxHp - before.MaxHp >= 9900 - 1, $"Expected >=9900 MaxHp from +330 GC, got {after.MaxHp - before.MaxHp}");
    }

    [Fact]
    public void NgaMyDan_Slot14_CaoCapReducesCooldownTo7s()
    {
        var nmd14 = Db.Skills["nga_my_tg_14"];
        var (world, hero, dummies) = CombatTestKit.Setup(nmd14, 10);
        hero.FreeCasting = false;
        hero.BaseStats.MaxMp = 5000; hero.CurrentMp = 5000;
        hero.MatTichTier = 1;
        Assert.True(world.TryCast(hero, nmd14, dummies[0], dummies[0].X, dummies[0].Z, out _, out _));
        Assert.Equal(10.0, hero.SkillCooldowns[nmd14.Id], 3);

        hero.SkillCooldowns.Clear();
        hero.MatTichTier = 2;
        hero.MatTichCaoCapLevel = 10;
        Assert.True(world.TryCast(hero, nmd14, dummies[0], dummies[0].X, dummies[0].Z, out _, out _));
        Assert.Equal(7.0, hero.SkillCooldowns[nmd14.Id], 3);
    }

    [Fact]
    public void MinhGiaoTranBinh_Slot14_SwitchesElementToLastTranKy_AndCaoCapNoiKich()
    {
        var mgtb14 = Db.Skills["minh_giao_tb_14"];
        var (world, hero, _) = CombatTestKit.Setup(mgtb14, 10);
        hero.BaseStats.Element = ElementType.Hoa;
        hero.BaseStats.NoiKich = 1000;
        hero.MatTichTier = 2;
        hero.MatTichCaoCapLevel = 10;

        // Chưa có Trận Kỳ: không gắn buff đổi hệ
        Assert.True(world.TryCast(hero, mgtb14, null, hero.X, hero.Z, out _, out _));
        Assert.DoesNotContain(hero.Buffs.ActiveBuffs, b => b.Def.Id == "buff_mgtb_phu_ky_lenh");

        // Đặt Trận Kỳ hệ Thủy → Phụ Kỳ Lệnh chuyển sang hệ Thủy + rl=10 tăng 20% Nội kích
        hero.SkillCooldowns.Clear();
        hero.LastZoneElement = ElementType.Thuy;
        Assert.True(world.TryCast(hero, mgtb14, null, hero.X, hero.Z, out _, out _));
        var st = hero.GetEffectiveStats();
        Assert.Equal(ElementType.Thuy, st.Element);
        Assert.True(st.NoiKich >= 1200 - 1, $"Expected +20% NoiKich, got {st.NoiKich}");
    }

    [Fact]
    public void MatTichPassiveGrowth_MatchesJassZ7Formula()
    {
        var prog = new ProgressionState { MatTichTier = 1, MatTichLevel = 100 };
        var mods1 = prog.GetProgressionModifiers("con_lon", "thien_su");
        // CLTS qH=(0,0,2,1), lx=100 => NC +100, GC +50
        Assert.Equal(100, mods1.First(m => m.Stat == StatKey.NoiCong).Value);
        Assert.Equal(50, mods1.First(m => m.Stat == StatKey.GanCot).Value);

        // Cao Cấp Lv100 => lx=200 => NC +200, GC +100
        prog.MatTichTier = 2;
        prog.MatTichLevel = 100;
        var mods2 = prog.GetProgressionModifiers("con_lon", "thien_su");
        Assert.Equal(200, mods2.First(m => m.Stat == StatKey.NoiCong).Value);
        Assert.Equal(100, mods2.First(m => m.Stat == StatKey.GanCot).Value);
    }

    [Fact]
    public void AllActiveSlot14Skills_CastCleanlyWithoutErrors()
    {
        var slot14Skills = Db.Skills.Values.Where(s => s.IsMatTich && !s.IsPassive).ToList();
        Assert.True(slot14Skills.Count >= 18, $"Expected >=18 active slot 14 skills, got {slot14Skills.Count}");
        foreach (var sk in slot14Skills)
        {
            var (world, hero, dummies) = CombatTestKit.Setup(sk, 10);
            hero.MatTichTier = 2;
            hero.MatTichCaoCapLevel = 10;
            hero.LastZoneElement = ElementType.Thuy;
            hero.BaseStats.IsMounted = sk.SectId == "duong_gia";   // Dương Gia: xemq/he8h4 cần cưỡi ngựa
            var tgt = sk.Cast?.Targeting == SkillTargeting.Ally ? null : dummies[0]; // chiêu buff đồng đội: không chọn = bản thân
            Assert.True(world.TryCast(hero, sk, tgt, dummies[0].X, dummies[0].Z, out _, out var err),
                $"Failed to cast {sk.Id} ({sk.Name}): {err}");
            for (int i = 0; i < 40; i++) world.Tick(0.1);
        }
    }
}
