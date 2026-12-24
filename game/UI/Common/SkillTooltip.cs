using System.Text;
using System.Text.RegularExpressions;
using VLKT.Core;

namespace VLKT.UI;

/// <summary>
/// Dựng tooltip kỹ năng (BBCode) dùng chung cho cửa sổ Kỹ Năng (K) và thanh phím tắt.
/// Bố cục: tên + loại kỹ năng (màu theo loại) → lời dẫn nghiêng → hàng chỉ số → hiệu ứng chính
/// (số liệu tô vàng) → từng đòn phát động trong khung riêng → ghi chú → dòng trạng thái học/dùng.
/// </summary>
public static class SkillTooltip
{
    /// <summary>Độ rộng chữ tooltip kỹ năng: đủ để mỗi gạch đầu dòng nằm trên 1–2 dòng.</summary>
    public const float Width = 400;

    private static readonly Regex Numbers = new(@"\(\s*\d[^()]*\)\s*%|\d+(?:[.,]\d+)?\s*%?", RegexOptions.CultureInvariant);

    private const string CText = "e9eee6", CDim = "9fb5b0", CNum = "ffd75e", CRule = "35615a",
        CProc = "d9a6ff", CGroup = "7fd8c0", CMatTich = "f0a0ff", CNote = "8fa39f", CNext = "73eb85";

    /// <summary>Số đứng sau mũi tên là của cấp kế tiếp: tô xanh thay vì vàng.</summary>
    private static readonly Regex NextNumbers = new(Regex.Escape(SkillDescriptionLevels.Arrow.TrimStart()) + @"\[color=#" + CNum + @"\]", RegexOptions.CultureInvariant);

    /// <param name="status">Các dòng trạng thái đã tô màu (BBCode), in sau đường kẻ cuối; có thể rỗng.</param>
    /// <param name="showNext">Ghi kèm số của cấp kế tiếp ("350% → 440%") khi đã học và chưa tối đa.</param>
    public static string Build(SkillDefinition k, int level, CombatEntity e, string? hotkey, string status, bool showNext = false)
    {
        bool next = showNext && level > 0 && level < k.MaxLevel;
        string text = k.DescriptionAt(level);
        var layout = SkillDescriptionLayout.Parse(next ? SkillDescriptionLevels.Compare(text, k.DescriptionAt(level + 1)) : text);
        var sb = new StringBuilder();
        sb.Append($"[font_size={VlktTheme.FontSmall + 1}]");

        // Tên và loại kỹ năng
        sb.Append($"[font_size={VlktTheme.FontHeader}][b][color=#{UiColors.Hex(UiColors.Accent)}]{Esc(k.Name)}[/color][/b][/font_size]");
        sb.Append($"   [color=#{CDim}]Cấp[/color] [b]{level}/{k.MaxLevel}[/b]\n");
        string category = layout.Category.Length > 0 ? layout.Category : k.IsPassive ? "Bị động" : "Chủ động";
        sb.Append($"[b][color=#{CategoryColor(category, k.IsPassive)}]◆ {Esc(category)}[/color][/b]\n");
        if (layout.Flavor.Length > 0) sb.Append($"[i][color=#{CDim}]{Esc(layout.Flavor)}[/color][/i]\n");

        // Hàng chỉ số (chỉ chiêu chủ động)
        if (!k.IsPassive)
        {
            Rule(sb);
            sb.Append(Stat("Hồi chiêu", $"{k.CooldownFor(e):0.#} giây"));
            sb.Append("    ").Append(Stat("Nội lực", ManaText(k, level, next)));
            if (k.Range > 0) sb.Append("    ").Append(Stat("Tầm", $"{k.Range:0.#}"));
            if (!string.IsNullOrEmpty(hotkey)) sb.Append("    ").Append(Stat("Phím", hotkey!));
            sb.Append('\n');
        }

        // Các khối hiệu ứng
        foreach (var block in layout.Blocks)
        {
            if (block.IsProc)
            {
                Rule(sb);
                sb.Append($"[b][color=#{CProc}]✦ {Esc(block.Title)}[/color][/b]  [color=#{CDim}]tỉ lệ phát động[/color] [b][color=#{CNum}]{Highlight(block.Chance!)}[/color][/b]\n");
            }
            else if (block.Title.Length > 0)
                sb.Append($"[b][color=#{CGroup}]{Esc(block.Title)}:[/color][/b]\n");
            else
                Rule(sb);
            foreach (var line in block.Lines)
                sb.Append(line.Kind == SkillDescLineKind.MatTich
                    ? $"[indent][color=#{CMatTich}]❖ Mật Tịch Cao Cấp:[/color] {Highlight(line.Text)}[/indent]\n"
                    : $"[indent][color=#{CDim}]•[/color] {Highlight(line.Text)}[/indent]\n");
        }
        foreach (var note in layout.Notes)
            sb.Append($"[i][color=#{CNote}]※ {Esc(note)}[/color][/i]\n");

        if (!string.IsNullOrEmpty(status))
        {
            Rule(sb);
            sb.Append(status.TrimStart('\n'));
        }
        sb.Append("[/font_size]");
        return sb.ToString().TrimEnd('\n');
    }

    private static string ManaText(SkillDefinition k, int level, bool next)
    {
        string now = $"{k.ManaAtLevel(System.Math.Max(1, level)):0}", then = $"{k.ManaAtLevel(level + 1):0}";
        return next && now != then ? now + SkillDescriptionLevels.Arrow + then : now;
    }

    /// <summary>Màu theo nhóm loại: tấn công đỏ cam, bị động ngọc bích, phòng thủ xanh lam, khống chế/hỗ trợ tím nhạt.</summary>
    public static string CategoryColor(string category, bool passive)
    {
        string c = category.ToLowerInvariant();
        if (c.Contains("tấn công")) return "ff8f5e";
        if (c.Contains("phòng") || c.Contains("hồi phục")) return "74b9ff";
        if (passive || c.Contains("bị động")) return "6fd6b8";
        if (c.Contains("khống chế") || c.Contains("trận") || c.Contains("bẫy")) return "e0a3ff";
        return "8ad0ff";
    }

    private static void Rule(StringBuilder sb) => sb.Append($"[hr color=#{CRule} height=1 width=100%]\n");

    private static string Stat(string label, string value) => $"[color=#{CDim}]{label}[/color] [b][color=#{CText}]{Esc(value)}[/color][/b]";

    /// <summary>Tô vàng các con số / tỉ lệ (350%, 15 giây, (7 + cấp)%) để mắt bắt được ngay.</summary>
    public static string Highlight(string text) =>
        NextNumbers.Replace(Numbers.Replace(Esc(text), m => $"[color=#{CNum}]{m.Value}[/color]"),
            m => $"{SkillDescriptionLevels.Arrow.TrimStart()}[color=#{CNext}]");

    /// <summary>Chặn ký tự '[' trong mô tả gốc bị hiểu là thẻ BBCode.</summary>
    public static string Esc(string s) => s.Replace("[", "[lb]");
}
