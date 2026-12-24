// Sinh từ JASS: hàm khảm yếu quyết theo B2 (zqW → W9 / qd, zqu → uO / qo cao cấp).
// Chỉ số cộng khi khảm (z8m / z8C / z8A ...), giãn cách đặt lại (BlzSetUnitAbilityCooldown = gốc − giá trị).
// NDTH ô 4 (sRvk) tự triệt tiêu (−wE rồi +wE) nên không có dòng nào.
using System.Collections.Generic;

namespace VLKT.Core;

public static partial class YeuQuyetData
{
    /// <summary>B2 → hiệu lực lúc khảm: chỉ số (giá trị × Scale) hoặc giãn cách ô kỹ năng = gốc − giá trị.</summary>
    public static readonly IReadOnlyDictionary<int, YeuQuyetEquip[]> EquipByB2 = new Dictionary<int, YeuQuyetEquip[]>
    {
        [1] = new YeuQuyetEquip[]
        {
            new(2, false, default, 0) { MaxNoKhi = true }, // tjtpe / gyvv / ofq32: Sne < 10 + qd (không nằm trong hàm khảm)
            new(6, false, StatKey.BoQuaNeTranhPct, 1), // wg
            new(9, false, StatKey.NgoaiPhong, 1), // z8C
            new(9, false, StatKey.NoiPhong, 1), // z8A
            new(4, false, StatKey.HpRegenPct, 0.01), // Oz
            new(4, false, StatKey.MpRegenPct, 0.01), // OL
            new(4, true, StatKey.NoiCong, 1), // z8Y
            new(9, true, StatKey.ControlRateReducePct, 0.01), // Xz
        },
        [2] = new YeuQuyetEquip[]
        {
            new(3, false, StatKey.HpRegenPct, 0.01), // Oz
            new(3, false, StatKey.MpRegenPct, 0.01), // OL
            YeuQuyetEquip.Cooldown(9, false, 9, 120),
            YeuQuyetEquip.Cooldown(10, false, 10, 13),
            new(3, true, StatKey.NoiCong, 1), // z8Y
            YeuQuyetEquip.Cooldown(4, true, 4, 15),
            YeuQuyetEquip.Cooldown(6, true, 6, 15),
            new(7, true, StatKey.ControlRateReducePct, 0.01), // Xz
        },
        [3] = new YeuQuyetEquip[]
        {
            new(2, false, StatKey.NgoaiCong, 1), // z8M
            new(5, false, StatKey.NgoaiPhong, 1), // z8C
            new(5, false, StatKey.NoiPhong, 1), // z8A
            YeuQuyetEquip.Cooldown(7, false, 7, 20),
            new(2, true, StatKey.TangStNgoaiPct, 0.01), // Bc
            new(5, true, StatKey.NeTranh, 1), // ED
        },
        [4] = new YeuQuyetEquip[]
        {
            new(2, false, StatKey.TocDoXuatChieuPct, 0.01), // Bu
            new(2, true, StatKey.TangStNgoaiPct, 0.01), // Bc
            new(12, true, StatKey.MaxHpPct, 0.01), // z8u
            new(12, true, StatKey.MaxMpPct, 0.01), // z8P
        },
        [5] = new YeuQuyetEquip[]
        {
            new(4, false, StatKey.AttackBuffDurationPct, 0.01), // oe
            new(4, false, StatKey.DefenseBuffDurationPct, 0.01), // X6
            new(5, false, StatKey.HieuLucThuocPct, 0.01), // Bt
            new(6, false, StatKey.SucManh, 1), // z8t
            new(6, false, StatKey.NoiCong, 1), // z8Y
            new(6, false, StatKey.ThanPhap, 1), // z8Z
            new(6, false, StatKey.GanCot, 1), // z8k
            YeuQuyetEquip.Cooldown(7, false, 7, 15),
            YeuQuyetEquip.Cooldown(12, false, 12, 30),
            new(4, true, StatKey.TocDoXuatChieuPct, 0.01), // Bu
            new(5, true, StatKey.NoiKich, 1), // z8I
        },
        [6] = new YeuQuyetEquip[]
        {
            new(5, false, StatKey.MaxHpPct, 0.01), // z8u
            new(7, false, StatKey.TocChay, 1), // z8K
            new(3, true, StatKey.NoiKich, 1), // z8I
            new(7, true, StatKey.WoundDurationReducePct, 0.01), // EE
            new(7, true, StatKey.RootDurationReducePct, 0.01), // Em
            new(7, true, StatKey.SlowDurationReducePct, 0.01), // Ed
            new(8, true, StatKey.BoQuaNeTranhPct, 1), // wg
            new(8, false, StatKey.TiLePhatDongPhuPct, 0.01), // KP += qd (điểm % phát động)
        },
        [7] = new YeuQuyetEquip[]
        {
            YeuQuyetEquip.Cooldown(3, false, 3, 10),
            new(6, false, StatKey.SlowImmunePct, 1), // MW
            new(6, false, StatKey.ConfuseImmunePct, 1), // WH
            new(12, false, StatKey.MaxMp, 1), // z8v
            YeuQuyetEquip.Cooldown(5, true, 5, 20),
        },
        [8] = new YeuQuyetEquip[]
        {
            new(3, false, StatKey.StBaoKichPct, 0.01), // E7
            new(6, false, StatKey.SlowDurationReducePct, 0.01), // Ed
            new(6, false, StatKey.SlowRateReducePct, 0.01), // wF
            new(7, false, StatKey.DodgeCapBonus, 1), // Dtc
            YeuQuyetEquip.Cooldown(10, false, 10, 20),
            new(7, true, StatKey.SlowDurationReducePct, 0.01), // Ed
            new(7, true, StatKey.ConfuseDurationReducePct, 0.01), // wB
            new(7, true, StatKey.SlowRateReducePct, 0.01), // wF
            new(7, true, StatKey.ConfuseRateReducePct, 0.01), // wO
        },
        [9] = new YeuQuyetEquip[]
        {
            new(2, false, StatKey.BoQuaNeTranhPct, 1), // wg
            new(6, false, StatKey.TiLeDocSatPct, 0.01), // OO
            new(2, true, StatKey.NgoaiCong, 1), // z8M
            new(6, true, StatKey.TiLeDocSatPct, 0.01), // OO
        },
        [10] = new YeuQuyetEquip[]
        {
            YeuQuyetEquip.Cooldown(4, false, 4, 30),
            YeuQuyetEquip.Cooldown(7, false, 7, 15),
            new(9, false, StatKey.TocChay, 1), // z8K
            new(2, true, StatKey.NgoaiCong, 1), // z8M
            new(6, true, StatKey.MaxHpPct, 0.01), // z8u
            YeuQuyetEquip.Cooldown(8, true, 8, 60),
            new(9, true, StatKey.BoQuaNeTranhPct, 1), // wg
        },
        [11] = new YeuQuyetEquip[]
        {
            new(2, false, StatKey.TocDanh, 1), // z8X
            YeuQuyetEquip.Cooldown(4, false, 4, 30),
            YeuQuyetEquip.Cooldown(7, false, 7, 120),
            new(9, false, StatKey.TocChay, 1), // z8K
            YeuQuyetEquip.Cooldown(12, false, 12, 240),
            new(2, true, StatKey.NgoaiCong, 1), // z8M
            new(6, true, StatKey.MaxHpPct, 0.01), // z8u
            YeuQuyetEquip.Cooldown(8, true, 8, 60),
            new(9, true, StatKey.BoQuaNeTranhPct, 1), // wg
        },
        [12] = new YeuQuyetEquip[]
        {
            new(3, false, StatKey.DocSat, 1), // Ot
            YeuQuyetEquip.Cooldown(12, false, 12, 90),
            new(3, true, StatKey.TangStNgoaiPct, 0.01), // Bc
            new(3, true, StatKey.TangStNoiPct, 0.01), // Bw
            new(6, true, StatKey.TocDoXuatChieuPct, 0.01), // Bu
        },
        [13] = new YeuQuyetEquip[]
        {
            YeuQuyetEquip.Cooldown(10, false, 10, 90),
            YeuQuyetEquip.Cooldown(9, false, 9, 12),
            new(12, true, StatKey.TangStNoiPct, 0.01), // Bw
        },
        [14] = new YeuQuyetEquip[]
        {
            new(2, false, StatKey.ChinhXac, 1), // E6
            new(9, false, StatKey.NgoaiPhong, 1), // z8C
            new(9, false, StatKey.NoiPhong, 1), // z8A
            new(12, false, StatKey.ControlImmunePct, 1), // fT
            new(2, true, StatKey.TangStNgoaiPct, 0.01), // Bc
            new(9, true, StatKey.ControlRateReducePct, 0.01), // Xz
            new(12, true, StatKey.GiamStBaoKichPct, 0.01), // EV
        },
        [15] = new YeuQuyetEquip[]
        {
            new(2, false, StatKey.NoiKich, 1), // z8I
            new(4, false, StatKey.ChinhXacPct, 0.01), // Od
            new(9, false, StatKey.RootRateReducePct, 0.01), // wc
            new(9, false, StatKey.SlowRateReducePct, 0.01), // wF
            YeuQuyetEquip.Cooldown(10, false, 10, 9),
            YeuQuyetEquip.Cooldown(11, false, 11, 8),
            YeuQuyetEquip.Cooldown(12, false, 12, 60),
            new(4, true, StatKey.BaoKich, 1), // ES
            YeuQuyetEquip.Cooldown(6, true, 6, 20),
            new(9, true, StatKey.MaxHpPct, 0.01), // z8u
        },
        [16] = new YeuQuyetEquip[]
        {
            YeuQuyetEquip.Cooldown(5, false, 5, 10),
            new(6, false, StatKey.DanceTimeReducePct, 0.01), // DI9
            YeuQuyetEquip.Cooldown(12, false, 12, 15),
            new(2, true, StatKey.ThanPhap, 1), // z8Z
            new(4, true, StatKey.TangStNgoaiPct, 0.01), // Bc
        },
        [17] = new YeuQuyetEquip[]
        {
            YeuQuyetEquip.Cooldown(2, false, 2, 10),
            YeuQuyetEquip.Cooldown(5, false, 5, 90),
            new(6, false, StatKey.ConfuseRateReducePct, 0.01), // wO
            new(9, false, StatKey.RootDurationReducePct, 0.01), // Em
            new(12, false, StatKey.NgoaiPhong, 1), // z8C
            new(12, false, StatKey.NoiPhong, 1), // z8A
            new(4, true, StatKey.VoCuPct, 0.01), // co
            new(6, true, StatKey.TocChay, 1), // z8K
            new(9, true, StatKey.StunDurationReducePct, 0.01), // EB
        },
        [18] = new YeuQuyetEquip[]
        {
            YeuQuyetEquip.Cooldown(6, false, 6, 60),
            YeuQuyetEquip.Cooldown(11, false, 11, 6.5),
            YeuQuyetEquip.Cooldown(9, false, 9, 90),
            new(7, false, StatKey.BaoKich, 1), // ES
            new(3, true, StatKey.ChinhXac, 1), // E6
            new(7, true, StatKey.StBaoKichPct, 0.01), // E7
        },
        [19] = new YeuQuyetEquip[]
        {
            new(2, false, default, 0) { MaxNoKhi = true }, // zBA: DyD ≤ 10 + qd (không nằm trong hàm khảm)
            YeuQuyetEquip.Cooldown(6, false, 6, 45),
            new(2, true, StatKey.ChinhXacPct, 1), // Od
            new(12, true, StatKey.NgoaiCong, 1), // z8M
        },
    };
}
