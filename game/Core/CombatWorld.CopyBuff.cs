using System;
using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core;

/// <summary>Một nguồn buff có thể học trộm: nhánh (B2) và kỹ năng buff của nhánh đó.</summary>
public sealed class CopyBuffSource
{
    public string SectId { get; set; } = "";
    public string Branch { get; set; } = "";
    public string SkillId { get; set; } = "";
}

/// <summary>
/// CBB Thâu Long Chuyển Phụng (zB0/zBw/zw2): đồng đội anh hùng đầu tiên trong Radius thuộc nhánh có trong Sources
/// thì học buff của nhánh đó, không thì ngẫu nhiên 1 trong Sources. Cấp buff = min(cấp chiêu, LevelCap), thời gian
/// DurationBase + DurationPerLevel × cấp chiêu, chỉ lên người thi triển.
/// </summary>
public sealed class CopyBuffDef
{
    public double Radius { get; set; } = 400 / 64.0;
    public int LevelCap { get; set; } = 8;
    public double DurationBase { get; set; } = 10;
    public double DurationPerLevel { get; set; } = 2;
    public List<CopyBuffSource> Sources { get; set; } = new();
}

public sealed partial class SkillEffectDef
{
    public CopyBuffDef? CopyBuff { get; set; }
}

public sealed partial class CombatWorld
{
    private void ApplyCopiedBuff(CombatEntity caster, CopyBuffDef cb, SkillCastResult res)
    {
        if (cb.Sources.Count == 0) return;
        int idx = Rng.Next(cb.Sources.Count);
        var ally = AllEntities().FirstOrDefault(e => e.IsAlive && e.IsPlayer && e.Team == caster.Team && !ReferenceEquals(e, caster)
            && double.Hypot(e.X - caster.X, e.Z - caster.Z) <= cb.Radius);
        if (ally != null)
        {
            int i = cb.Sources.FindIndex(s => s.SectId == ally.SectId && s.Branch == ally.Branch);
            if (i >= 0) idx = i;
        }
        if (!Catalog.TryGetValue(cb.Sources[idx].SkillId, out var sk)) return;
        var eff = sk.Effects.FirstOrDefault(e => e.Kind == SkillEffectKind.ApplyBuff && e.Buff != null);
        if (eff == null) return;
        var b = CloneBuff(LeveledBuff(caster, eff, Math.Min(cb.LevelCap, res.Level)));
        b.Duration = cb.DurationBase + cb.DurationPerLevel * res.Level;
        caster.Buffs.Replace(b, caster.Id);
        RaiseBuffGiven(caster, b, res);
    }
}
