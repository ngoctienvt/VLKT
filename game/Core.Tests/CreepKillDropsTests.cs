using System;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class CreepKillDropsTests
{
    private sealed class FixedRng : Random
    {
        private readonly double[] _d; private int _i;
        public FixedRng(params double[] d) => _d = d;
        public override double NextDouble() => _d[_i++];
        public override int Next(int min, int max) => min;
    }

    [Fact]
    public void TableMatchesJassVeY()
    {
        Assert.Equal(64, CreepKillDrops.GearRangeByUnit.Count);
        Assert.Equal((1001, 1019), CreepKillDrops.GearRangeByUnit["n00I"]);
        Assert.Equal((2901, 2922), CreepKillDrops.GearRangeByUnit["n0BN"]);
        Assert.True(CreepKillDrops.GearRangeByUnit.Keys.All(StealData.ItemByUnit.ContainsKey));
    }

    [Fact]
    public void NormalCreepDropsMaterialAtM6Percent()
    {
        // m6 = 2.4 + 1.6 = 4 → roll 3.99% rơi, 4.01% không.
        var hit = CreepKillDrops.Roll("n00I", false, 1.6, new FixedRng(0.0399));
        Assert.Equal(new[] { new CreepKillDrops.Drop(12, false) }, hit);
        Assert.Empty(CreepKillDrops.Roll("n00I", false, 1.6, new FixedRng(0.0401)));
        Assert.Empty(CreepKillDrops.Roll("e00J", true, 0, new FixedRng()));
    }

    [Fact]
    public void DaTau_needed_item_drops_at_25_percent()
    {
        Assert.Equal(new[] { new CreepKillDrops.Drop(12, false) }, CreepKillDrops.Roll("n00I", false, 0, new FixedRng(0.2499), daTauNeeded: true));
        Assert.Empty(CreepKillDrops.Roll("n00I", false, 0, new FixedRng(0.2501), daTauNeeded: true));
        // May mắn cao hơn 25% thì giữ tỷ lệ cao hơn
        Assert.Single(CreepKillDrops.Roll("n00I", false, 30, new FixedRng(0.32), daTauNeeded: true));
    }

    [Fact]
    public void DaTau_need_requires_matching_quest_and_empty_bag()
    {
        Assert.True(CreepKillDrops.DaTauNeeds(12, "n00I", _ => 0));
        Assert.False(CreepKillDrops.DaTauNeeds(12, "n00I", _ => 1));
        Assert.False(CreepKillDrops.DaTauNeeds(13, "n00I", _ => 0));
        Assert.False(CreepKillDrops.DaTauNeeds(0, "n00I", _ => 0));
    }

    [Fact]
    public void EliteAlwaysDropsMaterialPlusGearAndBonus()
    {
        // m6 = 2.4 → gear 24 + 48 = 72%; bonus 5%.
        var all = CreepKillDrops.Roll("n00I", true, 0, new FixedRng(0.72, 0.05));
        Assert.Equal(new[] { new CreepKillDrops.Drop(12, false), new CreepKillDrops.Drop(1001, true), new CreepKillDrops.Drop(7002, true) }, all);
        var none = CreepKillDrops.Roll("n00I", true, 0, new FixedRng(0.7201, 0.0501));
        Assert.Equal(new[] { new CreepKillDrops.Drop(12, false) }, none);
    }
}
