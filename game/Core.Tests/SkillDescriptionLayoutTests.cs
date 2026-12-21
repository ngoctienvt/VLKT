using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public sealed class SkillDescriptionLayoutTests
{
    [Fact]
    public void Splits_category_flavor_effects_and_proc_block()
    {
        var l = SkillDescriptionLayout.Parse(
            "Chủ động tấn công - Thiếu lâm đao thuật sơ cấp, ra đòn nhanh khi đối kháng\n- Vung đao liên tiếp về phía kẻ thù, gây 2 lần sát thương\n- Công kích ngoại công 350%\n\nPhật Đao Trảm Ma: 8% phát động\n- Lực tấn công tăng 70%");

        Assert.Equal("Chủ động tấn công", l.Category);
        Assert.Equal("Thiếu lâm đao thuật sơ cấp, ra đòn nhanh khi đối kháng", l.Flavor);
        Assert.Equal(2, l.Blocks.Count);
        Assert.Equal("", l.Blocks[0].Title);
        Assert.Equal(new[] { "Vung đao liên tiếp về phía kẻ thù, gây 2 lần sát thương", "Công kích ngoại công 350%" },
            l.Blocks[0].Lines.Select(x => x.Text));
        Assert.True(l.Blocks[1].IsProc);
        Assert.Equal("Phật Đao Trảm Ma", l.Blocks[1].Title);
        Assert.Equal("8%", l.Blocks[1].Chance);
        Assert.Equal("Lực tấn công tăng 70%", Assert.Single(l.Blocks[1].Lines).Text);
    }

    [Fact]
    public void Keeps_group_headers_notes_matTich_lines_and_formula_chance()
    {
        var l = SkillDescriptionLayout.Parse(
            "Chủ động tấn công - Tuyệt kỹ\nMỗi giây phát động:\n- Gây 1000% công kích nội công\n\n(Tăng 50% sát thương với kẻ địch không phải Thủ Lĩnh)\nDu Long Súy Vĩ: (7 + cấp)% phát động\n[Mật Tịch Cao Cấp] Tỉ lệ bỏ qua né tránh tăng (8×tầng)%");

        Assert.Equal("Mỗi giây phát động", l.Blocks[0].Title);
        Assert.False(l.Blocks[0].IsProc);
        Assert.Equal("Tăng 50% sát thương với kẻ địch không phải Thủ Lĩnh", Assert.Single(l.Notes));
        var proc = l.Blocks[1];
        Assert.Equal("(7 + cấp)%", proc.Chance);
        var mt = Assert.Single(proc.Lines);
        Assert.Equal(SkillDescLineKind.MatTich, mt.Kind);
        Assert.Equal("Tỉ lệ bỏ qua né tránh tăng (8×tầng)%", mt.Text);
    }

    [Fact]
    public void Description_without_category_uses_first_line_as_flavor()
    {
        var l = SkillDescriptionLayout.Parse("Kháng Long Hữu Hối\nDùng nội lực cực mạnh chưởng ra 18 đạo long chưởng");
        Assert.Equal("", l.Category);
        Assert.Equal("Kháng Long Hữu Hối", l.Flavor);
        Assert.Equal("Dùng nội lực cực mạnh chưởng ra 18 đạo long chưởng", Assert.Single(l.Blocks[0].Lines).Text);
    }

    [Fact]
    public void Every_shipped_skill_description_keeps_all_its_text()
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        foreach (var k in db.Skills.Values)
        {
            var l = SkillDescriptionLayout.Parse(k.Description);
            int parsed = (l.Category.Length + l.Flavor.Length > 0 ? 1 : 0) + l.Notes.Count
                + l.Blocks.Sum(b => b.Lines.Count + (b.Title.Length > 0 ? 1 : 0));
            int source = (k.Description ?? "").Split('\n').Count(s => s.Trim().Length > 0);
            Assert.True(parsed == source, $"{k.Id}: {parsed} != {source}");
        }
    }
}
