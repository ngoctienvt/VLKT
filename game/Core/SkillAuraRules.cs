using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core;

/// <summary>Hào quang của kỹ năng bị động: mỗi nhịp gắn/gỡ buff theo khoảng cách tới người đã học kỹ năng.</summary>
public static class SkillAuraRules
{
    public static void Apply(IReadOnlyList<CombatEntity> entities)
    {
        var auras = new List<(CombatEntity src, SkillAuraDef aura)>();
        foreach (var e in entities)
        {
            if (!e.IsAlive || e.SkillCatalog == null) continue;
            foreach (var (id, lv) in e.SkillLevels)
                if (lv > 0 && e.SkillCatalog.TryGetValue(id, out var sk) && sk.Aura != null) auras.Add((e, sk.Aura));
        }
        foreach (var (_, aura) in auras) KnownBuffIds.Add(aura.Buff.Id);
        if (KnownBuffIds.Count == 0) return;
        // Chụp danh sách một lần cho cả lượt (trước đây tạo một List mới cho mỗi thực thể mỗi nhịp, nhiều rác bộ nhớ).
        var known = KnownBuffIds.ToArray();
        foreach (var e in entities)
        {
            if (!e.IsAlive) continue;
            foreach (var id in known)
            {
                bool has = HasBuff(e, id);
                SkillAuraDef? inside = null;
                CombatEntity? from = null;
                foreach (var (src, aura) in auras)
                    if (aura.Buff.Id == id && src.Team == e.Team && (!aura.HeroesOnly || e.IsPlayer)
                        && double.Hypot(src.X - e.X, src.Z - e.Z) <= aura.Radius) { inside = aura; from = src; break; }
                if (inside != null && !has) e.Buffs.Apply(inside.Buff, from!.Id);
                else if (inside == null && has) e.Buffs.Remove(id);
            }
        }
    }

    /// <summary>Mọi buff hào quang từng xuất hiện, để gỡ khỏi người còn mang khi nguồn đã chết hoặc rời đi.</summary>
    private static readonly HashSet<string> KnownBuffIds = new();

    private static bool HasBuff(CombatEntity e, string id)
    {
        var buffs = e.Buffs.ActiveBuffs;
        for (int i = 0; i < buffs.Count; i++)
            if (buffs[i].Def.Id == id) return true;
        return false;
    }
}
