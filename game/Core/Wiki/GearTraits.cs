using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core.Wiki;

/// <summary>Cộng gộp chỉ số của nhiều món thành vài dòng dễ đọc, và rút ra nét riêng của một bộ.</summary>
public static class GearTraits
{
    private enum Theme { Attack, Potential, Defense, Utility, Drawback }

    private static readonly (Theme Theme, string Label)[] ThemeNames =
    {
        (Theme.Attack, "Tấn công"), (Theme.Potential, "Tiềm năng"), (Theme.Defense, "Phòng thủ"), (Theme.Utility, "Tiện ích"), (Theme.Drawback, "Đánh đổi"),
    };

    private static Theme ThemeOf(StatKey k) => k switch
    {
        StatKey.SucManh or StatKey.NoiCong or StatKey.ThanPhap or StatKey.GanCot => Theme.Potential,
        StatKey.NgoaiCong or StatKey.NoiKich or StatKey.TangStNgoaiPct or StatKey.TangStNoiPct or StatKey.PhaDichPct or StatKey.BaoKich or StatKey.BaoKichPct
            or StatKey.StBaoKichPct or StatKey.BoQuaPhongThuBaoKichPct or StatKey.ChinhXac or StatKey.ChinhXacPct or StatKey.BoQuaNeTranhPct or StatKey.DocSat
            or StatKey.TiLeDocSatPct or StatKey.TocDanh or StatKey.TocDanhPct or StatKey.TocDoXuatChieuPct or StatKey.TiLePhatDongPhuPct
            or StatKey.ProcDamageBonusPct or StatKey.DamageAmplificationPct or StatKey.AttackBuffDurationPct or StatKey.SectGearSpecial or StatKey.SectGearSkillBoost => Theme.Attack,
        StatKey.TakeExtraNgoaiPct or StatKey.TakeExtraNoiPct or StatKey.TakeExtraPoisonPct or StatKey.ReduceNgoaiDmgOutPct or StatKey.ReduceNoiDmgOutPct => Theme.Drawback,
        StatKey.TocChay or StatKey.TocChayPct or StatKey.HieuLucThuocPct or StatKey.MayMan or StatKey.ExpBonusPct or StatKey.MaxMp or StatKey.MaxMpPct
            or StatKey.MpRegenPct or StatKey.MpRegenPer5s => Theme.Utility,
        _ => Theme.Defense,
    };

    // Hai chỉ số nội / ngoại (hoặc bốn tiềm năng) bằng nhau thì gộp một dòng.
    private static readonly (StatKey[] Keys, string Name)[] Merged =
    {
        (new[] { StatKey.SucManh, StatKey.NoiCong, StatKey.ThanPhap, StatKey.GanCot }, "Tất cả tiềm năng"),
        (new[] { StatKey.NgoaiCong, StatKey.NoiKich }, "Công kích nội ngoại"),
        (new[] { StatKey.TangStNgoaiPct, StatKey.TangStNoiPct }, "Tăng sát thương nội ngoại"),
        (new[] { StatKey.NgoaiPhong, StatKey.NoiPhong }, "Nội ngoại phòng"),
        (new[] { StatKey.GiamStNgoaiPct, StatKey.GiamStNoiPct }, "Giảm sát thương nội ngoại"),
        (new[] { StatKey.TakeExtraNgoaiPct, StatKey.TakeExtraNoiPct }, "Chịu thêm sát thương nội ngoại"),
    };

    /// <summary>Tổng chỉ số theo nhóm, mỗi nhóm một dòng ("Tấn công", "Phòng thủ"...).</summary>
    public static List<(string Label, string Value)> Summary(IEnumerable<StatModifier> mods)
    {
        var lines = Totals(mods);
        return ThemeNames.Select(t => (t.Label, string.Join(", ", lines.Where(l => l.Theme == t.Theme).Select(l => l.Text)))).Where(t => t.Item2.Length > 0).ToList();
    }

    /// <summary>"Sinh lực tối đa +20%, Sức mạnh +80".</summary>
    public static string Line(IEnumerable<StatModifier> mods) => string.Join(", ", Totals(mods).Select(l => l.Text));

