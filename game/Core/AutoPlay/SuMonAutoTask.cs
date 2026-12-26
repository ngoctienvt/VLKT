using System;
using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core.AutoPlay;

/// <summary>Việc đang làm khi treo máy: đặt bộ lọc, điểm neo và ra các lệnh ngoài chiến đấu.</summary>
public interface IAutoTask
{
    /// <summary>Đang được đưa đi hoặc tự chạy đường dài: đổi khu vực lúc này là bình thường.</summary>
    bool Travelling { get; }
    /// <summary>Sắp đổi vùng vì việc đang làm (đi xe, hoặc về thành sau khi trọng thương), không phải do người chơi tự đi.</summary>
    bool ExpectsZoneChange => Travelling;
    /// <summary>Việc đang làm, để hiện cho người chơi.</summary>
    string Status { get; }
    /// <summary>Chạy trước khi chọn mục tiêu.</summary>
    void Prepare(AutoPlaySnapshot snap, AutoPlayConfig config, AutoPlayState state);
    /// <summary>null = để bộ não đánh như thường; có giá trị = làm lệnh này thay cho đánh.</summary>
    AutoIntent? Decide(AutoPlaySnapshot snap, AutoPlayConfig config, AutoPlayState state);
    /// <summary>Không có gì để đánh, hỏi trước khi nhặt đồ và về điểm neo. null = làm như thường.</summary>
    AutoIntent? Idle(AutoPlaySnapshot snap, AutoPlayConfig config, AutoPlayState state) => null;
    /// <summary>Lúc nhân vật đang trọng thương.</summary>
    AutoIntent WhenDead(AutoPlaySnapshot snap);
}

/// <summary>Những gì phần Godot cho biết ngoài ảnh chụp chiến đấu.</summary>
public sealed record SuMonWorld(RepeatableQuestState Quest, (double X, double Z)? Master, IReadOnlyDictionary<string, MobCatalogEntry>? Units);

/// <summary>
/// Tự làm Sư Môn trọn vòng. Bước đang làm luôn suy ra từ trạng thái nhiệm vụ thật, nên tắt game giữa chừng vẫn làm tiếp được.
/// </summary>
public sealed class SuMonAutoTask : IAutoTask
{
    public const string GoAction = "su_mon_go", PickAction = "su_mon_pick", SlotAction = "shop_slot", RespawnAction = "respawn_town";
    public const string TalkSlot = "123", CancelSlot = "124", MilestoneSlot = "125";
    public const double MasterRange = 6.0, FieldRange = 40.0, EmptyFieldSeconds = 12.0;
    public const double KillAttackersSeconds = 10.0, LootSeconds = 8.0;
    public const double RestBelowHpPct = 50.0, FleeBelowHpPct = 30.0, RestedHpPct = 80.0, RestSeconds = 90.0, FleeSeconds = 20.0;
    public const int MaxRests = 3, MaxGoFailures = 3, MaxDeathsPerQuest = 2, MaxCancels = 3, MaxTripsWithoutTarget = 6, MaxSameAction = 5;
    public const double GoRetrySeconds = 2.0, ActionGapSeconds = 1.0, TravelGraceSeconds = 1.5;

    public SuMonOfferPicker Picker { get; } = new();
    /// <summary>Phần Godot cập nhật trước mỗi nhịp.</summary>
    public SuMonWorld World { get; set; } = new(new(), null, null);
    public string Status { get; private set; } = "";
    public int Completed { get; private set; }
    public int DeathCount { get; private set; }
    public int CancelCount { get; private set; }
    public double StartedAt { get; private set; } = -1;
    public bool Travelling => _now < _travelUntil;
    /// <summary>Máy khách có thể thấy mình sống lại trước rồi mới thấy đổi vùng, nên chờ thêm chừng này.</summary>
    public const double ReviveZoneSeconds = 3.0;
    public bool ExpectsZoneChange => Travelling || _dead || _now < _reviveUntil;

    private double _now, _reviveUntil = -1, _travelUntil = -1, _nextGoAt, _nextActionAt, _lastSeenAt = -1, _attackedSince = -1, _doneSince = -1;
    private double _restSince = -1, _fleeSince = -1, _questStartedAt = -1, _lastX = double.NaN, _lastZ;
    private bool _dead, _resting, _restAtMaster, _announcedCancel;
    private int _rests, _goFailures, _questDeaths, _cancelsInRow, _trips, _sameAction, _questPoints;
    private string _lastSignature = "", _questKey = "";
    private SuMonKind _questKind;
    private bool _questWasActive;

