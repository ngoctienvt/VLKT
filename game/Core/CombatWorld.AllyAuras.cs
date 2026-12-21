using System;
using System.Collections.Generic;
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
        TickEnemyAuras(all);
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

    private readonly HashSet<(string entity, string buff)> _enemyAuraShown = new();

    /// <summary>Hào quang âm (BuffDefinition.EnemyAuraRadius): làm mới buff lên kẻ địch trong vùng; báo buff vào/ra để dựng hình.</summary>
    private void TickEnemyAuras(List<CombatEntity> all)
    {
        foreach (var holder in all)
        {
            foreach (var b in holder.Buffs.ActiveBuffs.Where(b => b.Def.EnemyAuraRadius > 0 && b.Def.EnemyAuraBuff != null).ToList())
            {
                var def = b.Def.EnemyAuraBuff!.CloneDefinition();
                def.Duration = AllyAuraRefresh * 2;
                def.Dispellable = false;
                foreach (var foe in all)
                {
                    if (foe.Team == holder.Team) continue;
                    if (double.Hypot(foe.X - holder.X, foe.Z - holder.Z) > b.Def.EnemyAuraRadius) continue;
                    foe.Buffs.Replace(def, holder.Id);
                    if (_enemyAuraShown.Add((foe.Id, def.Id))) RaiseBuff(new BuffRecord(foe.Id, def.Id, b.Remaining, true));
                }
            }
        }
        foreach (var key in _enemyAuraShown.ToList())
        {
            var e = all.FirstOrDefault(x => x.Id == key.entity);
            if (e != null && e.Buffs.ActiveBuffs.Any(x => x.Def.Id == key.buff)) continue;
            _enemyAuraShown.Remove(key);
            RaiseBuff(new BuffRecord(key.entity, key.buff, 0, false));
        }
    }
}
