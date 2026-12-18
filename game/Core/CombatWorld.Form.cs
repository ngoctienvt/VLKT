using System;
using System.Collections.Generic;

namespace VLKT.Core;

/// <summary>
/// Trạng thái biến thân sau khi thi triển (Vô Cực Phong Lôi): nhân vật vẫn di chuyển, bay lên, tăng tốc chạy và
/// có thể bị khoá các kỹ năng khác. Client nhận pha "form" / "formend" qua sự kiện gồng.
/// </summary>
public sealed partial class CombatWorld
{
    private sealed class ActiveForm
    {
        public CombatEntity Caster = null!;
        public SkillDefinition Skill = null!;
        public int CastId;
        public double Remaining;
    }

    private readonly List<ActiveForm> _forms = new();

    /// <summary>Kỹ năng biến thân đang hiệu lực trên thực thể, null nếu không có.</summary>
    public SkillDefinition? FormOf(CombatEntity e) => _forms.Find(f => f.Caster == e)?.Skill;

    private bool FormBlocksCast(CombatEntity caster, out string error)
    {
        var form = _forms.Find(f => f.Caster == caster);
        bool locked = form != null && form.Skill.Cast!.FormLocksSkills;
        error = locked ? $"Đang trong {form!.Skill.Name}, không dùng được kỹ năng khác." : "";
        return locked;
    }

    private void StartForm(CombatEntity caster, SkillDefinition skill, int castId)
    {
        var spec = skill.Cast!;
        EndForm(caster);
        _forms.Add(new ActiveForm { Caster = caster, Skill = skill, CastId = castId, Remaining = spec.FormSeconds });
        var buff = new BuffDefinition { Id = "form:" + skill.Id, Name = skill.Name, Dispellable = false, Duration = spec.FormSeconds };
        if (spec.FormMoveSpeed != 0) buff.Modifiers.Add(new StatModifier(skill.Name, StatKey.TocChay, spec.FormMoveSpeed));
        if (spec.FormDamageImmunity != 0) buff.Modifiers.Add(new StatModifier(skill.Name, StatKey.MienDichPct, spec.FormDamageImmunity));
        if (buff.Modifiers.Count > 0) caster.Buffs.Apply(buff, caster.Id);
        OnChannel?.Invoke(new ChannelRecord(castId, caster.Id, skill.Id, "form", spec.FormSeconds, 0));
    }

    private void EndForm(CombatEntity e)
    {
        var form = _forms.Find(f => f.Caster == e);
        if (form == null) return;
        _forms.Remove(form);
        OnChannel?.Invoke(new ChannelRecord(form.CastId, e.Id, form.Skill.Id, "formend", 0, 0));
    }

    private void TickForms(double dt)
    {
        foreach (var f in _forms.ToArray())
        {
            f.Remaining -= dt;
            if (!f.Caster.IsAlive || f.Remaining <= 0) EndForm(f.Caster);
        }
    }

    private void ResetForms()
    {
        foreach (var f in _forms.ToArray()) EndForm(f.Caster);
    }
}
