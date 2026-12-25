using System;
using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core;

/// <summary>
/// Các ô lưới NPC không bán vật phẩm: đổi quẻ Bát Quái (zK0), quà theo mốc (zCu), Học Kỵ Thuật (zL2), Mật Thám đưa đường (zbN).
/// Bản gốc giới hạn số lần đổi quẻ và di chuyển trong mỗi trận; ở đây không giới hạn.
/// </summary>
public static class NpcServiceExchange
{
    public const string ActionKind = "npc_service";
    public const int KyThuatSlot = 563, KyThuatGold = 500, FirstScoutSlot = 566, LastScoutSlot = 575;
    private const int FirstRing = 153, RingCount = 8;
    private const int Fh = RepeatableQuestConst.Fh, DF = EventItemRules.DF;

    public static readonly IReadOnlyList<int> Slots =
        new[] { 67, 68, 69, 107, KyThuatSlot, 565, 761, 762 }.Concat(Enumerable.Range(76, 7)).Concat(Enumerable.Range(FirstScoutSlot, 10)).ToArray();

    public static bool IsRing(int slot) => slot is >= 76 and <= 82 or 107;
    public static bool IsGift(int slot) => slot is 67 or 68 or 69 or 565 or 761 or 762;
    public static bool IsScout(int slot) => slot is >= FirstScoutSlot and <= LastScoutSlot;

    // ----- zK0 -----
    /// <summary>Ô cửa hàng → quẻ 1..8 (Càn, Khôn, Khảm, Đoài, Cấn, Ly, Chấn, Tốn).</summary>
    public static int RingOf(int slot) => slot switch { >= 76 and <= 81 => slot - 75, 107 => 7, 82 => 8, _ => 0 };

    public static RepeatableResult ExchangeRing(RepeatableQuestEnv env, int slot)
    {
        int ring = RingOf(slot);
        if (ring == 0 || env.ResolveItem(FirstRing + ring - 1) is not { } id) { env.Say("Không xác định được quẻ cần đổi."); return env.Done(false); }
        if (!TakeRing(env, id)) { env.Say("Không có Vòng Thái Hư Bát Quái này!"); return env.Done(false); }
        switch (ring)
        {
            case 1: env.ReturnBac(5L * Fh); env.Say("Nhận được 5 vàng!"); break;
            case 2: EventItemRules.GiveChanKhi(env.Prog, 3000); env.Say($"Nhận được {UiTextFormatter.Number(PointRate.Of(3000))} chân khí!"); break;
            case 3: EventItemRules.GiveStone(env, 2, 3); env.Say("Nhận được 3 Thiên Thạch!"); break;
            case 4: env.GiveExp(2L * DF); env.Say($"Nhận được {ExperienceRate.Of(20)} vạn kinh nghiệm!"); break;
            case 5:
                string got = env.ResolveItem(FirstRing + env.Rng.Next(RingCount))!;
                string key = RingKey(got);
                env.Prog.CraftResources[key] = env.Prog.CraftResources.GetValueOrDefault(key) + 1;
                env.Say("Nhận được ngẫu nhiên 1 Vòng Thái Hư Bát Quái!");
                break;
            case 6: env.GiveItem(env.Rng.Next(162, 165)); env.Say("Nhận được 1 nguyên liệu quý!"); break;
            case 7: env.GiveItem(194); env.Say("Nhận được Trứng Linh Thú - Sơ Cấp!"); break;
            case 8: env.Say($"Nhận được {UiTextFormatter.Number(env.Prog.EarnPoint("cong_trang", Fh))} công trạng!"); break;
        }
        return env.Done();
    }

    private static string RingKey(string id) => "bat-quai:" + id;

    /// <summary>Số vòng của quẻ ở ô này, gồm kho riêng và vòng còn trong túi.</summary>
    public static int RingCountOf(ProgressionState p, Inventory inv, int slot)
    {
        string id = $"map_item_{FirstRing + RingOf(slot) - 1}";
        return p.CraftResources.GetValueOrDefault(RingKey(id)) + inv.Bag.Where(i => i.ItemId == id).Sum(i => i.Quantity);
    }

    /// <summary>Vòng nằm ở kho riêng (SSr); save cũ còn vòng trong túi thì dùng sau.</summary>
    private static bool TakeRing(RepeatableQuestEnv env, string id)
    {
        int stock = env.Prog.CraftResources.GetValueOrDefault(RingKey(id));
        if (stock <= 0) return env.Inv.RemoveItem(id, 1);
        env.Prog.CraftResources[RingKey(id)] = stock - 1;
        return true;
    }

