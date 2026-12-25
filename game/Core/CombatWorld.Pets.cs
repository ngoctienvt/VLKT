using System;
using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core;

/// <summary>Thi thể và Cương Thi (Ngũ Độc Thi Hồn).</summary>
public sealed partial class CombatWorld
{
    public List<Corpse> Corpses { get; } = new();
    /// <summary>Thông báo cho người chơi (vd. "Cương thi đang được triệu hồi!").</summary>
    public event Action<CombatEntity, string>? OnNotice;

    public void Notify(CombatEntity who, string msg) => OnNotice?.Invoke(who, msg);

    /// <summary>Thi Phù (zpD loại 3): tạo thi thể của bản thân tại chỗ.</summary>
    public Corpse AddCorpse(CombatEntity owner, CuongThiType t, double x, double z)
    {
        var c = new Corpse { Id = NewSpawnId("corpse"), OwnerId = owner.Id, UnitId = t.UnitId, Name = t.Name, X = x, Z = z, FacingDeg = owner.FacingDeg, Remaining = CuongThiRules.CorpseSeconds };
        Corpses.Add(c);
        return c;
    }

    private void TickCorpses(double dt)
    {
        for (int i = Corpses.Count - 1; i >= 0; i--)
        {
            Corpses[i].Remaining -= dt;
            if (Corpses[i].Remaining <= 0) Corpses.RemoveAt(i);
        }
    }

    public CombatEntity? PetOf(CombatEntity owner, string kind)
        => Summons.FirstOrDefault(s => s.IsAlive && s.OwnerId == owner.Id && s.PetKind == kind);

    public event Action<CombatEntity>? OnPetCreated;

    /// <summary>Ngự Thi Thuật kết thúc gồng: tìm thi thể của mình quanh điểm, đủ Tà Linh thì hồi sinh (zmO/zmm/zmB).</summary>
    private void RaiseCorpseAt(CombatEntity caster, SkillEffectDef eff, int lv, SkillCastResult res)
    {
        var def = eff.RaiseCorpse ?? new RaiseCorpseDef();
        Notify(caster, $"Trị Tà Linh hiện tại: {CuongThiRules.TaLinh(caster)}");
        var corpse = Corpses.Where(c => c.OwnerId == caster.Id && double.Hypot(c.X - res.TargetX, c.Z - res.TargetZ) <= def.Radius)
            .OrderBy(c => double.Hypot(c.X - res.TargetX, c.Z - res.TargetZ)).FirstOrDefault();
        if (corpse == null || CuongThiData.ByUnit(corpse.UnitId) is not { } type) { Fizzle(caster, res); return; }
        if (PetOf(caster, def.PetKind) != null) { Notify(caster, "Cương thi đang được triệu hồi!"); Fizzle(caster, res); return; }
        if (CuongThiRules.TaLinh(caster) < type.TaLinhRequired) { Fizzle(caster, res); return; }
        var pet = AddCuongThi(caster, type, lv, def, corpse.X, corpse.Z, corpse.FacingDeg);
        Corpses.Remove(corpse);
        var rec = new SummonRecord(pet.Id, caster.Id, res.SkillId, pet.UnitTypeId, pet.X, pet.Z, 0);
        res.Summons.Add(rec);
        OnSummon?.Invoke(rec, "created");
        OnPetCreated?.Invoke(pet);
    }

    private CombatEntity AddCuongThi(CombatEntity owner, CuongThiType type, int lv, RaiseCorpseDef def, double x, double z, double facingDeg)
    {
        var pet = CuongThiRules.Build(type, owner, lv, NewSpawnId("pet"), def);
        pet.X = x; pet.Z = z; pet.FacingDeg = facingDeg;
        Register(pet);
        CuongThiRules.ApplyOwnerPetMods(pet, owner);
        pet.CurrentHp = pet.GetEffectiveStats().MaxHp;
        Summons.Add(pet);
        return pet;
    }

    /// <summary>Bậc Cương Thi đang sống để ghi vào bản lưu (Dk2). Oán Hồn, Địa Ngục Thi Vương không được lưu: 0.</summary>
    public int CuongThiTierOf(CombatEntity owner)
        => Summons.Where(s => s.IsAlive && s.OwnerId == owner.Id).Select(s => CuongThiData.ByUnit(s.UnitTypeId)?.Tier ?? 0).DefaultIfEmpty(0).Max();

    /// <summary>
    /// Nhân vật vừa vào game (xEwnw): bỏ thú và thi thể còn sót của phiên trước cùng mã, rồi gọi lại Cương Thi theo bậc đã lưu
    /// ngay tại chỗ chủ, đầy máu, theo cấp Ngự Thi Thuật và mật tịch hiện tại. Không xét lại Trị Tà Linh, không tốn Thi Phù.
    /// </summary>
    public CombatEntity? RestoreCuongThi(CombatEntity owner, int tier)
    {
        Summons.RemoveAll(s => s.OwnerId == owner.Id);
        Corpses.RemoveAll(c => c.OwnerId == owner.Id);
        if (CuongThiData.ByTier(tier) is not { } type) return null;
        Register(owner);
        foreach (var (id, lv) in owner.SkillLevels)
        {
            if (lv <= 0 || !Catalog.TryGetValue(id, out var skill) || !skill.Effects.Any(e => e.Kind == SkillEffectKind.RaiseCorpse)) continue;
            skill = MatTichSkillMods.Apply(skill, owner, () => Rng.NextDouble() * 100);
            var def = skill.Effects.First(e => e.Kind == SkillEffectKind.RaiseCorpse).RaiseCorpse ?? new RaiseCorpseDef();
            return AddCuongThi(owner, type, lv + skill.EffectLevelBonus, def, owner.X, owner.Z, owner.FacingDeg);
        }
        return null;
    }
}
