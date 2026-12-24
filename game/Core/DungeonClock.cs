using System;

namespace VLKT.Core;

public enum DungeonClockLevel { Normal, Warning, Critical }

/// <summary>Cách hiển thị và nhắc giờ phó bản.</summary>
public static class DungeonClock
{
    public const double WarningSeconds = 300, CriticalSeconds = 60;

    public static DungeonClockLevel LevelOf(double remaining) =>
        remaining <= CriticalSeconds ? DungeonClockLevel.Critical
        : remaining <= WarningSeconds ? DungeonClockLevel.Warning : DungeonClockLevel.Normal;

    /// <summary>Làm tròn lên để đồng hồ chỉ về 00:00 đúng lúc hết giờ.</summary>
    public static string Format(double remaining)
    {
        int total = (int)Math.Ceiling(Math.Max(0, remaining));
        return $"{total / 60:D2}:{total % 60:D2}";
    }

    /// <summary>Câu nhắc khi giờ còn lại bước sang mức gấp hơn mức đã nhắc; null nếu chưa cần.</summary>
    public static string? WarningFor(DungeonClockLevel warned, double remaining) =>
        remaining <= 0 || LevelOf(remaining) <= warned ? null
        : LevelOf(remaining) == DungeonClockLevel.Critical ? "Phó bản chỉ còn 1 phút!" : "Phó bản còn 5 phút!";
}
