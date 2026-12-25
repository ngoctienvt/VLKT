using System;
using System.Collections.Generic;
using System.IO;
using Godot;
using VLKT.Presentation.Vfx.Mdx;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>
/// Một vật thể lấy nguyên lưới và chất liệu từ model gốc của map (data/raw/vfx), để bản làm lại giữ đúng dáng quen thuộc.
/// Pivot: điểm của lưới gốc đưa về gốc toạ độ; Size: chiều dài gốc ứng với 1 m; PoseAt: lấy dáng ở mili giây này của hoạt hoạ (âm = dáng nghỉ);
/// MinZ: bỏ các bản sao nằm sau mặt phẳng này. Fit: tự đưa tâm về gốc và chiều dài theo X về Size (model có xương gốc chạy đi xa). Layer: lớp chất liệu lấy ảnh da.
/// </summary>
public sealed record Relic(string Model, int[] Surfaces, Vector3 Pivot, float Size, float PoseAt = -1, float MinZ = -99, bool Fit = false, int Layer = 0)
{
    /// <summary>Thương tua đỏ, dựng đứng, chuôi ở gốc, dài 1 m.</summary>
    public static readonly Relic Spear = new("EFF_spear", new[] { 0 }, new(0, -11.6f, 0), 10.95f);
    /// <summary>Khảm đao nằm trong mặt XZ, tâm ở gốc, dài 1 m.</summary>
    public static readonly Relic Cleaver = new("EFF_kangdao", new[] { 0 }, new(-0.05f, 0, 0), 1.41f);
    /// <summary>Đồ long đao: chuôi ở gốc, mũi ở +X, lưỡi quay xuống, dài 1 m.</summary>
    public static readonly Relic DragonSaber = new("EFF_daotram", new[] { 2 }, new(-0.2f, 0.2f, 0), 7.84f, MinZ: -0.4f);
    /// <summary>Đầu sói há miệng về +X, dài 1 m.</summary>
    public static readonly Relic WolfHead = new("DGT_bonlangthuong", new[] { 0 }, Vector3.Zero, 1f, 900, Fit: true);
    /// <summary>Rồng duỗi mình bay về +X, dài 1 m.</summary>
    public static readonly Relic Dragon = new("EFF_hoalong2", new[] { 0, 1 }, Vector3.Zero, 1f, 1200, Fit: true);
    /// <summary>Cùng con rồng, dáng duỗi liền thân để <see cref="DragonBody"/> uốn lại.</summary>
    public static readonly Relic LongDragon = new("EFF_hoalong2", new[] { 0, 1 }, Vector3.Zero, 1f, 130, Fit: true);
    /// <summary>Kiếm Lạc Sương, mũi ở gốc, chuôi ở y = 1 như <see cref="ElementMeshes.Sword"/>.</summary>
    public static readonly Relic FrostRevenant = new("VDK_lacsuongkiem2", new[] { 3 }, new(0, 30.24f, 0), 2.97f);
    /// <summary>Phi tiêu răng cưa, nằm phẳng, bán kính 1 m.</summary>
    public static readonly Relic Shuriken = new("DMAK_haptinhshuken2", new[] { 1 }, new(0, 0.78f, 0), 1.3f);
    /// <summary>Tảng dung nham tròn, tâm ở gốc, bán kính 1 m.</summary>
    public static readonly Relic LavaBoulder = new("EFF_firestone3", new[] { 0 }, new(0, 1.18f, 0), 1.29f);
    /// <summary>Cụm đá rêu quanh cổng, cỡ thật.</summary>
    public static readonly Relic FelRocks = new("EFF_HelGate", new[] { 1 }, new(0.2f, 0, -0.3f), 1f, Layer: 1);
    /// <summary>Bàn tay Phật dựng đứng, lòng tay về +X, cao 1 m, cổ tay ở gốc.</summary>
    public static readonly Relic BuddhaPalm = new("TLVT_tranphaichuong", new[] { 0 }, new(0, 0.15f, 0.04f), 1.19f);
    /// <summary>Thân mõ, đáy ở gốc, cao chừng 1 m.</summary>
    public static readonly Relic WoodFish = new("EFF_niemkinh", new[] { 1 }, new(0.36f, 0.12f, -0.03f), 0.9f);
    /// <summary>Dùi mõ, đầu cầm ở gốc, đầu gõ ở +X, cùng tỉ lệ với <see cref="WoodFish"/>.</summary>
    public static readonly Relic WoodFishMallet = new("EFF_niemkinh", new[] { 0 }, new(-1.1f, 1.08f, 0.35f), 0.9f);
}

