using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core;

/// <summary>
/// Dược phẩm bổ trợ (map gốc z_X → z_1 / jS61): vật phẩm JASS 325..354, mã loại "Fg-c2" từ Untip của XVAW
/// (325 + 5·(Fg−1) + c2 − 1 cho loại 1..5 cấp 1..5; 350..354 là loại 6..10). Mỗi loại một hiệu ứng tại một thời điểm,
/// loại 5 còn không dùng chung với Tỏa Yêu Chung. Thời hạn 300 giây (loại 5 và 10: 180 giây).
/// </summary>
public static class ElixirRules
{
    public const int First = 325, Last = 354;

    public static string BuffId(int fg) => $"elixir_{fg}";

    /// <summary>(Fg, c2) của vật phẩm JASS, null nếu không phải dược phẩm bổ trợ.</summary>
    public static (int fg, int c2)? Kind(int jassItem) => jassItem switch
    {
        >= First and < 350 => ((jassItem - First) / 5 + 1, (jassItem - First) % 5 + 1),
        >= 350 and <= Last => (jassItem - 344, 1),
        _ => null,
    };

    public static double Seconds(int fg) => fg is 5 or 10 ? 180 : 300;

    /// <summary>z_X: giá trị truyền cho z_1.</summary>
    public static double Value(int fg, int c2) => fg switch
    {
        1 or 3 or 4 => .1 + .05 * c2,
        2 => .03 + .03 * c2,
        5 => .25 + .1 * c2,
        6 or 8 => 120,
        7 => .3,
        9 => .35,
        _ => 0,
    };

    /// <summary>z_1: chỉ số cộng thêm trong thời gian hiệu lực.</summary>
    public static List<StatModifier> Modifiers(int fg, int c2)
    {
        string src = BuffId(fg);
        double v = Value(fg, c2);
        var m = new List<StatModifier>();
        void A(StatKey k, double x) => m.Add(new StatModifier(src, k, x));
        switch (fg)
        {
            case 1: A(StatKey.TangStNgoaiPct, v); A(StatKey.TangStNoiPct, v); break;
            case 2: A(StatKey.MienDichPct, v); break;
            case 3: A(StatKey.MaxHpPct, v); A(StatKey.MaxMpPct, v); break;
            case 4: A(StatKey.TiLeDocSatPct, v); break;
            case 5: A(StatKey.AmDamagePct, v); break;
            case 6: A(StatKey.TocDanh, v); break;
            case 7: A(StatKey.TocDoXuatChieuPct, v); break;
            case 8: A(StatKey.TocChay, v); break;
            case 9: A(StatKey.ControlDurationReducePct, v); break;
            case 10: A(StatKey.NeTranh, 800); A(StatKey.ChinhXac, 800); A(StatKey.BaoKich, 80); break;
        }
        return m;
    }

    public static BuffDefinition Buff(int fg, int c2, string itemName) => new()
    {
        Id = BuffId(fg), Name = itemName, Duration = Seconds(fg), Dispellable = false,
        Modifiers = Modifiers(fg, c2),
    };

    /// <summary>z_X: dùng thuốc; trả về thông báo và có tiêu hao vật phẩm hay không.</summary>
    public static (bool used, string msg) Use(BuffManager buffs, int jassItem, string itemName)
    {
        if (Kind(jassItem) is not var (fg, c2)) return (false, "");
        bool busy = buffs.ActiveBuffs.Any(b => b.Def.Id == BuffId(fg))
            || (fg == 5 && buffs.ActiveBuffs.Any(b => b.Def.Id == EventNpcRules.ToaYeuChungBuffId));
        if (busy) return (false, "Dược phẩm vẫn còn hiệu quả!");
        buffs.Replace(Buff(fg, c2, itemName), "");
        return (true, $"Sử dụng {itemName}");
    }
}