    public void Reset()
    {
        Picker.Clear();
        Status = "";
        (Completed, DeathCount, CancelCount, StartedAt) = (0, 0, 0, -1);
        ResetRun();
    }

    /// <summary>Bắt đầu lại từ trạng thái thật, giữ lại những gì đã học về nhiệm vụ.</summary>
    public void ResetRun()
    {
        (_travelUntil, _nextGoAt, _nextActionAt, _lastSeenAt, _attackedSince, _doneSince) = (-1, 0, 0, -1, -1, -1);
        _reviveUntil = -1;
        (_restSince, _fleeSince, _questStartedAt, _lastX) = (-1, -1, -1, double.NaN);
        (_dead, _resting, _restAtMaster, _announcedCancel, _questWasActive) = (false, false, false, false, false);
        (_rests, _goFailures, _questDeaths, _cancelsInRow, _trips, _sameAction) = (0, 0, 0, 0, 0, 0);
        (_lastSignature, _questKey) = ("", "");
    }

    /// <summary>Số nhiệm vụ mỗi giờ tính từ lúc bật.</summary>
    public double QuestsPerHour(double now) => StartedAt < 0 || now - StartedAt < 60 ? 0 : Completed * 3600.0 / (now - StartedAt);

    /// <summary>Kết quả lệnh đi Xa Phu từ host.</summary>
    public void OnGoResult(bool ok, double now)
    {
        if (ok)
        {
            _goFailures = 0;
            _travelUntil = now + SuMonTravel.CastSeconds + TravelGraceSeconds;
            return;
        }
        _goFailures++;
        _travelUntil = -1;
        _nextGoAt = now + GoRetrySeconds;
    }

    private bool OnQuest => World.Quest is { SuMonActive: true, SuMonRemaining: > 0 };

    private static List<AutoEntityInfo> Attackers(AutoPlaySnapshot snap) =>
        snap.NearbyEnemies.Where(m => m.IsAlive && m.TargetEntityId == snap.Self.Id && !m.ReturningHome).ToList();

    public void Prepare(AutoPlaySnapshot snap, AutoPlayConfig config, AutoPlayState state)
    {
        var self = snap.Self;
        _now = snap.NowSeconds;
        if (StartedAt < 0) StartedAt = _now;
        if (!double.IsNaN(_lastX) && Travelling && double.Hypot(self.X - _lastX, self.Z - _lastZ) > 0.3)
            _travelUntil = Math.Max(_travelUntil, _now + TravelGraceSeconds);
        (_lastX, _lastZ) = (self.X, self.Z);
        TrackQuest();

        var q = World.Quest;
        state.Filter = new() { RetaliateOnly = true };
        if (!OnQuest)
        {
            state.SetAnchor(self.X, self.Z);
            return;
        }
        string unit = SuMonRules.TargetUnit(q);
        // Treo máy khó hạ Tinh Anh: nhiệm vụ quét quái chỉ nhắm quái thường, trừ khi người chơi chọn ưu tiên boss.
        bool normalFirst = q.SuMonBoss == "" && !q.SuMonEliteHunt && config.SuMonChoice != SuMonChoice.PreferBoss;
        var near = snap.NearbyEnemies.Where(m => m.IsAlive && m.UnitTypeId == unit && !m.ReturningHome && !(normalFirst && m.IsElite)
            && !state.IsBlacklisted(m.Id, _now) && double.Hypot(m.X - self.X, m.Z - self.Z) <= FieldRange).ToList();
        if (near.Count > 0)
        {
            _lastSeenAt = _now;
            _trips = 0;
        }
        if (near.Count == 0) { state.SetAnchor(self.X, self.Z); return; }

        bool elitesOnly = q.SuMonEliteHunt;
        state.Filter = new() { OnlyUnitType = unit, ElitesOnly = elitesOnly, NormalFirst = normalFirst, PreferElites = !normalFirst && SuMonRules.NeedsElite(q) };
        var goal = near.Where(m => m.IsElite && SuMonRules.NeedsElite(q)).MinBy(m => double.Hypot(m.X - self.X, m.Z - self.Z));
        // Săn Tinh Anh mà nó chưa ra: đứng cạnh bầy (Tinh Anh chỉ ra gần quái thường còn sống), không dọn bầy.
        if (goal == null && elitesOnly) { state.SetAnchor(self.X, self.Z); return; }
        goal ??= near.MinBy(m => double.Hypot(m.X - self.X, m.Z - self.Z))!;
        // Neo theo nhóm: chỉ dời khi quanh neo cũ hết mục tiêu, để không trôi dần theo từng con.
        bool stillGood = state.HasAnchor && near.Any(m => double.Hypot(m.X - state.AnchorX, m.Z - state.AnchorZ) <= config.AnchorRadiusMeters * 0.8)
            && double.Hypot(self.X - state.AnchorX, self.Z - state.AnchorZ) <= FieldRange && !(goal.IsElite && SuMonRules.NeedsElite(q));
        if (!stillGood) state.SetAnchor(goal.X, goal.Z);
    }

