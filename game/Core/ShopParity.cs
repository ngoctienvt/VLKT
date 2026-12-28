using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace VLKT.Core;

/// <summary>
/// Chỉnh các ô cửa hàng mà bản xuất dữ liệu đọc từ mô tả không diễn đạt được, theo đúng hàm xử lý trong JASS:
/// số lượng mỗi gói, tích lũy bị trừ, điều kiện nhận, món đầu vào của từng nấc nâng cấp.
/// </summary>
internal static class ShopParity
{
    // zKL, zK5, zKQ, zKj, zKe, zKz: mã đầu ra → mã trang bị bị nâng cấp, cùng thứ tự trong dãy.
    private static readonly (int Output, int Count, int Input)[] Upgrades =
    {
        (5801, 5, 5601), (5901, 5, 5701), (6501, 5, 5801), (6601, 5, 5901),
        (7601, 5, 5801), (7701, 5, 5901), (6001, 6, 5301), (8701, 3, 6001), (6201, 18, 6101),
    };

    public static void Apply(ContentDatabase db, IReadOnlyDictionary<int, int> shopGear)
    {
        var npc = db.NpcCatalog;
        JianghuTomeText.ApplyToShop(npc);
        // Cửa hàng 114 tiêu Chi Chứng, còn hiep_nghia là cống hiến bang hội.
        if (npc.GetOptionGrid(114) is { } grid)
        {
            grid.PointKey = "hiep_nghia_chi_chung";
            grid.PointLabel = NpcShopLogic.PointDisplayName(grid.PointKey);
            foreach (int id in grid.Slots)
                if (npc.GetShopSlot(id) is { ActionKind: "hiep_nghia_exchange" } slot)
                    slot.PointType = grid.PointKey;
        }
        void Edit(int id, Action<NpcShopSlotDef> edit) { if (npc.GetShopSlot(id) is { } slot) edit(slot); }

        var idsByCode = db.Items.Keys.Select(id => (id, code: db.GearCodeOf(id))).Where(x => x.code != null)
            .ToLookup(x => x.code!.Value, x => x.id);
        foreach (var (id, code) in shopGear)
        {
            var up = Upgrades.FirstOrDefault(u => code >= u.Output && code < u.Output + u.Count);
            if (up.Count == 0 || npc.GetShopSlot(id) is not { } slot) continue;
            int input = up.Input + code - up.Output;
            if (!db.Items.TryGetValue($"map_equip_{input}", out var source)) throw new InvalidDataException($"Missing upgrade input {input}");
            slot.ReqEquipmentName = source.Name;
            // Dữ liệu ghi món đầu vào của Phá Quân như một nguyên liệu, nhưng không vật phẩm nào mang tên đó.
            slot.ReqMaterials.RemoveAll(m => m.ItemId.Length == 0 && m.Name == "Vũ khí Tuyệt Thế");
            foreach (string inputId in idsByCode[input]) slot.UpgradeTargets[inputId] = slot.OutputItemId;
        }

        // Ô nhận quà mốc Sư Môn: mỗi nhiệm vụ tính SuMonRules.MilestoneRate điểm mốc, mô tả gốc ghi theo số nhiệm vụ.
        Edit(125, s => s.TooltipBbcode = s.TooltipBbcode
            .Replace("Mỗi 10 tích lũy nhiệm vụ", $"Mỗi nhiệm vụ tính {SuMonRules.MilestoneRate} điểm mốc. Mỗi 10 điểm mốc")
            .Replace("Tích lũy 50 nhiệm vụ", $"Mốc 50 ({SuMonRules.QuestsUntil(new(), 50)} nhiệm vụ)")
            .Replace("Tích lũy 60 nhiệm vụ trở lên", $"Từ mốc 60 ({SuMonRules.QuestsUntil(new(), 60)} nhiệm vụ)"));

        // zbp: mỗi lần mua là một gói.
        foreach (var (id, quantity) in new[] { (10, 10), (11, 10), (12, 1000), (13, 50), (14, 100), (391, 10) })
            Edit(id, s => s.OutputQuantity = quantity);
        Edit(16, s => { s.PriceGold = 9; s.PriceSilver = 900; });

        // zKL: bộ Tướng Quân tốn 12 × FZ, mô tả ghi 160.
        for (int id = 326; id <= 330; id++)
            Edit(id, s => { s.PriceGold = 120; s.TooltipBbcode = s.TooltipBbcode.Replace("160 vàng", "120 vàng"); });
        // zC1: trừ tích lũy Tử Quang Các.
        for (int id = 336; id <= 348; id++)
        {
            int cost = id == 348 ? 20000 : id >= 346 ? 15000 : 10000;
            Edit(id, s => { s.PointType = "tu_quang"; s.PointCost = cost; });
        }

        // z1F: trường thứ hai / ba của mốc hoạt bát còn có Túi Thảo Dược hoặc Bảo Rương Thần Nông, bản xuất bỏ sót.
        foreach (var (id, item) in new[]
            { (115, 355), (116, 355), (117, 355), (118, 356), (119, 356), (120, 356), (121, 357), (538, 357), (539, 362) })
            if (npc.GetShopSlot(id)?.MatchReward is { } reward)
            {
                string? key = db.Sandbox?.Links.FirstOrDefault(l => l.ItemId == item)?.RuntimeId;
                if (key == null || !db.Items.ContainsKey(key)) throw new InvalidDataException($"Missing activity reward {item}");
                reward.Rewards[key] = 1;
            }

        ApplyMounts(Edit);
        ApplyExchanges(Edit);
    }

