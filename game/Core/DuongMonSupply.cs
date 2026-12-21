namespace VLKT.Core;

/// <summary>
/// Đường Môn Ám Khí (map gốc zxj ô 1 → VuL → gusot/jns0v): học kỹ năng ô 1 thì cứ 15 giây
/// nhận (cấp ô 1 + 6) ám khí và (cấp ô 1 / 2 + 1) Cơ Quan (bI/bM đếm theo nửa/phần ba vật phẩm).
/// </summary>
public static class DuongMonSupply
{
    public const double IntervalSeconds = 15;
    public const string SkillId = "duong_mon_01", AmKhiItem = "orig_14_am_khi", CoQuanItem = "orig_13_co_quan";

    public static (int AmKhi, int CoQuan) Grant(int slot1Level) => slot1Level <= 0 ? (0, 0) : (slot1Level + 6, slot1Level / 2 + 1);

    /// <summary>Cộng dồn thời gian; mỗi đủ 15s thì phát một lượt vào túi. Trả số lượt đã phát.</summary>
    public static int Tick(CombatEntity hero, ref double clock, double dt)
    {
        int lv = hero.SkillLevels.GetValueOrDefault(SkillId, 0);
        if (lv <= 0 || hero.Inventory == null) { clock = 0; return 0; }
        clock += dt;
        int n = 0;
        while (clock >= IntervalSeconds)
        {
            clock -= IntervalSeconds;
            var (a, c) = Grant(lv);
            hero.Inventory.AddItem(AmKhiItem, a);
            hero.Inventory.AddItem(CoQuanItem, c);
            n++;
        }
        return n;
    }
}
