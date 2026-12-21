using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Godot;
using VLKT.Core;
using VLKT.Presentation;

namespace VLKT.UI;

/// <summary>Khung xem model 3D môn phái xoay chậm (SubViewport riêng). Không có model thì hiện ảnh chân dung.</summary>
public partial class SectModelPreview : Control
{
    private readonly Dictionary<string, string> _paths = new();
    private readonly Dictionary<string, Node3D?> _cache = new();
    private readonly string _rawDir;
    private SubViewport _vp = null!;
    private Node3D _pivot = null!;
    private TextureRect _fallback = null!;
    private Node3D? _current;

    public SectModelPreview(string rawDir)
    {
        _rawDir = rawDir;
        string f = Path.Combine(rawDir, "sect-models.json");
        if (File.Exists(f))
        {
            var d = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(f));
            if (d != null) foreach (var kv in d) _paths[kv.Key] = kv.Value;
        }
    }

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(380, 440);
        var frame = new Panel { MouseFilter = MouseFilterEnum.Ignore };
        frame.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        frame.AddThemeStyleboxOverride("panel", VlktTheme.Flat(new Color(0.03f, 0.07f, 0.08f, 0.9f), UiColors.JadeDark, 4, 2, 0, 0));
        AddChild(frame);

        _fallback = new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = MouseFilterEnum.Ignore };
        _fallback.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_fallback);

        var svc = new SubViewportContainer { Stretch = true, MouseFilter = MouseFilterEnum.Ignore };
        svc.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _vp = new SubViewport { OwnWorld3D = true, TransparentBg = true, Msaa3D = Viewport.Msaa.Msaa4X, RenderTargetUpdateMode = SubViewport.UpdateMode.Always, Size = new Vector2I(380, 440) };
        svc.AddChild(_vp);
        AddChild(svc);

        var cam = new Camera3D { Position = new Vector3(0, 1.0f, 3.4f), Fov = 38 };
        _vp.AddChild(cam);
        cam.LookAt(new Vector3(0, 0.95f, 0));
        _vp.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-35, 30, 0), LightEnergy = 1.3f });
        var env = new WorldEnvironment { Environment = new Godot.Environment { AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(0.8f, 0.9f, 0.9f), AmbientLightEnergy = 0.7f } };
        _vp.AddChild(env);
        _pivot = new Node3D();
        _vp.AddChild(_pivot);
    }

    /// <summary>sectId là "sect" hoặc "sect:branch" — model theo nhánh (HeroModels), chân dung theo môn phái.</summary>
    public void ShowSect(string sectId)
    {
        string baseSect = sectId.Split(':', 2)[0];
        _fallback.Texture = SectArt.Portrait(baseSect);
        if (_current != null) { _pivot.RemoveChild(_current); _current = null; }
        _fallback.Visible = true;
        string? rel = HeroModels.For(sectId) ?? _paths.GetValueOrDefault(sectId) ?? _paths.GetValueOrDefault(baseSect);
        if (rel == null) return;
        if (!_cache.TryGetValue(sectId, out var node))
        {
            node = LoadFitted(Path.Combine(_rawDir, "models", rel));
            _cache[sectId] = node;
        }
        if (node == null) return;
        _current = node;
        _pivot.AddChild(node);
        _pivot.Rotation = Vector3.Zero;
        _fallback.Visible = false;
    }

    private static Node3D? LoadFitted(string glb)
    {
        var model = VfxSidecarLoader.LoadModelWithVfx(glb);
        if (model == null) return null;
        var holder = new Node3D();
        holder.AddChild(model);
        // Đo hộp bao để model nào cũng vừa khung và đứng dưới chân
        Aabb box = default; bool any = false;
        foreach (var n in model.FindChildren("*", "MeshInstance3D", true, false))
        {
            if (n is not MeshInstance3D mi || mi.Mesh == null) continue;
            var b = mi.Transform * mi.Mesh.GetAabb();
            box = any ? box.Merge(b) : b; any = true;
        }
        if (any && box.GetLongestAxisSize() > 0.001f)
        {
            float s = 1.9f / Mathf.Clamp(box.Size.Y, 0.001f, 1000f);
            model.Scale = Vector3.One * s;
            model.Position = new Vector3(-(box.Position.X + box.Size.X / 2) * s, -box.Position.Y * s, -(box.Position.Z + box.Size.Z / 2) * s);
        }
        return holder;
    }

    public override void _Process(double delta)
    {
        if (_current != null) _pivot.RotateY((float)delta * 0.6f);
    }
}
