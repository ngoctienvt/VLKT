using System;
using System.Collections.Generic;
using Godot;

namespace VLKT.Presentation;

/// <summary>
/// Đo chiều cao model theo đúng hình được vẽ: chỉ mesh đang hiện, bỏ các surface bị ẩn (meta "hidden_surfaces"
/// do <see cref="VfxSidecarLoader"/> gắn), và với mesh có khung xương thì biến đổi đỉnh theo tư thế xương hiện tại.
/// AABB thô của mesh có khung xương là AABB ở bind pose, có thể lệch rất xa kích thước thật (model WC3 hay có xương
/// co/giãn), khiến chuẩn hoá chiều cao làm model nhỏ xíu hoặc to quá.
/// </summary>
public static class ModelBounds
{
    /// <summary>Mỗi surface lấy tối đa chừng này đỉnh để đo (đủ chính xác, không tốn thời gian với model nặng).</summary>
    private const int MaxSampledVerticesPerSurface = 4000;

    /// <summary>
    /// Đo ở khung đầu của clip đứng yên (tư thế người chơi thấy nhiều nhất) thay vì tư thế bind:
    /// model WC3 có tư thế bind khác xa tư thế đứng (vũ khí giơ cao, thú co mình...). Model chưa ở trong cây cảnh
    /// thì tạm gắn vào <paramref name="host"/> để AnimationPlayer áp được tư thế, đo xong gỡ ra.
    /// </summary>
    public static float MeasureInStandPose(Node3D model, Node host, out float minY, out float maxY)
    {
        bool attached = false;
        if (!model.IsInsideTree() && host.IsInsideTree()) { host.AddChild(model); attached = true; }
        try
        {
            var ap = ActorAnimator.FindAnimationPlayer(model);
            string? stand = ap != null && model.IsInsideTree() ? ActorAnimator.StandClip(ap) : null;
            if (stand != null)
            {
                ap!.Play(stand);
                ap.Seek(0, update: true);
            }
            return Measure(model, out minY, out maxY);
        }
        finally
        {
            if (attached) host.RemoveChild(model);
        }
    }

    /// <summary>Chiều cao (mét, trong hệ toạ độ của <paramref name="model"/>) ở tư thế xương hiện tại; 0 nếu không đo được.</summary>
    public static float Measure(Node3D model, out float minY, out float maxY)
    {
        // Lớp sáng cộng/nhân (filterMode Additive/AddAlpha/Modulate: vệt kiếm, hào quang...) không phải thân người: map gốc
        // không dựa vào chúng để định cỡ. Dương Môn Cung Kỵ có vệt sáng cao 8m làm thân bị thu còn 1/3; chỉ đo cả lớp sáng
        // khi model không có gì khác.
        float h = Measure(model, skipGlow: true, out minY, out maxY);
        return h > 0f ? h : Measure(model, skipGlow: false, out minY, out maxY);
    }

