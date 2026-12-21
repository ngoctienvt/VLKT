using System;
using System.Collections.Generic;

namespace VLKT.Core;

/// <summary>Một lần gồng đang diễn ra: nhân vật đứng yên; chiêu có cổng chỉ bùng phát khi gồng đủ thời gian.</summary>
public sealed class ActiveChannel
{
    public CombatEntity Caster = null!;
    public SkillDefinition Skill = null!;
    public SkillCastResult Result = null!;
    public CombatEntity? Target;
    public int Level;
    public double Elapsed;
    public bool Released;
    /// <summary>Hệ số thời gian gồng: 1 / (1 + tốc độ xuất chiêu) khi chiêu chịu ảnh hưởng tốc độ xuất chiêu.</summary>
    public double TimeScale = 1.0;
    public double Gate => Skill.Cast!.EffectiveGate * TimeScale;
    public bool MovedDuringSong => Skill.Cast!.HoldFromPulses &&
        (Caster.X != Result.OriginX || Caster.Z != Result.OriginZ);
    public double HoldOverride;
    public double Hold => HoldOverride > 0 ? HoldOverride : Skill.Cast!.HoldSeconds * TimeScale;
}

/// <summary>Sự kiện gồng gửi cho client: "start" | "release" (bùng phát) | "end" (gồng xong) | "interrupt" (bị huỷ).</summary>
public sealed record ChannelRecord(int CastId, string CasterId, string SkillId, string Phase, double Seconds, double GateSeconds, CastGeometry? Geometry = null);

public sealed partial class CombatWorld
{
    private readonly List<ActiveChannel> _channels = new();
    private bool _firingInterrupt;

    public event Action<ChannelRecord>? OnChannel;

    /// <summary>Kênh gồng hiện tại của thực thể, null nếu không gồng.</summary>
    public ActiveChannel? ChannelOf(CombatEntity e) => _channels.Find(c => c.Caster == e);

    public bool IsChanneling(CombatEntity e) => ChannelOf(e) != null;

    /// <summary>Huỷ gồng (người chơi ra lệnh khác, bị khống chế, tử vong). Chiêu có cổng chưa bùng phát thì mất hiệu ứng.</summary>
    public bool InterruptChannel(CombatEntity e)
    {
        var ch = ChannelOf(e);
        if (ch == null) return false;
        _channels.Remove(ch);
        e.IsChanneling = false;
        e.ActionLockTimer = 0;
        e.AnimState = "Stand";
        e.ActionSeq++;
        EndChannelBuffs(ch);
        RaiseChannel(ch, "interrupt");
        CancelCastOnInterrupt(ch);
        if (ch.Skill.Cast is { InterruptHealChancePct: > 0 } ih && Rng.NextDouble() * 100 <= ih.InterruptHealChancePct)
            HealPct(e, ih.InterruptHealPctMaxHp);
        if (ch.Skill.Cast is { EndHealPctMaxHp: > 0 } eh) HealPct(e, eh.EndHealPctMaxHp);
        return true;
    }

    /// <summary>Huỷ đòn chưa tới của lần gồng bị ngắt; hiệu ứng FireOnInterrupt (đang bật) phát ngay, bỏ độ trễ gốc.</summary>
    private void CancelCastOnInterrupt(ActiveChannel ch)
    {
        int castId = ch.Result.CastId;
        if (ch.Skill.Cast!.CancelStrikesOnInterrupt) _pending.RemoveAll(p => p.CastId == castId);
        // Dừng các nhịp chưa phát, giữ đạn đã rời đàn.
        else if (ch.Skill.Cast.HoldFromPulses)
            _pending.RemoveAll(p => p.CastId == castId && !p.PulseCharged);
        // Chiêu có cổng: chỉ khi bị ngắt trước lúc bùng phát (qjkd: đổi lệnh trong lúc gồng).
        if (ch.Skill.Cast.Gated && ch.Released) return;
        var immediate = new List<PendingStrike>();
        for (int i = 0; i < ch.Skill.Effects.Count; i++)
        {
            var eff = ch.Skill.Effects[i];
            if (!eff.FireOnInterrupt || !eff.Enabled) continue;
            var now = eff.CloneWithDelay(0);
            _firingInterrupt = true;
            try { BuildEffect(ch.Caster, ch.Skill, now, i, ch.Level, ch.Target, ch.Result, immediate); }
            finally { _firingInterrupt = false; }
        }
        foreach (var p in immediate) ExecuteStrike(p);
    }

