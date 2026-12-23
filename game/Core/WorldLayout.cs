using System;
using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core;

/// <summary>Một vùng chữ nhật của map gốc được dời nguyên khối (đơn vị ô địa hình WC3 = 2 m, gốc ở góc tây nam).</summary>
public sealed record WorldBlock(string Id, int SrcX, int SrcY, int Width, int Height, int DstX, int DstY)
{
    public bool ContainsSrc(double tx, double ty, double margin = 0)
        => tx >= SrcX - margin && tx <= SrcX + Width + margin && ty >= SrcY - margin && ty <= SrcY + Height + margin;

    public bool ContainsDst(double tx, double ty, double margin = 0)
        => tx >= DstX - margin && tx <= DstX + Width + margin && ty >= DstY - margin && ty <= DstY + Height + margin;
}

/// <summary>
/// Bố cục "thế giới liền mạch": dữ liệu gốc (địa hình, quái, NPC, nhiệm vụ, hằng số trong code) giữ nguyên toạ độ map WC3,
/// chỉ đổi sang vị trí mới lúc nạp / lúc dùng. Vùng đất mới nằm phía bắc map cũ (hàng ô từ 480 trở lên) nên không vị trí mới
/// nào trùng vị trí cũ: gọi <see cref="Map"/> nhiều lần cho cùng một điểm vẫn ra một kết quả.
/// <see cref="Active"/> = null là map gốc.
/// </summary>
public sealed class WorldLayout
{
    public const double TileMeters = 2.0;
    public const double HalfExtent = 480.0;
    /// <summary>Số ô mỗi chiều của map gốc.</summary>
    public const int SourceTiles = 480;
    /// <summary>Tham số dòng lệnh bật bố cục mới.</summary>
    public const string Argument = "the-gioi-lien-mach";

    /// <summary>Bố cục đang dùng; null = map gốc. Đặt một lần lúc khởi động, trước khi nạp dữ liệu.</summary>
    public static WorldLayout? Active { get; set; }

    /// <summary>
    /// Đọc lời từ chối của chủ phòng ("Sai phiên bản… Host=…, bạn=…"): phòng đó có bật bố cục mới không; null nếu không phải lời từ chối ấy.
    /// </summary>
    public static bool? HostUsesLayout(string rejection)
    {
        int host = rejection.IndexOf("Host=", StringComparison.Ordinal), mine = rejection.IndexOf(", bạn=", StringComparison.Ordinal);
        return host < 0 || mine < host ? null : rejection[host..mine].Contains($"/{Trial.Id}/", StringComparison.Ordinal);
    }

    public string Id { get; }
    public int TilesX { get; }
    public int TilesY { get; }
    public IReadOnlyList<WorldBlock> Blocks { get; }
    /// <summary>Cổng bước-vào của map gốc nay được thay bằng đường đi bộ.</summary>
    public IReadOnlySet<string> RemovedPortals { get; }
    /// <summary>Lối đi nối hai vùng: hai đầu là hai cổng cũ (ô địa hình, vị trí mới).</summary>
    public IReadOnlyList<(double X1, double Y1, double X2, double Y2)> Roads { get; }
    /// <summary>Lòng sông nối nước giữa hai vùng.</summary>
    public IReadOnlyList<(double X1, double Y1, double X2, double Y2)> Rivers { get; }

    public WorldLayout(string id, int tilesX, int tilesY, IReadOnlyList<WorldBlock> blocks, IEnumerable<string> removedPortals,
        IReadOnlyList<(double, double, double, double)> roads, IReadOnlyList<(double, double, double, double)> rivers)
    {
        Id = id;
        TilesX = tilesX;
        TilesY = tilesY;
        Blocks = blocks;
        RemovedPortals = removedPortals.ToHashSet(StringComparer.Ordinal);
        Roads = roads;
        Rivers = rivers;
    }

