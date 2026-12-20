using System;
using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core;

/// <summary>Chiêu tác động lên thú cưng của người thi triển (Cương Thi của Ngũ Độc Thi Hồn).</summary>
public sealed partial class CombatWorld
{
    private static readonly SkillDefinition PetAuraSkill = new() { Id = "pet_aura", Name = "pet_aura" };

    /// <summary>Gỡ thú khỏi bản đồ ngay (RemoveUnit), không để lại thi thể.</summary>
    public void RemovePet(CombatEntity pet)
    {
        if (!Summons.Remove(pet)) return;
        pet.CurrentHp = 0;
        pet.DeathCorpseTimer = 0;
        OnSummon?.Invoke(new SummonRecord(pet.Id, pet.OwnerId, "", pet.UnitTypeId, pet.X, pet.Z, 0), "expired");
    }

    /// <summary>tl467: mục tiêu là thú của mình và máu ≤ MaxHpPct% thì nổ; trả về hệ số nhân cho sát thương còn lại.</summary>
    private double TryDetonatePet(CombatEntity caster, SkillDefinition skill, PetDetonateDef def, int lv, CombatEntity? target,
        SkillCastResult res, List<PendingStrike> immediate)
    {
        if (target == null || PetOf(caster, def.PetKind) != target) return 1.0;
        double maxHp = target.GetEffectiveStats().MaxHp;
        if (maxHp <= 0 || target.CurrentHp / maxHp * 100 > def.MaxHpPct) return 1.0;
        var blast = new SkillEffectDef
        {
            Kind = SkillEffectKind.Damage, Shape = SkillShape.TargetCircle, TargetTeam = TargetTeam.Enemy,
            DamageKind = def.DamageKind, Radius = def.Radius, ScaleOnBaseAttack = true, IgnoreRage = true,
            StatScale = def.ScaleBase, StatScalePerLevel = def.ScalePerLevel
        };
        immediate.Add(new PendingStrike
        {
            CastId = res.CastId, StrikeIndex = NextStrikeIndex(res.CastId), EffectIndex = 0, Effect = blast,
            Skill = skill, Caster = caster, Level = lv, DueAt = Time,
            OriginX = target.X, OriginZ = target.Z, CenterX = target.X, CenterZ = target.Z
        });
        RemovePet(target);
        return def.ThenDamageMult;
    }

    private IEnumerable<CombatEntity> PetRecipients(CombatEntity caster, SkillEffectDef eff)
        => PetOf(caster, eff.ApplyToPet) is { } pet ? new[] { pet } : Array.Empty<CombatEntity>();

    /// <summary>Chỉ số buff lên thú tính theo chỉ số của chính con thú (zBe: R2I(V6E × công kích gốc)).</summary>
    private static BuffDefinition WithPetPctMods(CombatEntity caster, CombatEntity pet, SkillEffectDef eff, int lv, BuffDefinition def)
    {
        if (eff.PetBuffPctMods.Count == 0) return def;
        var c = CloneBuff(def);
        var cs = caster.GetEffectiveStats();
        var ps = pet.GetEffectiveStats();
        foreach (var m in eff.PetBuffPctMods)
            c.Modifiers.Add(new StatModifier(def.Id + ":pet", m.Stat, Math.Floor(m.ValueFor(lv, cs) * ps.SourceValue(m.Stat))));
        return c;
    }

    /// <summary>Nhịp buff cần thế giới: rút máu thú (Hấp Hồn Khí) và hào quang độc quanh thú (Tà Độc Công).</summary>
    private void OnWorldBuffTick(CombatEntity bearer, BuffInstance buff)
    {
        var d = buff.Def;
        if (d.DrainPetPct > 0 && PetOf(bearer, d.DrainPetKind) is { } pet)
        {
            double pq = pet.GetEffectiveStats().MaxHp;
            if (pq > 0 && pet.CurrentHp / pq > d.DrainPetPct)
            {
                pet.CurrentHp -= d.DrainPetPct * pq;
                bearer.CurrentHp = Math.Min(bearer.GetEffectiveStats().MaxHp, bearer.CurrentHp + d.DrainPetPct * pq);
            }
        }
        if (d.AuraPoisonFlat > 0 && d.AuraRadius > 0 && FindEntity(buff.SourceEntityId) is { } owner)
        {
            var eff = new SkillEffectDef
            {
                Kind = SkillEffectKind.Damage, Shape = SkillShape.TargetCircle, TargetTeam = TargetTeam.Enemy,
                DamageKind = DamageKind.Poison, Radius = d.AuraRadius, MaxTargets = d.AuraMaxTargets,
                FlatBase = d.AuraPoisonFlat, StatScale = 0, IgnoreDodge = true
            };
            ExecuteStrike(new PendingStrike
            {
                CastId = 0, EffectIndex = 0, Effect = eff, Skill = PetAuraSkill, Caster = owner, Level = 1, DueAt = Time,
                OriginX = bearer.X, OriginZ = bearer.Z, CenterX = bearer.X, CenterZ = bearer.Z
            });
        }
    }
}
