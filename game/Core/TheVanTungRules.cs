using System;

namespace VLKT.Core;

/// <summary>
/// Thể Vân Tung (Kinh Mạch Nhâm 15 của Võ Đang Bát, map gốc kccz4/zq3 Fg==15 B2==8: UnitAddAbility XQX4).
/// Bộ xử lý sát thương: người mang XQX4 mỗi lần nhận sát thương gọi zBm: +R2I(.01 × Nx[15] × né tránh hiện có) né tránh trong 5s,
/// mỗi lần là một lượt riêng (cộng dồn, lượt sau tính trên né tránh đã tăng).
/// </summary>
public static class TheVanTungRules
{
    public const string BuffId = "the_van_tung_km";
    public const int SectIndex = 8;
    public const double Seconds = 5;

    public static void OnDamaged(CombatEntity victim)
    {
        double nx = victim.MatTich.Gate("Nx15");
        if (nx <= 0 || !victim.IsPlayer) return;
        if (KinhMachCatalog.ResolveWc3SectIndex(victim.SectId, victim.Branch) != SectIndex) return;
        double add = Math.Truncate(0.01 * nx * victim.GetEffectiveStats().NeTranh);
        if (add <= 0) return;
        victim.Buffs.Apply(new BuffDefinition
        {
            Id = BuffId, Name = "Thể Vân Tung", Duration = Seconds, IndependentInstances = true, Dispellable = false,
            Modifiers = { new StatModifier(BuffId, StatKey.NeTranh, add) },
        }, victim.Id);
    }
}
