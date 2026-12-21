using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;

namespace VLKT.Core;

/// <summary>
/// Một hiệu lực yếu quyết đọc trong hàm của chiêu (map gốc: if W9[ô] then … qd[ô] …, if uO[ô] then … qo[ô] …).
/// Path chỉ tới một trường số / bool của SkillDefinition, vd "Cooldown", "Effects[0].RadiusBase", "Effects[1].Procs[0].ChanceBase".
/// Op: divfloor → floor(x / (Base + v × Scale)) (R2I(n/F9)); add → x += v × Scale; mul → x × (1 + v × Scale); scale → x × v × Scale; set → x = Base + v × Scale; const → x += Base; enable → bool = true.
/// Chance: chỉ áp dụng khi GetRandomReal(0,100) ≤ v × ChanceScale (lăn một lần mỗi lần thi triển).
/// </summary>
public sealed class MatTichModDef
{
    /// <summary>Ô kỹ năng của yếu quyết (0 = ô của chính kỹ năng này).</summary>
    public int Slot { get; set; }
    /// <summary>true: cần yếu quyết Cao Cấp (uO) và dùng qo; false: W9 và qd.</summary>
    public bool CaoCap { get; set; }
    public string Path { get; set; } = "";
    public string Op { get; set; } = "add";
    public double Scale { get; set; } = 1;
    public double Base { get; set; }
    public bool Chance { get; set; }
    public double ChanceScale { get; set; } = 1;
    /// <summary>&gt; 0: làm tròn xuống theo bước này sau phép tính (số nhịp R2I(t / flaj) của map gốc), rồi nhân Mult.</summary>
    public double Floor { get; set; }
    public double Mult { get; set; } = 1;
    /// <summary>Giá trị dùng cho phép tính lấy từ ô / bậc khác với cờ điều kiện (vd. điều kiện uO nhưng giá trị qd), rỗng = cùng ô.</summary>
    public string ValueFrom { get; set; } = "";
    /// <summary>Chỉ áp dụng khi người thi triển đang mang buff này (vd. Cà Sa Phục Ma trong cửa sổ phối hợp của Bất Động Minh Vương).</summary>
    public string RequireCasterBuff { get; set; } = "";
    /// <summary>Các hiệu lực cùng nhóm dùng chung một lần lăn Chance (vd. Liên Xạ xuyên thấu: bật xuyên và tắt nổ cùng lúc).</summary>
    public string ChanceGroup { get; set; } = "";
    /// <summary>Không cần yếu quyết (v = 1): hiệu lực của chính chiêu, thường đi với RequireCasterBuff
    /// (vd. Toái Kim Tiễn trong cửa sổ Hồi Long Tiễn S0x: gồng /10, sát thương ×2).</summary>
    public bool Always { get; set; }
    /// <summary>Điều kiện ngoài mật tịch, thay cho W9/uO: "Xg"/"XF" (hiệu ứng đặc biệt trang bị môn phái),
    /// "Nx15"/"Nx30" (cấp huyệt Bách Li / Tinh Minh của Kinh Mạch). Giá trị v là giá trị của điều kiện; 0 thì bỏ qua.</summary>
    public string Gate { get; set; } = "";
}

