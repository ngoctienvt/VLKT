using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace VLKT.Core;

/// <summary>Một vùng chữ nhật của map gốc được dời nguyên khối (đơn vị ô địa hình WC3 = 2 m, gốc ở góc tây nam).</summary>
public sealed record WorldBlock(string Id, int SrcX, int SrcY, int Width, int Height, int DstX, int DstY)
{
    public bool ContainsSrc(double tx, double ty, double margin = 0)
        => tx >= SrcX - margin && tx <= SrcX + Width + margin && ty >= SrcY - margin && ty <= SrcY + Height + margin;

    public bool ContainsDst(double tx, double ty, double margin = 0)
        => tx >= DstX - margin && tx <= DstX + Width + margin && ty >= DstY - margin && ty <= DstY + Height + margin;
}

/// <summary>Một đoạn lối đi trên địa hình nối (ô địa hình, vị trí mới); <paramref name="HalfWidth"/> là nửa bề rộng chỗ đi được.
/// <paramref name="OpensGate"/>: map gốc rào kín sau ô cổng này, đường phải mở lối qua hàng rào ở trong vùng.</summary>
public sealed record WorldRoad(double X1, double Y1, double X2, double Y2, double HalfWidth = 8, bool OpensGate = false)
{
    public double Distance(double tx, double ty) => WorldLayout.SegmentDistance(tx, ty, X1, Y1, X2, Y2);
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
        return host < 0 || mine < host ? null : LayoutId.IsMatch(rejection[host..mine]);
    }

    /// <summary>Id bố cục của mọi bản game, để gặp phòng chạy bản khác thì báo lệch phiên bản chứ không tắt nhầm công tắc.</summary>
    private static readonly Regex LayoutId = new(@"/lm\d+/");

    public string Id { get; }
    public int TilesX { get; }
    public int TilesY { get; }
    public IReadOnlyList<WorldBlock> Blocks { get; }
    /// <summary>Cổng bước-vào của map gốc nay được thay bằng đường đi bộ.</summary>
    public IReadOnlySet<string> RemovedPortals { get; }
    /// <summary>Lối đi nối các vùng; điểm đầu và cuối của mỗi con đường nằm ở cổng cũ.</summary>
    public IReadOnlyList<WorldRoad> Roads { get; }
    /// <summary>Lòng sông nối nước giữa hai vùng.</summary>
    public IReadOnlyList<(double X1, double Y1, double X2, double Y2)> Rivers { get; }
    /// <summary>Các chặng đi được có sẵn trong vùng khó đi, chỉ để dẫn đường (<see cref="SeamlessRoads"/>), không đổi địa hình.</summary>
    public IReadOnlyList<(double X1, double Y1, double X2, double Y2)> Guides { get; }

    public WorldLayout(string id, int tilesX, int tilesY, IReadOnlyList<WorldBlock> blocks, IEnumerable<string> removedPortals,
        IReadOnlyList<WorldRoad> roads, IReadOnlyList<(double, double, double, double)> rivers,
        IReadOnlyList<(double, double, double, double)> guides)
    {
        Id = id;
        TilesX = tilesX;
        TilesY = tilesY;
        Blocks = blocks;
        RemovedPortals = removedPortals.ToHashSet(StringComparer.Ordinal);
        Roads = roads;
        Rivers = rivers;
        Guides = guides;
    }

    /// <summary>
    /// Thế giới của công tắc "Mở rộng": sáu vùng phía bắc Trung Nguyên liền nhau; các vùng khác vẫn ở map cũ và đi bằng cổng.
    /// Đổi bất cứ con số nào ở đây thì phải đổi Id, vì Id nằm trong bước bắt tay giữa chủ phòng và bạn chơi.
    /// </summary>
    public static readonly WorldLayout Expanded = new("lm2", 480, 864,
        new[]
        {
            new WorldBlock("bien_kinh", 8, 4, 128, 128, 202, 520),
            new WorldBlock("nga_my", 309, 80, 102, 60, 162, 665),
            new WorldBlock("thieu_lam", 154, 4, 62, 91, 287, 671),
            new WorldBlock("vo_dang", 231, 69, 63, 92, 71, 671),
            new WorldBlock("giang_tan", 6, 151, 130, 56, 46, 594),
            new WorldBlock("duong_mon", 231, 4, 111, 50, 22, 776),
        },
        new[]
        {
            "P->D2", "M->Di",   // Biện Kinh <-> Thiếu Lâm
            "w->Dg", "b->Dl",   // Biện Kinh <-> Nga My
            "N->DF", "p->Dc",   // Biện Kinh <-> Dương Môn
            "f->DE", "W->Dd",   // Biện Kinh <-> Giang Tân
            "h->DA", "T->DC",   // Nga My <-> Võ Đang
            "Q->D9", "j->Dx",   // Võ Đang <-> Giang Tân
        },
        new WorldRoad[]
        {
            new(264.6, 648, 260.9, 665),
            new(324.1, 648, 299.1, 671),
            // Đường lớn đông - tây từ cổng tây bắc Biện Kinh, qua ngã tư (148, 657) tới Võ Đang và cổng tây Giang Tân
            new(208, 644.5, 204, 657, 5, OpensGate: true),
            new(204, 657, 148, 657, 5),
            new(148, 657, 105, 660, 5),
            new(105, 660, 105, 671, 5),
            new(105, 660, 33, 656, 5),
            new(33, 656, 33, 636, 5),
            new(33, 636, 46, 635, 5),
            // Đường núi bắc - nam giữa Võ Đang và Nga My, lên Dương Môn
            new(148, 657, 148, 708, 5),
            new(148, 708, 148, 784, 5),
            new(148, 784, 133, 784, 5),
            new(134, 708, 148, 708, 5),
            new(148, 708, 162, 708, 5),
            // Cổng tây Biện Kinh, men phía nam Giang Tân tới cổng nam
            new(202, 589, 190, 586, 5),
            new(190, 586, 59, 586, 5),
            new(59, 586, 59, 594, 5),
        },
        new[]
        {
            (236.0, 648.0, 235.0, 665.0), (290.0, 648.0, 281.0, 662.0), (281.0, 662.0, 273.0, 684.0),
            // Nhánh sông tây bắc Biện Kinh dừng thành hồ giữa Biện Kinh và Giang Tân
            (202.0, 610.0, 190.0, 612.0), (190.0, 612.0, 189.0, 632.0),
        },
        new[]
        {
            // Ngoài thành Biện Kinh có hào và sông cắt ngang, chỉ qua được ở các cầu (lấy từ đường A* giữa các cổng)
            (324.1, 648.0, 299.0, 646.0), (299.0, 646.0, 289.9, 619.1), (289.9, 619.1, 240.0, 609.8), (240.0, 609.8, 234.6, 568.4), (234.6, 568.4, 219.9, 594.4),
            (219.9, 594.4, 220.4, 616.6), (220.4, 616.6, 234.9, 634.5), (234.9, 634.5, 264.6, 648.0), (234.9, 634.5, 208.0, 644.5),
            (220.4, 616.6, 208.0, 644.5), (219.9, 594.4, 202.0, 589.0), (234.6, 568.4, 202.0, 589.0),
        });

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

    public static double SegmentDistance(double px, double py, double x1, double y1, double x2, double y2)
    {
        double dx = x2 - x1, dy = y2 - y1;
        double t = Math.Clamp(((px - x1) * dx + (py - y1) * dy) / (dx * dx + dy * dy), 0, 1);
        return double.Hypot(px - x1 - t * dx, py - y1 - t * dy);
    }

    /// <summary>Khoảng cách (ô) từ điểm tới vùng ở vị trí mới; 0 nếu nằm trong.</summary>
    public static double RectDistance(WorldBlock b, double tx, double ty)
    {
        double dx = Math.Max(Math.Max(b.DstX - tx, tx - b.DstX - b.Width), 0);
        double dy = Math.Max(Math.Max(b.DstY - ty, ty - b.DstY - b.Height), 0);
        return Math.Sqrt(dx * dx + dy * dy);
    }
}
