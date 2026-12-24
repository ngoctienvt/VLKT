using System;
using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core.AutoPlay;

/// <summary>
/// Giai đoạn 3: Dựng đồ thị chuỗi chiêu từ ComboOpenSeconds và RequiresComboFrom,
/// chọn đường đi theo tình huống (đơn mục tiêu / đánh lan >= 3 quái) và giữ cửa sổ chuỗi.
/// </summary>
public static class AutoComboPlanner
{
    public const double WindowAbortMarginSeconds = 0.5;

    public static AutoIntent? Decide(
        AutoPlaySnapshot snap,
        AutoPlayConfig config,
        AutoBranchPreset? preset,
        AutoPlayState state,
        AutoEntityInfo target)
    {
        if (!target.IsAlive) return null;
        var self = snap.Self;
        var byId = new Dictionary<string, SkillDefinition>();
        for (int i = 0; i < snap.BranchSkills.Count; i++)
            byId[snap.BranchSkills[i].Id] = snap.BranchSkills[i];

        int enemiesNearTarget = ComboHits(snap, preset, byId, target);

        // 1. Đang có cửa sổ chuỗi đang mở -> bước kế tiếp ưu tiên cao nhất (chỉ sau cứu nguy)
        var openWindowIds = GetOpenComboWindowIds(self, snap.CombatTimeSeconds);
        if (openWindowIds.Count > 0)
        {
            var nextCandidates = FindContinuationSkills(snap, preset, byId, openWindowIds, enemiesNearTarget);
            foreach (var next in nextCandidates)
            {
                if (AutoCastGate.Check(next, snap, config, target, checkRange: true, out _, out _) == CastGateResult.Ready)
                    return AoeHitPredictor.Cast(next, snap, target, $"Chuỗi chiêu: {next.Name}");
            }

            // Nếu cửa sổ sắp hết mà không đủ nộ cho bước kế -> ghi nhật ký và bỏ chuỗi
            foreach (var next in nextCandidates)
            {
                if (next.NoKhiCost > self.NoKhi)
                {
                    double soonestEnd = EarliestWindowRemaining(self, snap.CombatTimeSeconds, next.RequiresComboFrom);
                    if (soonestEnd <= WindowAbortMarginSeconds)
                        state.Log.Add(snap.NowSeconds, next.Name, $"Bỏ chuỗi: thiếu nộ ({self.NoKhi}/{next.NoKhiCost})", "bỏ qua");
                }
            }
        }

        // 2. Mở chuỗi mới: chọn đường đi từ preset (hoặc tự dựng từ dữ liệu kỹ năng)
        var paths = ResolveComboPaths(snap.BranchSkills, preset, byId, enemiesNearTarget);
        foreach (var path in paths)
        {
            if (path.Count < 2) continue;
            if (!AllLearnedAndEnabled(path, self, config)) continue;

            int requiredNoKhi = Math.Max(config.ComboMinNoKhi, TotalRequiredNoKhi(path));
            if (self.NoKhi < requiredNoKhi) continue;

            var opener = path[0];
            if (AutoCastGate.Check(opener, snap, config, target, checkRange: true, out _, out _) == CastGateResult.Ready)
                return AoeHitPredictor.Cast(opener, snap, target, $"Mở chuỗi ({path.Count} bước): {opener.Name}");
        }

        return null;
    }

    /// <summary>Số con các chiêu trong chuỗi đánh lan trúng được, để chọn đường chuỗi đơn hay lan.</summary>
    private static int ComboHits(AutoPlaySnapshot snap, AutoBranchPreset? preset, Dictionary<string, SkillDefinition> byId, AutoEntityInfo target)
    {
        var skills = new HashSet<SkillDefinition>();
        foreach (var c in preset?.Combos ?? new())
            if ((c.When ?? "").StartsWith("aoe", StringComparison.OrdinalIgnoreCase))
                foreach (var id in c.Path)
                    if (byId.TryGetValue(id, out var sk) && snap.Self.SkillLevels.GetValueOrDefault(id) > 0) skills.Add(sk);
        return AoeHitPredictor.BestHits(skills, snap, target, 5.0);
    }