public static class MatTichSkillMods
{
    private static readonly MethodInfo Clone =
        typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic)!;

    /// <summary>
    /// DI9 (TYVT ô 6): nhịp vũ đạo F9 = 1 − giá trị; nhịp đầu và giãn cách × F9, số nhịp = R2I(số nhịp gốc / F9)
    /// (map gốc qym9f/gmav0/vw0et/mnb9/hI1j5/wI8kd), thời gian múa giữ nguyên.
    /// </summary>
    public static SkillDefinition WithDanceTime(SkillDefinition skill, double reduce)
    {
        if (skill.Dance is not { } d || reduce <= 0 || d.PulseEffectIndex < 0 || d.PulseEffectIndex >= skill.Effects.Count) return skill;
        double f9 = Math.Max(0.05, 1 - reduce);
        var copy = (SkillDefinition)Clone.Invoke(skill, null)!;
        copy.Effects = new List<SkillEffectDef>(skill.Effects);
        var e = (SkillEffectDef)Clone.Invoke(skill.Effects[d.PulseEffectIndex], null)!;
        e.Waves = (int)Math.Floor(e.Waves / f9 + 1e-9);
        e.Delay *= f9;
        e.WaveInterval *= f9;
        copy.Effects[d.PulseEffectIndex] = e;
        return copy;
    }

    /// <summary>Bản sao kỹ năng đã áp các yếu quyết đang khảm; trả lại chính nó nếu không có gì đổi.</summary>
    public static SkillDefinition Apply(SkillDefinition skill, CombatEntity caster, Func<double> roll100)
    {
        var modified = Apply(skill, caster.MatTich, roll100, id => caster.Buffs.ActiveBuffs.Any(b => b.Def.Id == id));
        if (skill.Cast is not { ScaleSongInterval: true } spec) return modified;
        var reduction = caster.GetEffectiveStats().SongTimeReducePct;
        if (reduction <= 0) return modified;
        // F9 = base × (1 - DtG - .1 Xg). Xg đã được áp trong Apply.
        int i = spec.PulseEffectIndex;
        var copy = (SkillDefinition)Clone.Invoke(modified, null)!;
        copy.Effects = new List<SkillEffectDef>(modified.Effects);
        var e = (SkillEffectDef)Clone.Invoke(modified.Effects[i], null)!;
        e.Delay = e.WaveInterval = Math.Max(spec.PulseTimerStep, e.WaveInterval - skill.Effects[i].WaveInterval * reduction);
        copy.Effects[i] = e;
        return copy;
    }

    public static SkillDefinition Apply(SkillDefinition skill, MatTichMods m, Func<double> roll100, Func<string, bool>? hasBuff = null)
    {
        if (skill.MatTich.Count == 0) return skill;
        SkillDefinition? copy = null;
        Dictionary<string, bool>? groups = null;
        foreach (var mod in skill.MatTich)
        {
            int slot = mod.Slot > 0 ? mod.Slot : skill.Slot;
            if (mod.Gate.Length > 0) { if (m.Gate(mod.Gate) == 0) continue; }
            else if (!mod.Always && (mod.CaoCap ? !m.UO(slot) : !m.W9(slot))) continue;
            if (mod.RequireCasterBuff.Length > 0 && (hasBuff == null || !hasBuff(mod.RequireCasterBuff))) continue;
            double v = mod.Always ? 1 : mod.Gate.Length > 0 && mod.ValueFrom.Length == 0 ? m.Gate(mod.Gate) : ValueOf(mod, slot, m);
            if (mod.Chance)
            {
                bool pass;
                if (mod.ChanceGroup.Length > 0)
                {
                    groups ??= new();
                    if (!groups.TryGetValue(mod.ChanceGroup, out pass)) groups[mod.ChanceGroup] = pass = roll100() <= v * mod.ChanceScale;
                }
                else pass = roll100() <= v * mod.ChanceScale;
                if (!pass) continue;
            }
            copy ??= (SkillDefinition)Clone.Invoke(skill, null)!;
            ApplyPath(copy, mod, v);
        }
        return copy ?? skill;
    }

    private static double ValueOf(MatTichModDef mod, int slot, MatTichMods m)
    {
        if (mod.ValueFrom.Length == 0) return mod.CaoCap ? m.Qo(slot) : m.Qd(slot);
        // "qd" / "qo" / "qd:5" / "qo:7"
        var parts = mod.ValueFrom.Split(':');
        int s = parts.Length > 1 ? int.Parse(parts[1], CultureInfo.InvariantCulture) : slot;
        return parts[0] == "qo" ? m.Qo(s) : m.Qd(s);
    }

    private static void ApplyPath(object root, MatTichModDef mod, double v) => ApplyAt(root, mod.Path.Split('.'), 0, mod, v);

    private static void ApplyAt(object cur, string[] tokens, int i, MatTichModDef mod, double v)
    {
        string tok = tokens[i];
        string? index = null;
        int br = tok.IndexOf('[');
        if (br >= 0) { index = tok[(br + 1)..^1]; tok = tok[..br]; }
        var prop = cur.GetType().GetProperty(tok, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Yếu quyết: không có trường '{tok}' trong {cur.GetType().Name} ({mod.Path}).");
        bool last = i == tokens.Length - 1;
        if (index != null)
        {
            var list = (IList)prop.GetValue(cur)!;
            var copyList = (IList)Activator.CreateInstance(list.GetType(), list)!;
            prop.SetValue(cur, copyList);
            var idxs = index == "*" ? Enumerable.Range(0, copyList.Count) : new[] { int.Parse(index, CultureInfo.InvariantCulture) };
            foreach (int k in idxs)
            {
                var el = copyList[k]!;
                if (last)
                {
                    copyList[k] = Convert.ChangeType(Compute(Convert.ToDouble(el, CultureInfo.InvariantCulture), mod, v), el.GetType(), CultureInfo.InvariantCulture);
                    continue;
                }
                el = Clone.Invoke(el, null)!;
                copyList[k] = el;
                ApplyAt(el, tokens, i + 1, mod, v);
            }
            return;
        }
        if (!last)
        {
            var child = prop.GetValue(cur) ?? throw new InvalidOperationException($"Yếu quyết: '{tok}' rỗng ({mod.Path}).");
            child = Clone.Invoke(child, null)!;
            prop.SetValue(cur, child);
            ApplyAt(child, tokens, i + 1, mod, v);
            return;
        }
        var t = prop.PropertyType;
        if (t == typeof(bool)) { prop.SetValue(cur, mod.Op != "disable"); return; }
        double nx = Compute(Convert.ToDouble(prop.GetValue(cur), CultureInfo.InvariantCulture), mod, v);
        if (t == typeof(int)) prop.SetValue(cur, (int)Math.Round(nx));
        else if (t == typeof(double)) prop.SetValue(cur, nx);
        else throw new InvalidOperationException($"Yếu quyết: trường '{tok}' kiểu {t.Name} không hỗ trợ.");
    }

    private static double Compute(double x, MatTichModDef mod, double v)
    {
        double nx = mod.Op switch
        {
            "add" => x + v * mod.Scale,
            "mul" => x * (1 + v * mod.Scale),
            "scale" => x * v * mod.Scale,
            "set" => mod.Base + v * mod.Scale,
            "enable" => 1,
            "const" => x + mod.Base,
            "divfloor" => Math.Floor(x / (mod.Base + v * mod.Scale) + 1e-9),
            _ => throw new InvalidOperationException($"Yếu quyết: phép '{mod.Op}' không hỗ trợ.")
        };
        if (mod.Floor > 0) nx = Math.Floor(nx / mod.Floor + 1e-9) * mod.Floor;
        return nx * mod.Mult;
    }
}