    // ----- zCu -----
    public const int GiftPower = 76700, GiftSuMonQuests = 100;
    private static string GiftKey(int slot) => $"npc_gift_{slot}";

    public static RepeatableResult ClaimGift(RepeatableQuestEnv env, int slot, bool questsDone, long power)
    {
        var p = env.Prog;
        if (p.ClaimedRewards.Contains(GiftKey(slot))) { env.Say("Bạn đã nhận phần thưởng này rồi!"); return env.Done(false); }
        if (slot is 68 or 69 && !p.ClaimedRewards.Contains(GiftKey(slot - 1)))
        { env.Say(slot == 68 ? "Hãy nhận Gói Quà Tân Tú trước!" : "Hãy nhận Gói Quà Trưởng Thành trước!"); return env.Done(false); }
        long activity = Math.Max(p.TotalHoatBat, p.HoatBat);
        string? missing = slot switch
        {
            67 when p.ChuyenSinh == 0 && env.Hero.Level < 50 => "Cần đạt cấp 50!",
            68 when p.ChuyenSinh < 2 || activity < 10_000 => "Cần Chuyển Sinh 2 và tích lũy 10.000 hoạt bát!",
            69 when p.ChuyenSinh < 5 || activity < 20_000 => "Cần Chuyển Sinh 5 và tích lũy 20.000 hoạt bát!",
            565 when p.Repeatable.SuMonPoints < GiftSuMonQuests => $"Cần tích lũy {GiftSuMonQuests} nhiệm vụ sư môn (có {p.Repeatable.SuMonPoints})!",
            761 when !questsDone => "Chưa hoàn thành tất cả nhiệm vụ.",
            762 when power <= GiftPower => $"Lực chiến chưa đạt yêu cầu ({power:N0}/{GiftPower:N0}).",
            _ => null,
        };
        if (missing != null) { env.Say(missing); return env.Done(false); }
        p.ClaimedRewards.Add(GiftKey(slot));
        switch (slot)
        {
            case 67:
                env.GiveBac(30L * Fh);
                env.GiveItem(136);
                env.Say($"Nhận Gói Quà Tân Tú: {GoldRate.Of(30)} vàng, 1 Hạt Giống Tứ Linh, {p.EarnPoint("hiep_nghia", 100)} cống hiến bang!");
                break;
            case 68: GiveLarge(300, 200_000, 60_000); env.Say($"Nhận Gói Quà Trưởng Thành: {GoldRate.Of(300)} vàng, {UiTextFormatter.Number(PointRate.Of(200_000))} chân khí, ngân quỹ bang +60.000!"); break;
            case 69: GiveLarge(600, 400_000, 100_000); env.Say($"Nhận Gói Quà Lịch Luyện: {GoldRate.Of(600)} vàng, {UiTextFormatter.Number(PointRate.Of(400_000))} chân khí, ngân quỹ bang +100.000!"); break;
            case 565: env.GiveItem(193, 10); env.Say("Nhận được 10 Tu Chân Yếu Quyết!"); break;
            default: env.GiveItem(493); env.GiveItem(494); env.Say("Nhận được 1 Hồi Tiên Đơn và 1 Linh Phách Đơn!"); break;
        }
        return env.Done();

        void GiveLarge(int gold, int chanKhi, int fund)
        {
            env.GiveBac((long)gold * Fh);
            EventItemRules.GiveChanKhi(p, chanKhi);
            p.AddPoint("ngan_quy", fund);
        }
    }

    /// <summary>be64 (Vân Du Chân Nhân, "Nhận Đồng Hành"): danh vọng đủ 10.000 thì tặng 1 Trứng Linh Thú sơ cấp, mỗi nhân vật một lần.</summary>
    public const int CompanionGiftSlot = 43, CompanionGiftDanhVong = 10_000;
    public static RepeatableResult ClaimCompanionEgg(RepeatableQuestEnv env)
    {
        string key = GiftKey(CompanionGiftSlot);
        if (env.Prog.DanhVong < CompanionGiftDanhVong) { env.Say($"Danh vọng chưa đạt yêu cầu ({env.Prog.DanhVong:N0}/{CompanionGiftDanhVong:N0})!"); return env.Done(false); }
        if (env.Prog.ClaimedRewards.Contains(key)) { env.Say("Mỗi nhân vật chỉ có thể nhận 1 lần!"); return env.Done(false); }
        if (!env.GiveItem(194)) { env.Say("Không tìm thấy Trứng Linh Thú."); return env.Done(false); }
        env.Prog.ClaimedRewards.Add(key);
        env.Say("Bạn nhận được Trứng Linh Thú - Sơ Cấp!");
        return env.Done();
    }

