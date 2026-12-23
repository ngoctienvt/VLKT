using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VLKT.UI;

/// <summary>
/// Dò lỗi bố cục trên cây control đang hiện: chữ bị cắt, chữ tràn khỏi khung chứa, hai dòng chữ đè nhau,
/// khung vượt khỏi màn hình. Dùng cho "ui-capture audit".
/// </summary>
public static class UiLayoutAudit
{
    private const float Tolerance = 1.5f;

    public static List<string> Check(Control root)
    {
        var issues = new List<string>();
        var screen = new Rect2(Vector2.Zero, root.GetViewportRect().Size);
        if (root is GameWindow && !screen.Grow(Tolerance).Encloses(root.GetGlobalRect()))
            issues.Add($"OFFSCREEN {root.GetGlobalRect()} màn hình {screen.Size}");

        var texts = new List<(Control Node, Rect2 Rect, string Text)>();
        Visit(root, root.GetGlobalRect(), texts, issues);
        for (int i = 0; i < texts.Count; i++)
            for (int j = i + 1; j < texts.Count; j++)
            {
                var hit = texts[i].Rect.Intersection(texts[j].Rect);
                if (hit.Size.X <= 3 || hit.Size.Y <= 4) continue;
                if (texts[i].Node.IsAncestorOf(texts[j].Node) || texts[j].Node.IsAncestorOf(texts[i].Node)) continue;
                issues.Add($"OVERLAP \"{Short(texts[i].Text)}\" x \"{Short(texts[j].Text)}\" {hit.Size}");
            }
        return issues;
    }

    /// <param name="clip">Vùng còn nhìn thấy của khung chứa gần nhất.</param>
    private static void Visit(Control node, Rect2 clip, List<(Control, Rect2, string)> texts, List<string> issues)
    {
        if (!node.IsVisibleInTree()) return;
        string text = TextOf(node);
        if (text.Length > 0)
        {
            var rect = TextRect(node, text);
            if (IsTrimmed(node, text, out float need)) issues.Add($"TRIMMED \"{Short(text)}\" cần {need:0} có {node.Size.X:0} ({PathOf(node)})");
            var seen = rect.Intersection(clip);
            if (seen.Size.X > 0 && seen.Size.Y > 0)
            {
                if (rect.Position.X < clip.Position.X - Tolerance || rect.End.X > clip.End.X + Tolerance)
                    issues.Add($"OUTSIDE \"{Short(text)}\" chữ {rect.Position.X:0}..{rect.End.X:0} khung {clip.Position.X:0}..{clip.End.X:0} ({PathOf(node)})");
                texts.Add((node, seen, text));
            }
        }
        if (node is RichTextLabel { ScrollActive: false } rich && rich.GetContentHeight() > rich.Size.Y + Tolerance)
            issues.Add($"CUT \"{Short(rich.GetParsedText())}\" cao {rich.GetContentHeight()} có {rich.Size.Y:0} ({PathOf(node)})");

        // Chữ con của một nút không được nút co giãn theo, nên phải tự kiểm chiều dọc.
        if (text.Length > 0 && ButtonAround(node) is { } holder && node.GetGlobalRect().End.Y > holder.GetGlobalRect().End.Y + Tolerance)
            issues.Add($"SPILL \"{Short(text)}\" đáy {node.GetGlobalRect().End.Y:0} quá nút {holder.GetGlobalRect().End.Y:0} ({PathOf(node)})");

        bool clips = node is ScrollContainer or PanelContainer or Panel || node.ClipContents;
        var inner = clips ? clip.Intersection(node.GetGlobalRect()) : clip;
        foreach (var child in node.GetChildren().OfType<Control>()) Visit(child, inner, texts, issues);
    }

    private static Button? ButtonAround(Control node)
    {
        for (var p = node.GetParent(); p is Control; p = p.GetParent())
            if (p is Button b) return b;
        return null;
    }

    private static string TextOf(Control node) => node switch
    {
        Label l => l.Text,
        Button b => b.Text,
        RichTextLabel r => r.GetParsedText(),
        _ => "",
    };

    private static Font FontOf(Control node) => node.GetThemeFont("font");

    private static float LineWidth(Control node, string text) => text.Split('\n')
        .Max(line => FontOf(node).GetStringSize(line, HorizontalAlignment.Left, -1, node.GetThemeFontSize("font_size")).X);

    /// <summary>Vùng chữ thật sự chiếm (không phải cả khung của nhãn).</summary>
    private static Rect2 TextRect(Control node, string text)
    {
        var box = node.GetGlobalRect();
        if (node is RichTextLabel rich) return new Rect2(box.Position, new Vector2(Mathf.Min(box.Size.X, rich.GetContentWidth()), Mathf.Min(box.Size.Y, rich.GetContentHeight())));
        if (node is Label { AutowrapMode: not TextServer.AutowrapMode.Off } wrapped)
        {
            float height = Mathf.Min(box.Size.Y, wrapped.GetLineCount() * wrapped.GetLineHeight());
            return new Rect2(box.Position, new Vector2(box.Size.X, height));
        }
        bool trims = node is Label { ClipText: true } or Button { ClipText: true } or Label { TextOverrunBehavior: not TextServer.OverrunBehavior.NoTrimming };
        float width = LineWidth(node, text);
        if (trims) width = Mathf.Min(width, box.Size.X);
        float lineHeight = FontOf(node).GetHeight(node.GetThemeFontSize("font_size")) * text.Split('\n').Length;
        var align = node is Label l ? l.HorizontalAlignment : ((Button)node).Alignment;
        float x = align switch
        {
            HorizontalAlignment.Center => box.Position.X + (box.Size.X - width) / 2,
            HorizontalAlignment.Right => box.End.X - width,
            _ => box.Position.X,
        };
        return new Rect2(x, box.Position.Y + Mathf.Max(0, (box.Size.Y - lineHeight) / 2), width, Mathf.Min(lineHeight, Mathf.Max(box.Size.Y, 1)));
    }

    private static bool IsTrimmed(Control node, string text, out float need)
    {
        need = 0;
        bool trims = node is Label { ClipText: true } or Button { ClipText: true } or Label { TextOverrunBehavior: not TextServer.OverrunBehavior.NoTrimming };
        if (!trims) return false;
        need = LineWidth(node, text);
        if (node is Label { AutowrapMode: not TextServer.AutowrapMode.Off } wrapped) return wrapped.GetLineCount() > wrapped.GetVisibleLineCount();
        return need > node.Size.X + Tolerance;
    }

    private static string Short(string s)
    {
        s = s.Replace('\n', '/');
        return s.Length > 48 ? s[..48] + "…" : s;
    }

    private static string PathOf(Node node)
    {
        var parts = new List<string>();
        for (Node? n = node; n != null && parts.Count < 4; n = n.GetParent()) parts.Add(n.GetType().Name);
        parts.Reverse();
        return string.Join('/', parts);
    }
}
