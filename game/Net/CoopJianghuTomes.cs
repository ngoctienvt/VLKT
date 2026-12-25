using System;
using System.Linq;
using VLKT.Core;

namespace VLKT.Net;

/// <summary>Mật Tịch Giang Hồ: đổi cuốn đang dùng (z0g), phím V (reuy), Võ Lâm Mật Tịch (Vft), đánh thường của 4 phổ đầu.</summary>
public partial class CoopNetworkManager
{
    /// <summary>ui action "jianghu": a = "equip" (n = cuốn, 0 = bỏ) | "cast".</summary>
    private string ActionJianghu(PlayerSession s, string a, int n)
    {
        switch (a)
        {
            case "equip":
            {
                if (n == s.Progression.JianghuEquipped) return "";
                // z0g gỡ hiệu lực cuốn cũ; buff Lăng Ba đang bật thì tắt theo.
                s.Entity.Buffs.Remove(JianghuTomeRules.BuffId(JianghuTomeRules.LangBaVuBo));
                string msg = JianghuTomeRules.Equip(s.Progression, n);
                RefreshEntityModifiers(s);
                return msg;
            }
            case "cast": return CastJianghuTome(s);
            default: return "Thao tác không hợp lệ.";
        }
    }

    private string CastJianghuTome(PlayerSession s)
    {
        var hero = s.Entity;
        int c8 = s.Progression.JianghuEquipped;
        if (!hero.IsAlive) return "Không thể thao tác khi đang trọng thương !";
        if (c8 == 0 || JianghuTomeRules.Cooldown(c8) <= 0) return "";
        if (hero.SkillCooldowns.TryGetValue(JianghuTomeRules.CooldownKey(c8), out double left) && left > 0)
            return $"Giãn cách kỹ năng: {Math.Ceiling(left)} giây!";
        int c2 = JianghuTomeRules.Level(s.Progression, c8);
        string langBa = JianghuTomeRules.BuffId(JianghuTomeRules.LangBaVuBo);
        var st = hero.GetEffectiveStats();
        var r = JianghuTomeRules.Activate(c8, c2, st, hero.Buffs.ActiveBuffs.Any(b => b.Def.Id == langBa));
        if (r == null) return "";
        hero.SkillCooldowns[JianghuTomeRules.CooldownKey(c8)] = JianghuTomeRules.Cooldown(c8);
        if (r.Heal > 0) hero.CurrentHp = Math.Min(st.MaxHp, hero.CurrentHp + r.Heal);
        if (r.RemoveLangBa) hero.Buffs.Remove(langBa);
        if (r.Buff != null) hero.Buffs.Replace(r.Buff, hero.Id);
        OnAudioEvent?.Invoke("skill");
        return "";
    }

    /// <summary>Võ Lâm Mật Tịch (Vft → lJ63): nâng cuốn đang dùng cùng bậc; không hợp thì giữ lại vật phẩm.</summary>
    private string? TryUseJianghuUpgradeItem(PlayerSession s, ItemDefinition def)
    {
        if (JassIndexOfItem(def.Id) is not int j || JianghuTomeRules.UpgradeTierOfMapItem(j) is not (> 0 and var tier)) return null;
        if (!JianghuTomeRules.UpgradeEquipped(s.Progression, tier, out string msg)) return msg;
        s.Inventory.RemoveItem(def.Id, 1);
        RefreshEntityModifiers(s);
        return msg;
    }

    /// <summary>czx32 / iYqn / xOgu / uHi25: vung đòn đánh thường gây thêm (1.4 + 0.6×cấp) công kích nếu dùng phổ 1–4 đúng kiểu đánh.</summary>
    private void ApplyJianghuBasicAttack(PlayerSession s, CombatEntity mob)
    {
        var p = s.Progression;
        int c8 = p.JianghuEquipped;
        if (c8 is < 1 or > 4 || !mob.IsAlive) return;
        int b2 = KinhMachCatalog.ResolveWc3SectIndex(s.Entity.SectId, s.Entity.Branch);
        if (JianghuTomeRules.BasicAttackBonus(c8, JianghuTomeRules.Level(p, c8), b2) is not { } bonus) return;
        var hero = s.Entity;
        var tst = mob.GetEffectiveStats();
        // zO3/zO4/zBO/zdl: VrK(..., fZ) → Vô hệ, không theo hệ môn phái.
        var hst = hero.GetEffectiveStats().Clone();
        hst.Element = JianghuTomeRules.BasicAttackElement;
        var res = DamageCalculator.Calculate(hst, tst, bonus.Kind, 0, bonus.Mult, mob.Buffs.IsWounded,
            _rng.NextDouble(), _rng.NextDouble(),
            ignoreDodgeRoll: tst.BoQuaNeTranhPct > 0 ? _rng.NextDouble() : 1.0,
            blockRoll: tst.BlockChancePct > 0 ? _rng.NextDouble() : 1.0,
            procDamageRoll: hst.ProcDamageBonusPct > 0 ? _rng.NextDouble() : 1.0,
            statProcRoll: _rng.NextDouble());
        double dealt = res.IsDodged ? 0 : DamageNegateRules.Apply(mob, res.FinalDamage * Difficulty.DamageMult(hero, mob), _rng);
        if (dealt <= 0) return;
        double before = mob.CurrentHp;
        mob.CurrentHp = Math.Max(0, before - dealt);
        Combat?.Sink.Report(hero, mob, before - mob.CurrentHp,
            new DamageTag(DamageOrigin.JianghuTome, $"mattichgh_{c8}", ElementMult: DamageTag.ElementOf(res, bonus.Kind)));
        OnMobDamaged(mob, hero);
        EmitCombatVfx("attack", (float)mob.X, (float)mob.Z, (float)dealt, res.IsCrit);
        if (!mob.IsAlive)
        {
            HandleMobKilled(s, mob);
            s.AutoAttackTargetMobId = "";
            s.AttackSwing.Cancel();
        }
    }
}