    private void StartChannel(CombatEntity caster, SkillDefinition skill, SkillCastResult res, CombatEntity? target, int lv)
    {
        var spec = skill.Cast!;
        var ch = new ActiveChannel { Caster = caster, Skill = skill, Result = res, Target = target, Level = lv, Released = !spec.Gated };
        if (spec.HasteScaled)
        {
            double fastSec = caster.Buffs.ActiveBuffs.Where(b => b.Def.FastChannelSeconds > 0).Select(b => b.Def.FastChannelSeconds).DefaultIfEmpty(0).Min();
            if (fastSec > 0 && spec.HoldSeconds > 0) ch.TimeScale = fastSec / spec.HoldSeconds;
            else
            {
                var stats = caster.GetEffectiveStats();
                double haste = skill.Effects.Any(e=>e.Kind==SkillEffectKind.Trap)
                    ? stats.TrapSpeedPct + 0.5 * stats.TocDoXuatChieuPct : stats.TocDoXuatChieuPct;
                ch.TimeScale = 1.0 / (1.0 + Math.Max(0.0, haste));
            }
        }
        if (spec.HoldFromPulses && spec.PulseEffectIndex >= 0 && spec.PulseEffectIndex < skill.Effects.Count)
        {
            var pe = skill.Effects[spec.PulseEffectIndex];
            int waves = Math.Max(1, pe.BaseWavesFor(caster, lv));
            ch.HoldOverride = spec.PulseTimerStep > 0
                ? waves * spec.PulsePeriod(pe.WaveInterval)
                : pe.Delay + (waves - 1) * pe.WaveInterval + 1e-6;
            caster.ActionLockTimer = ch.Hold;
        }
        _channels.Add(ch);
        caster.IsChanneling = true;
        RaiseChannel(ch, "start");
    }

    private void TickChannels(double dt)
    {
        foreach (var ch in _channels.ToArray())
        {
            var e = ch.Caster;
            if (!e.IsAlive || !e.Buffs.CanCast || ch.MovedDuringSong) { InterruptChannel(e); continue; }
            ch.Elapsed += dt;
            var spec = ch.Skill.Cast!;
            if (!ch.Released && ch.Elapsed >= ch.Gate) Release(ch);
            if (ch.Elapsed < ch.Hold) continue;
            _channels.Remove(ch);
            e.IsChanneling = false;
            FinishPose(e, spec);
            EndChannelBuffs(ch);
            RaiseChannel(ch, "end");
            if (spec.EndHealPctMaxHp > 0) HealPct(e, spec.EndHealPctMaxHp);
        }
    }

    /// <summary>Gồng đủ thời gian: dựng và thi hành mọi hiệu ứng của chiêu tại điểm đã chọn lúc bắt đầu.</summary>
    private void Release(ActiveChannel ch)
    {
        ch.Released = true;
        if (ch.Skill.ItemCost is { ConsumeOnRelease: true } ic && ch.Caster.Inventory != null && !ch.Caster.FreeCasting)
            ch.Caster.Inventory.TryConsume(ic.ItemId, ic.CountFor(ch.Target));
        var immediate = new List<PendingStrike>();
        for (int i = 0; i < ch.Skill.Effects.Count; i++)
            if (!ch.Skill.IsProcOnlyEffect(i))
                BuildEffect(ch.Caster, ch.Skill, ch.Skill.Effects[i], i, ch.Level, ch.Target, ch.Result, immediate);
        RaiseChannel(ch, "release");
        foreach (var p in immediate) ExecuteStrike(p);
        if (ch.Skill.Cast!.EndAnim != "") PlayClip(ch.Caster, ch.Skill.Cast.EndAnim, 1.0, 0.8);
    }

    private static void EndChannelBuffs(ActiveChannel ch)
    {
        if (ch.Skill.CastImmunity != null) ch.Caster.Buffs.Remove(CastImmunityBuffId(ch.Skill));
        if (ch.Skill.Cast?.BuffEndsWithChannel != true) return;
        foreach (var eff in ch.Skill.Effects)
            if (eff.Kind == SkillEffectKind.ApplyBuff && eff.Buff is { IsDebuff: false } b) ch.Caster.Buffs.Remove(b.Id);
    }

    private static void FinishPose(CombatEntity e, SkillCastSpec spec)
    {
        if (e.AnimState.StartsWith("Clip:" + spec.EndAnim + "*") && spec.EndAnim != "") return;
        e.ActionLockTimer = 0;
        e.AnimState = "Stand";
    }

    private static void PlayClip(CombatEntity e, string clip, double speed, double lockSeconds)
    {
        e.AnimState = SkillCastSpec.ClipState(clip, speed);
        e.ActionSeq++;
        e.ActionLockTimer = lockSeconds;
    }

    private void RaiseChannel(ActiveChannel ch, string phase)
    {
        double seconds = ch.Hold;
        // VaE nhận SN6, Vac đóng thanh khi hết nhịp.
        if (phase == "start" && ch.Skill.Cast is { PulseTimerStep: > 0 } spec)
        {
            double duration = ch.Skill.Effects[spec.PulseEffectIndex].WaveDuration(ch.Caster);
            seconds = duration > 0 ? duration : spec.ChannelSeconds;
        }
        OnChannel?.Invoke(new ChannelRecord(ch.Result.CastId, ch.Caster.Id, ch.Skill.Id, phase, seconds, ch.Gate, phase == "release" ? ch.Result.Geometry : null));
    }
}
