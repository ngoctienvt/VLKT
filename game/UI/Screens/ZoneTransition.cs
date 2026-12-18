using System;
using Godot;

namespace VLKT.UI;

/// <summary>Chuyển khu vực: mờ về đen, nạp, rồi hiện lại kèm biển tên khu vực trong 2 giây.</summary>
public partial class ZoneTransition : Control
{
    private ColorRect _fade = null!;
    private Label _banner = null!;
    private Tween? _tween;

    public bool Busy { get; private set; }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _fade = new ColorRect { Color = new Color(0, 0, 0, 0), MouseFilter = MouseFilterEnum.Ignore };
        _fade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_fade);
        _banner = ScreenKit.Text("", 44, UiColors.Accent, true, HorizontalAlignment.Center);
        _banner.AddThemeConstantOverride("outline_size", 8);
        _banner.AnchorLeft = 0; _banner.AnchorRight = 1; _banner.AnchorTop = 0.18f;
        _banner.MouseFilter = MouseFilterEnum.Ignore;
        _banner.Modulate = new Color(1, 1, 1, 0);
        AddChild(_banner);
    }

    /// <summary>Mờ dần, chạy <paramref name="load"/> khi màn hình đã đen, rồi hiện lại và báo tên khu vực.</summary>
    public void Go(string zoneName, Action load)
    {
        if (Busy) { load(); return; }
        Busy = true;
        _tween?.Kill();
        _fade.MouseFilter = MouseFilterEnum.Stop;
        _tween = CreateTween();
        _tween.TweenProperty(_fade, "color:a", 1.0f, 0.25);
        _tween.TweenCallback(Callable.From(() =>
        {
            try { load(); } catch (Exception ex) { GD.PushError($"[ZoneTransition] {ex}"); }
            _banner.Text = zoneName;
        }));
        _tween.TweenProperty(_fade, "color:a", 0.0f, 0.35);
        _tween.TweenCallback(Callable.From(() => { _fade.MouseFilter = MouseFilterEnum.Ignore; Busy = false; ShowBanner(zoneName); }));
    }

    /// <summary>Hiện biển tên khu vực (dùng cả khi vừa vào game).</summary>
    public void ShowBanner(string zoneName)
    {
        _banner.Text = zoneName;
        var t = CreateTween();
        t.TweenProperty(_banner, "modulate:a", 1.0f, 0.3);
        t.TweenInterval(1.4);
        t.TweenProperty(_banner, "modulate:a", 0.0f, 0.3);
    }
}
