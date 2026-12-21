using System;
using Godot;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>
/// Một lưới động chứa thân sét, nhánh, tia phụ và vầng điện của một hiệu ứng (dischargeMesh của Eteru, combat/lightning.js).
/// Mỗi khung: <see cref="Reset"/>, nhiều lần <see cref="Draw"/>, rồi <see cref="Flush"/> (một lần gửi lưới, một lần vẽ).
/// Đường tâm nằm trong toạ độ của nút; shader nở mặt cắt về phía camera.
/// </summary>
public sealed class DischargeMesh
{
    private const int MaxPoints = 3072;
    // Độ dày dao động theo nút để tia không đều như ống (widths của Eteru, đủ cho đường 64 đoạn).
    private static readonly float[] Widths = BuildWidths();

    private readonly MeshInstance3D _node;
    private readonly ArrayMesh _mesh = new();
    private readonly Vector3[] _pos = new Vector3[MaxPoints * 2];
    private readonly Vector3[] _flow = new Vector3[MaxPoints * 2];
    private readonly Vector2[] _profile = new Vector2[MaxPoints * 2];
    private readonly Vector2[] _energy = new Vector2[MaxPoints * 2];
    private readonly int[] _index = new int[MaxPoints * 6];
    private int _vertices, _indices;

    public MeshInstance3D Node => _node;

    public DischargeMesh(NativePalette palette, float intensity = 2.2f)
    {
        var mat = NativeVfxShaders.Material(NativeVfxShaders.Discharge, palette);
        mat.SetShaderParameter("intensity", intensity);
        _node = new MeshInstance3D
        {
            Name = "Discharge", Mesh = _mesh, MaterialOverride = mat,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 4f,
        };
    }

    private static float[] BuildWidths()
    {
        var w = new float[65];
        for (int i = 0; i < w.Length; i++) w[i] = 0.9f + 0.12f * MathF.Sin(i * 8.46f);
        return w;
    }

    public void Reset() { _vertices = 0; _indices = 0; }

    /// <summary>
    /// Thêm một đường. reveal 0..1 cắt dần từ gốc (đầu mút nội suy), width bán kính mặt cắt, power độ sáng,
    /// tail thu nhỏ về cuối đường, returnAt vị trí (0..1) của đợt sáng ngược (return stroke) — âm là không có.
    /// </summary>
    public void Draw(Vector3[] path, float reveal, float width, float power, float tail = 0, float returnAt = -1)
    {
        int n = path.Length - 1;
        float limit = n * Math.Clamp(reveal, 0f, 1f);
        int end = (int)MathF.Ceiling(limit);
        if (end == 0 || power < 0.006f || _vertices + 2 * (end + 1) > MaxPoints * 2) return;
        var tip = path[end - 1].Lerp(path[end], limit - end + 1);
        for (int i = 0; i <= end; i++)
        {
            var centre = i == end ? tip : path[i];
            var tangent = (i >= end - 1 ? tip : path[i + 1]) - path[Math.Max(0, i - 1)];
            float u = Math.Min(i, limit) / n;
            float surge = MathF.Exp(-MathF.Abs(u - returnAt) * 11f);
            float radius = width * (1 - tail * u) * (Widths[Math.Min(i, 64)] + 0.41f * surge);
            float gain = power * (1 - tail * u * u) * (0.93f + 0.56f * surge);
            for (int side = 0; side < 2; side++)
            {
                int v = _vertices + side;
                _pos[v] = centre;
                _flow[v] = tangent;
                _profile[v] = new Vector2(side == 0 ? -1 : 1, radius);
                _energy[v] = new Vector2(gain, surge);
            }
            _vertices += 2;
            if (i == 0) continue;
            int k = _vertices - 4;
            _index[_indices] = k; _index[_indices + 1] = k + 2; _index[_indices + 2] = k + 1;
            _index[_indices + 3] = k + 1; _index[_indices + 4] = k + 2; _index[_indices + 5] = k + 3;
            _indices += 6;
        }
    }

    /// <summary>Gửi lưới của khung này cho GPU.</summary>
    public void Flush()
    {
        _mesh.ClearSurfaces();
        _node.Visible = _indices > 0;
        if (_indices == 0) return;
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = _pos.AsSpan(0, _vertices).ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = _flow.AsSpan(0, _vertices).ToArray();
        arrays[(int)Mesh.ArrayType.TexUV] = _profile.AsSpan(0, _vertices).ToArray();
        arrays[(int)Mesh.ArrayType.TexUV2] = _energy.AsSpan(0, _vertices).ToArray();
        arrays[(int)Mesh.ArrayType.Index] = _index.AsSpan(0, _indices).ToArray();
        _mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
    }
}
