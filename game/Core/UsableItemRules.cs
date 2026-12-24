namespace VLKT.Core;

/// <summary>
/// Vật phẩm bấm dùng được trong hành trang ngoài thuốc: máy chủ xử lý theo mã map gốc, còn dữ liệu không đánh dấu tiêu hao.
/// Giữ danh sách này khớp với các nhánh TryUse* của ActionUseOrEquipItem để người chơi thấy gợi ý "Chuột phải: dùng".
/// </summary>
public static class UsableItemRules
{
    public static bool Handles(int mapItem) =>
        TuLinhRules.IsUsableItem(mapItem)
        || CuongThiData.ByThiPhuItem(mapItem) != null
        || LinhDieuRules.CanFeed(mapItem)
        || JianghuTomeRules.UpgradeTierOfMapItem(mapItem) > 0
        || TownScroll.FromIndex(mapItem) != null
        || mapItem is BoPhiYenRules.SummonItem
            or >= EventItemRules.DuaHau and <= EventItemRules.LuuBut
            or >= ThanhHoaDanRules.FirstFlame and <= ThanhHoaDanRules.LastFlame;
}
