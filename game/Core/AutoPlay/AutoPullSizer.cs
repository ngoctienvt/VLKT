using System;
using System.Collections.Generic;

namespace VLKT.Core.AutoPlay;

/// <summary>Tự chỉnh số quái gom mỗi lượt theo máu còn lại, nhớ riêng từng loại quái trong phiên.</summary>
public sealed class AutoPullSizer
{
    public const int Min = 2;
    public const int Max = 8;
    public const int MaxWithoutPotion = 3;
    public const double GrowAboveHpPct = 70.0;
    public const double ShrinkBelowHpPct = 45.0;

    private readonly Dictionary<string, int> _sizes = new();

    public int Size(string unitType, int aoeThreshold, int userMax, bool hasHpPotion)
    {
        int size = _sizes.TryGetValue(unitType, out int known) ? known : aoeThreshold;
        int cap = Math.Clamp(userMax, Min, Max);
        if (!hasHpPotion) cap = Math.Min(cap, MaxWithoutPotion);
        return Math.Clamp(size, Min, cap);
    }

    /// <summary>Xong một lượt: còn dư sức thì thêm một con, chật vật hoặc phải uống thuốc thì bớt một con.</summary>
    public void Report(string unitType, int used, double lowestHpPct, bool drankPotion)
    {
        if (lowestHpPct < ShrinkBelowHpPct || drankPotion) _sizes[unitType] = Math.Max(Min, used - 1);
        else if (lowestHpPct > GrowAboveHpPct) _sizes[unitType] = Math.Min(Max, used + 1);
        else _sizes[unitType] = used;
    }

    public void Clear() => _sizes.Clear();
}
