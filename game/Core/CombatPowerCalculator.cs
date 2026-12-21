namespace VLKT.Core;

/// <summary>Công thức lực chiến hiển thị trên HUD (trước đây nằm trong GameHud.RefreshStats).</summary>
public static class CombatPowerCalculator
{
    public static long Calculate(CombatStats st, ProgressionState progression)
        => Calculate(st, progression.ChuyenSinh) + progression.MatTichPower + progression.CompanionTraining.Power;

    public static long Calculate(CombatStats st, int chuyenSinh)
        => (long)(st.MaxHp * 0.12
                  + (st.NgoaiCong + st.NoiKich) * 3.5
                  + (st.NgoaiPhong + st.NoiPhong) * 12
                  + chuyenSinh * 2500);
}
