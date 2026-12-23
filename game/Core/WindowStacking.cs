namespace VLKT.Core;

/// <summary>
/// Quy tắc mở bảng: mỗi lúc chỉ một bảng, trừ các cặp cần đặt cạnh nhau để so đồ hoặc kéo đồ.
/// Bảng con mở từ bảng chính sẽ thay chỗ bảng chính, đóng bảng con thì quay lại bảng chính.
/// </summary>
public static class WindowStacking
{
    private const string Bag = "inventory";
    /// <summary>Kết quả phụ bản tự hiện và chỉ hiện một lần: không đóng bảng đang xem, cũng không bị bảng khác đóng mất.</summary>
    private const string DungeonResult = "dungeon_result";

    private static readonly HashSet<string> BesideBag = new() { "character", "socket", "npc", "comau", "linhdieu" };

    private static readonly Dictionary<string, string> Parents = new()
    {
        ["titles"] = "character", ["jianghu"] = "mattich", ["ngoaihinh"] = "lichduyet", ["kytrancac"] = "lichduyet", ["keybinds"] = "settings",
    };

    /// <summary>Hai bảng này được phép cùng hiện.</summary>
    public static bool CanCoexist(string a, string b) =>
        a == b || a == DungeonResult || b == DungeonResult || a == Bag && BesideBag.Contains(b) || b == Bag && BesideBag.Contains(a);

    /// <summary>Bảng chính của một bảng con, hoặc null.</summary>
    public static string? ParentOf(string id) => Parents.GetValueOrDefault(id);
}