    /// <summary>Dòng trạng thái dưới lựa chọn "Nhận Đồng Hành": đã nhận, đủ điều kiện hay còn thiếu bao nhiêu danh vọng.</summary>
    public static string CompanionEggStatus(ProgressionState p) =>
        p.ClaimedRewards.Contains(GiftKey(CompanionGiftSlot)) ? "Nhân vật này đã nhận trứng."
        : p.DanhVong >= CompanionGiftDanhVong ? "Đủ danh vọng, bấm để nhận trứng."
        : $"Danh vọng hiện có {p.DanhVong:N0}/{CompanionGiftDanhVong:N0}, còn thiếu {CompanionGiftDanhVong - p.DanhVong:N0}.";

    /// <summary>ctm8r: mọi chuỗi nhiệm vụ đều tới bước cuối.</summary>
    public static bool AllQuestsDone(ProgressionState p, StoryQuestCatalog? story) => story is { Chains.Count: > 0 }
        && story.Chains.All(c => StoryQuestRules.GetStep(p, c.Key) >= c.Value.Steps);

    // ----- zL2 -----
    public static int KyThuatMax(ProgressionState p) => 1 + p.ChuyenSinh;

    public static RepeatableResult LearnKyThuat(RepeatableQuestEnv env, bool mounted)
    {
        if (mounted) { env.Say("Cần xuống ngựa để học kỹ năng!"); return env.Done(false); }
        if (env.Prog.KyThuat >= KyThuatMax(env.Prog))
        { env.Say($"Bạn chỉ có thể tăng tối đa {50 * KyThuatMax(env.Prog)} tốc độ di chuyển!"); return env.Done(false); }
        if (!env.SpendBac((long)KyThuatGold * Fh)) { env.Say("Không đủ ngân lượng!"); return env.Done(false); }
        env.Prog.KyThuat++;
        env.Say($"Bạn đã học Kỵ Thuật tăng thêm {env.Prog.KyThuat * 50} tốc độ di chuyển khi cưỡi ngựa!");
        return env.Done();
    }

    /// <summary>struct991.f8: +50 tốc chạy mỗi lần học, Dương Môn +30.</summary>
    public static int KyThuatSpeed(ProgressionState p, bool duongMon) => p.KyThuat * (duongMon ? 30 : 50);

    // ----- zbN -----
    public static long ScoutCost(ProgressionState p) => Fh + 500L * p.ChuyenSinh;

    private static readonly (string Name, double MinX, double MinY, double MaxX, double MaxY)[] ScoutAreas =
    {
        ("Giang Tân Thôn", -28512, -11104, -28160, -10752),
        ("Phục Ngưu Sơn", 6272, -17248, 6624, -16896),
        ("Kiếm Môn Quan", 13376, -18944, 13728, -18560),
        ("Đại Thảo Nguyên", 4832, -28928, 5312, -28384),
        ("Tây Song Bản Nạp Bắc", -10720, -8384, -10368, -8032),
        ("Tây Song Bản Nạp Nam", -3552, -3776, -3200, -3424),
        ("Lương Sơn Bạc", 28672, -15232, 29056, -14880),
        ("Ngũ Độc Mê Cung", 28832, -5760, 29184, -5408),
        ("Phong Đô Quỷ Thành", -21248, -9536, -20576, -8672),
        ("Chân Núi Thiếu Lâm", -9568, -29984, -9216, -29632),
    };

    public static XaPhuTeleport.Destination? ScoutDestination(int slot)
    {
        if (!IsScout(slot)) return null;
        var a = ScoutAreas[slot - FirstScoutSlot];
        return new(a.Name, "toan_map", [WorldLayout.Map((a.MinX + a.MaxX) / 128, -(a.MinY + a.MaxY) / 128)], XaPhuTeleport.NoGates);
    }
}
