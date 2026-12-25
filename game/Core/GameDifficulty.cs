using System;
using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core;

/// <summary>
/// Chế độ chơi của cả phòng, chọn lúc mở phòng (hộp thoại "Chọn độ khó" tg8dr). Khác map gốc: không khoá save theo chế độ.
/// </summary>
/// <param name="DealtMult">lQpff: hệ số sát thương nhân vật gây lên quái.</param>
/// <param name="TakenMult">wGrvi: hệ số sát thương nhân vật nhận.</param>
/// <param name="ExpPerTeammate">rm6o: phần kinh nghiệm nhiệm vụ và thưởng (Vs8) thêm cho mỗi đồng đội trong phòng. Hạ quái (Vs7) không có.</param>
public sealed record GameDifficulty(string Id, string Name, double DealtMult, double TakenMult, double ExpPerTeammate)
{
    public static readonly GameDifficulty TanThu = new("tan_thu", "Tân Thủ", 1.3, 0.65, 0);
    public static readonly GameDifficulty HiepKhach = new("hiep_khach", "Hiệp Khách", 1.0, 1.0, 0);
    public static readonly GameDifficulty AnhHung = new("anh_hung", "Anh Hùng", 0.5, 1.35, 0.10);
    public static readonly GameDifficulty TongSu = new("tong_su", "Tông Sư", 0.3, 1.5, 0.15);

    /// <summary>Theo thứ tự nút trong map gốc.</summary>
    public static IReadOnlyList<GameDifficulty> All { get; } = new[] { TanThu, HiepKhach, AnhHung, TongSu };

    /// <summary>Tra theo mã; mã lạ hoặc rỗng thì về Hiệp Khách.</summary>
    public static GameDifficulty Find(string? id) => All.FirstOrDefault(d => d.Id == id) ?? HiepKhach;

    /// <summary>eKg3: nhân vật đánh quái luôn chỉ gây 60%, ở mọi chế độ.</summary>
    public const double HeroDealtBase = 0.6;
    /// <summary>zqd: nhân vật luôn chỉ nhận 75%, ở mọi chế độ.</summary>
    public const double HeroTakenBase = 0.75;

    /// <summary>zqd (so cy hai bên): quái hơn nhân vật 1 chuyển sinh thì còn 50% sát thương, hơn từ 2 thì còn 1%.</summary>
    public static double RebirthGapMult(int heroCs, int mobCs) => (mobCs - heroCs) switch { <= 0 => 1.0, 1 => 0.5, _ => 0.01 };

    /// <summary>zqd: nhân vật bị đánh thì nhân phần nhận; nhân vật đánh quái thì nhân phần gây. Thú tự đánh thường không phải nhân vật nên giữ nguyên.</summary>
    public double DamageMult(CombatEntity? attacker, CombatEntity victim)
        => victim.IsPlayer ? HeroTakenBase * TakenMult
            : attacker is { IsPlayer: true } ? HeroDealtBase * DealtMult * RebirthGapMult(attacker.ChuyenSinh, victim.ChuyenSinh)
            : 1.0;

    /// <summary>Đòn phản của người bị đánh (S6L) theo chế độ, khi người đó là nhân vật. Chưa gồm eKg3 và không xét chênh chuyển sinh.</summary>
    public double ReflectMult(CombatEntity defender) => defender.IsPlayer ? DealtMult : 1.0;

    /// <summary>Hệ số kinh nghiệm nhiệm vụ và thưởng khi phòng có <paramref name="players"/> người.</summary>
    public double ExpMult(int players) => 1.0 + ExpPerTeammate * Math.Max(0, players - 1);

    /// <summary>Tóm tắt cho người chơi.</summary>
    public string Summary => $"Gây {DealtMult * 100:0}% sát thương, nhận {TakenMult * 100:0}% sát thương."
        + (ExpPerTeammate > 0 ? $" Mỗi đồng đội thêm {ExpPerTeammate * 100:0}% kinh nghiệm nhiệm vụ và thưởng." : "");
}
