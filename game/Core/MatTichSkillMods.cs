using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;

namespace VLKT.Core;

/// <summary>
/// Một hiệu lực yếu quyết đọc trong hàm của chiêu (map gốc: if W9[ô] then … qd[ô] …, if uO[ô] then … qo[ô] …).
/// Path chỉ tới một trường số / bool của SkillDefinition, vd "Cooldown", "Effects[0].RadiusBase", "Effects[1].Procs[0].ChanceBase".
/// Op: add → x += v × Scale; mul → x × (1 + v × Scale); set → x = Base + v × Scale; const → x += Base; enable → bool = true.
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
}

public static class MatTichSkillMods
{
    private static readonly MethodInfo Clone =
        typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic)!;

    /// <summary>Bản sao kỹ năng đã áp các yếu quyết đang khảm; trả lại chính nó nếu không có gì đổi.</summary>
    public static SkillDefinition Apply(SkillDefinition skill, MatTichMods m, Func<double> roll100)
    {
        if (skill.MatTich.Count == 0 || !m.Any) return skill;
        SkillDefinition? copy = null;
        foreach (var mod in skill.MatTich)
        {
            int slot = mod.Slot > 0 ? mod.Slot : skill.Slot;
            if (mod.CaoCap ? !m.UO(slot) : !m.W9(slot)) continue;
            double v = ValueOf(mod, slot, m);
            if (mod.Chance && roll100() > v * mod.ChanceScale) continue;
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

    private static void ApplyPath(object root, MatTichModDef mod, double v)
    {
        object cur = root;
        var tokens = mod.Path.Split('.');
        for (int i = 0; i < tokens.Length; i++)
        {
            string tok = tokens[i];
            int idx = -1;
            int br = tok.IndexOf('[');
            if (br >= 0) { idx = int.Parse(tok[(br + 1)..^1], CultureInfo.InvariantCulture); tok = tok[..br]; }
            var prop = cur.GetType().GetProperty(tok, BindingFlags.Public | BindingFlags.Instance)
                ?? throw new InvalidOperationException($"Yếu quyết: không có trường '{tok}' trong {cur.GetType().Name} ({mod.Path}).");
            bool last = i == tokens.Length - 1;
            if (idx >= 0)
            {
                var list = (IList)prop.GetValue(cur)!;
                var copyList = (IList)Activator.CreateInstance(list.GetType(), list)!;
                prop.SetValue(cur, copyList);
                var el = Clone.Invoke(copyList[idx]!, null)!;
                copyList[idx] = el;
                if (last) throw new InvalidOperationException($"Yếu quyết: đường dẫn kết thúc ở phần tử danh sách ({mod.Path}).");
                cur = el;
                continue;
            }
            if (!last)
            {
                var child = prop.GetValue(cur) ?? throw new InvalidOperationException($"Yếu quyết: '{tok}' rỗng ({mod.Path}).");
                child = Clone.Invoke(child, null)!;
                prop.SetValue(cur, child);
                cur = child;
                continue;
            }
            var t = prop.PropertyType;
            if (t == typeof(bool)) { prop.SetValue(cur, mod.Op != "disable"); return; }
            double x = Convert.ToDouble(prop.GetValue(cur), CultureInfo.InvariantCulture);
            double nx = mod.Op switch
            {
                "add" => x + v * mod.Scale,
                "mul" => x * (1 + v * mod.Scale),
                "set" => mod.Base + v * mod.Scale,
                "enable" => 1,
                "const" => x + mod.Base,
                _ => throw new InvalidOperationException($"Yếu quyết: phép '{mod.Op}' không hỗ trợ.")
            };
            if (mod.Floor > 0) nx = Math.Floor(nx / mod.Floor + 1e-9) * mod.Floor;
            nx *= mod.Mult;
            if (t == typeof(int)) prop.SetValue(cur, (int)Math.Round(nx));
            else if (t == typeof(double)) prop.SetValue(cur, nx);
            else throw new InvalidOperationException($"Yếu quyết: trường '{tok}' kiểu {t.Name} không hỗ trợ.");
        }
    }
}