/// <summary>Đọc lưới từ glb gốc một lần, đưa về hệ chuẩn của <see cref="Relic"/>, rồi dùng chung cho mọi hiệu ứng.</summary>
public static class RelicMeshes
{
    private static readonly Dictionary<Relic, (ArrayMesh Mesh, Texture2D? Skin)> Cache = new();

    /// <summary>Lô vật thể gốc. INSTANCE_CUSTOM: r = seed, g = độ phát sáng, b = phần đã hiện (0..1, mép tan cháy sáng).</summary>
    public static SolidBatch Batch(Node3D root, int capacity, Relic relic, Color glow, float lift = 1, float molten = 0, float metal = 0.35f, bool ghost = false, bool shadows = false, Color? wash = null, bool fade = false)
    {
        var (mesh, skin) = Get(relic);
        var mat = new ShaderMaterial { Shader = NativeVfxShaders.Get(ghost ? Ghost : fade ? SolidFade : Solid), RenderPriority = ghost ? 1 : 0 };
        if (skin != null) mat.SetShaderParameter("skin", skin);
        mat.SetShaderParameter("glow", glow);
        mat.SetShaderParameter("lift", lift);
        if (!ghost) { mat.SetShaderParameter("molten", molten); mat.SetShaderParameter("metal", metal); mat.SetShaderParameter("wash", wash ?? new Color(1, 1, 1, 0)); }
        var batch = new SolidBatch(capacity, mesh, mat, "Relic" + relic.Model, shadows && NativeVfxJuice.Budget.Detail >= 1);
        root.AddChild(batch.Node);
        return batch;
    }

    internal static ArrayMesh MeshOf(Relic relic) => Get(relic).Mesh;

    private static (ArrayMesh Mesh, Texture2D? Skin) Get(Relic relic)
    {
        if (Cache.TryGetValue(relic, out var hit) && GodotObject.IsInstanceValid(hit.Mesh)) return hit;
        var made = Load(relic);
        Cache[relic] = made;
        return made;
    }

    private static (ArrayMesh Mesh, Texture2D? Skin) Load(Relic relic)
    {
        string file = Path.Combine(MdxMaterials.TextureDir, "..", relic.Model + ".glb");
        var doc = new GltfDocument(); var state = new GltfState();
        if (!File.Exists(file) || doc.AppendFromFile(file, state) != Error.Ok || doc.GenerateScene(state) is not Node3D scene)
        {
            GD.PushWarning($"[VFX] thiếu lưới gốc {relic.Model}");
            return (new ArrayMesh(), null);
        }
        var side = MdxSidecar.Load(Path.ChangeExtension(file, ".vfx.json"));
        if (relic.PoseAt >= 0) Pose(scene, relic.PoseAt / 1000f);
        if (relic.Fit) relic = Fitted(scene, relic);
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        int order = 0; string? texture = null;
        foreach (var node in Walk(scene))
        {
            if (node is not MeshInstance3D { Mesh: { } mesh } mi) continue;
            for (int s = 0; s < mesh.GetSurfaceCount(); s++, order++)
            {
                if (Array.IndexOf(relic.Surfaces, order) < 0) continue;
                Append(st, mi, mesh.SurfaceGetArrays(s), relic);
                if (side == null || order >= side.Geosets.Count) continue;
                var layers = side.Materials[side.Geosets[order].MaterialId].Layers;
                if (layers.Count > 0) texture ??= layers[Math.Min(relic.Layer, layers.Count - 1)].Texture;
            }
        }
        scene.Free();
        return (st.Commit(), MdxMaterials.Texture(texture));
    }

    private static IEnumerable<Node> Walk(Node n)
    {
        yield return n;
        foreach (var c in n.GetChildren()) foreach (var d in Walk(c)) yield return d;
    }

