using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class KinhMachTests
{
    [Fact]
    public void Catalog_Has_Exact_60_Acupoints_Across_4_Branches()
    {
        Assert.Equal(60, KinhMachCatalog.All.Count);
        Assert.Equal(15, KinhMachCatalog.All.Count(a => a.Branch == KinhMachBranch.Nham));
        Assert.Equal(15, KinhMachCatalog.All.Count(a => a.Branch == KinhMachBranch.Doc));
        Assert.Equal(15, KinhMachCatalog.All.Count(a => a.Branch == KinhMachBranch.Doi));
        Assert.Equal(15, KinhMachCatalog.All.Count(a => a.Branch == KinhMachBranch.Xung));

        // Verify unique IDs, GlobalIds 1..60, and valid prereq slots
        Assert.Equal(60, KinhMachCatalog.ById.Count);
        Assert.Equal(60, KinhMachCatalog.ByGlobalId.Count);
        foreach (var def in KinhMachCatalog.All)
        {
            Assert.InRange(def.GlobalId, 1, 60);
            Assert.InRange(def.Slot, 1, 15);
            if (def.IsBranchRoot)
            {
                Assert.Equal(0, def.Prereq1Slot);
                Assert.Equal(0, def.Prereq2Slot);
            }
            else
            {
                Assert.True(def.Prereq1Slot >= 1 && def.Prereq1Slot <= 15);
                Assert.True(def.Prereq2Slot >= 0 && def.Prereq2Slot <= 15);
            }
            var (x, y, size) = def.CanvasRect;
            Assert.InRange(x, 0f, 1024f);
            Assert.InRange(y, 0f, 576f);
            Assert.True(size == (def.IsBranchRoot ? 48f : 36f));
        }
    }

    [Fact]
    public void Prerequisite_Graph_Enforces_Order_And_Or_Merge_Logic()
    {
        var prog = new ProgressionState { KinhMachPoints = 20 };

        // Cannot unlock nham_2 before nham_1
        Assert.False(prog.TryUpgradeAcupoint("nham_2", out string err));
        Assert.Contains("Nhâm Mạch", err);

        // Unlock path nham_1 -> nham_2 -> nham_3 -> nham_6 (Cưu Vĩ)
        Assert.True(prog.TryUpgradeAcupoint("nham_1", out _));
        Assert.True(prog.TryUpgradeAcupoint("nham_2", out _));
        Assert.True(prog.TryUpgradeAcupoint("nham_3", out _));
        Assert.True(prog.TryUpgradeAcupoint("nham_6", out _));

        // nham_8 (Phong Trì) has prereq 6 OR 7 — having nham_6=1 without nham_7 unlocks nham_8!
        Assert.True(prog.TryUpgradeAcupoint("nham_8", out _));
        Assert.Equal(1, prog.Acupoints["nham_8"]);
    }

    [Fact]
    public void DanDien_Realms_And_ChanKhi_Absorption_Match_Original_Thresholds()
    {
        var prog = new ProgressionState { ChanKhi = 10_000_000, KinhMachPoints = 10 };
        prog.NormalizeKinhMachState();

        // Starts at Võ Giả (1), Khí Hải 200,000
        Assert.Equal(1, prog.DanDienRealm);
        Assert.Equal(200_000, prog.KhiHaiCap);

        // Can open nham_1 to level 1, but CANNOT upgrade to level 2 at Võ Giả
        Assert.True(prog.TryUpgradeAcupoint("nham_1", out _));
        Assert.False(prog.TryUpgradeAcupoint("nham_1", out string realmErr));
        Assert.Contains("Võ Tướng", realmErr);

        // Absorb 20,000 normal, 100,000 bulk -> capped at 200,000 Khí Hải
        Assert.True(prog.TryAbsorbChanKhi(false, out _));
        Assert.Equal(20_000, prog.DanDienChanKhi);
        Assert.True(prog.TryAbsorbChanKhi(true, out _));
        Assert.Equal(120_000, prog.DanDienChanKhi);
        Assert.True(prog.TryAbsorbChanKhi(true, out _)); // clamped to 80,000 remaining
        Assert.Equal(200_000, prog.DanDienChanKhi);
        Assert.False(prog.TryAbsorbChanKhi(false, out _)); // full

        // Expand Khí Hải with Kim Nhân (+60k) x 5 -> 500,000 -> absorb to 500,000 -> Võ Tướng (2)!
        for (int i = 0; i < 5; i++)
            Assert.True(prog.TryExpandKhiHai(KinhMachCatalog.KimNhanBonus, out _));
        Assert.Equal(500_000, prog.KhiHaiCap);

        for (int i = 0; i < 3; i++)
            Assert.True(prog.TryAbsorbChanKhi(true, out _)); // +300,000 -> 500,000
        Assert.Equal(500_000, prog.DanDienChanKhi);
        Assert.Equal(2, prog.DanDienRealm);

        // Now can upgrade nham_1 to level 2!
        Assert.True(prog.TryUpgradeAcupoint("nham_1", out _));
        Assert.Equal(2, prog.Acupoints["nham_1"]);

        // Verify all 6 realm thresholds (FZ = 10,000)
        Assert.Equal(1, KinhMachCatalog.ComputeDanDienRealm(0));
        Assert.Equal(2, KinhMachCatalog.ComputeDanDienRealm(500_000));
        Assert.Equal(3, KinhMachCatalog.ComputeDanDienRealm(1_500_000));
        Assert.Equal(4, KinhMachCatalog.ComputeDanDienRealm(3_000_000));
        Assert.Equal(5, KinhMachCatalog.ComputeDanDienRealm(5_000_000));
        Assert.Equal(6, KinhMachCatalog.ComputeDanDienRealm(8_000_000));
    }

    [Fact]
    public void KinhMach_Items_Respect_PerItem_And_201_Total_Cap()
    {
        var prog = new ProgressionState();

        // Huyền Hoàng Bảo Đan: max 5 uses x 3 = 15 points
        for (int i = 0; i < 5; i++)
            Assert.True(prog.TryUseKinhMachPointItem("km_huyen_hoang_dan", 5, out _));
        Assert.False(prog.TryUseKinhMachPointItem("km_huyen_hoang_dan", 5, out _));
        Assert.Equal(15, prog.KinhMachPoints);

        // Unique item: max 1 use
        Assert.True(prog.TryUseKinhMachPointItem("km_thai_hu_than_du_dan", 1, out _));
        Assert.False(prog.TryUseKinhMachPointItem("km_thai_hu_than_du_dan", 1, out _));
        Assert.Equal(18, prog.KinhMachPoints);

        // Total cap 201
        int added = prog.AddKinhMachPoints(500);
        Assert.Equal(201 - 18, added);
        Assert.Equal(201, prog.TotalKinhMachPointsEarned);
        Assert.Equal(201, prog.KinhMachPoints);
    }

    [Fact]
    public void Acupoint_Modifiers_Scale_Potentials_And_Derived_Stats()
    {
        var baseStats = new CombatStats { MaxHp = 1000, MaxMp = 500, NgoaiCong = 100, NoiKich = 100 };
        var potentials = new PotentialStats { SucManh = 150, NoiCong = 150, GanCot = 100, ThanPhap = 0 };

        var prog = new ProgressionState
        {
            Acupoints =
            {
                ["doi_4"] = 1,  // +20 GanCot -> effGc = 120
                ["doi_5"] = 2,  // +4 HP per GanCot -> +480 HP
                ["doi_7"] = 1,  // +1% ST Ngoại per 150 SM -> +1%
                ["nham_14"] = 1,// +8% MaxHpPct
                ["xung_11"] = 1,// +8% MaxMpPct
                ["nham_4"] = 2, // +10% ExpBonusPct
                ["nham_5"] = 1, // +120 HpRegenPer5s & MpRegenPer5s
            }
        };

        var withoutKm = CombatStats.Compute(baseStats, potentials, System.Array.Empty<StatModifier>());
        var withKm = CombatStats.Compute(baseStats, potentials, prog.GetProgressionModifiers("thieu_lam", "tuc_gia"));

        // effGc = 120 (+20 gân cốt × 30 sinh lực theo z8k), Hoàn Cốt = +480, then * 1.08
        double expectedHp = (withoutKm.MaxHp + 20 * 30 + 120 * 4) * 1.08;
        Assert.Equal(expectedHp, withKm.MaxHp, precision: 3);
        Assert.Equal(withoutKm.MaxMp * 1.08, withKm.MaxMp, precision: 3);
        Assert.Equal(0.01, withKm.TangStNgoaiPct, precision: 4);
        Assert.Equal(0.10, withKm.ExpBonusPct, precision: 4);
        // Sức mạnh cũng cho +1 Bl / điểm (z8t), nên so phần chênh.
        Assert.Equal(withoutKm.HpRegenPer5s + 120, withKm.HpRegenPer5s, precision: 3);
    }

    [Fact]
    public void Reset_And_Legacy_Save_Migration_Refund_Points_Cleanly()
    {
        var save = new CharacterSaveData
        {
            Progression = new ProgressionState
            {
                KinhMachPoints = 5,
                KhiHaiCap = 0,
                DanDienRealm = 0,
                Acupoints = { ["bach_hoi"] = 3, ["an_duong"] = 2 }
            }
        };

        string json = SaveSystem.Serialize(save);
        var loaded = SaveSystem.DeserializeAndMigrate(json);

        // Legacy acupoints migrated & refunded, Khí Hải & Đan Điền normalized
        Assert.Empty(loaded.Progression.Acupoints);
        Assert.Equal(10, loaded.Progression.KinhMachPoints);
        Assert.Equal(KinhMachCatalog.InitialKhiHaiCap, loaded.Progression.KhiHaiCap);
        Assert.Equal(1, loaded.Progression.DanDienRealm);

        // Spend 2 points then reset
        Assert.True(loaded.Progression.TryUpgradeAcupoint("nham_1", out _));
        Assert.True(loaded.Progression.TryUpgradeAcupoint("nham_2", out _));
        Assert.Equal(8, loaded.Progression.KinhMachPoints);

        Assert.True(loaded.Progression.TryResetKinhMach(out _));
        Assert.Equal(10, loaded.Progression.KinhMachPoints);
        Assert.Empty(loaded.Progression.Acupoints);
    }

    [Fact]
    public void ThienTong_ThuongKhuc_GiveU7AndDZ0_AppliedTenPercentOfSkillHits()
    {
        var mods = KinhMachCatalog.BuildModifiers(new Dictionary<string, int> { ["doi_3"] = 4, ["xung_3"] = 2 });
        Assert.Contains(mods, m => m.Stat == StatKey.NgoaiCongProcPct && System.Math.Abs(m.Value - 0.20) < 1e-9);
        Assert.Contains(mods, m => m.Stat == StatKey.NoiCongProcPct && System.Math.Abs(m.Value - 0.10) < 1e-9);
        var st = new CombatStats { NgoaiCongProcPct = 0.2, NoiCongProcPct = 0.1 };
        // z8U/z8y: GetRandomReal(0,100) <= 10.
        Assert.Equal(1.2, DamageCalculator.StatProcMult(st, DamageKind.Physical, 0.10), 9);
        Assert.Equal(1.1, DamageCalculator.StatProcMult(st, DamageKind.Internal, 0.05), 9);
        Assert.Equal(1.0, DamageCalculator.StatProcMult(st, DamageKind.Physical, 0.1001), 9);
    }
}
