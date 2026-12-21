using System;
using Godot;
using VLKT.Core;
using VLKT.Presentation.Vfx.Mdx;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>
/// Danh mục hiệu ứng dựng sẵn cho kiểu thay thế <c>"kind": "preset"</c> trong vfx-custom/overrides.json.
/// Tên preset là chung (không gắn với kỹ năng nào); overrides.json quyết định model gốc nào dùng preset nào.
/// </summary>
public static class NativeVfxPresets
{
    public static readonly string[] Names =
    {
        "lightning_strike", "lightning_strike_heavy", "thunder_nova", "lightning_burst",
        "charge_orb", "lightning_orb_missile", "storm_aura", "wind_aura",
    };

    public static NativePreset? Create(string name) => name switch
    {
        // Một tia trời, ấn ngắm, sóng 1.8 (vừa vùng nổ Thiên Lôi Phù r 1.875).
        "lightning_strike" => new LightningImpactPreset(new(1, 1f, 0, 0, 1.8f, false, 0, 0, 0, 1, 1.1f, 0.12f, 6f, 1.1f, 44, 0)),
        // Ba tia trời chạm lệch nhịp 0.06 s, ấn lục giác vàng đất, sóng + vòng nghiêng 3.1.
        "lightning_strike_heavy" => new LightningImpactPreset(new(3, 1.5f, 1.5f, 0.06f, 3.1f, false, 0, 0, 0, 0, 3.1f, 0.3f, 9f, 1.8f, 80, 60)),
        // Tia trời xuống tâm, nổ nova: sáu tia bò mặt đất, ấn tổ ong, hạt phụt thẳng lên.
        "thunder_nova" => new LightningImpactPreset(new(1, 1.3f, 0, 0, 3f, true, 6, 2.6f, 0.15f, 2, 2.8f, 0.25f, 9f, 1.6f, 60, 182)),
        // Cầu điện nổ ngang hông (Arc Urchin): tám tia cắm xuống đất quanh điểm nổ.
        "lightning_burst" => new LightningImpactPreset(new(0, 0.8f, 0, 0, 1.5f, false, 8, 1.8f, 0.7f, -1, 0, 0.1f, 6f, 1f, 30, 40)),
        "charge_orb" => new ChargeOrbPreset(),
        "lightning_orb_missile" => new LightningOrbMissilePreset(),
        "storm_aura" => new StormAuraPreset(),
        "wind_aura" => new WindAuraPreset(),
        _ => null,
    };

    /// <summary>
    /// Bọc preset thành MdxEffect để mọi chỗ gọi dùng như model gốc: hold âm = giữ tới khi Destroy() (gồng, đạn, buff),
    /// không thì sống max(hold, thời gian tự nhiên của preset).
    /// </summary>
    public static MdxEffect? Effect(VfxOverrideEntry e, float holdSeconds)
    {
        var preset = Create(e.Preset);
        if (preset == null) { GD.PushWarning($"[VFX] không có preset '{e.Preset}'"); return null; }
        var root = new Node3D { Name = "preset_" + e.Preset };
        var inner = new Node3D { Scale = Vector3.One * (float)Math.Max(0.01, e.Scale), Position = new Vector3(0, (float)e.OffsetY, 0) };
        root.AddChild(inner);
        inner.AddChild(preset.Root);
        return MdxEffect.Custom(root, holdSeconds, e.Life > 0 ? (float)e.Life : preset.Life, preset.Tick);
    }
}