    private static T? Find<T>(Node root) where T : Node
    {
        foreach (var n in Walk(root)) if (n is T hit) return hit;
        return null;
    }

    /// <summary>Đặt xương theo hoạt hoạ mà không cần đưa model vào cảnh.</summary>
    private static void Pose(Node scene, float at)
    {
        if (Find<AnimationPlayer>(scene) is not { } player || Find<Skeleton3D>(scene) is not { } bones || player.GetAnimationList().Length == 0) return;
        var clip = player.GetAnimation(player.GetAnimationList()[0]);
        for (int k = 0; k < clip.GetTrackCount(); k++)
        {
            var path = clip.TrackGetPath(k);
            int bone = path.GetSubNameCount() > 0 ? bones.FindBone(path.GetSubName(0)) : -1;
            if (bone < 0) continue;
            switch (clip.TrackGetType(k))
            {
                case Animation.TrackType.Position3D: bones.SetBonePosePosition(bone, clip.PositionTrackInterpolate(k, at)); break;
                case Animation.TrackType.Rotation3D: bones.SetBonePoseRotation(bone, clip.RotationTrackInterpolate(k, at)); break;
                case Animation.TrackType.Scale3D: bones.SetBonePoseScale(bone, clip.ScaleTrackInterpolate(k, at)); break;
            }
        }
    }

