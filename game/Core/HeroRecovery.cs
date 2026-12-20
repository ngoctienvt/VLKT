namespace VLKT.Core;

public sealed record RecoveryRate(double Hp, double Mp);

// zoa schedules vNrlu once a second; D33 is applied every fifth callback.
public sealed class HeroRecovery
{
    private double _elapsed;

    public int Advance(double seconds)
    {
        if (!double.IsFinite(seconds) || seconds <= 0) return 0;
        _elapsed += seconds;
        int pulses = (int)Math.Floor((_elapsed + 1e-9) / 5);
        _elapsed -= pulses * 5;
        return pulses;
    }

    public void Tick(CombatEntity hero, CombatStats stats, SandboxData data, double seconds)
    {
        int pulses = Advance(seconds);
        if (!hero.IsAlive) return;
        hero.CurrentHp = Math.Min(hero.CurrentHp, stats.MaxHp);
        hero.CurrentMp = Math.Min(hero.CurrentMp, stats.MaxMp);
        if (pulses == 0) return;
        int branch = KinhMachCatalog.ResolveWc3SectIndex(hero.SectId, hero.Branch);
        var rate = data.Recovery[branch - 1];
        double scale = hero.Level + 100.0 * hero.ChuyenSinh;
        double hp = (rate.Hp * scale + stats.HpRegenPer5s) * (1 + stats.HpRegenPct);
        double mp = (rate.Mp * scale + stats.MpRegenPer5s) * (1 + stats.MpRegenPct);
        hero.CurrentHp = Math.Clamp(hero.CurrentHp + pulses * hp, 0, stats.MaxHp);
        hero.CurrentMp = Math.Clamp(hero.CurrentMp + pulses * mp, 0, stats.MaxMp);
    }
}
