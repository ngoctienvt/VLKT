using System.Globalization;

namespace VLKT.Core;

/// <summary>Tên tiếng Việt và cách hiển thị từng chỉ số cho tooltip, cửa sổ Nhân Vật và so sánh trang bị.</summary>
public static class StatLabels
{
    private static readonly CultureInfo Vi = new("vi-VN");

    public static string Name(StatKey k) => k switch
    {
        StatKey.MaxHp => "Sinh lực", StatKey.MaxMp => "Nội lực",
        StatKey.NgoaiCong => "Ngoại công", StatKey.NoiKich => "Nội công",
        StatKey.NgoaiPhong => "Ngoại phòng", StatKey.NoiPhong => "Nội phòng",
        StatKey.TangStNgoaiPct => "Tăng sát thương ngoại", StatKey.TangStNoiPct => "Tăng sát thương nội",
        StatKey.GiamStNgoaiPct => "Giảm sát thương ngoại", StatKey.GiamStNoiPct => "Giảm sát thương nội",
        StatKey.DamageAmplificationPct => "Khuếch đại sát thương gây ra",
        StatKey.BlockChancePct => "Tỉ lệ hóa giải sát thương", StatKey.BlockPct => "Hóa giải sát thương", StatKey.DamageTakenDivPct => "Giảm sát thương nhận vào", StatKey.PoisonTakenReducePct => "Hóa giải sát thương độc", StatKey.SongTimeReducePct => "Rút ngắn nhịp đàn", StatKey.DanceTimeReducePct => "Rút ngắn vũ đạo",
        StatKey.PhaDichPct => "Phá địch", StatKey.VoCuPct => "Vô cụ", StatKey.GiamStPhaiChiuPct => "Giảm sát thương phải chịu", StatKey.MienDichPct => "Miễn dịch sát thương",
        StatKey.HoaGiaiNguHanhPct => "Hóa giải sát thương ngũ hành",
        StatKey.MpRegenPct => "Tỉ lệ nội lực hồi phục",
        StatKey.SlowDurationReducePct => "Giảm thời gian bị chậm",
        StatKey.RootDurationReducePct => "Giảm thời gian bị tê liệt",
        StatKey.TocChayPct => "Tốc độ di chuyển",
        StatKey.TocDanhPct => "Tốc độ đánh",
        StatKey.TocDanh => "Tốc đánh", StatKey.TocChay => "Tốc chạy",
        StatKey.TrietTieuNgoaiPct => "Triệt tiêu ngoại", StatKey.TrietTieuNoiPct => "Triệt tiêu nội",
        StatKey.BaoKich => "Bạo kích", StatKey.PhongThuBaoKich => "Phòng thủ bạo kích",
        StatKey.StBaoKichPct => "Sát thương bạo kích", StatKey.GiamStBaoKichPct => "Giảm sát thương bạo kích",
        StatKey.BoQuaPhongThuBaoKichPct => "Xuyên phòng thủ bạo kích",
        StatKey.NeTranh => "Né tránh", StatKey.ChinhXac => "Chính xác", StatKey.BoQuaNeTranhPct => "Tỉ lệ bỏ qua né tránh",
        StatKey.NeTranhPct => "% né tránh", StatKey.ChinhXacPct => "% chính xác",
        StatKey.BaoKichPct => "% bạo kích", StatKey.PhongThuBaoKichPct => "% phòng thủ bạo kích",
        StatKey.StunDurationReducePct => "Giảm thời gian bị choáng",
        StatKey.SealDurationReducePct => "Giảm thời gian bị điểm huyệt",
        StatKey.ConfuseDurationReducePct => "Giảm thời gian bị hỗn loạn",
        StatKey.ControlDurationReducePct => "Giảm thời gian trạng thái bất lợi",
        StatKey.WoundRateReducePct => "Giảm tỉ lệ bị thọ thương",
        StatKey.SlowRateReducePct => "Giảm tỉ lệ bị chậm",
        StatKey.RootRateReducePct => "Giảm tỉ lệ bị tê liệt",
        StatKey.StunRateReducePct => "Giảm tỉ lệ bị choáng",
        StatKey.SealRateReducePct => "Giảm tỉ lệ bị điểm huyệt",
        StatKey.ConfuseRateReducePct => "Giảm tỉ lệ bị hỗn loạn",
        StatKey.ControlRateReducePct => "Giảm tỉ lệ trạng thái bất lợi",
        StatKey.ControlImmunePct => "Miễn trạng thái bất lợi",
        StatKey.SlowImmunePct => "Miễn làm chậm",
        StatKey.SealImmunePct => "Miễn điểm huyệt",
        StatKey.ConfuseImmunePct => "Miễn hỗn loạn",
        StatKey.DocSat => "Độc sát", StatKey.TiLeDocSatPct => "Tỉ lệ độc sát", StatKey.KhangDocPct => "Kháng độc",
        StatKey.TrapSpeedPct => "Tốc độ đặt bẫy", StatKey.HieuLucThuocPct => "Hiệu lực thuốc", StatKey.TocDoXuatChieuPct => "Tốc độ xuất chiêu",
        StatKey.TiLePhatDongPhuPct => "Tỉ lệ phát động phụ", StatKey.MayMan => "May mắn",
        StatKey.SucManh => "Sức mạnh", StatKey.NoiCong => "Nội công (tiềm năng)",
        StatKey.ThanPhap => "Thân pháp", StatKey.GanCot => "Gân cốt",
        StatKey.MaxHpPct => "Sinh lực tối đa", StatKey.MaxMpPct => "Nội lực tối đa",
        StatKey.ExpBonusPct => "Kinh nghiệm tiêu diệt", StatKey.AmDamagePct => "Sát thương thuộc tính âm",
        StatKey.SectGearSpecial => "Hiệu ứng đặc biệt môn phái", StatKey.SectGearSkillBoost => "Lực tấn công chiêu môn phái", StatKey.ProcDamageBonusPct => "15% tăng sát thương gây ra", StatKey.NgoaiCongProcPct => "10% tăng công kích ngoại công", StatKey.NoiCongProcPct => "10% tăng công kích nội công",
        StatKey.HpRegenPer5s => "Hồi sinh lực / 5 giây", StatKey.MpRegenPer5s => "Hồi nội lực / 5 giây",
        StatKey.AttackBuffDurationPct => "Thời gian hỗ trợ tấn công",
        StatKey.DefenseBuffDurationPct => "Thời gian hỗ trợ phòng thủ",
        StatKey.WoundDurationReducePct => "Giảm thời gian thọ thương",
        StatKey.KnockbackResistPct => "Hóa giải đẩy lùi / kéo lại",
        StatKey.HpPerGanCotBonus => "Sinh lực thêm mỗi điểm gân cốt",
        StatKey.NgoaiDmgPer150SucManhPct => "ST ngoại thêm mỗi 150 sức mạnh",
        StatKey.NoiDmgPer150NoiCongPct => "ST nội thêm mỗi 150 nội công",
        StatKey.HpRegenPct => "Tỉ lệ hồi sinh lực",
        StatKey.ReflectDamagePct => "Phản đòn sát thương kỹ năng",
        StatKey.TakeExtraNgoaiPct => "Chịu thêm sát thương ngoại",
        StatKey.TakeExtraNoiPct => "Chịu thêm sát thương nội", StatKey.TakeExtraPoisonPct => "Chịu thêm độc sát",
        StatKey.ReduceNgoaiDmgOutPct => "Giảm sát thương ngoại gây ra",
        StatKey.ReduceNoiDmgOutPct => "Giảm sát thương nội gây ra",
        StatKey.CritCapBonus => "Giới hạn bạo kích tối đa",
        StatKey.DodgeCapBonus => "Giới hạn né tránh tối đa",
        _ => k.ToString(),
    };

    /// <summary>Giá trị cộng thêm, ví dụ "+120" hoặc "+3,5%". Chỉ số tính theo phần trăm tự nhận biết qua tên (Pct) hoặc cờ.</summary>
    public static string Delta(StatKey k, double value, bool isPercent)
    {
        // Bạo / né / chính xác là số thô như map gốc ("Bạo kích tăng 95"), không phải %.
        bool pct = isPercent || k.ToString().EndsWith("Pct") || k == StatKey.SectGearSkillBoost;
        string sign = value >= 0 ? "+" : "−";
        double abs = System.Math.Abs(value);
        if (!pct) return sign + abs.ToString("#,##0.##", Vi);
        // Extracted modifiers use fractions even when IsPercent is set.
        double shown = isPercent || abs <= 1.0 || k == StatKey.SectGearSkillBoost ? abs * 100 : abs;
        return sign + shown.ToString("0.#", Vi) + "%";
    }

    public static string Line(StatModifier m) => $"{Name(m.Stat)} {Delta(m.Stat, m.Value, m.IsPercent)}";
}