    /// <summary>
    /// Nếu nhánh có chuỗi chiêu hợp lệ nhưng chưa đủ nộ để mở chuỗi, trả true kèm tập chiêu mở chuỗi cần giữ nộ.
    /// </summary>
    public static bool NeedsNoKhiToOpenCombo(
        AutoPlaySnapshot snap,
        AutoPlayConfig config,
        AutoBranchPreset? preset,
        AutoEntityInfo target,
        out int neededNoKhi,
        out HashSet<string> comboSkillIds)
    {
        neededNoKhi = 0;
        comboSkillIds = new HashSet<string>();
        var self = snap.Self;
        var byId = new Dictionary<string, SkillDefinition>();
        for (int i = 0; i < snap.BranchSkills.Count; i++)
            byId[snap.BranchSkills[i].Id] = snap.BranchSkills[i];

        int enemiesNearTarget = ComboHits(snap, preset, byId, target);
        var paths = ResolveComboPaths(snap.BranchSkills, preset, byId, enemiesNearTarget);
        foreach (var path in paths)
        {
            if (path.Count < 2 || !AllLearnedAndEnabled(path, self, config)) continue;
            int req = Math.Max(config.ComboMinNoKhi, TotalRequiredNoKhi(path));
            if (req > 0 && self.NoKhi < req)
            {
                neededNoKhi = req;
                foreach (var sk in path) comboSkillIds.Add(sk.Id);
                return true;
            }
        }
        return false;
    }

    /// <summary>Tính tổng nộ khí tối thiểu cần có trước khi mở chuỗi để đi trọn đường đi.</summary>
    public static int TotalRequiredNoKhi(IReadOnlyList<SkillDefinition> path)
    {
        int current = 0;
        int minStart = 0;
        for (int i = 0; i < path.Count; i++)
        {
            var sk = path[i];
            if (current < sk.NoKhiCost)
            {
                minStart += sk.NoKhiCost - current;
                current = sk.NoKhiCost;
            }
            current = current - sk.NoKhiCost + sk.NoKhiGain;
        }
        return minStart;
    }

    public static bool IsValidComboPath(IReadOnlyList<string> path, IReadOnlyDictionary<string, SkillDefinition> catalog)
    {
        if (path.Count < 2) return false;
        if (!catalog.TryGetValue(path[0], out var first) || first.ComboOpenSeconds <= 0) return false;
        for (int i = 1; i < path.Count; i++)
        {
            if (!catalog.TryGetValue(path[i], out var step)) return false;
            if (!step.RequiresComboFrom.Contains(path[i - 1])) return false;
        }
        return true;
    }

    private static List<string> GetOpenComboWindowIds(AutoSelfState self, double combatTime)
    {
        var open = new List<string>();
        foreach (var (id, w) in self.ComboWindows)
            if (combatTime >= w.From - 1e-9 && combatTime <= w.Until + 1e-9)
                open.Add(id);
        return open;
    }

    private static double EarliestWindowRemaining(AutoSelfState self, double combatTime, IReadOnlyList<string> fromIds)
    {
        double best = double.PositiveInfinity;
        for (int i = 0; i < fromIds.Count; i++)
        {
            if (self.ComboWindows.TryGetValue(fromIds[i], out var w) && combatTime <= w.Until + 1e-9)
                best = Math.Min(best, Math.Max(0, w.Until - combatTime));
        }
        return best;
    }