    // zLg
    private static void ApplyMounts(Action<int, Action<NpcShopSlotDef>> edit)
    {
        edit(39, s => s.MinLevel = 30);
        edit(40, s => s.ReqMaterials = [new() { Name = "Vòng Thái Hư Bát Quái - Chấn", ItemId = "map_item_159", Qty = 1 }]);
        edit(41, s => { s.ReqMaterials = []; s.RequiredClaim = "cs_reward_1"; s.RequiredClaimText = "Cần nhận thưởng Chuyển Sinh 1 trước."; });
        edit(42, s => { s.ReqMaterials = []; s.RequiredClaim = "activity_total_1"; s.RequiredClaimText = "Cần nhận mốc tích lũy hoạt bát đầu tiên trước."; });
        edit(43, s => { s.PointType = "ngan_quy"; s.PointCost = 500_000; });
        edit(44, s => { s.ReqMaterials = []; s.PointType = "lenh_bai_bang"; s.PointCost = 150; });
    }

    private static void ApplyExchanges(Action<int, Action<NpcShopSlotDef>> edit)
    {
        // jpvv: 60 tích lũy đá quý → cấp 5; zzd: 100 điểm sự kiện → cấp 4; 63-05..08: Ngũ Sắc Chi Tinh → cấp 6.
        foreach (var (first, grade, point) in new[] { (634, 5, "da_quy"), (678, 4, "su_kien"), (763, 6, "ngu_sac") })
            for (int type = 1; type <= GemRules.Types; type++)
            {
                int gem = type;
                edit(first + type - 1, s =>
                {
                    s.ActionKind = "gem_exchange";
                    s.OutputItemId = GemRules.Id(gem, grade);
                    s.PointType = point;
                    s.ReqMaterials = [];
                });
            }
        edit(699, s => { s.OutputItemId = ""; s.BranchBookOutput = true; });
        edit(767, s => { s.OutputItemId = "mat_linh_phach"; s.ReqMaterials = []; });
        edit(768, s =>
        {
            s.OutputItemId = EquipmentEnhanceLogic.StoneTinhThachId;
            s.OutputQuantity = 50;
            s.ActionKind = "buy_item";
            s.ReqMaterials = [];
        });
        foreach (int id in NpcServiceExchange.Slots)
            edit(id, s =>
            {
                s.ActionKind = NpcServiceExchange.ActionKind;
                s.OutputItemId = "";
                s.PriceGold = s.PriceSilver = s.PointCost = 0;
                s.PointType = "";
                s.ReqMaterials = [];
            });
    }
}