    private static List<(Theme Theme, string Text)> Totals(IEnumerable<StatModifier> mods)
    {
        var sum = new Dictionary<StatKey, double>();
        var order = new List<StatKey>();
        // Phần trăm lưu dạng phân số; tổng nhiều món có thể vượt 1 nên phải nhớ từ trị số từng món.
        var points = new HashSet<StatKey>();
        foreach (var m in mods)
        {
            if (!sum.ContainsKey(m.Stat)) order.Add(m.Stat);
            sum[m.Stat] = sum.GetValueOrDefault(m.Stat) + m.Value;
            if (System.Math.Abs(m.Value) > 1) points.Add(m.Stat);
        }
        var result = new List<(Theme, string)>();
        foreach (var k in order)
        {
            if (!sum.TryGetValue(k, out double v)) continue;
            string name = StatLabels.Name(k).Replace("% ", "");
            var merge = Merged.FirstOrDefault(m => m.Keys.Contains(k) && m.Keys.All(x => sum.TryGetValue(x, out double o) && System.Math.Abs(o - v) < 1e-9));
            if (merge.Keys != null)
            {
                foreach (var x in merge.Keys) sum.Remove(x);
                name = merge.Name;
            }
            // Cờ bật hiệu ứng, giá trị 1 không có nghĩa với người đọc.
            result.Add((ThemeOf(k), k == StatKey.SectGearSpecial ? name : $"{name} {StatLabels.Delta(k, v, k.ToString().EndsWith("Pct", System.StringComparison.Ordinal) && !points.Contains(k))}"));
        }
        return result;
    }

    // Thứ tự là độ ưu tiên khi hai nét hiếm như nhau.
    private static readonly (string Tag, StatKey[] Keys)[] Tags =
    {
        ("bật hiệu ứng riêng của chiêu môn phái", new[] { StatKey.SectGearSpecial, StatKey.SectGearSkillBoost }),
        ("độc sát", new[] { StatKey.DocSat, StatKey.TiLeDocSatPct }),
        ("phá địch", new[] { StatKey.PhaDichPct }),
        ("bạo kích", new[] { StatKey.BaoKich, StatKey.StBaoKichPct }),
        ("chính xác", new[] { StatKey.ChinhXac }),
        ("né tránh", new[] { StatKey.NeTranh }),
        ("chống trạng thái bất lợi", new[] { StatKey.ControlDurationReducePct, StatKey.ControlRateReducePct, StatKey.ControlImmunePct }),
        ("chống bạo kích", new[] { StatKey.PhongThuBaoKich, StatKey.GiamStBaoKichPct }),
        ("giảm sát thương phải chịu", new[] { StatKey.GiamStPhaiChiuPct, StatKey.VoCuPct }),
        ("phát động phụ", new[] { StatKey.TiLePhatDongPhuPct, StatKey.ProcDamageBonusPct }),
        ("hồi phục bằng thuốc", new[] { StatKey.HieuLucThuocPct }),
        ("kéo dài hỗ trợ", new[] { StatKey.AttackBuffDurationPct, StatKey.DefenseBuffDurationPct }),
        ("nội lực dồi dào", new[] { StatKey.MaxMp, StatKey.MaxMpPct }),
        ("di chuyển nhanh", new[] { StatKey.TocChay, StatKey.TocChayPct }),
        ("ra chiêu nhanh", new[] { StatKey.TocDoXuatChieuPct }),
        ("nhiều sinh lực", new[] { StatKey.MaxHp, StatKey.MaxHpPct }),
        ("sát thương", new[] { StatKey.TangStNgoaiPct, StatKey.TangStNoiPct, StatKey.NgoaiCong, StatKey.NoiKich }),
    };

    private static IEnumerable<int> TagsOf(IEnumerable<StatModifier> mods)
    {
        var keys = mods.Select(m => m.Stat).ToHashSet();
        return Enumerable.Range(0, Tags.Length).Where(i => Tags[i].Keys.Any(keys.Contains));
    }

    /// <summary>Tần suất từng nét trong mọi bộ, để biết nét nào là của riêng.</summary>
    public static int[] CountTags(IEnumerable<IEnumerable<StatModifier>> sets)
    {
        var count = new int[Tags.Length];
        foreach (var s in sets)
            foreach (int i in TagsOf(s)) count[i]++;
        return count;
    }

    /// <summary>Ba nét ít bộ khác có nhất, ví dụ "bạo kích, phá địch, chống trạng thái bất lợi".</summary>
    public static string Describe(IEnumerable<StatModifier> mods, int[] counts, int max = 3)
        => string.Join(", ", TagsOf(mods).OrderBy(i => counts[i]).ThenBy(i => i).Take(max).Select(i => Tags[i].Tag));
}
