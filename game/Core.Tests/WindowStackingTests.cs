using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class WindowStackingTests
{
    [Theory]
    [InlineData("inventory", "character", true)]
    [InlineData("npc", "inventory", true)]
    [InlineData("socket", "inventory", true)]
    [InlineData("dungeon_result", "skills", true)]
    [InlineData("quests", "dungeon_result", true)]
    [InlineData("skills", "quests", false)]
    [InlineData("character", "skills", false)]
    [InlineData("character", "npc", false)]
    [InlineData("pause", "inventory", false)]
    public void OnlyPairsThatWorkTogetherStayOpen(string a, string b, bool expected)
    {
        Assert.Equal(expected, WindowStacking.CanCoexist(a, b));
        Assert.Equal(expected, WindowStacking.CanCoexist(b, a));
    }

    [Theory]
    [InlineData("titles", "character")]
    [InlineData("jianghu", "mattich")]
    [InlineData("ngoaihinh", "lichduyet")]
    [InlineData("kytrancac", "lichduyet")]
    [InlineData("keybinds", "settings")]
    [InlineData("skills", null)]
    public void SubWindowsKnowTheWindowTheyReturnTo(string id, string? parent) => Assert.Equal(parent, WindowStacking.ParentOf(id));
}
