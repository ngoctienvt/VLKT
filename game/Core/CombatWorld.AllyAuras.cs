using System;
using System.Linq;

namespace VLKT.Core;

/// <summary>Hào quang AOae lên đồng minh quanh người mang buff (BuffDefinition.AllyAuraRadius).</summary>
public sealed partial class CombatWorld
{
    /// <summary>Nhịp làm mới hào quang; buff hào quang trên đồng minh sống gấp đôi nhịp nên ra khỏi vùng là mất ngay sau đó.</summary>
    public const double AllyAuraRefresh = 0.25;
    private double _allyAuraTimer;

    private void TickAllyAuras(double dt)
    {
        _allyAuraTimer -= dt;
        if (_allyAuraTimer > 0) return;
        _allyAuraTimer = AllyAuraRefresh;
        var all = AllEntities().Where(e => e.IsAlive).ToList();
        foreach (var holder in all)
        {
            foreach (var b in holder.Buffs.ActiveBuffs.Where(b => b.Def.AllyAuraRadius > 0 && b.Def.AllyAuraStats.Count > 0).ToList())
            {
                var mods = b.Def.Modifiers.Where(m => b.Def.AllyAuraStats.Contains(m.Stat)).ToList();
                if (mods.Count == 0) continue;
                var aura = new BuffDefinition
                {
                    Id = "aura_" + b.Def.Id, Name = b.Def.Name, Duration = AllyAuraRefresh * 2, Dispellable = false,
                    Modifiers = mods.Select(m => m with { Source = "aura_" + b.Def.Id }).ToList()
                };
                foreach (var ally in all)
                {
                    if (ReferenceEquals(ally, holder) || ally.Team != holder.Team) continue;
                    if (ally.Buffs.ActiveBuffs.Any(x => x.Def.Id == b.Def.Id)) continue;
                    if (double.Hypot(ally.X - holder.X, ally.Z - holder.Z) > b.Def.AllyAuraRadius) continue;
                    ally.Buffs.Replace(aura, holder.Id);
                }
            }
        }
    }
}
