using System;
using System.Collections.Generic;

namespace VLKT.Core;

/// <summary>
/// Thánh Hỏa Đàn (JASS z1U nhánh $1F1..$1F5 và z1J): dùng Ngọn Lửa Vàng/Lục/Lam/Đỏ/Đen nhận 5 vạn kinh nghiệm và 3 điểm sự kiện,
/// mỗi màu tích tối đa 9; đủ cả 5 màu thì ghép 1 Ngọn Lửa Ngũ Sắc ($1F6). Giao Ngọn Lửa Ngũ Sắc ở Thánh Hỏa Đàn (option 146)
/// nhận 30 lượng, 3 vạn chân khí, 10 điểm sự kiện và 1 Ngũ Sắc Chi Tinh.
/// </summary>
public static class ThanhHoaDanRules
{
    public const int FirstFlame = 497, LastFlame = 501, NguSacFlame = 502;
    public const int MaxPerColor = 9;

    public readonly record struct FlameResult(long Exp, int EventPoints, bool MadeNguSac);

    /// <summary>Gk[1..5]: số lửa đã tích theo màu (chỉ số 0..4).</summary>
    public static FlameResult UseFlame(Dictionary<int, int> counts, int jassItem)
    {
        if (jassItem is < FirstFlame or > LastFlame) throw new ArgumentOutOfRangeException(nameof(jassItem));
        int color = jassItem - (FirstFlame - 1);
        counts[color] = Math.Min(MaxPerColor, counts.GetValueOrDefault(color) + 1);
        bool all = true;
        for (int c = 1; c <= 5; c++) all &= counts.GetValueOrDefault(c) >= 1;
        if (all)
            for (int c = 1; c <= 5; c++) counts[c]--;
        return new FlameResult(5L * RepeatableQuestConst.FZ, 3, all);
    }

    public readonly record struct TurnInResult(long Bac, long ChanKhi, int EventPoints, int NguSacChiTinh);

    /// <summary>z1J sau khi đã trừ 1 Ngọn Lửa Ngũ Sắc.</summary>
    public static TurnInResult TurnIn() => new(3L * RepeatableQuestConst.FZ, 3L * RepeatableQuestConst.FZ, 10, 1);
}
