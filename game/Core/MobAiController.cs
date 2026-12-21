using System;
using System.Collections.Generic;

namespace VLKT.Core;

public enum MobAiState { Idle, Chase, Attack, ReturnHome }

public sealed class MobAiController
{
    public MobAiState State { get; private set; } = MobAiState.Idle;
    public double AggroRange { get; set; } = 10.0;
    public double LeashRange { get; set; } = 22.0;
    /// <summary>Tầm vũ khí (mét, rangeN1/64), tính từ mép va chạm; tầm theo tâm = AttackRange + bán kính hai bên.</summary>
    public double AttackRange { get; set; } = 1.8;

    /// <summary>Bị đánh từ xa thì quái đuổi theo người gần nhất trong bán kính này (giây còn lại tính bằng <see cref="_provokedTimer"/>).</summary>
    public double ProvokedAggroRange { get; set; } = 30.0;
    private double _provokedTimer;
    private readonly Queue<(double x, double z)> _waypoints = new();
    private double _repathTimer;
    private CombatEntity? _target;
    /// <summary>Id thực thể mà quái đang nhắm đánh (chỉ đọc, phục vụ HUD/Auto).</summary>
    public string CurrentTargetId => _target is { IsAlive: true } ? _target.Id : "";

    /// <summary>Chu kỳ đánh thường WC3 (damage point, backswing, đệm tầm) của quái này.</summary>
    public BasicAttackSwing Swing { get; } = new();

    /// <summary>Về tới nhà thì hồi đầy máu (quái thường); thú triệu hồi của người chơi không hồi.</summary>
    public bool HealOnReturnHome { get; set; } = true;

    /// <summary>Mục tiêu bị chỉ định (vd. Dẫn Hồn Tà Chú): đuổi đánh bất kể tầm phát hiện và không bị kéo về nhà.</summary>
    public CombatEntity? ForcedTarget { get; set; }
    private bool HasForcedTarget => ForcedTarget is { IsAlive: true };

    /// <summary>Bộ kỹ năng của quái (null = chỉ đánh thường).</summary>
    public MobSkillBrain? Skills { get; set; }

    /// <summary>Quái bị đánh thường (sự kiện "bị công kích", map gốc qsjz): boss hẹn lượt ra chiêu nhắm kẻ đánh.</summary>
    public void OnAttackedBy(CombatEntity attacker)
    {
        Skills?.Provoke(attacker);
        // Quái đang rảnh (chưa có mục tiêu sống) quay sang đánh kẻ vừa đánh mình, như creep WC3.
        if ((_target == null || !_target.IsAlive) && attacker.Team != 1) _target = attacker;
    }

    /// <summary>
    /// Quái nhận sát thương từ bất kỳ nguồn nào (map gốc bIfx8 → zqd, nhánh TAUREN): boss bật Cuồng Bạo khi máu ≤ 50%,
    /// và 3% ra lệnh chiêu Điểm nhắm nguồn sát thương. Trả về true khi vừa bật Cuồng Bạo.
    /// </summary>
    public bool OnDamagedBy(CombatEntity mob, CombatEntity? source, Random rng,
        Func<CombatEntity, SkillDefinition, CombatEntity, bool>? tryCast)
    {
        if (!mob.IsBoss || !mob.IsAlive) return false;
        // zqd → z84: kiểm tra khi nhận sát thương, không phải mỗi frame.
        if (double.Hypot(mob.X - mob.HomeX, mob.Z - mob.HomeZ) > 4000.0 / 64
            && rng.NextDouble() <= 0.30)
        {
            System.Diagnostics.Debug.WriteLine($"[z84] {mob.Id} ({mob.X},{mob.Z}) -> ({mob.HomeX},{mob.HomeZ})");
            mob.X = mob.HomeX;
            mob.Z = mob.HomeZ;
            Swing.Cancel();
            _target = null;
            _waypoints.Clear();
            _repathTimer = _provokedTimer = 0;
            State = MobAiState.Idle;
            mob.AnimState = "Stand";
            BossRageRules.OnLeashReset(mob);
            mob.CurrentHp = mob.AiLastHp = mob.GetEffectiveStats().MaxHp;
        }
        if (source != null && source.IsAlive && Skills != null && tryCast != null && mob.Buffs.CanCast
            && rng.NextDouble() * 100.0 <= MobSkillBrain.PointOnDamageChancePct)
            Skills.CastPoint(mob, source, tryCast);
        return BossRageRules.OnBossDamaged(mob);
    }

