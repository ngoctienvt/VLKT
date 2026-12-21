using System;
using System.Linq;
using VLKT.Core;

namespace VLKT.Net;

/// <summary>Yếu quyết của mật tịch (map gốc cEred / z_c khảm, ô qb tháo, zs3a nâng Cao Cấp).</summary>
public partial class CoopNetworkManager
{
    private string? RuntimeIdOfJassItem(int jassItem)
    {
        _jassToRuntimeItem ??= (Content.Sandbox?.Links ?? Array.Empty<MapItemLink>())
            .Where(l => l.RuntimeId != null).GroupBy(l => l.ItemId).ToDictionary(g => g.Key, g => g.First().RuntimeId!);
        return _jassToRuntimeItem.TryGetValue(jassItem, out var id) ? id : null;
    }

    private void SyncYeuQuyet(PlayerSession s)
    {
        int b2 = KinhMachCatalog.ResolveWc3SectIndex(s.Entity.SectId, s.Entity.Branch);
        var st = s.Entity.GetEffectiveStats();
        s.Entity.MatTich = YeuQuyetRules.Compute(s.Progression, b2).WithGates(YeuQuyetRules.Gates(s.Progression, st));
    }

    private string ActionYeuQuyetToggle(PlayerSession s, int index)
    {
        var p = s.Progression;
        string err = YeuQuyetRules.IsEquipped(p, index) ? YeuQuyetRules.Unequip(p, index) : YeuQuyetRules.Equip(p, index);
        if (err.Length > 0) return err;
        RefreshEntityModifiers(s);
        int b2 = KinhMachCatalog.ResolveWc3SectIndex(s.Entity.SectId, s.Entity.Branch);
        string name = YeuQuyetRules.Row(b2, index)?.Name ?? $"Yếu quyết {index}";
        return YeuQuyetRules.IsEquipped(p, index) ? $"Đã khảm {name} vào mật tịch." : $"Đã tháo {name} khỏi mật tịch.";
    }

    private string ActionYeuQuyetUpgrade(PlayerSession s, int index)
    {
        var p = s.Progression;
        var inv = s.Inventory;
        string? piece = RuntimeIdOfJassItem(YeuQuyetRules.TanQuyenMapItem);
        long Total() => inv.Gold * RepeatableQuestConst.Fh + inv.Silver;
        string err = YeuQuyetRules.Upgrade(p,
            bac => Total() >= bac,
            bac =>
            {
                long t = Total() - bac;
                inv.Gold = t / RepeatableQuestConst.Fh;
                inv.Silver = t % RepeatableQuestConst.Fh;
                return true;
            },
            n => piece == null ? 0 : inv.CountOf(piece),
            n => piece != null && inv.TryConsume(piece, n),
            index);
        if (err.Length > 0) return err;
        RefreshEntityModifiers(s);
        OnAudioEvent?.Invoke("gold");
        return "Bạn đã nâng cấp Yếu Quyết Cao Cấp!";
    }
}
