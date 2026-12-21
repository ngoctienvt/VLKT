using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace VLKT.Core;

/// <summary>Loại dòng trong một khối mô tả kỹ năng.</summary>
public enum SkillDescLineKind
{
    /// <summary>Dòng hiệu ứng thường (gạch đầu dòng "- " hoặc câu trơn).</summary>
    Effect,
    /// <summary>Dòng bổ sung "[Mật Tịch Cao Cấp] ..." — chỉ có khi đạt Mật Tịch Cao Cấp.</summary>
    MatTich,
}

public sealed record SkillDescLine(SkillDescLineKind Kind, string Text);

/// <summary>
/// Một khối mô tả: khối đầu (Title rỗng) là hiệu ứng chính; khối có <see cref="Chance"/> là đòn phát động
/// ("Phật Đao Trảm Ma: 8% phát động"); khối có Title mà không có Chance là nhóm hiệu ứng ("Mỗi giây phát động:").
/// </summary>
public sealed class SkillDescBlock
{
    public string Title { get; init; } = "";
    public string? Chance { get; init; }
    public List<SkillDescLine> Lines { get; } = new();
    public bool IsProc => Chance != null;
}

/// <summary>
/// Tách mô tả kỹ năng thô (chuỗi nhiều dòng từ tooltip bản đồ gốc) thành các phần có nghĩa để UI tô màu riêng:
/// loại kỹ năng, lời dẫn, các khối hiệu ứng / phát động, và ghi chú trong ngoặc. Không đổi chữ nào của mô tả.
/// </summary>
public sealed class SkillDescriptionLayout
{
    private static readonly Regex ProcHeader = new(@"^(?<name>.+?):\s*(?<chance>[^:]*%)\s*phát động\s*$", RegexOptions.CultureInvariant);
    private const string MatTichTag = "[Mật Tịch Cao Cấp]";

    /// <summary>Phần trước " - " ở dòng đầu, ví dụ "Chủ động tấn công". Rỗng nếu mô tả không có.</summary>
    public string Category { get; private init; } = "";
    /// <summary>Lời dẫn sau " - " ở dòng đầu (hoặc cả dòng đầu nếu không có loại).</summary>
    public string Flavor { get; private init; } = "";
    public List<SkillDescBlock> Blocks { get; } = new();
    /// <summary>Các dòng ghi chú trong ngoặc "( ... )", in nghiêng cuối tooltip.</summary>
    public List<string> Notes { get; } = new();

    public static SkillDescriptionLayout Parse(string? description)
    {
        var lines = (description ?? "").Replace("\r", "").Split('\n');
        string first = lines.Length > 0 ? lines[0].Trim() : "";
        int dash = first.IndexOf(" - ", StringComparison.Ordinal);
        var layout = new SkillDescriptionLayout
        {
            Category = dash > 0 ? first[..dash].Trim() : "",
            Flavor = dash > 0 ? first[(dash + 3)..].Trim() : first,
        };

        var current = new SkillDescBlock();
        layout.Blocks.Add(current);
        for (int i = 1; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (line.Length == 0) continue;

            var proc = ProcHeader.Match(line);
            if (proc.Success)
            {
                current = new SkillDescBlock { Title = proc.Groups["name"].Value.Trim(), Chance = proc.Groups["chance"].Value.Trim() };
                layout.Blocks.Add(current);
                continue;
            }
            if (line.EndsWith(':'))
            {
                current = new SkillDescBlock { Title = line.TrimEnd(':').Trim() };
                layout.Blocks.Add(current);
                continue;
            }
            if (line.StartsWith('(') && line.EndsWith(')'))
            {
                layout.Notes.Add(line[1..^1].Trim());
                continue;
            }
            if (line.StartsWith(MatTichTag, StringComparison.Ordinal))
            {
                current.Lines.Add(new SkillDescLine(SkillDescLineKind.MatTich, line[MatTichTag.Length..].Trim()));
                continue;
            }
            string text = line.StartsWith("- ", StringComparison.Ordinal) ? line[2..].Trim() : line;
            current.Lines.Add(new SkillDescLine(SkillDescLineKind.Effect, text));
        }
        layout.Blocks.RemoveAll(b => b.Lines.Count == 0 && b.Title.Length == 0);
        return layout;
    }
}
