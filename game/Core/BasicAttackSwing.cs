using System;

namespace VLKT.Core;

/// <summary>
/// Chu kỳ đánh thường theo engine WC3 (UnitWeapons.slk của map gốc), dùng chung cho quái và anh hùng:
/// vung đòn → chờ damage point (dmgpt1 = 0,3 s) → gây sát thương → backswing (backSw1 = 0,3 s).
/// Hồi đòn (cool1) tính từ lúc bắt đầu vung. Trong lúc vung quái đứng yên; nếu mục tiêu chạy ra ngoài
/// tầm + đệm (RngBuff1 = 250), mục tiêu chết, hoặc quái bị choáng/hất trước damage point thì đòn huỷ, không gây sát thương.
/// Hai mốc thời gian co lại theo tốc đánh giống WC3 (cùng tỉ lệ với hồi đòn).
/// </summary>
public sealed class BasicAttackSwing
{
    /// <summary>Damage point mặc định của quái map gốc (dmgpt1).</summary>
    public const double DefaultDamagePoint = 0.3;
    /// <summary>Backswing mặc định của quái map gốc (backSw1).</summary>
    public const double DefaultBackswing = 0.3;
    /// <summary>Đệm tầm đánh mặc định (RngBuff1 = 250 đơn vị WC3), mét.</summary>
    public const double DefaultRangeBuffer = 250.0 / 64.0;

    public double DamagePoint { get; set; } = DefaultDamagePoint;
    public double Backswing { get; set; } = DefaultBackswing;
    public double RangeBuffer { get; set; } = DefaultRangeBuffer;

    private CombatEntity? _target;
    private double _windupLeft;
    private double _backswingLeft;

    /// <summary>Đang chờ damage point (chưa gây sát thương).</summary>
    public bool IsWindingUp => _target != null && _windupLeft > 0;
    /// <summary>Đang vung hoặc thu đòn: quái không di chuyển.</summary>
    public bool IsBusy => IsWindingUp || _backswingLeft > 0;
    public CombatEntity? Target => _target;

    public void Cancel()
    {
        _target = null;
        _windupLeft = 0;
        _backswingLeft = 0;
    }

    /// <summary>Bắt đầu vung đòn: đặt hồi đòn, phát hoạt ảnh Attack khoá hết windup + backswing.</summary>
    public void Begin(CombatEntity mob, CombatEntity target, CombatStats mobStats)
    {
        double cooldown = mobStats.AttackCooldownSeconds;
        double haste = mobStats.BaseAttackCooldown > 0 ? cooldown / mobStats.BaseAttackCooldown : 1.0;
        _target = target;
        _windupLeft = Math.Max(1e-6, DamagePoint * haste);
        _backswingLeft = Math.Max(0, Backswing * haste);
        mob.AttackCooldownTimer = cooldown;
        mob.FaceTowards(target.X, target.Z);
        mob.TriggerAction("Attack", _windupLeft + _backswingLeft);
    }

    /// <summary>
    /// Tiến đồng hồ vung đòn. Trả về mục tiêu khi vừa tới damage point và đòn còn hợp lệ (người gọi gây sát thương);
    /// null nếu chưa tới hoặc đòn bị huỷ. <paramref name="reach"/> là tầm đánh tính theo tâm (đã cộng bán kính hai bên).
    /// </summary>
    public CombatEntity? Advance(CombatEntity mob, double dt, double reach)
    {
        if (_target == null) { _backswingLeft = Math.Max(0, _backswingLeft - dt); return null; }

        if (_windupLeft > 0)
        {
            if (!mob.Buffs.CanAttack || mob.IsDisplaced || !_target.IsAlive
                || Distance(mob, _target) > reach + RangeBuffer)
            {
                InterruptWindup(mob);
                return null;
            }
            mob.FaceTowards(_target.X, _target.Z);
            _windupLeft -= dt;
            if (_windupLeft > 0) return null;
            double spill = -_windupLeft;
            _windupLeft = 0;
            var hit = _target;
            _target = null;
            _backswingLeft = Math.Max(0, _backswingLeft - spill);
            return hit;
        }

        _backswingLeft = Math.Max(0, _backswingLeft - dt);
        return null;
    }

    /// <summary>Huỷ đòn đang vung (chưa tới damage point): bỏ backswing và nhả khoá hoạt ảnh để quái đuổi tiếp.</summary>
    private void InterruptWindup(CombatEntity mob)
    {
        Cancel();
        if (mob.AnimState == "Attack") mob.ActionLockTimer = 0;
    }

    /// <summary>Thu đòn sớm khi mục tiêu đã rời tầm (AI WC3 ra lệnh đuổi mới, cắt backswing).</summary>
    public void SkipBackswing() { if (_target == null) _backswingLeft = 0; }

    public static double Distance(CombatEntity a, CombatEntity b) => double.Hypot(a.X - b.X, a.Z - b.Z);
}
