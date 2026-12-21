using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace VLKT.Core;

/// <summary>
/// Icon cho hàng buff trên HUD: buff không có icon riêng (WC3 cũng hiện icon của chiêu / vật phẩm gây ra nó),
/// nên tra ngược: buff khai báo trong chiêu → icon chiêu; dược phẩm z_X → icon vật phẩm; Mật Tịch Giang Hồ → icon ô shop;
/// còn lại thử chiêu có id là tiền tố / nằm trong id buff.
/// </summary>
public sealed class BuffIcons
{
    private readonly Dictionary<string, string> _byBuff = new(StringComparer.Ordinal);
    private readonly List<(string id, string icon)> _skillsLongestFirst;
    private readonly Dictionary<string, string?> _cache = new(StringComparer.Ordinal);

    public BuffIcons(ContentDatabase content, IEnumerable<SkillDefinition>? extraSkills = null)
    {
        var skills = content.Skills.Values.Concat(extraSkills ?? Array.Empty<SkillDefinition>()).ToList();
        foreach (var sk in skills)
        {
            if (string.IsNullOrEmpty(sk.IconPath)) continue;
            foreach (var b in FindBuffs(sk)) _byBuff.TryAdd(b.Id, sk.IconPath);
        }
        _skillsLongestFirst = skills.Where(s => !string.IsNullOrEmpty(s.IconPath) && s.Id.Length >= 4)
            .Select(s => (s.Id, s.IconPath)).OrderByDescending(s => s.Id.Length).ToList();

        var links = content.Sandbox?.Links ?? Array.Empty<MapItemLink>();
        string? ItemIcon(int jass) => links.FirstOrDefault(l => l.ItemId == jass && l.RuntimeId != null) is { } l
            && content.Items.TryGetValue(l.RuntimeId!, out var def) && !string.IsNullOrEmpty(def.IconPath) ? def.IconPath : null;
        for (int fg = 1; fg <= 10; fg++)
        {
            int jass = fg <= 5 ? ElixirRules.First + 5 * (fg - 1) : 344 + fg;
            if (ItemIcon(jass) is { } ic) _byBuff.TryAdd(ElixirRules.BuffId(fg), ic);
        }
        foreach (var slot in content.NpcCatalog.ShopSlots.Values)
            if (slot.TomeId > 0 && !string.IsNullOrEmpty(slot.IconPath))
                _byBuff.TryAdd(JianghuTomeRules.BuffId(slot.TomeId), slot.IconPath);
    }

    /// <summary>Đường dẫn icon (tương đối data/raw) hoặc null nếu không tra được.</summary>
    public string? For(BuffDefinition def)
    {
        if (!string.IsNullOrEmpty(def.IconPath)) return def.IconPath;
        return For(def.Id) ?? Generic(def);
    }

    /// <summary>Buff không tra được nguồn (khống chế của boss, buff dựng trong code): icon WC3 theo loại hiệu ứng.</summary>
    public static string Generic(BuffDefinition def)
    {
        var c = def.Control;
        if ((c & (ControlStatus.Stun | ControlStatus.Knockdown | ControlStatus.Knockback)) != 0) return "icons/PASBTNBash.png";
        if ((c & ControlStatus.Root) != 0) return "icons/BTNEnsnare.png";
        if ((c & ControlStatus.Seal) != 0) return "icons/BTNSilence.png";
        if ((c & ControlStatus.Confuse) != 0) return "icons/BTNCharm.png";
        if ((c & ControlStatus.Wounded) != 0) return "icons/BTNCripple.png";
        if ((c & ControlStatus.Slow) != 0) return "icons/BTNSlowOn.png";
        if (def.TickDamage > 0) return def.TickDamageKind == DamageKind.Poison ? "icons/BTNShadowStrike.png" : "icons/BTNImmolationOn.png";
        if (def.TickHeal > 0) return "icons/BTNRejuvenation.png";
        return def.IsDebuff ? "icons/BTNCurseOn.png" : "icons/BTNInnerFireOn.png";
    }

    public string? For(string buffId)
    {
        if (string.IsNullOrEmpty(buffId)) return null;
        if (_cache.TryGetValue(buffId, out var hit)) return hit;
        string? icon = _byBuff.GetValueOrDefault(buffId);
        if (icon == null)
            foreach (var (id, ic) in _skillsLongestFirst)
                if (buffId.Contains(id, StringComparison.Ordinal)) { icon = ic; break; }
        return _cache[buffId] = icon;
    }

    /// <summary>Mọi BuffDefinition nằm trong đồ thị đối tượng của chiêu (hiệu ứng, bước con, bị động…).</summary>
    public static IEnumerable<BuffDefinition> FindBuffs(object root)
    {
        var seen = new HashSet<object>(ReferenceEqualityComparer.Instance);
        var stack = new Stack<object>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var o = stack.Pop();
            if (!seen.Add(o)) continue;
            if (o is BuffDefinition b) { if (b.Id.Length > 0) yield return b; continue; }
            if (o is string || o.GetType().IsPrimitive || o.GetType().IsEnum) continue;
            if (o is IDictionary dict) { foreach (var v in dict.Values) if (v != null && IsWalkable(v.GetType())) stack.Push(v); continue; }
            if (o is IEnumerable seq) { foreach (var v in seq) if (v != null && IsWalkable(v.GetType())) stack.Push(v); continue; }
            foreach (var p in o.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (p.GetIndexParameters().Length > 0 || !IsWalkable(p.PropertyType)) continue;
                object? v;
                try { v = p.GetValue(o); } catch { continue; }
                if (v != null) stack.Push(v);
            }
        }
    }

    private static bool IsWalkable(Type t) =>
        !t.IsPrimitive && !t.IsEnum && t != typeof(string) && t != typeof(decimal)
        && (t.Namespace?.StartsWith("VLKT") == true || typeof(IEnumerable).IsAssignableFrom(t) || t == typeof(object) || t.IsInterface);
}