    /// <summary>Theo dõi nhận, xong, hủy và thời gian làm.</summary>
    private void TrackQuest()
    {
        var q = World.Quest;
        if (q.SuMonActive)
        {
            string key = $"{SuMonRules.TargetUnit(q)}|{q.SuMonAccepted}|{q.SuMonPoints}|{q.SuMonCancels}";
            if (key != _questKey)
            {
                (_questKey, _questStartedAt, _questDeaths, _goFailures, _trips, _doneSince) = (key, _now, 0, 0, 0, -1);
                _questPoints = q.SuMonPoints;
                _questKind = q.SuMonBoss != "" ? SuMonKind.Boss : q.SuMonEliteHunt ? SuMonKind.Elite : SuMonKind.Sweep;
            }
        }
        else if (_questWasActive)
        {
            if (q.SuMonPoints <= _questPoints)
            {
                // Người chơi tự hủy thì không tính là quá sức.
                if (_announcedCancel) { _cancelsInRow++; CancelCount++; }
            }
            else
            {
                Completed++;
                _cancelsInRow = 0;
                if (_questStartedAt >= 0) Picker.Learn(_questKind, _now - _questStartedAt);
            }
            _announcedCancel = false;
            _questKey = "";
        }
        _questWasActive = q.SuMonActive;
    }

    public AutoIntent WhenDead(AutoPlaySnapshot snap)
    {
        _now = snap.NowSeconds;
        TrackQuest();
        if (!_dead)
        {
            _dead = true;
            DeathCount++;
            _questDeaths++;
            _travelUntil = -1;
            (_resting, _restAtMaster, _fleeSince, _restSince) = (false, false, -1, -1);
            if (World.Quest.SuMonActive && (World.Quest.SuMonBoss != "" || _questDeaths >= MaxDeathsPerQuest))
                Picker.TooHard.Add(SuMonRules.TargetUnit(World.Quest));
            _nextActionAt = _now + ActionGapSeconds;
        }
        Status = "Trọng thương, đang về thành";
        if (_now < _nextActionAt) return AutoIntent.None(Status);
        _nextActionAt = _now + 2.0;
        return AutoIntent.UiAction(RespawnAction, "", 0, "Trọng thương: về thành rồi quay lại");
    }

