using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Lực chiến theo các chỗ gọi VsF của map gốc.</summary>
public class CombatPowerTests
{
    private static readonly Dictionary<string, ItemDefinition> Items = ContentDatabase.LoadFromDirectory(
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../Content"))).Items;

    private static long Total(ProgressionState p, Inventory? inv = null) => CombatPowerCalculator.Of(p, inv ?? new Inventory(), Items).Total;

    [Fact]
    public void NewCharacterHasNoPower() => Assert.Equal(0, Total(new ProgressionState()));

    [Fact]
    public void GearUsesGradeRequirementAndEnhancement()
    {
        var inv = new Inventory();
        // Kim Điều Cân: bậc 1, yêu cầu cấp 20 nên c2 = 3 (khớp phòng thủ 2×1 + 3 + 3 = 8 của món này).
        inv.Equipped[EquipSlot.Helm] = new ItemInstance { ItemId = "map_equip_1101", EnhanceLevel = 3 };
        Assert.Equal(200 * 1 + 80 * 3 + 100 * 3, Total(new(), inv));
        Assert.Equal(400 * 5 + 160 * 15 + 200 * 7, new GearRank(5, 100, EquipSlot.Weapon).Power(7));
        Assert.Equal(300 * 3 + 120 * 19, new GearRank(3, 102, EquipSlot.Ring1).Power(0));
        inv.Equipped.Clear();
        inv.Equipped[EquipSlot.Mount] = new ItemInstance { ItemId = Items.Values.First(i => i.IsMapMount).Id };
        Assert.Equal(0, Total(new(), inv));
    }

    [Fact]
    public void ManualCountsTierLevelAndSocketedSecrets()
    {
        var p = new ProgressionState { MatTichTier = 1, MatTichLevel = 60, YeuQuyetSlots = [3, 0, 7] };
        Assert.Equal(60 * 30 + 2 * 300, Total(p));
        p.MatTichTier = 2;
        p.MatTichLevel = 1;
        Assert.Equal(3000 + 30 + 600, Total(p));
    }

    [Fact]
    public void KimXaAddsSixHundredPerTierAndOneHundredPerEnhancement()
    {
        var p = new ProgressionState { KimXa = [new(3, 1, 2), new(1, 2), new()] };
        Assert.Equal(3 * 600 + 2 * 100 + 600, Total(p));
    }

    [Fact]
    public void RebirthAddsTwoThousandAndCompanionCountsOnlyWhenDeployed()
    {
        var p = new ProgressionState { ChuyenSinh = 3 };
        Assert.Equal(6000, Total(p));
        p.CompanionTraining = new CompanionTraining { Level = 5, Skills = [1, 9] };
        Assert.Equal(6000, Total(p));
        p.CompanionTraining.Active = new CompanionEssence(1, 30);
        Assert.Equal(6000 + 400 * 5 + 300 * 2, Total(p));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1299, 1)]
    [InlineData(1300, 2)]
    [InlineData(76700, 60)]
    [InlineData(80599, 62)]
    [InlineData(80600, 63)]
    [InlineData(500000, 63)]
    public void RankRisesEveryThirteenHundred(long power, int rank) => Assert.Equal(rank, CombatPowerCalculator.RankOf(power));
}
