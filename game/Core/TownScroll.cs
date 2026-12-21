namespace VLKT.Core;

// kbfn1: rect centers i, LW, Hw. WC3 Y increases toward negative world Z.
public sealed record TownScroll(string Name, double X, double Z)
{
    public const double Duration = 8;
    public static TownScroll? FromIndex(int? item) => item switch
    {
        476 => new("Biện Kinh", -21712 / 64d, 24608 / 64d),
        477 => new("Đại Lý", 20688 / 64d, -4608 / 64d),
        478 => new("Phượng Tường", 4160 / 64d, -4464 / 64d),
        _ => null
    };
}