    private static List<SkillDefinition> FindContinuationSkills(
        AutoPlaySnapshot snap,
        AutoBranchPreset? preset,
        Dictionary<string, SkillDefinition> byId,
        List<string> openWindowIds,
        int enemiesNearTarget)
    {
        var ordered = new List<SkillDefinition>();
        var seen = new HashSet<string>();

        // Ưu tiên bước kế tiếp theo đường đi khớp điều kiện trong preset
        if (preset != null)
        {
            foreach (var c in OrderPresetCombos(preset.Combos, enemiesNearTarget))
            {
                for (int i = 0; i < c.Path.Count - 1; i++)
                {
                    if (!openWindowIds.Contains(c.Path[i])) continue;
                    string nextId = c.Path[i + 1];
                    if (byId.TryGetValue(nextId, out var nextSk) && seen.Add(nextId))
                        ordered.Add(nextSk);
                }
            }
        }

        // Bổ sung các chiêu bất kỳ trong nhánh có RequiresComboFrom khớp cửa sổ đang mở
        for (int i = 0; i < snap.BranchSkills.Count; i++)
        {
            var sk = snap.BranchSkills[i];
            if (sk.RequiresComboFrom.Count == 0 || seen.Contains(sk.Id)) continue;
            if (sk.RequiresComboFrom.Any(id => openWindowIds.Contains(id)))
            {
                seen.Add(sk.Id);
                ordered.Add(sk);
            }
        }

        return ordered;
    }

    private static List<List<SkillDefinition>> ResolveComboPaths(
        IReadOnlyList<SkillDefinition> branchSkills,
        AutoBranchPreset? preset,
        Dictionary<string, SkillDefinition> byId,
        int enemiesNearTarget)
    {
        var result = new List<List<SkillDefinition>>();
        if (preset != null && preset.Combos.Count > 0)
        {
            foreach (var c in OrderPresetCombos(preset.Combos, enemiesNearTarget))
            {
                var path = new List<SkillDefinition>();
                bool ok = true;
                for (int i = 0; i < c.Path.Count; i++)
                {
                    if (!byId.TryGetValue(c.Path[i], out var sk)) { ok = false; break; }
                    path.Add(sk);
                }
                if (ok && path.Count >= 2) result.Add(path);
            }
            if (result.Count > 0) return result;
        }

        // Tự dựng chuỗi từ ComboOpenSeconds & RequiresComboFrom nếu preset chưa khai báo
        var starters = branchSkills.Where(s => s.ComboOpenSeconds > 0 && s.RequiresComboFrom.Count == 0).ToList();
        foreach (var s1 in starters)
        {
            var step2s = branchSkills.Where(s => s.RequiresComboFrom.Contains(s1.Id)).ToList();
            foreach (var s2 in step2s)
            {
                var step3s = branchSkills.Where(s => s.RequiresComboFrom.Contains(s2.Id)).ToList();
                if (step3s.Count == 0)
                    result.Add(new List<SkillDefinition> { s1, s2 });
                else
                    foreach (var s3 in step3s)
                        result.Add(new List<SkillDefinition> { s1, s2, s3 });
            }
        }
        return result;
    }

    private static IEnumerable<AutoComboPathDef> OrderPresetCombos(List<AutoComboPathDef> combos, int enemiesNearTarget)
    {
        bool Matches(string when)
        {
            string w = (when ?? "any").Trim().ToLowerInvariant();
            if (w is "" or "any") return true;
            if (w == "single") return enemiesNearTarget < 3;
            if (w.StartsWith("aoe>=") && int.TryParse(w[5..], out int n)) return enemiesNearTarget >= n;
            return true;
        }

        // Đường khớp điều kiện cụ thể ưu tiên trước "any"
        return combos
            .Where(c => Matches(c.When))
            .OrderByDescending(c => !string.IsNullOrEmpty(c.When) && !string.Equals(c.When, "any", StringComparison.OrdinalIgnoreCase));
    }

    private static bool AllLearnedAndEnabled(IReadOnlyList<SkillDefinition> path, AutoSelfState self, AutoPlayConfig config)
    {
        for (int i = 0; i < path.Count; i++)
        {
            if (self.SkillLevels.GetValueOrDefault(path[i].Id, 0) <= 0) return false;
            if (config.IsSkillDisabled(path[i].Id)) return false;
        }
        return true;
    }
}
