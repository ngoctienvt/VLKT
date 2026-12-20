using System;

namespace VLKT.Core;

/// <summary>
/// NMK Đại Từ Đại Bi Chú (zc0/zcw): đồng đội anh hùng đã trọng thương đầu tiên trong Radius quanh điểm đích, chưa có lời mời,
/// nhận lời mời hồi sinh (PctBase + PctPerLevel × cấp)% trong 30 giây; phụ hiệu Cửu Khí Quy Chân nâng lên 100%.
/// Tốn 1 vật phẩm CostItemId (b4 ≥ 2 nửa), thiếu thì báo CostMessage.
/// </summary>
public sealed class ReviveAllyDef
{
    public double Radius { get; set; } = 200 / 64.0;
    public int PctBase { get; set; } = 40;
    public int PctPerLevel { get; set; } = 4;
    public string ProcName { get; set; } = "Cửu Khí Quy Chân";
    public double FullChanceBase { get; set; } = 7;
    public double FullChancePerLevel { get; set; } = 1;
    public double FullChanceCap { get; set; } = 80;
    public string CostItemId { get; set; } = "";
    public string CostMessage { get; set; } = "";
    /// <summary>zcw/zc9 (yếu quyết uO ô 12): người được hồi sinh nhận Ab = ShieldPct trong 5 giây.</summary>
    public double ShieldPct { get; set; }
}

public sealed partial class SkillEffectDef
{
    public ReviveAllyDef? ReviveAlly { get; set; }
}

public sealed partial class CombatWorld
{
    /// <summary>Host: tìm người chơi trọng thương trong bán kính quanh (x, z) chưa có lời mời và gửi lời mời pct%; true nếu có người nhận.
    /// pct = 0: chỉ hỏi có người như vậy hay không, không gửi gì.</summary>
    public Func<CombatEntity, double, double, double, int, double, bool>? OfferRevive { get; set; }

    private void TryOfferRevive(CombatEntity caster, ReviveAllyDef def, int lv, double x, double z)
    {
        if (OfferRevive == null) return;
        int pct = def.PctBase + def.PctPerLevel * lv;
        double chance = Math.Min(def.FullChanceCap, def.FullChanceBase + def.FullChancePerLevel * lv
            + caster.GetEffectiveStats().TiLePhatDongPhuPct * 100);
        if (Rng.NextDouble() * 100 <= chance) { pct = 100; Notify(caster, def.ProcName); }
        if (def.CostItemId.Length > 0 && caster.Inventory != null && !caster.FreeCasting && caster.Inventory.CountOf(def.CostItemId) < 1)
        {
            // zc0 chỉ báo thiếu khi thật sự có người để hồi sinh: thử với pct = 0 để hỏi host có ai không.
            if (OfferRevive(caster, x, z, def.Radius, 0, 0)) Notify(caster, def.CostMessage);
            return;
        }
        if (OfferRevive(caster, x, z, def.Radius, pct, def.ShieldPct) && def.CostItemId.Length > 0 && caster.Inventory != null && !caster.FreeCasting)
            caster.Inventory.RemoveItem(def.CostItemId, 1);
    }
}