    private static Relic Fitted(Node scene, Relic relic)
    {
        int order = 0;
        Aabb? box = null;
        foreach (var node in Walk(scene))
        {
            if (node is not MeshInstance3D { Mesh: { } mesh } mi) continue;
            for (int s = 0; s < mesh.GetSurfaceCount(); s++, order++)
            {
                if (Array.IndexOf(relic.Surfaces, order) < 0) continue;
                var data = mesh.SurfaceGetArrays(s);
                var v = data[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                if (relic.PoseAt >= 0) Skin(mi, data, v, Array.Empty<Vector3>());
                foreach (var p in v) box = box?.Expand(p) ?? new Aabb(p, Vector3.Zero);
            }
        }
        return box is { } b ? relic with { Pivot = b.GetCenter(), Size = Math.Max(0.01f, b.Size.X) / relic.Size } : relic;
    }

    private static void Append(SurfaceTool st, MeshInstance3D mi, Godot.Collections.Array data, Relic relic)
    {
        var v = data[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var n = data[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var uv = data[(int)Mesh.ArrayType.TexUV].AsVector2Array();
        var idx = data[(int)Mesh.ArrayType.Index].AsInt32Array();
        if (relic.PoseAt >= 0) Skin(mi, data, v, n);
        void Corner(int i)
        {
            if (i < n.Length) st.SetNormal(n[i]);
            if (i < uv.Length) st.SetUV(uv[i]);
            st.AddVertex((v[i] - relic.Pivot) / relic.Size);
        }
        for (int i = 0; i + 2 < idx.Length; i += 3)
        {
            if (v[idx[i]].Z < relic.MinZ || v[idx[i + 1]].Z < relic.MinZ || v[idx[i + 2]].Z < relic.MinZ) continue;
            Corner(idx[i]); Corner(idx[i + 1]); Corner(idx[i + 2]);
        }
    }

    private static void Skin(MeshInstance3D mi, Godot.Collections.Array data, Vector3[] v, Vector3[] n)
    {
        if (mi.Skin is not { } skin || mi.GetParent() is not Skeleton3D bones) return;
        var joints = data[(int)Mesh.ArrayType.Bones].AsInt32Array();
        var weights = data[(int)Mesh.ArrayType.Weights].AsFloat32Array();
        if (v.Length == 0 || joints.Length < v.Length) return;
        var pose = new Transform3D[skin.GetBindCount()];
        for (int b = 0; b < pose.Length; b++)
        {
            int bone = skin.GetBindBone(b);
            if (bone < 0) bone = bones.FindBone(skin.GetBindName(b));
            pose[b] = bone < 0 ? Transform3D.Identity : bones.GetBoneGlobalPose(bone) * skin.GetBindPose(b);
        }
        int per = joints.Length / v.Length;
        for (int i = 0; i < v.Length; i++)
        {
            Vector3 p = Vector3.Zero, m = Vector3.Zero;
            for (int k = 0; k < per; k++)
            {
                float w = weights[i * per + k];
                if (w <= 0) continue;
                var x = pose[joints[i * per + k]];
                p += x * v[i] * w;
                if (i < n.Length) m += x.Basis * n[i] * w;
            }
            v[i] = p;
            if (i < n.Length && m.LengthSquared() > 1e-9f) n[i] = m.Normalized();
        }
    }

    /// <summary>Như Solid nhưng hiện và tắt bằng độ trong, vật luôn nguyên khối, không tan thành mảnh.</summary>
    private static readonly string SolidFade = Solid.Replace("render_mode ", "render_mode depth_prepass_alpha, ").Replace("left < 0.0 || ", "").Replace("float burn = (1.0 - smoothstep(0.0, 0.14, left)) * step(inst.b, 0.98);", "float burn = 0.0; ALPHA = clamp(inst.b, 0.0, 1.0);");

    private const string Solid = @"
shader_type spatial;
render_mode cull_disabled, diffuse_burley, specular_schlick_ggx;
uniform sampler2D skin : source_color, filter_linear_mipmap, repeat_enable;
uniform vec3 glow : source_color;
uniform float lift = 1.0;
uniform float molten = 0.0;
uniform float metal = 0.35;
uniform vec4 wash : source_color = vec4(1.0, 1.0, 1.0, 0.0);
varying vec4 inst;
varying vec3 obj;
" + ElementShaders.Noise + @"
void vertex(){ inst = INSTANCE_CUSTOM; obj = VERTEX; }
void fragment(){
  vec4 c = texture(skin, UV);
  c.rgb = mix(c.rgb, wash.rgb * (0.25 + 1.5 * dot(c.rgb, vec3(0.3, 0.5, 0.2))), wash.a);
  float n = noise(obj.xy * 9.0 + obj.z * 5.0 + inst.r * 31.0);
  float left = inst.b * 1.15 - n;
  if (left < 0.0 || (molten < 0.01 && c.a < 0.35)) discard;
  if (dot(NORMAL, VIEW) < 0.0) NORMAL = -NORMAL;
  float edge = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 2.5);
  float burn = (1.0 - smoothstep(0.0, 0.14, left)) * step(inst.b, 0.98);
  ALBEDO = c.rgb * lift; METALLIC = metal; ROUGHNESS = mix(0.88, 0.38, smoothstep(0.0, 0.35, metal));
  EMISSION = glow * (inst.g * (0.10 + 0.9 * edge) + burn * 2.2) + c.rgb * c.a * molten;
}";

    /// <summary>Hồn khí: giữ nét chất liệu gốc nhưng trong mờ, rực ở viền.</summary>
    private const string Ghost = @"
shader_type spatial;
render_mode blend_mix, unshaded, cull_disabled, depth_draw_always, shadows_disabled, fog_disabled;
uniform sampler2D skin : source_color, filter_linear_mipmap, repeat_enable;
uniform vec3 glow : source_color;
uniform float lift = 1.0;
uniform float clock = 0.0;
varying vec4 inst;
varying vec3 obj;
" + ElementShaders.Noise + @"
void vertex(){ inst = INSTANCE_CUSTOM; obj = VERTEX; }
void fragment(){
  vec4 c = texture(skin, UV);
  float lum = dot(c.rgb, vec3(0.35, 0.45, 0.2)) * lift;
  float edge = pow(1.0 - abs(dot(normalize(NORMAL), normalize(VIEW))), 1.6);
  float flow = fbm(vec2(obj.x * 4.0 + clock * 2.5, obj.y * 5.0 + obj.z * 3.0) + inst.r * 17.0);
  float a = (0.50 + 0.45 * edge + 0.35 * lum) * smoothstep(1.0 - inst.b, 1.25 - inst.b, flow + 0.55) * inst.g;
  if (a <= 0.01) discard;
  ALBEDO = mix(glow * 0.35, mix(glow, vec3(1.0), 0.65) * 1.25, clamp(lum * 0.9 + edge * 0.8 + (flow - 0.5) * 0.4, 0.0, 1.0));
  ALPHA = clamp(a, 0.0, 0.96);
}";
}
