using System;
using System.Linq;
using System.Collections.Generic;

namespace VLKT.Core;

public sealed partial class CombatWorld
{
    /// <summary>Thực thi một đòn: chọn nạn nhân theo shape, tính sát thương qua cổng duy nhất, phát sự kiện.</summary>
    private StrikeRecord? ExecuteStrike(PendingStrike p)
    {
        var eff = p.Effect ?? p.Skill.Effects[p.EffectIndex];
        if (!p.Caster.IsAlive && p.CastId != 0) return null;

        if (eff.WaveAnim.Length > 0) PlayClip(p.Caster, eff.WaveAnim, eff.WaveAnimSpeed, eff.WaveInterval);
        if (eff.FollowCaster)
        {
            p.OriginX = p.CenterX = p.Caster.X;
            p.OriginZ = p.CenterZ = p.Caster.Z;
            // zgK, zg5: lấy vị trí boss tại từng nhịp, rồi mới chọn điểm rơi.
            if (eff.ScatterSquareHalf > 0)
            {
                p.CenterX += (2 * Rng.NextDouble() - 1) * eff.ScatterSquareHalf;
                p.CenterZ += (2 * Rng.NextDouble() - 1) * eff.ScatterSquareHalf;
            }
        }
        // nc2v scans a small disc but only the final zoq burst deals damage.
        if (eff.BurstRadius > 0)
        {
            double head = Math.Min(eff.Length, p.TravelFrom + eff.TravelSpeed * MissileStep);
            p.CenterX = p.OriginX + p.DirX * head;
            p.CenterZ = p.OriginZ + p.DirZ * head;
            if (head < eff.Length && !AllEntities().Any(v => v.IsAlive &&
                SkillHitShapeResolver.TeamMatches(p.Caster, v, eff.TargetTeam) &&
                double.Hypot(v.X - p.CenterX, v.Z - p.CenterZ) <= eff.LineWidth / 2))
            {
                p.TravelFrom = head;
                p.DueAt += MissileStep;
                _pending.Add(p);
                return null;
            }
        }
        var rec = new StrikeRecord
        {
            CastId = p.CastId, StrikeIndex = p.StrikeIndex, CasterId = p.Caster.Id, SkillId = p.Skill.Id,
            EffectIndex = p.EffectIndex, Wave = p.Wave,
            X = eff.Shape == SkillShape.SelfCircle ? p.OriginX : p.CenterX,
            Z = eff.Shape == SkillShape.SelfCircle ? p.OriginZ : p.CenterZ
        };

        bool sampled = eff.SampleMissileDisc && eff.TravelSpeed > 0 && eff.Shape == SkillShape.Line;
        var victims = eff.BurstRadius > 0 ? AllEntities().Where(v => v.IsAlive &&
            SkillHitShapeResolver.TeamMatches(p.Caster, v, eff.TargetTeam) &&
            double.Hypot(v.X - p.CenterX, v.Z - p.CenterZ) <= eff.BurstRadius).ToList() : sampled ? new List<CombatEntity>() : eff.Kind == SkillEffectKind.Dash && !(eff.DashStep > 0 && eff.Shape == SkillShape.TargetCircle)
            ? AllEntities().Where(e => e.IsAlive && SkillHitShapeResolver.TeamMatches(p.Caster, e, eff.TargetTeam) &&
                SkillHitShapeResolver.DistanceToSegment(e.X, e.Z, p.DashStartX, p.DashStartZ, p.CenterX, p.CenterZ) <= eff.LineWidth / 2.0).ToList()
            : SkillHitShapeResolver.Select(eff, p.Caster, p.OriginX, p.OriginZ, p.DirX, p.DirZ,
                p.CenterX, p.CenterZ, p.Target, AllEntities());
        if (eff.BurstRadius <= 0 && eff.TravelSpeed > 0 && eff.Shape == SkillShape.Line)
        {
            bool first = p.TravelHits == null;
            victims = AdvanceMissile(p, eff, victims);
            if (!first && victims.Count == 0) return null;
        }
        if (eff.MaxTargets > 0 && victims.Count > eff.MaxTargets)
            victims = victims.OrderBy(_ => Rng.Next()).Take(eff.MaxTargets).ToList();

        double scale = eff.ScaleAt(p.Level);
        double flat = eff.FlatBase + eff.FlatPerLevel * (p.Level - 1);
        if (eff.BonusInternalScale > 0)
            flat += scale * eff.BonusInternalScale * p.Caster.GetEffectiveStats().NoiKich;
        if (eff.ScaleOnBaseAttack)
        {
            var cs = p.Caster.GetEffectiveStats();
            double rage = eff.IgnoreRage ? 1.0 : BossRageRules.SkillDamageMult(p.Caster);
            flat += scale * (p.Caster.IsInternalAttack ? cs.NoiKich : cs.NgoaiCong) * rage;
            scale = 0;
        }
        // zFC lăn phụ hiệu một lần khi tạo sóng, không lăn lại cho mỗi nạn nhân dọc đường.
        if (eff.ProcPerWave && !p.WaveProcResolved)
        {
            p.WaveProcResolved = true;
            foreach (var proc in RollProcs(p.Caster, eff, p.Level))
            {
                p.DamageMult *= proc.DamageMultiplier;
                p.KnockbackGuaranteed |= proc.KnockbackGuaranteed;
                p.ExtraStun += proc.StunSeconds;
                if (proc.NoKhiGain != 0) p.Caster.AddNoKhi(proc.NoKhiGain);
                if (proc.SelfBuff != null) GiveBuff(p.Caster, p.Caster, proc.SelfBuff, null);
                p.ExtraBuff ??= proc.TargetBuff;
            }
        }
        double tagMult = p.EffectIndex == -1 ? 1 : p.Caster.GetTagDamageMultiplier(p.Skill.Tags);
        double mult = tagMult * p.DamageMult;
        if (eff.AllPotentialBonusDivisor > 0)
        {
            int basePot = p.Caster.IsPlayer ? JassCombatCurves.StartingPotential : 0;
            double totalPot = p.Caster.Potentials.SucManh + p.Caster.Potentials.GanCot
                            + p.Caster.Potentials.NoiCong + p.Caster.Potentials.ThanPhap + basePot * 4;
            double bonus = (totalPot / eff.AllPotentialBonusDivisor) * 0.01;
            if (eff.AllPotentialBonusCap > 0) bonus = Math.Min(eff.AllPotentialBonusCap, bonus);
            mult *= 1.0 + bonus;
        }
        int rl = p.Caster.MatTichCaoCapLevel;
        if (eff.CaoCap is { } ccWave && rl > 0 && ccWave.WaveEscalationPct > 0 && p.Wave > 0)
            mult *= Math.Pow(1.0 + ccWave.WaveEscalationPct, p.Wave);
        double stun = eff.StunSeconds + p.ExtraStun;

        for (int h = 0; h < Math.Max(1, eff.Hits); h++)
        {
            int previousTargets = 0;
            foreach (var v in victims)
            {
                if (!v.IsAlive) { continue; }
                // Người chơi đang né (Khinh Công): đòn của quái/boss trượt hẳn, không sát thương, không dính hiệu ứng.
                if (v.IsPlayer && v.IsEvading && !p.Caster.IsPlayer)
                {
                    rec.Hits.Add(new HitEntry(v.Id, 0, false, true, false));
                    continue;
                }
                var atk = p.Caster.GetEffectiveStats();
                // Coating already captured Ot at application; OO and oQ remain live per tick.
                if (p.EffectIndex == -1) { atk = atk.Clone(); atk.DocSat = 0; }
                if (eff.Element is { } el && atk.Element != el) { atk = atk.Clone(); atk.Element = el; }
                var def = v.GetEffectiveStats();
                if (eff.IgnoreDefensePct > 0)
                {
                    def = def.Clone();
                    def.NgoaiPhong *= 1.0 - eff.IgnoreDefensePct;
                    def.NoiPhong *= 1.0 - eff.IgnoreDefensePct;
                }
                bool oneHit = p.Caster.OneHitKill && !v.IsPlayer && !v.IsStaticDummy;
                var dr = DamageCalculator.Calculate(atk, def, eff.DamageKind, flat, scale, v.Buffs.IsWounded,
                    (eff.IgnoreDodge || oneHit) ? 1.0 : Rng.NextDouble(), Rng.NextDouble(), eff.Quang,
                    ignoreDodgeRoll: def.BoQuaNeTranhPct > 0 ? Rng.NextDouble() : 1.0);
                double vMult = mult + tagMult * eff.DamagePerPreviousTarget * previousTargets++;
                if (!v.IsBoss && !v.IsPlayer) vMult *= eff.NonBossDamageMult;
                if (eff.ArmorBonusDamageCap > 0 && def.NgoaiPhong > 0)
                {
                    double armorRatio = def.NgoaiPhong * 0.01 / (def.NgoaiPhong * 0.01 + 1.0);
                    vMult *= Math.Min(eff.ArmorBonusDamageCap, 1.0 + armorRatio * 4.0);
                }
                double dealt = dr.IsDodged ? 0 : (oneHit ? Math.Max(dr.FinalDamage * vMult, v.CurrentHp) : dr.FinalDamage * vMult);
                // Xác suất hóa giải 100% hoặc giảm 50% (S6V Linh Cổ) sát thương nhận vào.
                if (dealt > 0 && !oneHit)
                {
                    foreach (var b in v.Buffs.ActiveBuffs)
                    {
                        if (b.Def.DamageNegateChancePct > 0 && Rng.NextDouble() * 100.0 <= b.Def.DamageNegateChancePct)
                        {
                            dealt = 0;
                            break;
                        }
                        if (b.Def.DamageHalveChancePct > 0 && Rng.NextDouble() * 100.0 <= b.Def.DamageHalveChancePct)
                            dealt *= 0.5;
                    }
                }
                // Đòn không có hệ số (map gốc không gọi VrK, chỉ khống chế / trừ % sinh lực) thì không gây sát thương.
                bool noDamage = flat == 0 && scale == 0;
                if (noDamage) dealt = 0;
                // zgW và zLC: SetUnitState trước VrK, vẫn tôn trọng luật né của game.
                if (h == 0 && !dr.IsDodged && eff.TargetManaLossPct > 0) v.CurrentMp *= 1.0 - eff.TargetManaLossPct;
                if (h == 0 && !dr.IsDodged && eff.TargetHpLossPct > 0 && !v.Invulnerable) v.CurrentHp *= 1.0 - eff.TargetHpLossPct;
                bool killed = !dr.IsDodged && !noDamage && dealt > 0 && Sink.Apply(p.Caster, v, dealt, p.Skill.Id);
                // Phản đòn sát thương kỹ năng (DtJ = 93: La Hán Trận, Càn Khôn Đại Na Di).
                if (dealt > 0 && def.ReflectDamagePct > 0 && p.Caster.IsAlive && !ReferenceEquals(p.Caster, v))
                    Sink.Apply(v, p.Caster, dealt * def.ReflectDamagePct, "reflect");
                rec.Hits.Add(new HitEntry(v.Id, dealt, dr.IsCrit, dr.IsDodged, killed));
                if (!v.IsAlive) continue;
                // Né: không sát thương, không mất sinh lực / nội lực, buff có lợi không áp; debuff (khống chế) vẫn dính
                // vì trong JASS các zz? gọi độc lập với VrK.
                bool dodged = dr.IsDodged;
                void Give(BuffDefinition b) { if (!dodged || b.IsDebuff) GiveBuff(p.Caster, v, b, null); }
                if (eff.Buff != null)
                {
                    var lb = LeveledBuff(p.Caster, eff, p.Level);
                    if (p.ExtraBuffDuration > 0) { lb = CloneBuff(lb); lb.Duration += p.ExtraBuffDuration; }
                    Give(lb);
                }
                if (p.ExtraBuff != null && h == 0 && (!eff.PreventProcRefresh ||
                    !v.Buffs.ActiveBuffs.Any(b => b.Def.Id == p.ExtraBuff.Id))) Give(p.ExtraBuff);
                if (h == 0 && eff.CaoCap is { } ccHit && rl > 0)
                {
                    if (!dodged && (ccHit.HitHealPctMaxHpBase > 0 || ccHit.HitHealPctMaxHpPerRl > 0) && p.Caster.IsAlive)
                    {
                        double cMax = p.Caster.GetEffectiveStats().MaxHp;
                        p.Caster.CurrentHp = Math.Min(cMax, p.Caster.CurrentHp + (ccHit.HitHealPctMaxHpBase + ccHit.HitHealPctMaxHpPerRl * rl) * cMax);
                    }
                    if (ccHit.TargetDebuffMods.Count > 0 && eff.Buff == null)
                    {
                        var rdb = new BuffDefinition
                        {
                            Id = $"debuff_cc_{p.Skill.Id}", Name = $"{p.Skill.Name} (Cao Cấp)", IsDebuff = true,
                            Duration = ccHit.TargetDebuffDuration > 0 ? ccHit.TargetDebuffDuration : 5.0,
                            Modifiers = ccHit.TargetDebuffMods.Select(m => new StatModifier($"cc_{p.Skill.Id}", m.Stat, m.At(rl))).ToList()
                        };
                        Give(rdb);
                    }
                    if (ccHit.TargetKnockdownSeconds > 0)
                    {
                        var kd = new BuffDefinition
                        {
                            Id = $"kd_cc_{p.Skill.Id}", Name = "Đánh Ngã", IsDebuff = true,
                            Duration = ccHit.TargetKnockdownSeconds, Control = ControlStatus.Knockdown,
                            ControlRatePct = ccHit.TargetKnockdownChanceBase + ccHit.TargetKnockdownChancePerRl * rl
                        };
                        Give(kd);
                    }
                }
                if (h == 0 && !dodged && eff.NonBossTargetHpLossPct > 0 && !v.IsBoss && !v.Invulnerable
                    && v.CurrentHp / Math.Max(1.0, def.MaxHp) > eff.NonBossTargetHpLossPct)
                    v.CurrentHp *= 1.0 - eff.NonBossTargetHpLossPct;
                if (h == 0)
                    foreach (var hb in eff.HitBuffs)
                        if (!(eff.ProcReplacesStun && p.ExtraStun > 0 && hb.Control == ControlStatus.Stun)) Give(hb);
                if (stun > 0 && h == 0) Give(StunBuff(stun));
                if (h == 0)
                {
                    if (eff.CoatingChancePct > 0) TryApplyCoating(p, v, atk, eff.CoatingChancePct);
                    ApplyKnockback(p, eff, v);
                    double stop = eff.StopOrderPct + eff.StopOrderPerLevel * p.Level;
                    if (stop > 0 && Rng.NextDouble() * 100 <= stop)
                    {
                        InterruptChannel(v);
                        OnStopOrder?.Invoke(v);
                    }
                }
                if (h == 0 && !dodged && eff.OnHit.Count > 0) ScheduleChildren(p, eff.OnHit, v.X, v.Z, v);
            }
        }
        OnStrike?.Invoke(rec);
        return rec;
    }

