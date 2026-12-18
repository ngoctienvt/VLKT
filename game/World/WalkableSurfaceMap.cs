using System;
using System.Collections.Generic;
using Godot;

namespace VLKT.World;

/// <summary>
/// Độ cao mặt đi được của doodad cầu (cầu gỗ, cầu đá...). Mặt đất WC3 dưới cầu là đáy sông, nên nếu đặt nhân vật theo
/// độ cao địa hình thì nhân vật chìm dưới mặt cầu. Lớp này rải các tam giác phẳng của mesh cầu lên lưới 0.25 m và lưu độ
/// cao mặt cầu; vị trí nhân vật/quái lấy max(địa hình, mặt cầu).
/// </summary>
public sealed class WalkableSurfaceMap
{
    private const float CellSize = 0.25f;
    /// <summary>Tam giác coi là "mặt sàn" khi |pháp tuyến.Y| ≥ 0.7 (dốc ≤ ~45°, đủ cho cầu vồng).</summary>
    private const float MinFloorNormalY = 0.7f;
    /// <summary>Mặt phẳng phải cao hơn địa hình chừng này mới tính (bỏ phần cầu chôn dưới đất ở hai đầu).</summary>
    private const float MinAboveTerrain = 0.1f;
    /// <summary>Ô cao hơn trung vị vùng 5x5 quanh nó quá mức này là cột/lan can mảnh: hạ về trung vị.</summary>
    private const float MaxSpikeAboveNeighbours = 0.4f;

    /// <summary>Độ cao mặt hướng lên cao nhất mỗi ô (chân trụ/móng thấp hơn ván bị bỏ, mặt dưới ván hướng xuống bị bỏ).</summary>
    private readonly Dictionary<(int, int), float> _pending = new();
    private readonly Dictionary<(int, int), float> _deck = new();

    public int CellCount => _deck.Count;

    private static (int, int) Cell(float x, float z) => ((int)MathF.Floor(x / CellSize), (int)MathF.Floor(z / CellSize));

    /// <summary>Thêm một mesh đã đặt vào thế giới (transform = transform instance × transform cục bộ của mesh).</summary>
    public void AddMesh(Mesh mesh, Transform3D xform, Func<float, float, float> terrainHeight)
    {
        var floors = new List<(Vector3 a, Vector3 b, Vector3 c, bool up)>();
        for (int s = 0; s < mesh.GetSurfaceCount(); s++)
        {
            var arrays = mesh.SurfaceGetArrays(s);
            if (arrays.Count <= (int)Mesh.ArrayType.Index) continue;
            var verts = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var idx = arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
            int triCount = idx.Length > 0 ? idx.Length / 3 : verts.Length / 3;
            for (int t = 0; t < triCount; t++)
            {
                Vector3 a = xform * verts[idx.Length > 0 ? idx[t * 3] : t * 3];
                Vector3 b = xform * verts[idx.Length > 0 ? idx[t * 3 + 1] : t * 3 + 1];
                Vector3 c = xform * verts[idx.Length > 0 ? idx[t * 3 + 2] : t * 3 + 2];
                Vector3 n = (b - a).Cross(c - a);
                float len = n.Length();
                if (len < 1e-6f || MathF.Abs(n.Y / len) < MinFloorNormalY) continue;
                floors.Add((a, b, c, n.Y > 0));
            }
        }
        if (floors.Count == 0) return;

        // Chiều quấn tam giác của model chuyển đổi không chắc đúng: mặt sàn cao nhất của mesh chắc chắn hướng lên,
        // nên dấu pháp tuyến của nó cho biết dấu "hướng lên" của cả mesh. Mặt dưới ván (hướng xuống) bị loại.
        var top = floors[0];
        foreach (var f in floors)
            if (f.a.Y + f.b.Y + f.c.Y > top.a.Y + top.b.Y + top.c.Y) top = f;
        foreach (var f in floors)
            if (f.up == top.up) AddTriangle(f.a, f.b, f.c, terrainHeight);
    }

    private void AddTriangle(Vector3 a, Vector3 b, Vector3 c, Func<float, float, float> terrainHeight)
    {
        float minX = MathF.Min(a.X, MathF.Min(b.X, c.X)), maxX = MathF.Max(a.X, MathF.Max(b.X, c.X));
        float minZ = MathF.Min(a.Z, MathF.Min(b.Z, c.Z)), maxZ = MathF.Max(a.Z, MathF.Max(b.Z, c.Z));
        var (cx0, cz0) = Cell(minX, minZ);
        var (cx1, cz1) = Cell(maxX, maxZ);
        for (int cz = cz0; cz <= cz1; cz++)
        for (int cx = cx0; cx <= cx1; cx++)
        {
            float px = (cx + 0.5f) * CellSize, pz = (cz + 0.5f) * CellSize;
            if (!TryBarycentricHeight(a, b, c, px, pz, out float h)) continue;
            if (h < terrainHeight(px, pz) + MinAboveTerrain) continue;
            if (!_pending.TryGetValue((cx, cz), out float cur) || h > cur) _pending[(cx, cz)] = h;
        }
    }

    private static bool TryBarycentricHeight(Vector3 a, Vector3 b, Vector3 c, float px, float pz, out float h)
    {
        h = 0;
        float d = (b.Z - c.Z) * (a.X - c.X) + (c.X - b.X) * (a.Z - c.Z);
        if (MathF.Abs(d) < 1e-9f) return false;
        float w0 = ((b.Z - c.Z) * (px - c.X) + (c.X - b.X) * (pz - c.Z)) / d;
        float w1 = ((c.Z - a.Z) * (px - c.X) + (a.X - c.X) * (pz - c.Z)) / d;
        float w2 = 1f - w0 - w1;
        const float eps = -0.01f;
        if (w0 < eps || w1 < eps || w2 < eps) return false;
        h = w0 * a.Y + w1 * b.Y + w2 * c.Y;
        return true;
    }

    /// <summary>
    /// Chốt độ cao: mỗi ô lấy mặt hướng lên cao nhất (ván cầu, không phải móng/chân trụ bên dưới), rồi hạ các ô nhô cao
    /// hơn hẳn xung quanh (đầu cột, lan can mảnh) về trung vị vùng 5x5 để nhân vật không bị nhấc lên lan can.
    /// </summary>
    public void Finish()
    {
        var around = new List<float>(25);
        foreach (var (key, h) in _pending)
        {
            around.Clear();
            for (int dz = -2; dz <= 2; dz++)
            for (int dx = -2; dx <= 2; dx++)
                if (_pending.TryGetValue((key.Item1 + dx, key.Item2 + dz), out float nh)) around.Add(nh);
            around.Sort();
            float median = around[around.Count / 2];
            _deck[key] = h > median + MaxSpikeAboveNeighbours ? median : h;
        }
        _pending.Clear();
    }

    /// <summary>Độ cao mặt cầu tại (x, z), hoặc null nếu không có cầu.</summary>
    public float? SampleDeck(float x, float z) => _deck.TryGetValue(Cell(x, z), out float h) ? h : null;
}