    public void Update(
        CombatEntity mob,
        IReadOnlyList<CombatEntity> players,
        double dt,
        Random rng,
        Action<CombatEntity, DamageResult>? onHit = null,
        PathingMap? pathing = null,
        Action<CombatEntity, CombatEntity>? onAttacked = null,
        Func<CombatEntity, SkillDefinition, CombatEntity, bool>? tryCast = null,
        Func<CombatEntity, SkillDefinition, CombatEntity, bool>? attackProc = null)
    {
        if (!mob.IsAlive || mob.IsStaticDummy) return;
        // Map gốc ra lệnh kỹ năng boss cả khi bị trói chân hay không di chuyển được; chỉ khống chế cấm chiêu mới chặn.
        if (Skills != null && tryCast != null && mob.Buffs.CanCast) Skills.Tick(mob, dt, tryCast);
        if (mob.IsDisplaced || mob.BaseStats.TocChay <= 0) { Swing.Cancel(); return; }
        if (UpdateConfused(mob, dt, rng, pathing)) return;

        // Bị trúng đòn (máu giảm so với lần kiểm trước) thì nổi giận và mở rộng tầm phát hiện một lúc
        if (mob.AiLastHp != double.MaxValue && mob.CurrentHp < mob.AiLastHp - 0.01) _provokedTimer = 8.0;
        mob.AiLastHp = mob.CurrentHp;
        if (_provokedTimer > 0) _provokedTimer = Math.Max(0, _provokedTimer - dt);
        double aggro = _provokedTimer > 0 ? Math.Max(AggroRange, ProvokedAggroRange) : AggroRange;

        if (_repathTimer > 0) _repathTimer = Math.Max(0, _repathTimer - dt);

        // 1. Đòn đang vung: chờ damage point rồi gây sát thương; quái đứng yên tới hết backswing.
        if (Swing.Target is { } swingTarget)
        {
            var hit = Swing.Advance(mob, dt, ReachTo(mob, swingTarget));
            if (hit != null) LandBasicAttack(mob, hit, rng, onHit);
        }
        else if (Swing.IsBusy)
        {
            Swing.Advance(mob, dt, 0);
        }

        bool canMove = mob.Buffs.CanMove;
        double distHome = double.Hypot(mob.X - mob.HomeX, mob.Z - mob.HomeZ);
        if (!mob.IsBoss && !HasForcedTarget && distHome > LeashRange && !Swing.IsWindingUp) { State = MobAiState.ReturnHome; _target = null; }

        if (HasForcedTarget && State == MobAiState.ReturnHome) State = MobAiState.Idle;
        if (State == MobAiState.ReturnHome)
        {
            Swing.Cancel();
            if (!canMove) return;
            MoveTowards(mob, mob.HomeX, mob.HomeZ, dt, pathing);
            if (double.Hypot(mob.X - mob.HomeX, mob.Z - mob.HomeZ) < HomeArrivalTolerance(mob))
            {
                if (HealOnReturnHome) mob.CurrentHp = mob.GetEffectiveStats().MaxHp;
                BossRageRules.OnLeashReset(mob);
                _waypoints.Clear();
                State = MobAiState.Idle;
                if (mob.ActionLockTimer <= 0) mob.AnimState = "Stand";
            }
            return;
        }

        var target = PickTarget(mob, players, aggro);
        if (target == null)
        {
            Swing.Cancel();
            State = distHome > HomeArrivalTolerance(mob) + 0.4 ? MobAiState.ReturnHome : MobAiState.Idle;
            if (State == MobAiState.Idle)
            {
                _waypoints.Clear();
                if (mob.ActionLockTimer <= 0) mob.AnimState = "Stand";
            }
            return;
        }

        double dist = BasicAttackSwing.Distance(mob, target);
        double reach = ReachTo(mob, target);
        if (Swing.IsWindingUp) { State = MobAiState.Attack; return; }

        if (dist <= reach)
        {
            State = MobAiState.Attack;
            _waypoints.Clear();
            if (Swing.IsBusy) return; // đang thu đòn (backswing)
            mob.FaceTowards(target.X, target.Z);
            if (mob.AttackCooldownTimer <= 0 && mob.Buffs.CanAttack)
            {
                BeginBasicAttack(mob, target, rng, onAttacked, attackProc);
                // Bước nhỏ hơn damage point thì đòn chưa trúng; dt lớn (máy chậm) xử lý luôn trong tick này.
                var hit = Swing.Advance(mob, dt, reach);
                if (hit != null) LandBasicAttack(mob, hit, rng, onHit);
            }
            else if (mob.ActionLockTimer <= 0)
            {
                mob.AnimState = "Stand";
            }
            return;
        }

        // Mục tiêu rời tầm: bỏ backswing, đuổi theo (AI WC3 ra lệnh đánh mới, cắt hoạt ảnh thu đòn).
        Swing.SkipBackswing();
        if ((dist <= aggro * 1.4 || HasForcedTarget) && canMove)
        {
            State = MobAiState.Chase;
            if (mob.AnimState == "Attack") mob.ActionLockTimer = 0;
            MoveTowards(mob, target.X, target.Z, dt, pathing);
        }
        else if (mob.ActionLockTimer <= 0)
        {
            mob.AnimState = "Stand";
        }
    }

