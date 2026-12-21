using System;
using Godot;
using VLKT.Core;

namespace VLKT.UI;

/// <summary>
/// Màn "trọng thương": toàn màn hình chuyển xám, hiện tên kẻ hạ gục, đếm ngược tự về thành và hai lựa chọn hồi sinh.
/// Trạng thái do host quyết định (CoopDeathRespawn.cs); màn này chỉ hiển thị và gửi hành động respawn_town / respawn_here.
/// </summary>
public partial class DeathOverlay : Control
{
    /// <summary>Sau bao nhiêu giây kể từ lúc chết thì nút "Về thành" mới bấm được (tránh bấm nhầm khi đang chiến đấu).</summary>
    public const double TownButtonDelay = 3.0;

    public Func<int> ReviveItemCount { get; set; } = () => 0;
    public Action<string> DoAction { get; set; } = _ => { };

    private readonly Label _killer = ScreenKit.Text("", VlktTheme.FontHeader, UiColors.Text, true, HorizontalAlignment.Center);
    private readonly Label _count = ScreenKit.Text("", VlktTheme.FontBody, UiColors.Accent, true, HorizontalAlignment.Center);
    private Button _town = null!, _here = null!, _daiBi = null!;
    private int _offerPct;
    private double _remaining;
    private double _elapsed;

    public bool IsShowing => Visible;

    public override void _Ready()
    {
        Name = "DeathOverlay";
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        Visible = false;
        ZIndex = 80;

        var shader = new Shader
        {
            Code = "shader_type canvas_item;\nuniform sampler2D tex : hint_screen_texture, filter_linear_mipmap;\n" +
                   "void fragment(){ vec3 c = texture(tex, SCREEN_UV).rgb; float g = dot(c, vec3(0.299, 0.587, 0.114));\n" +
                   "COLOR = vec4(mix(c, vec3(g) * 0.55, 0.85), 1.0); }"
        };
        AddChild(new ColorRect { Color = Colors.White, Material = new ShaderMaterial { Shader = shader }, MouseFilter = MouseFilterEnum.Ignore }
            .WithFullRect());

        var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(center);
        var panel = new PanelContainer { ThemeTypeVariation = "HudPanel", CustomMinimumSize = new Vector2(520, 0) };
        panel.AddThemeStyleboxOverride("panel", VlktTheme.Flat(new Color(0.04f, 0.05f, 0.06f, 0.88f), new Color(0.75f, 0.2f, 0.18f, 0.9f), 8, 2, 28, 22));
        center.AddChild(panel);
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", 12);
        panel.AddChild(v);
        v.AddChild(ScreenKit.Text("Bạn đã trọng thương", 34, new Color(1f, 0.42f, 0.38f), true, HorizontalAlignment.Center));
        v.AddChild(_killer);
        v.AddChild(_count);
        _town = ScreenKit.Big("Về thành", () => DoAction("respawn_town"), 420, true);
        _here = ScreenKit.Big("Hồi sinh tại chỗ", () => DoAction("respawn_here"), 420);
        _daiBi = ScreenKit.Big("Đại Bi Chú phục sinh", () => DoAction("respawn_daibi"), 420);
        _daiBi.Visible = false;
        v.AddChild(_daiBi);
        v.AddChild(_town);
        v.AddChild(_here);
        v.AddChild(ScreenKit.Dim("Hồi sinh tại chỗ cần 1 Hồi Sinh Đan (mua ở Chủ Tiệm Dược Phẩm).", VlktTheme.FontSmall));
    }

    /// <summary>Nhận trạng thái mới từ host: đã chết hay đã hồi sinh.</summary>
    public void SetState(bool dead, double countdown, string killer, int reviveOfferPct = 0)
    {
        Visible = dead;
        if (!dead) return;
        _offerPct = reviveOfferPct;
        _remaining = countdown;
        _elapsed = 0;
        _killer.Text = $"Bị {killer} hạ gục";
        UpdateTexts();
    }

    public override void _Process(double delta)
    {
        if (!Visible) return;
        _remaining = Math.Max(0, _remaining - delta);
        _elapsed += delta;
        UpdateTexts();
    }

    private void UpdateTexts()
    {
        _count.Text = $"Tự động về thành sau {Math.Ceiling(_remaining):0} giây";
        bool townReady = _elapsed >= TownButtonDelay;
        _town.Disabled = !townReady;
        _town.Text = townReady ? "Về thành" : $"Về thành ({Math.Ceiling(TownButtonDelay - _elapsed):0})";
        _daiBi.Visible = _offerPct > 0;
        _daiBi.Text = $"Đại Bi Chú phục sinh ({_offerPct}% sinh lực, nội lực)";
        int items = ReviveItemCount();
        _here.Disabled = items <= 0;
        _here.Text = items > 0 ? $"Hồi sinh tại chỗ (Hồi Sinh Đan x{items})" : "Hồi sinh tại chỗ (không có Hồi Sinh Đan)";
    }
}

internal static class ControlLayoutExtensions
{
    public static T WithFullRect<T>(this T c) where T : Control { c.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); return c; }
}
