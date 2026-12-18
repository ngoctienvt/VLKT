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
        bool ok = e.Level >= def.ReqLevel && s.Progression.ChuyenSinh >= def.ReqChuyenSinh;
        if (def.ReqLevel > 1 || def.ReqChuyenSinh > 0)
            sb.Append($"[color=#{UiColors.Hex(ok ? UiColors.Good : UiColors.Error)}]Yêu cầu: {UiTextFormatter.LevelReq(def.ReqLevel, def.ReqChuyenSinh)}[/color]\n");

        foreach (var m in def.BaseModifiers) sb.Append($"[color=#{UiColors.Hex(UiColors.Link)}]{StatLabels.Line(m)}[/color]\n");
        if (def.Potion == null && def.RestoreHp > 0) sb.Append($"Hồi {UiTextFormatter.Number((long)def.RestoreHp)} sinh lực\n");
        if (def.Potion == null && def.RestoreMp > 0) sb.Append($"Hồi {UiTextFormatter.Number((long)def.RestoreMp)} nội lực\n");
        if (def.MaxSockets > 0) sb.Append($"Lỗ khảm: {inst.SocketedGems.Count}/{def.MaxSockets}\n");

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

        AppendCompare(sb, def, s, content, inst);
        if (!string.IsNullOrWhiteSpace(def.Description)) sb.Append($"\n[i]{def.Description}[/i]\n");
        if (def.SellPriceSilver > 0) sb.Append($"\n[color=#{UiColors.Hex(UiColors.TextDim)}]Giá bán: {UiTextFormatter.Number(def.SellPriceSilver)} bạc[/color]");
        if (inst.Quantity > 1) sb.Append($"\n[color=#{UiColors.Hex(UiColors.TextDim)}]Số lượng: {inst.Quantity}[/color]");
        return sb.ToString().TrimEnd();
    }

    /// <summary>So sánh với món đang mặc ở cùng ô: xanh ▲ nếu tốt hơn, đỏ ▼ nếu kém hơn.</summary>
    private static void AppendCompare(StringBuilder sb, ItemDefinition def, PlayerSession s, ContentDatabase content, ItemInstance inst)
    {
        if (def.Slot == EquipSlot.None || !s.Inventory.Equipped.TryGetValue(def.Slot, out var worn) || worn.InstanceId == inst.InstanceId) return;
        if (!content.Items.TryGetValue(worn.ItemId, out var wornDef)) return;
        var cur = wornDef.BaseModifiers.GroupBy(m => m.Stat).ToDictionary(g => g.Key, g => g.Sum(m => m.Value));
        var nw = def.BaseModifiers.GroupBy(m => m.Stat).ToDictionary(g => g.Key, g => g.Sum(m => m.Value));
        var lines = new List<string>();
        foreach (var k in cur.Keys.Union(nw.Keys))
        {
            double d = nw.GetValueOrDefault(k) - cur.GetValueOrDefault(k);
            if (System.Math.Abs(d) < 1e-9) continue;
            bool pct = def.BaseModifiers.Concat(wornDef.BaseModifiers).FirstOrDefault(m => m.Stat == k)?.IsPercent ?? false;
            string c = UiColors.Hex(d > 0 ? UiColors.Good : UiColors.Error);
            lines.Add($"[color=#{c}]{(d > 0 ? "▲" : "▼")} {StatLabels.Name(k)} {StatLabels.Delta(k, d, pct)}[/color]");
        }
        if (lines.Count == 0) return;
        sb.Append($"\n[color=#{UiColors.Hex(UiColors.Accent)}]So với {wornDef.Name} đang mặc:[/color]\n").Append(string.Join("\n", lines)).Append('\n');
    }
}
