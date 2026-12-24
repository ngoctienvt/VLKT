using System;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Mô tả vật phẩm phải là của chính nó, không lệch sang món bên cạnh và không bị cắt giữa câu.</summary>
public class ItemDescriptionTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);

    private static ItemDefinition Item(int mapItem) => Db.Items[Db.Sandbox!.Links.Single(l => l.ItemId == mapItem).RuntimeId!];

    [Fact]
    public void EveryMapItemHasAWholeDescription()
    {
        // Số 11 là ô trống trong bảng của map gốc.
        var bad = Db.Sandbox!.Links.Where(l => l.ItemId != 11).Select(l => (l.ItemId, l.Name, Text: Db.Items[l.RuntimeId!].Description))
            .Where(x => string.IsNullOrWhiteSpace(x.Text) || char.IsLower(x.Text[0]) || char.IsDigit(x.Text[0]) || x.Text.Contains('"') ||
                x.Text.Contains("không bảo lưu khi save", StringComparison.OrdinalIgnoreCase) ||
                x.Text.Contains("Ngự Thi Thuật") != x.Name.Contains("Thi Phù"))
            .Select(x => $"{x.ItemId} {x.Name}: {x.Text}").ToArray();
        Assert.True(bad.Length == 0, string.Join("\n", bad));
    }

    [Theory]
    [InlineData(99, "Hỗn Nguyên Công")]
    [InlineData(105, "bí kíp đồng hành sơ cấp")]
    [InlineData(137, "cây Tứ Linh")]
    [InlineData(186, "yến tiệc bang hội")]
    [InlineData(400, "Hỗn Nguyên Công")]
    [InlineData(401, "đá quý cấp 1")]
    [InlineData(407, "đá quý cấp 7")]
    [InlineData(418, "Thúy Yên Linh Nữ")]
    [InlineData(419, "truy nã cấp 1")]
    [InlineData(422, "truy nã cấp 4")]
    [InlineData(426, "Bộ Phi Yên")]
    [InlineData(427, "Tứ Linh Vô Song Phổ")]
    [InlineData(458, "Tiền Xu Cổ")]
    [InlineData(463, "Trứng của đại bàng")]
    [InlineData(475, "Lông của đại bàng")]
    [InlineData(502, "Thánh Hỏa Đàn")]
    public void DescriptionBelongsToTheItem(int mapItem, string expected) => Assert.Contains(expected, Item(mapItem).Description);

    [Fact]
    public void KimXaStonesNameTheirOwnTier()
    {
        var stones = Db.Sandbox!.Links.Where(l => l.Name.StartsWith("Tẩy Tâm Thạch") || l.Name.StartsWith("Luyện Lô Thiết")).ToArray();
        Assert.True(stones.Length >= 16);
        foreach (var s in stones)
            Assert.EndsWith("cấp " + s.Name.Split(' ')[^1], Db.Items[s.RuntimeId!].Description);
    }
}
