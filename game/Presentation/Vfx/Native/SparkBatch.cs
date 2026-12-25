using System;
using Godot;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>
/// Tia lửa không trạng thái (sparks của Eteru, combat/surfaces.js): mỗi khung hiệu ứng tính lại vị trí mọi hạt từ thời gian
/// và seed rồi <see cref="Emit"/>; một MultiMesh bát diện kéo dài theo hướng bay, một lần vẽ. Không có hạt sống qua khung,
/// nên tua/làm chậm hiệu ứng vẫn cho đúng hình.
/// </summary>
public sealed class SparkBatch
{
    private const int Stride = 16; // 12 số transform + 4 số màu riêng
    private readonly MultiMesh _multi;
    private readonly float[] _buffer;
    private readonly int _capacity;
    private int _count;

    public MultiMeshInstance3D Node { get; }

    public SparkBatch(int capacity)
    {
        _capacity = Math.Max(1, capacity);
        _buffer = new float[_capacity * Stride];
        _multi = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true,
            Mesh = Octahedron(), InstanceCount = _capacity, VisibleInstanceCount = 0,
        };
        Node = new MultiMeshInstance3D
        {
            Name = "Sparks", Multimesh = _multi, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 6f,
            MaterialOverride = new ShaderMaterial { Shader = NativeVfxShaders.Get(NativeVfxShaders.Spark), RenderPriority = 3 },
        };
    }

    private static ArrayMesh Octahedron()
    {
        var v = new[] { Vector3.Right, Vector3.Left, Vector3.Up, Vector3.Down, Vector3.Back, Vector3.Forward };
        var idx = new[] { 0, 2, 4, 2, 1, 4, 1, 3, 4, 3, 0, 4, 2, 0, 5, 1, 2, 5, 3, 1, 5, 0, 3, 5 };
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = v;
        arrays[(int)Mesh.ArrayType.Index] = idx;
        var m = new ArrayMesh();
        m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return m;
    }

    /// <summary>true: lô không vẽ gì, dùng cho chiêu cố ý không có hạt vụn.</summary>
    public bool Muted { get; init; }

    public void Clear() => _count = 0;

    /// <summary>Thêm một tia: vị trí, hướng, bán kính, độ dài (theo hướng), màu, năng lượng (nhân vào màu).</summary>
    public void Emit(Vector3 p, Vector3 dir, float radius, float length, Color color, float power = 1)
    {
        if (Muted || power < 0.005f || radius < 0.0001f || _count >= _capacity) return;
        var z = dir.LengthSquared() > 1e-8f ? dir.Normalized() : Vector3.Up;
        var x = z.Cross(Mathf.Abs(z.Y) > 0.94f ? Vector3.Right : Vector3.Up).Normalized();
        var y = x.Cross(z);
        x *= radius; y *= radius; z *= length;
        int o = _count++ * Stride;
        _buffer[o] = x.X; _buffer[o + 1] = y.X; _buffer[o + 2] = z.X; _buffer[o + 3] = p.X;
        _buffer[o + 4] = x.Y; _buffer[o + 5] = y.Y; _buffer[o + 6] = z.Y; _buffer[o + 7] = p.Y;
        _buffer[o + 8] = x.Z; _buffer[o + 9] = y.Z; _buffer[o + 10] = z.Z; _buffer[o + 11] = p.Z;
        _buffer[o + 12] = color.R; _buffer[o + 13] = color.G; _buffer[o + 14] = color.B; _buffer[o + 15] = power;
    }

    public void Flush()
    {
        Node.Visible = _count > 0;
        _multi.VisibleInstanceCount = _count;
        if (_count > 0) _multi.Buffer = _buffer;
    }
}
