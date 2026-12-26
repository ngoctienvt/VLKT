using System;
using System.Collections.Generic;

namespace VLKT.Core.AutoPlay;

public enum SuMonChoice
{
    /// <summary>Quét quái thường trước; Tinh Anh chỉ khi không còn việc quét hợp sức, không tự nhận boss.</summary>
    Auto = 0,
    PreferBoss = 1,
    SweepOnly = 2
}

/// <summary>Chọn 1 trong 3 nhiệm vụ Sư Môn theo thưởng chia thời gian, học dần từ thời gian làm thật trong phiên.</summary>
public sealed class SuMonOfferPicker
{
    /// <summary>Khối lượng việc tính bằng máu một quái thường: 40 con đã gồm Tinh Anh giữa chừng; 3 Tinh Anh × 4 lần máu.</summary>
    public const double SweepWork = 34.0, EliteWork = 12.0, BossWork = 40.0;
    public const double SecondsPerWork = 4.0;
    /// <summary>Đi, về và nói chuyện.</summary>
    public const double TravelSeconds = 40.0;

    private readonly Dictionary<SuMonKind, double> _seconds = new();
    /// <summary>Mục tiêu đã thua hoặc quá sức trong phiên này.</summary>
    public HashSet<string> TooHard { get; } = new();

    public void Clear()
    {
        _seconds.Clear();
        TooHard.Clear();
    }

    /// <summary>Ghi lại một nhiệm vụ làm xong; lần sau tin một nửa vào kết quả mới.</summary>
    public void Learn(SuMonKind kind, double seconds) =>
        _seconds[kind] = _seconds.TryGetValue(kind, out double old) ? (old + seconds) / 2 : seconds;

    public double ExpectedSeconds(SuMonKind kind, double averageAoeHits)
    {
        if (_seconds.TryGetValue(kind, out double known)) return known;
        double work = kind switch
        {
            SuMonKind.Boss => BossWork,
            SuMonKind.Elite => EliteWork,
            _ => SweepWork / Math.Max(1.0, averageAoeHits),
        };
        return TravelSeconds + work * SecondsPerWork;
    }

    public double Score(SuMonKind kind, double averageAoeHits) =>
        (kind == SuMonKind.Boss ? 2.0 : 1.0) / ExpectedSeconds(kind, averageAoeHits);

    /// <summary>Boss chỉ nhận khi cấp và chuyển sinh không thấp hơn nó và chưa thua nó.</summary>
    public bool CanTakeBoss(string unitId, int level, int chuyenSinh, IReadOnlyDictionary<string, MobCatalogEntry>? units) =>
        !TooHard.Contains(unitId) && units != null && units.TryGetValue(unitId, out var boss)
        && (chuyenSinh > boss.ChuyenSinh || chuyenSinh == boss.ChuyenSinh && level >= boss.Level);

    public int Pick(IReadOnlyList<SuMonOffer> offers, SuMonChoice choice, int level, int chuyenSinh, double averageAoeHits,
        IReadOnlyDictionary<string, MobCatalogEntry>? units)
    {
        int best = -1;
        double bestScore = double.NegativeInfinity;
        for (int i = 0; i < offers.Count; i++)
        {
            var o = offers[i];
            bool allowed = o.Kind == SuMonKind.Boss
                ? choice == SuMonChoice.PreferBoss && CanTakeBoss(o.UnitId, level, chuyenSinh, units)
                : !TooHard.Contains(o.UnitId) && (choice != SuMonChoice.SweepOnly || o.Kind == SuMonKind.Sweep);
            double score = Score(o.Kind, averageAoeHits);
            if (choice == SuMonChoice.PreferBoss && o.Kind == SuMonKind.Boss) score += 1000;
            if (choice == SuMonChoice.Auto && o.Kind == SuMonKind.Sweep) score += 1000;
            if (!allowed) score -= 1_000_000;   // không còn gì hợp thì vẫn nhận một cái để được chào danh sách mới
            if (score > bestScore) (best, bestScore) = (i, score);
        }
        return best;
    }

    /// <summary>Lý do chọn, ghi vào nhật ký.</summary>
    public string Why(SuMonOffer offer, SuMonChoice choice) =>
        TooHard.Contains(offer.UnitId) ? "không còn nhiệm vụ nào hợp sức" : offer.Kind switch
        {
            SuMonKind.Boss => "ưu tiên boss",
            SuMonKind.Sweep => choice == SuMonChoice.SweepOnly ? "chỉ quét quái" : "quét quái thường",
            _ => "ít con phải hạ nhất",
        };
}