    // zoA and zom start independent timers, even if another poison is already active.
    private void TryApplyCoating(PendingStrike parent, CombatEntity victim, CombatStats stats, double chance)
    {
        var caster = parent.Caster;
        int level = caster.SkillLevels.GetValueOrDefault("duong_mon_06");
        if (level <= 0 || Rng.NextDouble() * 100 > chance) return;
        double damage = (9 + level) * stats.EffectiveNoiCong + stats.DocSat;
        if (caster.Buffs.ActiveBuffs.Any(b => b.Def.Id == "buff_cc_self_duong_mon_14"))
            damage *= 1 + caster.MatTichCaoCapLevel * 0.06;
        var poison = new SkillEffectDef
        {
            Kind = SkillEffectKind.Damage, Shape = SkillShape.Single, DamageKind = DamageKind.Poison,
            FlatBase = damage, StatScale = 0, IgnoreDodge = true
        };
        for (int tick = 1; tick <= 3; tick++)
            _pending.Add(new PendingStrike
            {
                CastId = parent.CastId, StrikeIndex = NextStrikeIndex(parent.CastId), EffectIndex = -1,
                Skill = parent.Skill, Effect = poison, Caster = caster, Target = victim, Level = level,
                DueAt = Time + tick, Wave = tick - 1, TotalWaves = 3, CenterX = victim.X, CenterZ = victim.Z
            });
    }

    private static BuffDefinition StunBuff(double seconds) => new()
    {
        Id = "stun_skill", Name = "Choáng", IsDebuff = true, Duration = seconds, Control = ControlStatus.Stun
    };
}