    /// <summary>
    /// Ngưỡng coi là đã về nhà: tách va chạm giữ các quái chung một chỗ đứng cách nhau ~2 bán kính,
    /// nên ngưỡng phải rộng hơn thế, nếu không quái bị đẩy ra sẽ đi về mãi không tới.
    /// </summary>
    private static double HomeArrivalTolerance(CombatEntity mob) => Math.Max(0.6, mob.CollisionRadius * 2.5);

    /// <summary>Tầm đánh theo tâm: tầm vũ khí (rangeN1) cộng bán kính va chạm hai bên, như WC3 đo từ mép tới mép.</summary>
    private double ReachTo(CombatEntity mob, CombatEntity target)
        => AttackRange + mob.CollisionRadius + target.CollisionRadius;

    /// <summary>
    /// Giữ mục tiêu đang đánh (WC3 không đổi mục tiêu mỗi khung hình); chỉ chọn người gần nhất khi mục tiêu cũ
    /// chết, đổi phe hoặc chạy quá xa (1,4 × tầm phát hiện). Mục tiêu mới phải nằm trong tầm phát hiện.
    /// </summary>
    private CombatEntity? PickTarget(CombatEntity mob, IReadOnlyList<CombatEntity> players, double aggro)
    {
        if (ForcedTarget is { IsAlive: true } forced && forced.Team != mob.Team) return _target = forced;
        if (_target != null && _target.IsAlive && _target.Team != mob.Team && !_target.Buffs.IsStealthed && Contains(players, _target)
            && BasicAttackSwing.Distance(mob, _target) <= aggro * 1.4)
            return _target;

        _target = null;
        double bestDist = double.MaxValue;
        foreach (var p in players)
        {
            if (!p.IsAlive || p.Team == mob.Team || p.Buffs.IsStealthed) continue;
            double d = BasicAttackSwing.Distance(mob, p);
            if (d < bestDist) { bestDist = d; _target = p; }
        }
        if (_target != null && bestDist > aggro) _target = null;
        return _target;
    }

    private static bool Contains(IReadOnlyList<CombatEntity> list, CombatEntity e)
    {
        for (int i = 0; i < list.Count; i++) if (ReferenceEquals(list[i], e)) return true;
        return false;
    }

    /// <summary>
    /// Bắt đầu vung: đặt hồi đòn, phát hoạt ảnh. Sự kiện "bị công kích" (EVENT_PLAYER_UNIT_ATTACKED) của WC3 bắn lúc
    /// bắt đầu vung, nên boss hẹn chiêu, đòn kèm theo (attackProc) và phản ứng của người bị đánh chạy ở đây.
    /// </summary>
    private void BeginBasicAttack(CombatEntity mob, CombatEntity target, Random rng,
        Action<CombatEntity, CombatEntity>? onAttacked,
        Func<CombatEntity, SkillDefinition, CombatEntity, bool>? attackProc)
    {
        Swing.Begin(mob, target, mob.GetEffectiveStats());
        Skills?.Provoke(target);
        if (attackProc != null) Skills?.OnSwing(mob, target, attackProc);
        if (onAttacked != null) onAttacked(mob, target);
        else AttackedReactionRules.OnAttacked(mob, target, rng);
    }

