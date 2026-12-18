using Godot;
using VLKT.Presentation;

namespace VLKT.UI;

/// <summary>
/// Lớp 2D toàn màn hình (nằm dưới mọi khung HUD) vẽ thanh máu trên đầu tất cả actor.
/// Mỗi khung hình: chạy chuyển động từng thanh, chiếu điểm neo 3D ra màn hình rồi vẽ bằng <see cref="HealthBarPainter"/>.
/// </summary>
public partial class OverheadBarLayer : Control
{
    private double _time;

    public override void _Ready()
    {
        Name = "OverheadBars";
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    public override void _Process(double delta)
    {
        _time += delta;
        foreach (var bar in OverheadHpBar.Active) bar.Motion.Tick(delta);
        QueueRedraw();
    }

    public override void _Draw()
    {
        var cam = GetViewport()?.GetCamera3D();
        if (cam == null) return;
        var screen = GetViewportRect().Size;
        foreach (var bar in OverheadHpBar.Active)
        {
            if (!bar.IsVisibleInTree()) continue;
            var world = bar.GlobalPosition;
            if (cam.IsPositionBehind(world)) continue;
            Vector2 p = cam.UnprojectPosition(world);
            var size = bar.PixelSize;
            if (p.X < -size.X || p.Y < -size.Y || p.X > screen.X + size.X || p.Y > screen.Y + size.Y) continue;
            // Treo thanh ngay dưới điểm neo để chừa chỗ cho tên (nameplate 3D nằm phía trên)
            var r = new Rect2(new Vector2(p.X - size.X / 2, p.Y).Round(), size);
            // Bóng đổ mờ dưới thanh để tách khỏi nền cỏ/khói
            DrawRect(r.Grow(2), new Color(0, 0, 0, 0.28f));
            var look = new BarLook(bar.Fill, bar.IsBoss ? 4 : 0, bar.IsBoss ? HealthBarPainter.BossFrame : null);
            HealthBarPainter.Draw(this, r, bar.Motion, look, _time);
        }
    }
}
