using System;
using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core;

/// <summary>
/// Bức tường bằng nhiều mảnh có sinh lực, chặn đường đi (VDK Huyền Vũ Kiếm Trận zdg / zdi / qvyuq): các mảnh xếp trên đường
/// vuông góc hướng thi triển, tâm là điểm chọn. Tường đứng bằng thời gian buff của chính hiệu ứng (BuffDurationBase + PerLevel × cấp).
/// </summary>
public sealed class UnitWallDef
{
    public string UnitId { get; set; } = "";
    public string Name { get; set; } = "";
    public string Model { get; set; } = "";
    public double ModelScale { get; set; } = 1.0;
    public int Pieces { get; set; } = 13;
    public double Spacing { get; set; } = 50 / 64.0;
    /// <summary>Mảnh hiện ra sau từng này giây kể từ lúc đặt; thời gian đứng tính cả đoạn này.</summary>
    public double AppearDelay { get; set; } = 0.5;
    public double HpPerLevel { get; set; }
    /// <summary>Ngoại phòng của mảnh = sinh lực / giá trị này (BlzSetUnitArmor(B3 / 200)).</summary>
    public double ArmorHpDivisor { get; set; } = 200;
    public double CollisionRadius { get; set; } = 12 / 64.0;
    public ElementType Element { get; set; } = ElementType.VoHe;
    /// <summary>Kẻ địch cách một mảnh không quá PushRadius lúc đặt bị đẩy PushDistance theo hướng thi triển.</summary>
    public double PushRadius { get; set; }
    public double PushDistance { get; set; }
    public double PushSeconds { get; set; } = 0.2;
    /// <summary>Phụ hiệu lăn một lần khi đặt: trúng thì mỗi RegenInterval giây các mảnh còn sống đầy lại sinh lực.</summary>
    public ProcDef? RegenProc { get; set; }
    public double RegenInterval { get; set; } = 0.5;
}

public sealed partial class SkillEffectDef
{
    public UnitWallDef? UnitWall { get; set; }
}

public sealed partial class CombatWorld
{
    private sealed class UnitWall
    {
        public CombatEntity Owner = null!;
        public string SkillId = "", BuffId = "";
        public UnitWallDef Def = null!;
        public int Level;
        public List<(double X, double Z)> Spots = new();
        public List<CombatEntity> Pieces = new();
        public double AppearAt, ExpiresAt, NextRegen;
        public bool Built, Regen;
    }

    private readonly List<UnitWall> _unitWalls = new();

    private void CreateUnitWall(CombatEntity caster, SkillDefinition skill, SkillEffectDef eff, UnitWallDef def, int lv, SkillCastResult res)
    {
        var wall = new UnitWall
        {
            Owner = caster, SkillId = skill.Id, BuffId = eff.Buff?.Id ?? "", Def = def, Level = lv,
            AppearAt = Time + def.AppearDelay, ExpiresAt = Time + eff.BuffDurationBase + eff.BuffDurationPerLevel * lv,
            NextRegen = Time + def.AppearDelay + def.RegenInterval,
            Regen = def.RegenProc != null && RollProcs(caster, new SkillEffectDef { Procs = { def.RegenProc } }, lv, res).Count > 0
        };
        double half = (def.Pieces - 1) / 2.0;
        for (int i = 0; i < def.Pieces; i++)
        {
            double along = (i - half) * def.Spacing;
            double x = res.TargetX - res.DirZ * along, z = res.TargetZ + res.DirX * along;
            if (Pathing == null || Pathing.IsWalkable(x, z, 0)) wall.Spots.Add((x, z));
        }
        PushFromWall(caster, skill, def, wall.Spots, res);
        _unitWalls.Add(wall);
    }

    private void PushFromWall(CombatEntity caster, SkillDefinition skill, UnitWallDef def, List<(double X, double Z)> spots, SkillCastResult res)
    {
        if (def.PushDistance <= 0) return;
        var push = new SkillEffectDef
        {
            KnockbackDistance = def.PushDistance, KnockbackSeconds = def.PushSeconds, KnockbackDirection = "cast", KnockbackChancePct = 100
        };
        var strike = new PendingStrike { Caster = caster, Skill = skill, DirX = res.DirX, DirZ = res.DirZ, CenterX = res.TargetX, CenterZ = res.TargetZ };
        foreach (var e in AllEntities().Where(e => e.IsAlive && e.Team != caster.Team
                     && spots.Exists(s => double.Hypot(e.X - s.X, e.Z - s.Z) <= def.PushRadius)).ToList())
            ApplyKnockback(strike, push, e);
    }

    private void TickUnitWalls(double dt)
    {
        const double eps = 1e-9;
        for (int i = _unitWalls.Count - 1; i >= 0; i--)
        {
            var w = _unitWalls[i];
            if (!w.Built && Time >= w.AppearAt - eps) BuildWall(w);
            foreach (var p in w.Pieces) if (p.IsAlive) p.Tick(dt);
            foreach (var p in w.Pieces.Where(p => !p.IsAlive || Time >= w.ExpiresAt - eps).ToList())
            {
                Pathing?.RemoveBlocker(p.Id);
                p.LifetimeRemaining = 0; // TickSummons bỏ mảnh này và báo "expired"
                w.Pieces.Remove(p);
            }
            for (; w.Built && w.NextRegen <= Time + eps; w.NextRegen += w.Def.RegenInterval)
                if (w.Regen) foreach (var p in w.Pieces) p.CurrentHp = p.GetEffectiveStats().MaxHp;
            if (!w.Built || w.Pieces.Count > 0) continue;
            _unitWalls.RemoveAt(i);
            // Suj về 0 khi không còn mảnh nào: các chiêu mạnh hơn "khi có Kiếm Trận" thôi được cộng.
            if (w.BuffId.Length > 0 && !_unitWalls.Exists(o => o.Owner == w.Owner && o.BuffId == w.BuffId)) w.Owner.Buffs.Remove(w.BuffId);
        }
    }

    private void BuildWall(UnitWall w)
    {
        w.Built = true;
        double hp = w.Def.HpPerLevel * w.Level;
        foreach (var (x, z) in w.Spots)
        {
            var piece = new CombatEntity
            {
                Id = NewSpawnId("wall"), Name = w.Def.Name, UnitTypeId = w.Def.UnitId, Team = w.Owner.Team, OwnerId = w.Owner.Id,
                IsSummon = true, IsBarrier = true, LifetimeRemaining = w.ExpiresAt - Time, X = x, Z = z, CollisionRadius = w.Def.CollisionRadius,
                CurrentHp = hp,
                BaseStats = new CombatStats
                {
                    MaxHp = hp, NgoaiPhong = w.Def.ArmorHpDivisor > 0 ? hp / w.Def.ArmorHpDivisor : 0, Element = w.Def.Element,
                    NoiPhong = 0, NeTranh = 0, BaoKich = 0, TocChay = 0, KnockbackResistPct = 1
                }
            };
            Register(piece);
            Summons.Add(piece);
            w.Pieces.Add(piece);
            Pathing?.AddBlocker(piece.Id, x, z, Pathing.SealedRadius(w.Def.Spacing));
            OnSummon?.Invoke(new SummonRecord(piece.Id, w.Owner.Id, w.SkillId, w.Def.UnitId, x, z, piece.LifetimeRemaining), "created");
        }
    }

    private void ClearUnitWalls()
    {
        foreach (var p in _unitWalls.SelectMany(w => w.Pieces)) Pathing?.RemoveBlocker(p.Id);
        _unitWalls.Clear();
    }
}