    /// <summary>Tới damage point: lăn sát thương đánh thường và trừ máu mục tiêu.</summary>
    private static void LandBasicAttack(CombatEntity mob, CombatEntity target, Random rng,
        Action<CombatEntity, DamageResult>? onHit)
    {
        if (target.IsEvading) return; // đang né bằng Khinh Công: đòn đánh thường của quái trượt
        var st = mob.GetEffectiveStats();
        var dmgKind = mob.IsInternalAttack ? DamageKind.Internal : DamageKind.Physical;
        var tst = target.GetEffectiveStats();
        var res = DamageCalculator.Calculate(
            st, tst, dmgKind,
            0, 1.0, target.Buffs.IsWounded, rng.NextDouble(), rng.NextDouble(),
            ignoreDodgeRoll: tst.BoQuaNeTranhPct > 0 ? rng.NextDouble() : 1.0,
            blockRoll: tst.BlockChancePct > 0 ? rng.NextDouble() : 1.0,
            procDamageRoll: st.ProcDamageBonusPct > 0 ? rng.NextDouble() : 1.0);
        if (!res.IsDodged && !target.Invulnerable)
        {
            double dealt = DamageNegateRules.Apply(target, res.FinalDamage, rng);
            target.CurrentHp = Math.Max(0, target.CurrentHp - Math.Max(0, ManaShieldRules.Apply(target, dealt)));
            target.LastAttackerName = mob.Name;
        }
        if (!target.IsAlive) BossRageRules.OnKilledHero(mob);
        onHit?.Invoke(target, res);
    }

    /// <summary>Hỗn loạn: bỏ đòn/mục tiêu, đi tới điểm ngẫu nhiên đổi mỗi 0,3s (zze). Trả true nếu đang hỗn loạn.</summary>
    private bool UpdateConfused(CombatEntity mob, double dt, Random rng, PathingMap? pathing)
    {
        var step = ConfuseWander.Tick(mob, dt, rng, out double wx, out double wz);
        if (step == ConfuseWanderStep.None) return false;
        if (step == ConfuseWanderStep.Started)
        {
            Swing.Cancel();
            _target = null;
            _waypoints.Clear();
            _confuseDest = null;
            if (mob.ActionLockTimer <= 0) mob.AnimState = "Stand";
            return true;
        }
        if (step == ConfuseWanderStep.NewPoint)
        {
            _confuseDest = (wx, wz);
            _waypoints.Clear();
        }
        if (_confuseDest is { } d && mob.Buffs.CanMove)
        {
            State = MobAiState.Chase;
            MoveTowards(mob, d.x, d.z, dt, pathing);
        }
        return true;
    }

    private (double x, double z)? _confuseDest;

    private void MoveTowards(CombatEntity mob, double tx, double tz, double dt, PathingMap? pathing)
    {
        double destX = tx, destZ = tz;
        if (_waypoints.Count > 0)
        {
            var wp = _waypoints.Peek();
            if (double.Hypot(wp.x - mob.X, wp.z - mob.Z) < 0.45)
            {
                _waypoints.Dequeue();
            }
            if (_waypoints.Count > 0)
            {
                var nextWp = _waypoints.Peek();
                destX = nextWp.x;
                destZ = nextWp.z;
            }
        }

        double dx = destX - mob.X, dz = destZ - mob.Z;
        double d = double.Hypot(dx, dz);
        if (d < 0.05) return;

        double speedMeters = mob.GetEffectiveStats().EffectiveMoveSpeed / 64.0;
        double step = Math.Min(d, speedMeters * dt);
        double nx = mob.X + (dx / d) * step;
        double nz = mob.Z + (dz / d) * step;

        bool moved = true;
        if (pathing != null)
        {
            moved = pathing.TryResolveStep(mob.X, mob.Z, nx, nz, PathingMap.DefaultActorRadius, out double rx, out double rz);
            double actualMove = double.Hypot(rx - mob.X, rz - mob.Z);
            if (actualMove > 1e-4)
            {
                // Quay mặt theo hướng muốn đi, không theo hướng trượt tường (tránh giật mặt khi cọ tường).
                mob.FaceTowards(destX, destZ);
                mob.X = rx;
                mob.Z = rz;
            }
            // If blocked or stuck against a wall, compute a short A* detour
            if ((!moved || actualMove < step * 0.25) && _repathTimer <= 0)
            {
                _repathTimer = 0.6;
                _waypoints.Clear();
                var path = Pathfinder.FindPath(pathing, mob.X, mob.Z, tx, tz, maxExpandedNodes: 600);
                foreach (var pt in path) _waypoints.Enqueue(pt);
            }
        }
        else
        {
            mob.FaceTowards(nx, nz);
            mob.X = nx;
            mob.Z = nz;
        }

        if (moved && mob.ActionLockTimer <= 0)
        {
            mob.AnimState = "Walk";
        }
    }
}
