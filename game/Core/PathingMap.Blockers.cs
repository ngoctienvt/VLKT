using System;
using System.Collections.Generic;

namespace VLKT.Core;

public sealed partial class PathingMap
{
    /// <summary>Ô bị vật cản tạm thời chiếm (tường kiếm): chỉ số ô → số vật cản đang phủ lên nó.</summary>
    private readonly Dictionary<int, int> _blockedCells = new();
    private readonly Dictionary<string, List<int>> _blockers = new();

    public int BlockerCount => _blockers.Count;

    /// <summary>
    /// Đặt vật cản tròn: mọi ô có tâm cách (x, z) không quá radius thành không đi được, cho tới RemoveBlocker.
    /// Tìm đường, bước đi và lướt đều đọc qua IsCellWalkable nên tự vòng qua. Gọi lại cùng id thì bỏ qua.
    /// </summary>
    public void AddBlocker(string id, double x, double z, double radius)
    {
        if (_blockers.ContainsKey(id)) return;
        var cells = new List<int>();
        var (cx, cy) = WorldToCell(x, z);
        int span = (int)Math.Ceiling(radius * Wc3PerGodotMeter / CellWc3Size);
        for (int j = cy - span; j <= cy + span; j++)
            for (int i = cx - span; i <= cx + span; i++)
            {
                if (!InBounds(i, j)) continue;
                var (gx, gz) = CellToWorld(i, j);
                if (double.Hypot(gx - x, gz - z) > radius) continue;
                int cell = j * Width + i;
                cells.Add(cell);
                _blockedCells[cell] = _blockedCells.GetValueOrDefault(cell) + 1;
            }
        _blockers[id] = cells;
    }

    public void RemoveBlocker(string id)
    {
        if (!_blockers.Remove(id, out var cells)) return;
        foreach (int cell in cells)
            if (_blockedCells[cell] <= 1) _blockedCells.Remove(cell);
            else _blockedCells[cell]--;
    }

    public void ClearBlockers()
    {
        _blockers.Clear();
        _blockedCells.Clear();
    }

    /// <summary>
    /// Bán kính chắn của một mảnh tường để cả hàng mảnh cách nhau spacing kín, không hở ô nào: điểm xa nhất trên tường
    /// cách mảnh gần nhất spacing / 2, tâm ô chứa điểm đó cách nó tối đa nửa đường chéo ô.
    /// </summary>
    public double SealedRadius(double spacing) => double.Hypot(spacing / 2, CellWc3Size / Wc3PerGodotMeter / Math.Sqrt(2));
}
