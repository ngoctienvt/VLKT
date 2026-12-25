using System.Collections.Generic;
using System.Linq;
using System.Text;
using VLKT.Core;
using VLKT.Net;

namespace VLKT.UI;

/// <summary>Dựng nội dung tooltip vật phẩm (BBCode): tên theo phẩm chất, yêu cầu, chỉ số, so sánh với món đang mặc, mô tả, giá bán.</summary>
public static class ItemTooltip
{
    public static string Build(ItemInstance inst, PlayerSession s, ContentDatabase content)
    {
        if (!content.Items.TryGetValue(inst.ItemId, out var def)) return "[b]Vật phẩm không rõ[/b]";
        var sb = new StringBuilder();
        string col = UiColors.Hex(UiColors.ForRarity(def.Rarity));
        string plus = inst.EnhanceLevel > 0 ? $" +{inst.EnhanceLevel}" : "";
        sb.Append($"[b][color=#{col}]{def.Name}{plus}[/color][/b]\n");
        string kind = def.IsConsumable ? "Thuốc / tiêu hao" : def.IsGem ? "Đá khảm" : UiTextFormatter.Slot(def.Slot);
        sb.Append($"[color=#{UiColors.Hex(UiColors.TextDim)}]{kind} · {UiTextFormatter.Rarity(def.Rarity)}[/color]\n");

        var e = s.Entity;
        int requiredLevel = def.RequiredLevelFor(e);
        bool ok = def.Potion is { } potion ? PotionSlotRules.CanUse(e, potion)
            : e.Level >= requiredLevel && s.Progression.ChuyenSinh >= def.ReqChuyenSinh;
        if (def.Rank is { } rank)
            sb.AppendLine($"Cấp trang bị: {rank.Level} · Lực chiến: {rank.Power(inst.EnhanceLevel)}");
        if (def.ReqLevel > 1 || def.ReqChuyenSinh > 0)
        {
            string req = (def.Rank != null || def.IsMapMount) && def.ReqChuyenSinh > 0 ? $"Chuyển sinh {def.ReqChuyenSinh}" : UiTextFormatter.LevelReq(requiredLevel, def.ReqChuyenSinh);
            sb.AppendLine($"[color=#{UiColors.Hex(ok ? UiColors.Good : UiColors.Error)}]Yêu cầu: {req}[/color]");
        }
        if (def.WeaponType != WeaponType.None)
            sb.AppendLine($"Loại vũ khí: {GearWearRules.Name(def.WeaponType)}");
        if (!GearWearRules.Allows(def, e))
            sb.AppendLine($"[color=#{UiColors.Hex(UiColors.Error)}]Môn phái của bạn không dùng được[/color]");

        var mods = GearStats.Modifiers(def, inst, content.Items, e).ToList();
        foreach (var m in mods.Take(def.BaseModifiers.Count))
            sb.AppendLine($"[color=#{UiColors.Hex(UiColors.Link)}]{StatLabels.Line(m)}[/color]");
        if (s.Inventory.Spirits.TryGetValue(def.Slot, out var spirit) && s.Inventory.Equipped.GetValueOrDefault(def.Slot)?.InstanceId == inst.InstanceId)
            sb.AppendLine($"Uẩn linh cấp {spirit.Level} · {string.Join(", ", spirit.Modifiers(def.Slot).Select(StatLabels.Line))}");
        if (def.Potion == null && def.RestoreHp > 0) sb.Append($"Hồi {UiTextFormatter.Number((long)def.RestoreHp)} sinh lực\n");
        if (def.Potion == null && def.RestoreMp > 0) sb.Append($"Hồi {UiTextFormatter.Number((long)def.RestoreMp)} nội lực\n");
        if (def.MaxSockets > 0)
        {
            sb.AppendLine($"Lỗ khảm: {inst.SocketedGems.Count}/{def.MaxSockets}");
            foreach (var id in inst.SocketedGems)
                if (content.Items.TryGetValue(id, out var gem))
                {
                    var stats = GemRules.TryParse(id, out int type, out int grade) ? GemRules.Modifiers(def.Slot, type, grade) : gem.BaseModifiers;
                    sb.AppendLine($"• {gem.Name}: {string.Join(", ", stats.Select(StatLabels.Line))}");
                }
        }

        if (!string.IsNullOrEmpty(def.SetId) && content.Sets.TryGetValue(def.SetId, out var setDef))
        {
            int wornCount = s.Inventory.Equipped.Values.Count(w => content.Items.GetValueOrDefault(w.ItemId)?.SetId == def.SetId);
            sb.Append($"\n[color=#ffd24a]Thuộc tính bộ — {setDef.Name} ({wornCount} món):[/color]\n");
            foreach (var (reqPieces, bMods) in setDef.PieceBonuses.OrderBy(k => k.Key))
            {
                string sc = wornCount >= reqPieces ? UiColors.Hex(UiColors.Good) : UiColors.Hex(UiColors.TextDim);
                string line = string.Join(", ", bMods.Select(StatLabels.Line));
                sb.Append($"[color=#{sc}]({reqPieces} món) {line}[/color]\n");
            }
        }

        AppendCompare(sb, def, s, content, inst, mods);
        if (!string.IsNullOrWhiteSpace(def.Description)) sb.Append($"\n[i]{def.Description}[/i]\n");
        if (def.SellPriceSilver > 0) sb.Append($"\n[color=#{UiColors.Hex(UiColors.TextDim)}]Giá bán: {UiTextFormatter.Number(def.SellPriceSilver)} bạc[/color]");
        if (inst.Quantity > 1) sb.Append($"\n[color=#{UiColors.Hex(UiColors.TextDim)}]Số lượng: {inst.Quantity}[/color]");
        return sb.ToString().TrimEnd();
    }

    /// <summary>So sánh với món đang mặc ở cùng ô: xanh ▲ nếu tốt hơn, đỏ ▼ nếu kém hơn.</summary>
    private static void AppendCompare(StringBuilder sb, ItemDefinition def, PlayerSession s, ContentDatabase content, ItemInstance inst, List<StatModifier> mods)
    {
        if (def.Slot == EquipSlot.None || !s.Inventory.Equipped.TryGetValue(def.Slot, out var worn) || worn.InstanceId == inst.InstanceId) return;
        if (!content.Items.TryGetValue(worn.ItemId, out var wornDef)) return;
        var equipped = GearStats.Modifiers(wornDef, worn, content.Items, s.Entity).ToList();
        var cur = equipped.GroupBy(m => m.Stat).ToDictionary(g => g.Key, g => g.Sum(m => m.Value));
        var nw = mods.GroupBy(m => m.Stat).ToDictionary(g => g.Key, g => g.Sum(m => m.Value));
        var lines = new List<string>();
        foreach (var k in cur.Keys.Union(nw.Keys))
        {
            double d = nw.GetValueOrDefault(k) - cur.GetValueOrDefault(k);
            if (System.Math.Abs(d) < 1e-9) continue;
            bool pct = mods.Concat(equipped).Any(m => m.Stat == k && m.IsPercent);
            string c = UiColors.Hex(d > 0 ? UiColors.Good : UiColors.Error);
            lines.Add($"[color=#{c}]{(d > 0 ? "▲" : "▼")} {StatLabels.Name(k)} {StatLabels.Delta(k, d, pct)}[/color]");
        }
        if (lines.Count == 0) return;
        sb.Append($"\n[color=#{UiColors.Hex(UiColors.Accent)}]So với {wornDef.Name} đang mặc:[/color]\n").Append(string.Join("\n", lines)).Append('\n');
    }
}
