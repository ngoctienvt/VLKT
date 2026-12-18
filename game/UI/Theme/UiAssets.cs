using System.Collections.Generic;
using System.IO;
using Godot;

namespace VLKT.UI;

/// <summary>
/// Nạp art UI gốc đã trích sang PNG (data/raw/ui) và font. Có cache; thiếu file thì trả null để UI tự lùi về StyleBoxFlat.
/// </summary>
public static class UiAssets
{
    public static string RawDir { get; private set; } = "E:/VoLamKyTruyen/data/raw";
    private static readonly Dictionary<string, Texture2D?> Cache = new();
    private static FontFile? _font;

    public static void Init(string rawDir) => RawDir = rawDir;

    /// <summary>Texture từ đường dẫn tương đối trong data/raw (vd "ui/frames/FrameUI_NPCMenu2.png").</summary>
    public static Texture2D? Load(string relPath)
    {
        if (string.IsNullOrWhiteSpace(relPath)) return null;
        if (Cache.TryGetValue(relPath, out var cached)) return cached;
        string full = Path.Combine(RawDir, relPath);
        Texture2D? tex = null;
        if (File.Exists(full))
        {
            var img = Image.LoadFromFile(full);
            if (img != null) tex = ImageTexture.CreateFromImage(img);
        }
        Cache[relPath] = tex;
        return tex;
    }

    public static Texture2D? Ui(string subPath) => Load("ui/" + subPath);

    public static StyleBoxTexture? NinePatch(string relPath, int left, int top, int right, int bottom)
    {
        var tex = Load(relPath);
        if (tex == null) return null;
        return new StyleBoxTexture
        {
            Texture = tex,
            TextureMarginLeft = left, TextureMarginTop = top, TextureMarginRight = right, TextureMarginBottom = bottom,
            AxisStretchHorizontal = StyleBoxTexture.AxisStretchMode.Stretch,
            AxisStretchVertical = StyleBoxTexture.AxisStretchMode.Stretch,
        };
    }

    /// <summary>Font UTM Alexander (đủ dấu tiếng Việt). Null nếu không đọc được: Godot dùng font mặc định.</summary>
    public static Font? Font
    {
        get
        {
            if (_font != null) return _font;
            // Ưu tiên bản đã import (dùng được cả khi xuất game), lùi về đọc byte trực tiếp
            if (ResourceLoader.Exists("res://UI/Theme/Fonts/vlkt-font.ttf") && GD.Load<FontFile>("res://UI/Theme/Fonts/vlkt-font.ttf") is { } imported)
                return _font = imported;
            string path = ProjectSettings.GlobalizePath("res://UI/Theme/Fonts/vlkt-font.ttf");
            if (!File.Exists(path)) return null;
            _font = new FontFile { Data = File.ReadAllBytes(path), Antialiasing = TextServer.FontAntialiasing.Gray, Hinting = TextServer.Hinting.Light };
            return _font;
        }
    }
}