    public AutoIntent? Decide(AutoPlaySnapshot snap, AutoPlayConfig config, AutoPlayState state)
    {
        if (_dead) _reviveUntil = snap.NowSeconds + ReviveZoneSeconds;
        _dead = false;
        var self = snap.Self;
        var q = World.Quest;
        if (SuMonTravel.MasterOf(self.SectId) == null)
            return AutoIntent.Stop("Cần gia nhập môn phái trước khi tự làm Sư Môn.");
        if (_cancelsInRow >= MaxCancels)
            return AutoIntent.Stop("Đã dừng tự làm Sư Môn: 3 nhiệm vụ liên tiếp quá sức. Bậc nhiệm vụ tăng theo điểm tích lũy và hủy không làm giảm bậc, "
                + "nên cần lên cấp hoặc nâng trang bị rồi bật lại.");
        if (Travelling) return Wait("Đang trên đường");

        var attackers = Attackers(snap);
        if (Recover(snap, state, attackers) is { } recover) return recover;
        if (_resting) return Wait(Status);

        if (OnQuest && (_questDeaths >= MaxDeathsPerQuest || _questDeaths == 0 && Picker.TooHard.Contains(SuMonRules.TargetUnit(q)) || _goFailures >= MaxGoFailures
                || _trips >= MaxTripsWithoutTarget))
            return Act(SlotAction, CancelSlot, 0, _goFailures >= MaxGoFailures || _trips >= MaxTripsWithoutTarget
                ? "Không tới được mục tiêu: đổi nhiệm vụ" : "Mục tiêu quá sức: đổi nhiệm vụ", cancel: true);

        bool atField = OnQuest && state.Filter.OnlyUnitType.Length > 0;
        if (atField)
        {
            _attackedSince = -1;
            Status = q.SuMonBoss != "" ? "Đang đánh boss" : q.SuMonEliteHunt ? $"Săn Tinh Anh, còn {q.SuMonRemaining}" : $"Quét quái, còn {q.SuMonRemaining}";
            return null;
        }

        // Sắp phải đi: hạ hết quái đang đánh mình trước, có giới hạn để không bị quấn mãi.
        if (attackers.Count > 0)
        {
            if (_attackedSince < 0) _attackedSince = _now;
            if (_now - _attackedSince < KillAttackersSeconds) { Status = "Hạ quái đang bám theo"; return null; }
        }
        else _attackedSince = -1;

        if (OnQuest)
        {
            // Bãi vừa hết quái: chờ hồi sinh trước khi đi tìm chỗ khác.
            if (_lastSeenAt >= 0 && _now - _lastSeenAt < EmptyFieldSeconds)
            {
                Status = "Chờ quái hồi sinh";
                return AutoMovementRules.TryPickupLoot(snap, config, state) ?? Wait(Status);
            }
            return Go("target", "Tới bãi quái");
        }

        if (q.SuMonActive)
        {
            if (_doneSince < 0) _doneSince = _now;
            if (_now - _doneSince < LootSeconds && AutoMovementRules.TryPickupLoot(snap, config, state) is { } loot) return loot;
        }
        if (World.Master is not { } master || double.Hypot(master.X - self.X, master.Z - self.Z) > MasterRange)
            return _goFailures >= MaxGoFailures
                ? AutoIntent.Stop("Đã dừng tự làm Sư Môn: không tìm được đường về Chưởng Môn.")
                : Go("master", "Về sư môn");

        _lastSeenAt = -1;
        if (q.SuMonActive) return Act(SlotAction, TalkSlot, 0, "Trả nhiệm vụ");
        if (SuMonRules.ReadyMilestones(q) > 0) return Act(SlotAction, MilestoneSlot, 0, "Nhận thưởng mốc tích lũy");
        if (q.SuMonOffers.Count == 0) return Act(SlotAction, TalkSlot, 0, "Xin nhiệm vụ mới");
        int pick = Picker.Pick(q.SuMonOffers, config.SuMonChoice, self.Level, self.ChuyenSinh, state.Pull.AverageHits, World.Units);
        string unit = q.SuMonOffers[pick].UnitId;
        return Act(PickAction, "", pick, $"Nhận nhiệm vụ {World.Units?.GetValueOrDefault(unit)?.Name ?? unit}: {Picker.Why(q.SuMonOffers[pick], config.SuMonChoice)}");
    }

