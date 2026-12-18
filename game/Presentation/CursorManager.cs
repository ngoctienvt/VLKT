using Godot;

namespace VLKT.Presentation;

public enum CursorKind { Default, Attack, Talk, Pickup }

/// <summary>
/// Đổi con trỏ chuột theo thứ đang rê lên: kiếm đỏ cho kẻ địch, bong bóng thoại cho NPC, bàn tay khi nhặt đồ.
/// Hình vẽ bằng code (không có art con trỏ gốc dùng được), tạo một lần rồi dùng lại.
/// </summary>
public partial class CursorManager : Node
{
    private CursorKind _current = CursorKind.Default;
    private ImageTexture? _attack, _talk;

    public void Set(CursorKind kind)
    {
        if (kind == _current) return;
        _current = kind;
        switch (kind)
        {
            case CursorKind.Attack: Input.SetCustomMouseCursor(_attack ??= MakeAttack(), Input.CursorShape.Arrow, new Vector2(4, 4)); break;
            case CursorKind.Talk: Input.SetCustomMouseCursor(_talk ??= MakeTalk(), Input.CursorShape.Arrow, new Vector2(4, 4)); break;
            case CursorKind.Pickup: Input.SetCustomMouseCursor(null, Input.CursorShape.Arrow); Input.SetDefaultCursorShape(Input.CursorShape.PointingHand); break;
            default: Input.SetCustomMouseCursor(null, Input.CursorShape.Arrow); Input.SetDefaultCursorShape(Input.CursorShape.Arrow); break;
        }
    }

    private static ImageTexture MakeAttack()
    {
        var img = Image.CreateEmpty(32, 32, false, Image.Format.Rgba8);
        var blade = new Color(1f, 0.30f, 0.26f); var edge = new Color(0.1f, 0.02f, 0.02f);
        for (int i = 2; i < 24; i++) { Px(img, i, i, blade, edge); Px(img, i + 1, i, blade, edge); }   // thân kiếm chéo
        for (int i = -5; i <= 5; i++) Px(img, 19 + i, 19 - i, new Color(1f, 0.82f, 0.38f), edge);        // chắn tay
        for (int i = 0; i < 6; i++) Px(img, 24 + i, 24 + i, new Color(0.55f, 0.35f, 0.18f), edge);       // cán
        return ImageTexture.CreateFromImage(img);
    }

    private static ImageTexture MakeTalk()
    {
        var img = Image.CreateEmpty(32, 32, false, Image.Format.Rgba8);
        var fill = new Color(0.98f, 0.98f, 0.92f); var edge = new Color(0.15f, 0.15f, 0.15f);
        for (int y = 4; y < 20; y++) for (int x = 4; x < 28; x++) Px(img, x, y, fill, edge, x == 4 || x == 27 || y == 4 || y == 19);
        for (int i = 0; i < 6; i++) for (int x = 8; x < 14 - i; x++) Px(img, x, 20 + i, fill, edge, x == 8 || x == 13 - i);
        for (int x = 9; x < 24; x += 5) { Px(img, x, 12, edge, edge); Px(img, x + 1, 12, edge, edge); }
        return ImageTexture.CreateFromImage(img);
    }

    private static void Px(Image img, int x, int y, Color c, Color outline, bool border = false)
    {
        if (x < 0 || y < 0 || x >= img.GetWidth() || y >= img.GetHeight()) return;
        img.SetPixel(x, y, border ? outline : c);
    }
}
