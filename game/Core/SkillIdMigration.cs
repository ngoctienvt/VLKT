using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core;

/// <summary>
/// Chuyển id kỹ năng cũ dạng "&lt;phái&gt;_&lt;phím&gt;" (phím gán theo thứ tự ô 1..9) sang id theo ô của map gốc "&lt;phái&gt;_NN".
/// Chỉ áp dụng cho phái đã có id mới trong nội dung; Khinh Công ("_c") giữ nguyên id.
/// </summary>
public static class SkillIdMigration
{
    private static readonly string OldHotkeyOrder = "qwerdfzxt";

    public static string? MapOldId(string oldId, IReadOnlyDictionary<string, SkillDefinition> skills)
    {
        if (skills.ContainsKey(oldId)) return null;
        int us = oldId.LastIndexOf('_');
        if (us <= 0 || oldId.Length - us != 2) return null;
        int idx = OldHotkeyOrder.IndexOf(oldId[us + 1]);
        if (idx < 0) return null;
        string candidate = $"{oldId[..us]}_{idx + 1:00}";
        return skills.ContainsKey(candidate) ? candidate : null;
    }

    /// <summary>Đổi tên khoá trong SkillLevels, giữ cấp cao nhất nếu trùng. Trả về số khoá đã đổi.</summary>
    public static int Migrate(Dictionary<string, int> levels, IReadOnlyDictionary<string, SkillDefinition> skills)
    {
        int changed = 0;
        foreach (var old in levels.Keys.ToList())
        {
            var nid = MapOldId(old, skills);
            if (nid == null) continue;
            levels[nid] = levels.TryGetValue(nid, out int cur) ? System.Math.Max(cur, levels[old]) : levels[old];
            levels.Remove(old); changed++;
        }
        return changed;
    }

    /// <summary>
    /// Nếu nhân vật thuộc nhánh có bộ kỹ năng riêng (vd. minh_giao_tb_NN thay vì minh_giao_NN),
    /// chuyển kỹ năng cũ sang đúng ô tương ứng của nhánh.
    /// </summary>
    public static int MigrateForBranch(
        Dictionary<string, int> levels,
        SectBranchDef? branch,
        IReadOnlyDictionary<string, SkillDefinition> skills)
    {
        int changed = Migrate(levels, skills);
        if (branch == null || branch.SkillIds.Count == 0) return changed;
        var allowed = new HashSet<string>(branch.SkillIds);
        var bySlot = new Dictionary<int, string>();
        foreach (var sid in branch.SkillIds)
            if (skills.TryGetValue(sid, out var def) && def.Slot > 0)
                bySlot[def.Slot] = sid;

        foreach (var old in levels.Keys.ToList())
        {
            if (allowed.Contains(old) || old.EndsWith("_c")) continue;
            if (!skills.TryGetValue(old, out var oldDef) || oldDef.Slot <= 0) continue;
            if (!bySlot.TryGetValue(oldDef.Slot, out var targetId)) continue;
            levels[targetId] = levels.TryGetValue(targetId, out int cur) ? System.Math.Max(cur, levels[old]) : levels[old];
            levels.Remove(old);
            changed++;
        }
        return changed;
    }
}
