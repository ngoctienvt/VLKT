using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace VLKT.Core;

/// <summary>
/// Mô tả kỹ năng có số đổi theo cấp, như tooltip map gốc (hàm znr): Text chứa {0}, {1}...;
/// Values[i] là giá trị của {i} ở cấp 1, 2, 3... nối bằng '|'.
/// </summary>
public sealed class SkillDescriptionLevels
{
    /// <summary>Dấu ngăn giữa số hiện tại và số của cấp kế tiếp.</summary>
    public const string Arrow = " → ";

    private static readonly Regex Token = new(@"\{(\d+)\}", RegexOptions.CultureInvariant);
    private static readonly Regex Number = new(@"\d+(?:[.,]\d+)?%?", RegexOptions.CultureInvariant);

    public string Text { get; set; } = "";
    public List<string> Values { get; set; } = new();

    public string At(int level) => Token.Replace(Text, m =>
    {
        var row = Values[int.Parse(m.Groups[1].Value)].Split('|');
        return row[System.Math.Clamp(level, 1, row.Length) - 1];
    });

    /// <summary>Ghép hai mô tả cùng mẫu: số nào khác nhau thì ghi "cũ → mới", phần còn lại giữ nguyên.</summary>
    public static string Compare(string current, string next)
    {
        if (current == next) return current;
        var after = Number.Matches(next);
        if (after.Count != Number.Matches(current).Count) return current;
        int i = 0;
        return Number.Replace(current, m =>
        {
            string to = after[i++].Value;
            return to == m.Value ? to : m.Value + Arrow + to;
        });
    }
}
