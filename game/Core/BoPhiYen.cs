using System;
using System.Collections.Generic;

namespace VLKT.Core;

/// <summary>
/// Bộ Phi Yên (n0E7): dùng Sinh Thần Cang (vật phẩm JASS 426, z_T) trong Dã Trư Lâm (rect go) để triệu hồi boss ở rect gn,
/// bậc = chuyển sinh người triệu hồi (z_h → z8T). Đứng yên bất tử tới khi đếm Gm 425 → 420 (wKvfu chạy mỗi giây), hết 425 giây thì biến mất.
/// Mỗi thời điểm chỉ một con. Thưởng khi hạ ở nhánh n0E7 của hàm thưởng boss (L101857).
/// </summary>
public static class BoPhiYenRules
{
    public const string UnitId = "n0E7";
    public const int SummonItem = 426;
    public const int LifetimeTicks = 425, UnfreezeTick = 420;
    /// <summary>wKvfu: lần chạy thứ (425 − 420 + 1) thấy Gm == 420 thì bỏ dừng.</summary>
    public const double FrozenSeconds = LifetimeTicks - UnfreezeTick + 1;
    public const double LifetimeSeconds = LifetimeTicks;

    // Rect(23616,-30304,30080,-14304) và Rect(28288,-16416,28672,-15968), toạ độ WC3.
    public const double AreaMinX = 23616, AreaMinY = -30304, AreaMaxX = 30080, AreaMaxY = -14304;
    public const double SpawnX = (28288 + 28672) / 2.0, SpawnY = (-16416 + -15968) / 2.0;

    /// <summary>VeO(cE, go): đứng trong Dã Trư Lâm (toạ độ WC3).</summary>
    public static bool InSummonArea(double wc3X, double wc3Y) =>
        wc3X >= AreaMinX && wc3X <= AreaMaxX && wc3Y >= AreaMinY && wc3Y <= AreaMaxY;

    /// <summary>Thưởng khi hạ, Gd = bậc boss: zC9(150·Gd danh vọng, 3·Gd·Fh bạc, hoạt bát Gd) cho mọi người,
    /// rơi tại chỗ 1 trang bị 8301..8316, 404 (3%) / 403 (15 + 3·Gd %) / 402, và 453.</summary>
    public static WorldBossKillReward Reward(int gd, Random rng)
    {
        int stone = rng.NextDouble() * 100 <= 3 ? 404 : rng.NextDouble() * 100 <= 15 + 3 * gd ? 403 : 402;
        return new WorldBossKillReward
        {
            Party = new WorldBossPartyReward { DanhVong = 150 * gd, Silver = 3L * gd * RepeatableQuestConst.Fh, HoatBat = gd },
            Gear = { new WorldBossDropRange { Min = 0x206D, Max = 0x207C } },
            Items = { new WorldBossDropRange { Min = stone, Max = stone }, new WorldBossDropRange { Min = 453, Max = 453 } },
        };
    }

    /// <summary>Phần riêng người triệu hồi: Thiên Thạch 3·Gd (Xp ô 2), hiệp nghĩa Fh + 200·Gd (Vsg).</summary>
    public static (int thienThach, int hiepNghia) SummonerReward(int gd) => (3 * gd, RepeatableQuestConst.Fh + 200 * gd);
}
