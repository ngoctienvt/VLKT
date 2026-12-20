using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Yếu quyết của mật tịch: bảng zoN, z_c khảm, z_z / z_L giá trị, zs3a nâng Cao Cấp.</summary>
public class YeuQuyetTests
{
    private static ProgressionState Prog(int tier, int level, params int[] owned)
    {
        var p = new ProgressionState { MatTichTier = tier, MatTichLevel = level };
        p.Repeatable.YeuQuyet.AddRange(owned);
        return p;
    }

    [Fact]
    public void Data_MatchesJassZoN_ForThieuLamVoTong()
    {
        // zoN(lk,2,0,1,8,2) / zoN(lk,13,20,10,10,10) của B2 = 1.
        var r2 = YeuQuyetRules.Row(1, 1)!;
        Assert.Equal((2, 0, 1, 8, 2), (r2.SkillSlot, r2.QdBase, r2.QdPer, r2.QoBase, r2.QoPer));
        Assert.Equal("Thất Bảo Chiếu Quyết", r2.Name);
        var r13 = YeuQuyetRules.Row(1, 12)!;
        Assert.Equal((13, 20, 10, 10, 10), (r13.SkillSlot, r13.QdBase, r13.QdPer, r13.QoBase, r13.QoPer));
        Assert.All(Enumerable.Range(1, 19), b => Assert.Equal(12, YeuQuyetData.ByB2[b].Length));
    }

    [Fact]
    public void SlotCount_IsLevelOver20_OrFiveWhenCaoCap()
    {
        Assert.Equal(0, YeuQuyetRules.Tier(Prog(0, 0)));
        Assert.Equal(0, YeuQuyetRules.Tier(Prog(1, 19)));
        Assert.Equal(3, YeuQuyetRules.Tier(Prog(1, 79)));
        Assert.Equal(5, YeuQuyetRules.Tier(Prog(1, 100)));
        Assert.Equal(5, YeuQuyetRules.Tier(Prog(2, 1)));
    }

    [Fact]
    public void Equip_FillsOpenSlots_ThenComputesQdByTier()
    {
        var p = Prog(1, 40, 2, 3, 12);
        Assert.Equal("", YeuQuyetRules.Equip(p, 2));
        Assert.Equal("Yếu quyết đang được sử dụng!", YeuQuyetRules.Equip(p, 2));
        Assert.Equal("", YeuQuyetRules.Equip(p, 12));
        Assert.Equal("Mật tịch không còn ô trống!", YeuQuyetRules.Equip(p, 3));
        Assert.Equal("Chưa sở hữu yếu quyết này!", YeuQuyetRules.Equip(p, 5));
        var m = YeuQuyetRules.Compute(p, 1);
        Assert.True(m.W9(3)); Assert.False(m.UO(3));
        Assert.Equal(10 + 2 * 5, m.Qd(3));      // La Hán Quyền Quyết: qm 10 + c2 2 × qB 5
        Assert.Equal(0, m.Qo(3));
        Assert.Equal(20 + 2 * 10, m.Qd(13));
        Assert.False(m.W9(4));
        Assert.Equal("", YeuQuyetRules.Unequip(p, 2));
        Assert.False(YeuQuyetRules.Compute(p, 1).W9(3));
    }

    [Fact]
    public void Upgrade_FollowsJassCheckOrder_AndGivesQo()
    {
        var p = Prog(1, 100, 2);
        long bac = 100_000; int pieces = 10;
        string Up() => YeuQuyetRules.Upgrade(p, x => bac >= x, x => { bac -= x; return true; }, n => pieces, n => { pieces -= n; return true; }, 2);
        Assert.Equal("Phải sở hữu mật tịch cao cấp và yếu quyết chưa nâng cấp!", Up());
        p.MatTichTier = 2;
        YeuQuyetRules.Equip(p, 2);
        Assert.Equal("Cần tách yếu quyết ra khỏi mật tịch!", Up());
        YeuQuyetRules.Unequip(p, 2);
        bac = 29_999;
        Assert.Equal("Không đủ ngân lượng!", Up());
        bac = 30_000;
        Assert.Equal("", Up());
        Assert.Equal(0, bac);
        Assert.Equal(7, pieces);
        YeuQuyetRules.Equip(p, 2);
        var m = YeuQuyetRules.Compute(p, 1);
        Assert.True(m.UO(3));
        Assert.Equal(10 + 5 * 5, m.Qd(3));
        Assert.Equal(10 + 5 * 2, m.Qo(3));
    }
}