    /// <summary>Bản thử: Biện Kinh, Thiếu Lâm và Nga My liền nhau; các vùng khác vẫn ở map cũ và đi bằng cổng.</summary>
    public static readonly WorldLayout Trial = new("lm1", 480, 800,
        new[]
        {
            new WorldBlock("bien_kinh", 8, 4, 128, 128, 170, 520),
            new WorldBlock("nga_my", 309, 80, 102, 60, 130, 665),
            new WorldBlock("thieu_lam", 154, 4, 62, 91, 255, 671),
        },
        // Biện Kinh <-> Thiếu Lâm, Biện Kinh <-> Nga My
        new[] { "P->D2", "M->Di", "w->Dg", "b->Dl" },
        new[] { (232.6, 648.0, 228.9, 665.0), (292.1, 648.0, 267.1, 671.0) },
        new[] { (204.0, 648.0, 203.0, 665.0), (258.0, 648.0, 249.0, 662.0), (249.0, 662.0, 241.0, 684.0) });

    private static (double tx, double ty) ToTile(double x, double z)
        => ((x + HalfExtent) / TileMeters, (HalfExtent - z) / TileMeters);

    /// <summary>Toạ độ map gốc (mét) → vị trí trong bố cục đang dùng. Điểm không thuộc vùng được dời thì giữ nguyên.</summary>
    public static (double x, double z) Map(double x, double z) => Active?.Forward(x, z) ?? (x, z);

    /// <summary>Vị trí đang dùng → toạ độ map gốc, để so với rect / điểm lấy từ JASS. Điểm trên địa hình nối giữ nguyên.</summary>
    public static (double x, double z) Unmap(double x, double z) => Active?.Backward(x, z) ?? (x, z);

    /// <summary>
    /// Vị trí ghi vào bản lưu: luôn theo toạ độ map gốc để bản lưu dùng được ở cả hai bố cục.
    /// Đứng trên địa hình nối (map gốc không có) thì lấy điểm gần nhất trong vùng bên cạnh.
    /// </summary>
    public static (double x, double z) ForSave(double x, double z) => Active?.BackwardClamped(x, z) ?? (x, z);

    public (double x, double z) Forward(double x, double z)
    {
        var (tx, ty) = ToTile(x, z);
        foreach (var b in Blocks)
            if (b.ContainsSrc(tx, ty)) return Shift(x, z, b.DstX - b.SrcX, b.DstY - b.SrcY);
        return (x, z);
    }

    public (double x, double z) Backward(double x, double z)
    {
        var (tx, ty) = ToTile(x, z);
        foreach (var b in Blocks)
            if (b.ContainsDst(tx, ty)) return Shift(x, z, b.SrcX - b.DstX, b.SrcY - b.DstY);
        return (x, z);
    }

    public (double x, double z) BackwardClamped(double x, double z)
    {
        var (tx, ty) = ToTile(x, z);
        if (ty <= SourceTiles) return (x, z);
        var b = Blocks.MinBy(k => RectDistance(k, tx, ty))!;
        const double inset = 1.0;
        tx = Math.Clamp(tx, b.DstX + inset, b.DstX + b.Width - inset);
        ty = Math.Clamp(ty, b.DstY + inset, b.DstY + b.Height - inset);
        return Shift(tx * TileMeters - HalfExtent, HalfExtent - ty * TileMeters, b.SrcX - b.DstX, b.SrcY - b.DstY);
    }

    private static (double x, double z) Shift(double x, double z, int dtx, int dty)
        => (x + dtx * TileMeters, z - dty * TileMeters);

    /// <summary>Khoảng cách (ô) từ điểm tới vùng ở vị trí mới; 0 nếu nằm trong.</summary>
    public static double RectDistance(WorldBlock b, double tx, double ty)
    {
        double dx = Math.Max(Math.Max(b.DstX - tx, tx - b.DstX - b.Width), 0);
        double dy = Math.Max(Math.Max(b.DstY - ty, ty - b.DstY - b.Height), 0);
        return Math.Sqrt(dx * dx + dy * dy);
    }
}