    private static float Measure(Node3D model, bool skipGlow, out float minY, out float maxY)
    {
        minY = float.PositiveInfinity;
        maxY = float.NegativeInfinity;
        bool any = false;
        foreach (var n in model.FindChildren("*", "MeshInstance3D", true, false))
        {
            if (n is not MeshInstance3D mi || mi.Mesh == null || !IsShownUnder(mi, model)) continue;
            Transform3D meshToModel = RelativeTransform(mi, model);
            HashSet<int>? hidden = HiddenSurfaces(mi);
            var skinMats = SkinMatrices(mi, model);
            for (int s = 0; s < mi.Mesh.GetSurfaceCount(); s++)
            {
                if (hidden != null && hidden.Contains(s)) continue;
                if (skipGlow && IsGlowSurface(mi, s)) continue;
                var arrays = mi.Mesh.SurfaceGetArrays(s);
                if (arrays.Count <= (int)Mesh.ArrayType.Vertex) continue;
                var verts = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                if (verts == null || verts.Length == 0) continue;
                int[]? bones = null;
                float[]? weights = null;
                int influences = 0;
                if (skinMats != null && arrays.Count > (int)Mesh.ArrayType.Weights
                    && arrays[(int)Mesh.ArrayType.Bones].VariantType != Variant.Type.Nil
                    && arrays[(int)Mesh.ArrayType.Weights].VariantType != Variant.Type.Nil)
                {
                    bones = arrays[(int)Mesh.ArrayType.Bones].AsInt32Array();
                    weights = arrays[(int)Mesh.ArrayType.Weights].AsFloat32Array();
                    influences = bones.Length / verts.Length;
                    if (influences is not (4 or 8) || weights.Length != bones.Length) bones = null;
                }
                int step = Math.Max(1, verts.Length / MaxSampledVerticesPerSurface);
                for (int i = 0; i < verts.Length; i += step)
                {
                    float y = bones != null
                        ? SkinnedY(verts[i], i, bones, weights!, influences, skinMats!)
                        : (meshToModel * verts[i]).Y;
                    if (float.IsNaN(y)) continue;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                    any = true;
                }
            }
        }
        if (!any) { minY = 0f; maxY = 0f; return 0f; }
        float h = maxY - minY;
        return h > 0.05f ? h : 0f;
    }

    private static float SkinnedY(Vector3 v, int index, int[] bones, float[] weights, int influences, Transform3D[] mats)
    {
        float y = 0f, wSum = 0f;
        for (int k = 0; k < influences; k++)
        {
            float w = weights[index * influences + k];
            if (w <= 0f) continue;
            int b = bones[index * influences + k];
            if ((uint)b >= (uint)mats.Length) continue;
            y += w * (mats[b] * v).Y;
            wSum += w;
        }
        return wSum > 0.0001f ? y / wSum : float.NaN;
    }

    /// <summary>Ma trận đưa đỉnh (bind) về hệ model theo tư thế xương hiện tại, theo thứ tự bind của Skin; null nếu không có xương.</summary>
    private static Transform3D[]? SkinMatrices(MeshInstance3D mi, Node3D model)
    {
        if (mi.Skin == null || mi.Skeleton.IsEmpty) return null;
        if (mi.GetNodeOrNull(mi.Skeleton) is not Skeleton3D skel) return null;
        Transform3D skelToModel = RelativeTransform(skel, model);
        int count = mi.Skin.GetBindCount();
        var mats = new Transform3D[count];
        for (int i = 0; i < count; i++)
        {
            int bone = mi.Skin.GetBindBone(i);
            if (bone < 0)
            {
                string name = mi.Skin.GetBindName(i);
                bone = string.IsNullOrEmpty(name) ? -1 : skel.FindBone(name);
            }
            mats[i] = bone >= 0 && bone < skel.GetBoneCount()
                ? skelToModel * skel.GetBoneGlobalPose(bone) * mi.Skin.GetBindPose(i)
                : RelativeTransform(mi, model);
        }
        return mats;
    }

    private static bool IsGlowSurface(MeshInstance3D mi, int surface)
        => mi.GetActiveMaterial(surface) is BaseMaterial3D m
           && m.BlendMode is BaseMaterial3D.BlendModeEnum.Add or BaseMaterial3D.BlendModeEnum.Mul;

    private static HashSet<int>? HiddenSurfaces(MeshInstance3D mi)
    {
        if (!mi.HasMeta("hidden_surfaces")) return null;
        var arr = mi.GetMeta("hidden_surfaces").AsInt32Array();
        return arr is { Length: > 0 } ? new HashSet<int>(arr) : null;
    }

    private static bool IsShownUnder(Node node, Node root)
    {
        for (Node? cur = node; cur != null && cur != root; cur = cur.GetParent())
            if (cur is Node3D n3 && !n3.Visible) return false;
        return true;
    }

    private static Transform3D RelativeTransform(Node node, Node root)
    {
        Transform3D xform = Transform3D.Identity;
        for (Node? cur = node; cur != null && cur != root; cur = cur.GetParent())
            if (cur is Node3D n3) xform = n3.Transform * xform;
        return xform;
    }
}
