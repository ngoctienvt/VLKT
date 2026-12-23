using System;
using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core;

/// <summary>
/// Cổ thuật Ngũ Độc Cổ Sư: dấu cổ trên mục tiêu (ability đánh dấu của map gốc) quyết định vòng lặp độc / nổ còn chạy hay không,
/// Thi Cổ phản sát thương, Tàm Cổ cộng hưởng theo Độc Cổ / Thi Cổ đang có trên mục tiêu.
/// </summary>
public sealed partial class CombatWorld
{
    // (nạn nhân, Id buff dấu) → lần thi triển gắn gần nhất và lúc dấu tự hết hạn.
    private readonly Dictionary<(string VictimId, string BuffId), (int CastId, double ExpiresAt)> _boundBuffs = new();

    private void RegisterBoundBuff(PendingStrike p, CombatEntity v, BuffDefinition b)
    {
        if (!v.Buffs.ActiveBuffs.Any(x => x.Def.Id == b.Id)) return;
        _boundBuffs[(v.Id, b.Id)] = (p.CastId, Time + b.Duration);
    }

    /// <summary>Dấu cổ của đúng lần thi triển này còn trên mục tiêu (hết hạn tự nhiên trùng nhịp cuối vẫn tính là còn).</summary>
    private bool BoundBuffHolds(PendingStrike p, SkillEffectDef eff, CombatEntity target)
    {
        if (!target.IsAlive) return false;
        if (!_boundBuffs.TryGetValue((target.Id, eff.BoundToTargetBuff), out var mark) || mark.CastId != p.CastId) return false;
        if (target.Buffs.ActiveBuffs.Any(b => b.Def.Id == eff.BoundToTargetBuff)) return true;
        return mark.ExpiresAt >= p.DueAt - 1e-6;
    }

    /// <summary>Trả về false nếu đòn bị bỏ vì dấu cổ đã mất.</summary>
    private bool CheckBoundStrike(PendingStrike p, SkillEffectDef eff)
    {
        if (eff.BoundToTargetBuff.Length == 0 || p.Target is not { } t) return true;
        if (eff.BoundDetonate)
        {
            if (_boundBuffs.TryGetValue((t.Id, eff.BoundToTargetBuff), out var mark) && mark.CastId != p.CastId) return false;
            (p.CenterX, p.CenterZ) = (t.X, t.Z);
            return true;
        }
        return BoundBuffHolds(p, eff, t);
    }

    /// <summary>Đòn nổ gắn dấu cổ: dấu mất sớm (bị giải, mục tiêu chết) thì nổ ngay tại chỗ mục tiêu.</summary>
    private void TickBoundDetonations()
    {
        foreach (var p in _pending)
        {
            if (p.DueAt <= Time || p.Target is not { } t) continue;
            var eff = p.Effect ?? p.Skill.Effects[p.EffectIndex];
            if (!eff.BoundDetonate || eff.BoundToTargetBuff.Length == 0) continue;
            if (!_boundBuffs.TryGetValue((t.Id, eff.BoundToTargetBuff), out var mark) || mark.CastId != p.CastId) continue;
            if (t.IsAlive && t.Buffs.ActiveBuffs.Any(b => b.Def.Id == eff.BoundToTargetBuff)) continue;
            p.DueAt = Time;
        }
    }

    /// <summary>Thi Cổ: buff trúng đòn mang phản sát thương theo Nội công của người thi triển.</summary>
    private BuffDefinition WithDealtReflect(PendingStrike p, SkillEffectDef eff, CombatEntity v, BuffDefinition hb)
    {
        double coef = eff.HitBuffDealtReflectNoiCongBase + eff.HitBuffDealtReflectNoiCongPerLevel * p.Level;
        if (coef <= 0) return hb;
        int basePot = p.Caster.IsPlayer ? JassCombatCurves.StartingPotential : 0;
        double flat = coef * (p.Caster.Potentials.NoiCong + basePot) * p.Caster.GetTagDamageMultiplier(p.Skill.Tags);
        if (eff.HitBuffHalfAtChuyenSinhDiff > 0 && v.ChuyenSinh - p.Caster.ChuyenSinh == eff.HitBuffHalfAtChuyenSinhDiff) flat *= 0.5;
        // zoX: Vm2 ×zB8(BL) — mục tiêu mang Tâm Cổ thì ×(1 + .04 Nx30) (BonusVsTargetBuff của hiệu ứng).
        if (eff.BonusVsTargetBuff.Length > 0 && v.Buffs.ActiveBuffs.Any(b => b.Def.Id == eff.BonusVsTargetBuff)) flat *= eff.BonusVsTargetBuffMult;
        var c = hb.CloneDefinition();
        c.DealtDamageReflectFlat = flat;
        return c;
    }

    /// <summary>Tàm Cổ zBV: chọn mục đầu tiên khớp trạng thái hiện có của mục tiêu.</summary>
    private void ApplyConditionalHitBuffs(PendingStrike p, SkillEffectDef eff, CombatEntity v)
    {
        foreach (var c in eff.ConditionalHitBuffs)
        {
            if (!c.RequireTargetBuffs.All(id => v.Buffs.ActiveBuffs.Any(b => b.Def.Id == id))) continue;
            if (c.TargetBuff != null) GiveBuff(p.Caster, v, c.TargetBuff, null, p.Skill.Id);
            if (c.CasterBuff != null && p.Caster.IsAlive)
            {
                p.Caster.Buffs.Replace(c.CasterBuff, p.Caster.Id);
                RaiseBuffGiven(p.Caster, c.CasterBuff, null);
            }
            return;
        }
    }
}
