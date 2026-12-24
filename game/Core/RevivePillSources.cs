namespace VLKT.Core;

/// <summary>
/// Chỗ kiếm Hồi Sinh Đan, thuộc nội dung "Mở rộng" (tự thiết kế, không có trong map gốc). Rương ẩn và Tinh Anh sự kiện chỉ xuất hiện
/// khi phòng bật công tắc, nên tắt công tắc thì không có viên nào mới.
/// </summary>
public static class RevivePillSources
{
    /// <summary>Mỗi rương ẩn mở một lần: 32 rương đủ vốn ban đầu và là lý do để đi tìm.</summary>
    public const int PerHiddenChest = 1;
    /// <summary>Nguồn lặp lại: Tinh Anh ra mỗi 150 giây, nên săn liên tục được chừng 1 viên mỗi 12 phút.</summary>
    public const double EliteChance = .2;

    public static bool TryEliteDrop(Inventory inventory, Random rng) =>
        rng.NextDouble() < EliteChance && inventory.AddItem(DeathRules.ReviveItemId);
}