    /// <summary>Hết thuốc máu mà yếu: rút ra chỗ an toàn nghỉ; đang bị đánh và quá yếu thì bỏ chạy trước.</summary>
    private AutoIntent? Recover(AutoPlaySnapshot snap, AutoPlayState state, List<AutoEntityInfo> attackers)
    {
        var self = snap.Self;
        if (_resting && self.HpPct >= RestedHpPct)
        {
            (_resting, _restAtMaster, _restSince, _fleeSince, _rests) = (false, false, -1, -1, 0);
            _lastSeenAt = _lastSeenAt < 0 ? -1 : _now;
        }
        if (AutoSurvivalRules.HasUsablePotion(snap.BagItems, self, wantHp: true) && !_resting) return null;

        if (attackers.Count > 0)
        {
            bool fleeing = _fleeSince >= 0 && _now - _fleeSince < FleeSeconds;
            if (self.HpPct >= FleeBelowHpPct && !fleeing) { _resting = false; return null; }
            if (_fleeSince < 0) _fleeSince = _now;
            if (_now - _fleeSince >= FleeSeconds) { _resting = false; return null; }   // không thoát được thì quay lại đánh
            Status = "Hết thuốc, đang thoát khỏi quái";
            return StepAway(snap, attackers, 12) ?? null;
        }
        _fleeSince = -1;
        if (!_resting)
        {
            if (self.HpPct >= RestBelowHpPct) return null;
            (_resting, _restSince) = (true, _now);
        }
        Status = _restAtMaster ? "Nghỉ ở sư môn" : "Nghỉ hồi máu";
        if (_now - _restSince >= RestSeconds)
        {
            if (self.HpPct >= RestBelowHpPct) { (_resting, _restAtMaster, _rests) = (false, false, 0); return null; }
            _rests++;
            if (_rests >= MaxRests)
                return AutoIntent.Stop("Đã dừng tự làm Sư Môn: hết thuốc sinh lực và nghỉ mãi không hồi lại. Hãy mang thêm thuốc rồi bật lại.");
            (_restSince, _restAtMaster) = (_now, true);
        }
        if (_restAtMaster && World.Master is { } m && double.Hypot(m.X - self.X, m.Z - self.Z) > MasterRange && _goFailures < MaxGoFailures)
            return Go("master", "Về sư môn nghỉ");
        // Đứng ngoài tầm phát hiện của mọi con.
        var close = snap.NearbyEnemies.Where(e => e.IsAlive && double.Hypot(e.X - self.X, e.Z - self.Z) < e.AcquireRange + 3).ToList();
        return close.Count > 0 ? StepAway(snap, close, 8) ?? Wait(Status) : Wait(Status);
    }

    /// <summary>Chạy về phía xa đám quái nhất; hướng thẳng bị tường chặn thì lách dần sang hai bên.</summary>
    private AutoIntent? StepAway(AutoPlaySnapshot snap, List<AutoEntityInfo> from, double meters)
    {
        var self = snap.Self;
        if (!self.CanMove) return null;
        double cx = from.Average(m => m.X), cz = from.Average(m => m.Z);
        double away = Math.Atan2(self.Z - cz, self.X - cx);
        foreach (int deg in new[] { 0, 35, -35, 70, -70, 105, -105 })
        {
            double a = away + deg * Math.PI / 180;
            double x = self.X + Math.Cos(a) * meters, z = self.Z + Math.Sin(a) * meters;
            if (snap.Pathing != null && !(snap.Pathing.IsWalkable(x, z) && snap.Pathing.HasClearance(self.X, self.Z, x, z))) continue;
            return AutoIntent.Move(x, z, Status);
        }
        return null;
    }

    private AutoIntent Go(string to, string status)
    {
        Status = status;
        if (_now < _nextGoAt) return Wait(status);
        _nextGoAt = _now + GoRetrySeconds;
        if (to == "target") _trips++;
        if (to == "target") _lastSeenAt = -1;
        return AutoIntent.UiAction(GoAction, to, 0, status);
    }

    private AutoIntent Act(string kind, string arg, int n, string why, bool cancel = false)
    {
        Status = why;
        if (_now < _nextActionAt) return Wait(why);
        var q = World.Quest;
        string signature = $"{kind}{arg}|{q.SuMonActive}|{q.SuMonRemaining}|{q.SuMonOffers.Count}|{q.SuMonPoints}|{q.SuMonMilestone}|{q.SuMonCancels}";
        _sameAction = signature == _lastSignature ? _sameAction + 1 : 1;
        _lastSignature = signature;
        if (_sameAction > MaxSameAction)
            return AutoIntent.Stop($"Đã dừng tự làm Sư Môn: không thực hiện được bước \"{why}\".");
        _nextActionAt = _now + ActionGapSeconds;
        if (cancel) _announcedCancel = true;
        return AutoIntent.UiAction(kind, arg, n, why);
    }

    private AutoIntent Wait(string status)
    {
        Status = status;
        return AutoIntent.None(status);
    }
}
