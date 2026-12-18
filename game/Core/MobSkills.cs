using System;
using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core;

/// <summary>
/// Bộ kỹ năng của một loại quái/boss (map gốc: ba ability Boss_Instant 15s / Boss_Line 8s / Boss_Point 8s,
/// hàm riêng từng boss trong z0X / z0K / z0C). Nạp từ Content/mob-skills.json.
/// </summary>
public sealed class MobSkillKitDef
{
    public string UnitId { get; set; } = "";
    public string Name { get; set; } = "";
    public SkillDefinition? Instant { get; set; }
    public SkillDefinition? Line { get; set; }
    public SkillDefinition? Point { get; set; }
    /// <summary>Đòn đánh của boss (map gốc tUknf, boss có 'OikO' CREEP_ATTACK_SKILL): mỗi lần vung đòn gọi hàm riêng
    /// với FE = công kích gốc × 0,051 × k, không nhân Cuồng Bạo.</summary>
    public SkillDefinition? Attack { get; set; }
    /// <summary>Map gốc (qsjz → z0n): bị đánh hoặc vung đòn thì sau ReactDelay giây mới ra lệnh thi triển.</summary>
    public double ReactDelay { get; set; } = 0.5;
    /// <summary>Map gốc (z0O): sau chiêu Điểm, chừng ấy giây thì thử chiêu Đường thẳng nếu mục tiêu trong LineAfterPointMaxRange.</summary>
    public double LineAfterPointSeconds { get; set; } = 2.0;
    public double LineAfterPointMaxRange { get; set; } = 15.625;
    public Dictionary<string, string> Sources { get; set; } = new();

    public IEnumerable<SkillDefinition> All() => new[] { Instant, Line, Point, Attack }.Where(s => s != null)!;
}

/// <summary>Thi triển kỹ năng của quái theo AI map gốc. Một thể hiện cho mỗi con quái.</summary>
public sealed class MobSkillBrain
{
    private readonly MobSkillKitDef _kit;
    private double _reactTimer = -1, _followTimer = -1;
    private CombatEntity? _target;

    /// <summary>Map gốc: boss bị sát thương có 3% ra lệnh chainlightning (chiêu Điểm) nhắm nguồn sát thương.</summary>
    public const double PointOnDamageChancePct = 3.0;

    public MobSkillBrain(MobSkillKitDef kit) => _kit = kit;

    /// <summary>Ra lệnh chiêu Điểm ngay (nếu có và hồi xong); thành công thì hẹn chiêu Đường thẳng nối tiếp như z0O.</summary>
    public bool CastPoint(CombatEntity mob, CombatEntity target, Func<CombatEntity, SkillDefinition, CombatEntity, bool> tryCast)
    {
        if (_kit.Point == null || double.Hypot(target.X - mob.X, target.Z - mob.Z) > _kit.Point.Range) return false;
        if (!tryCast(mob, _kit.Point, target)) return false;
        _target = target;
        _followTimer = _kit.LineAfterPointSeconds;
        return true;
    }

    /// <summary>Quái vừa vung đòn hoặc vừa bị đánh (sự kiện "bị công kích"): hẹn lượt ra lệnh nếu chưa có.</summary>
    public void Provoke(CombatEntity target)
    {
        _target = target;
        if (_reactTimer < 0) _reactTimer = _kit.ReactDelay;
    }

    /// <summary>
    /// Quái vừa vung đòn đánh thường vào target (map gốc EVENT_PLAYER_UNIT_ATTACKED → tUknf, bắn cả khi đòn bị né):
    /// gọi chiêu đòn đánh qua attackProc (host cấp CombatWorld.TryMobAttackProc). Trả về true khi có chiêu được gọi.
    /// </summary>
    public bool OnSwing(CombatEntity mob, CombatEntity target, Func<CombatEntity, SkillDefinition, CombatEntity, bool> attackProc)
        => _kit.Attack != null && attackProc(mob, _kit.Attack, target);

    /// <summary>
    /// tryCast(mob, skill, target) do host cấp (CombatWorld.TryMobCast). Map gốc ra lệnh lần lượt Điểm → Đường thẳng → Tức thì;
    /// lệnh sau đè lệnh trước nên chiêu hồi xong có thứ tự ưu tiên Tức thì > Đường thẳng > Điểm.
    /// </summary>
    public void Tick(CombatEntity mob, double dt, Func<CombatEntity, SkillDefinition, CombatEntity, bool> tryCast)
    {
        if (_target is { IsAlive: false }) _target = null;
        if (_followTimer >= 0 && (_followTimer -= dt) < 0 && _target != null && _kit.Line != null
            && double.Hypot(_target.X - mob.X, _target.Z - mob.Z) < _kit.LineAfterPointMaxRange)
            tryCast(mob, _kit.Line, _target);
        if (_reactTimer < 0 || (_reactTimer -= dt) >= 0) return;
        _reactTimer = -1;
        if (_target == null) return;
        double dist = double.Hypot(_target.X - mob.X, _target.Z - mob.Z);
        if (_kit.Instant != null && tryCast(mob, _kit.Instant, _target)) return;
        if (_kit.Line != null && dist <= _kit.Line.Range && tryCast(mob, _kit.Line, _target)) return;
        CastPoint(mob, _target, tryCast);
    }
}

/// <summary>Danh mục bộ kỹ năng quái theo mã unit gốc.</summary>
public static class MobSkillCatalog
{
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, MobSkillKitDef> ByUnit = new();

    public static void Register(MobSkillKitDef kit) => ByUnit[kit.UnitId] = kit;

    public static MobSkillKitDef? For(string unitId)
        => !string.IsNullOrEmpty(unitId) && ByUnit.TryGetValue(unitId, out var k) ? k : null;
}
