using System;
using System.Collections.Generic;
using Godot;

namespace VLKT.Presentation.Vfx.Mdx;

/// <summary>Ribbon emitter của MDX: mỗi lần phát sinh một cặp điểm trên/dưới theo vị trí nút; các cặp liền nhau nối thành dải, sống hết lifespan.</summary>
public sealed class MdxRibbonEmitter
{
    private sealed class Node { public Vector3 Above, Below; public float Health; public Color Color; public int Slot; }

    private readonly MdxRibbonDef _d;
    private readonly MdxSidecar _sc;
    private readonly Func<Transform3D> _xform;
    private readonly MeshInstance3D _mi;
    private readonly ImmediateMesh _mesh = new();
    private readonly List<Node> _chain = new();
    private float _carry;

    public int Alive => _chain.Count;
    public float Lifespan => _d.Lifespan;

    public MdxRibbonEmitter(MdxRibbonDef d, MdxSidecar sc, Node3D owner, Func<Transform3D> nodeTransform)
    {
        _d = d; _sc = sc; _xform = nodeTransform;
        // Dải (ribbon) lấy filterMode từ lớp vật liệu (materialId) nên theo bảng mã của Layer (3 = Additive, 4 = AddAlpha),
        // không phải bảng mã ParticleEmitter2 (2/3 = Modulate) — đọc nhầm bảng làm dải cộng sáng thành mảng đen.
        var mat = MdxMaterials.Make(d.Texture, MdxMaterials.BlendOfLayer(d.FilterMode), atlas: false);
        _mi = new MeshInstance3D { Mesh = _mesh, MaterialOverride = mat, TopLevel = true, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new Vector3(-500, -500, -500), new Vector3(1000, 1000, 1000)) };
        owner.AddChild(_mi);
    }

    private float Scalar(MdxTrack? tr, float s, float e, float t, float def) => tr != null && tr.TrySample(t, s, e, _sc.GlobalSequences, out var v) ? v[0] : def;

    public void Update(float dt, float tMs, float seqStart, float seqEnd, bool emitting)
    {
        float vis = Scalar(_d.Tracks.Visibility, seqStart, seqEnd, tMs, 1f);
        float alpha = Scalar(_d.Tracks.Alpha, seqStart, seqEnd, tMs, _d.Alpha);
        var color = _d.Color;
        if (_d.Tracks.Color != null && _d.Tracks.Color.TrySample(tMs, seqStart, seqEnd, _sc.GlobalSequences, out var cv) && cv.Length >= 3) color = cv;
        int slot = (int)Scalar(_d.Tracks.TextureSlot, seqStart, seqEnd, tMs, _d.TextureSlot);
        if (emitting && vis > 0.5f)
        {
            _carry += _d.EmissionRate * dt;
            if (_carry >= 1f)
            {
                _carry = 0f;
                float above = Scalar(_d.Tracks.HeightAbove, seqStart, seqEnd, tMs, _d.HeightAbove);
                float below = Scalar(_d.Tracks.HeightBelow, seqStart, seqEnd, tMs, _d.HeightBelow);
                var xf = _xform();
                // Trục y cục bộ của WC3 là -z của Godot.
                _chain.Add(new Node { Above = xf * new Vector3(0, 0, -above), Below = xf * new Vector3(0, 0, below), Health = _d.Lifespan });
            }
        }
        for (int i = _chain.Count - 1; i >= 0; i--)
        {
            var n = _chain[i];
            n.Health -= dt;
            if (n.Health <= 0) { _chain.RemoveAt(i); continue; }
            float g = _d.Gravity * dt * dt;
            n.Above.Y -= g; n.Below.Y -= g;
            n.Color = new Color(color[0], color[1], color[2], alpha); n.Slot = slot;
        }
        Draw();
    }

    private void Draw()
    {
        _mesh.ClearSurfaces();
        int n = _chain.Count;
        if (n < 2) return;
        int cols = Math.Max(1, _d.Columns), rows = Math.Max(1, _d.Rows);
        float f = 1f / (n - 1);
        _mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles);
        for (int i = 0; i < n - 1; i++)
        {
            var a = _chain[i]; var b = _chain[i + 1];
            float left = (a.Slot % cols + (1f - i * f - f)) / cols, right = left + f / cols;
            float top = (float)Math.Floor((double)a.Slot / cols) / rows, bottom = top + 1f / rows;
            Vert(a.Above, a.Color, right, top); Vert(a.Below, a.Color, right, bottom); Vert(b.Below, b.Color, left, bottom);
            Vert(a.Above, a.Color, right, top); Vert(b.Below, b.Color, left, bottom); Vert(b.Above, b.Color, left, top);
        }
        _mesh.SurfaceEnd();
    }

    private void Vert(Vector3 p, Color c, float u, float v) { _mesh.SurfaceSetColor(c); _mesh.SurfaceSetUV(new Vector2(u, v)); _mesh.SurfaceAddVertex(p); }

    public void Free() { if (GodotObject.IsInstanceValid(_mi)) _mi.QueueFree(); }
}
