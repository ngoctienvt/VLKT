using System;
using System.Linq;

namespace VLKT.Core.AutoPlay;

public sealed record DaTauGoal(string Unit, string Name, string Item = "", bool Hunt = false)
{
    public static readonly DaTauGoal Home = new(RepeatableQuestTracker.DaTauNpcs, "Dã Tẩu");

    public static DaTauGoal Resolve(RepeatableQuestEnv env, NpcCatalogData catalog)
    {
        int selector = env.State.DaTauSelector;
        if (selector == 0) return Home;
        if (selector is < 12 or > 89) return new("", "");
        int index = DaTauRules.ItemIndex(selector);
        if (env.CountItem(index) > 0) return Home;
        if (env.ResolveItem(index) is not { } item) return new("", "");
        if (selector < 74)
        {
            string unit = StealData.ItemByUnit.FirstOrDefault(p => p.Value == index).Key ?? "";
            return new(unit, env.UnitName(unit), item, true);
        }
        string hint = DaTauRules.Hint(selector);
        foreach (var (id, npc) in catalog.NpcsByUnitId)
            if (npc.MenuOptionIds.Contains(141) && EventNpcRules.DaTauNpcMatches(hint, npc.Name)) return new(id, npc.Name, item);
        return new("", "");
    }
}

public sealed class DaTauAutoTask : IAutoTask
{
    public RepeatableQuestState Quest { get; set; } = new();
    public DaTauGoal Goal { get; set; } = DaTauGoal.Home;
    public bool AtNpc { get; set; }
    public bool HasSpace { get; set; }
    public string Status { get; private set; } = "";
    public bool Travelling => _now < _travelUntil;
    public bool ExpectsZoneChange => Travelling || _dead || _now < _reviveUntil;

    private double _now, _travelUntil, _reviveUntil, _nextAction, _lastX, _lastZ, _lastMob = -100;
    private bool _dead, _atField;
    private int _deaths, _tries;
    private string _lastStep = "";
    private (int Selector, int Points) _quest;

    public void Prepare(AutoPlaySnapshot snap, AutoPlayConfig config, AutoPlayState state)
    {
        _now = snap.NowSeconds;
        var me = snap.Self;
        if (_dead) _reviveUntil = _now + SuMonAutoTask.ReviveZoneSeconds;
        _dead = false;
        if (_quest != (Quest.DaTauSelector, Quest.DaTauPoints))
        {
            _quest = (Quest.DaTauSelector, Quest.DaTauPoints);
            _tries = _deaths = 0;
            _lastMob = -100;
        }
        if (Travelling && double.Hypot(me.X - _lastX, me.Z - _lastZ) > 0.3)
            _travelUntil = Math.Max(_travelUntil, _now + SuMonAutoTask.TravelGraceSeconds);
        (_lastX, _lastZ) = (me.X, me.Z);
        var mob = Goal.Hunt ? snap.NearbyEnemies.Where(m => m.IsAlive && !m.ReturningHome && !m.IsElite && !m.IsBoss && m.UnitTypeId == Goal.Unit
                && (string.IsNullOrEmpty(m.TargetEntityId) || m.TargetEntityId == me.Id)
                && !state.IsBlacklisted(m.Id, _now) && double.Hypot(m.X - me.X, m.Z - me.Z) <= SuMonAutoTask.FieldRange)
            .MinBy(m => double.Hypot(m.X - me.X, m.Z - me.Z)) : null;
        _atField = mob != null;
        if (_atField) _lastMob = _now;
        state.SetAnchor(mob?.X ?? me.X, mob?.Z ?? me.Z);
        state.Filter = _atField ? new() { OnlyUnitType = Goal.Unit, NormalFirst = true } : new() { RetaliateOnly = true };
    }

    public AutoIntent WhenDead(AutoPlaySnapshot snap)
    {
        _now = snap.NowSeconds;
        if (!_dead)
        {
            _dead = true;
            _deaths++;
            _travelUntil = 0;
            _nextAction = _now + 1;
        }
        return Act("respawn_town", "", "Trọng thương, về thành");
    }

    public AutoIntent? Decide(AutoPlaySnapshot snap, AutoPlayConfig config, AutoPlayState state)
    {
        if (_deaths >= SuMonAutoTask.MaxDeathsPerQuest) return AutoIntent.Stop("Dã Tẩu: trọng thương nhiều lần, đã giữ nhiệm vụ.");
        if (Goal.Unit == "") return AutoIntent.Stop("Dã Tẩu: chưa xác định được nguồn vật phẩm.");
        if (Travelling) return AutoIntent.None(Status);
        if (Goal != DaTauGoal.Home && !HasSpace) return AutoIntent.Stop("Dã Tẩu: hãy dọn chỗ trống trong túi.");
        if (Goal.Hunt)
        {
            var me = snap.Self;
            var loot = snap.NearbyLoots.Where(l => l.ItemId == Goal.Item && !state.IsBlacklisted("loot:" + l.LootId, _now)
                    && double.Hypot(l.X - me.X, l.Z - me.Z) <= SuMonAutoTask.FieldRange)
                .MinBy(l => double.Hypot(l.X - me.X, l.Z - me.Z));
            if (loot != null)
            {
                Status = "Nhặt vật phẩm Dã Tẩu";
                if (double.Hypot(loot.X - me.X, loot.Z - me.Z) <= AutoMovementRules.LootPickupRange)
                    return AutoIntent.PickupLoot(loot.LootId, loot.X, loot.Z, Status);
                if (me.CanMove && AutoMovementRules.BuildMoveStep(snap, state, "loot:" + loot.LootId,
                    loot.X, loot.Z, AutoMovementRules.LootPickupRange, Status) is { } move) return move;
            }
            if (_atField)
            {
                _tries = 0;
                Status = $"Săn {Goal.Name}";
                return null;
            }
            if (_now - _lastMob < SuMonAutoTask.EmptyFieldSeconds)
                return AutoIntent.None(Status = "Chờ quái hồi sinh");
        }
        else if (AtNpc)
        {
            if (Goal != DaTauGoal.Home)
            {
                if (Quest.DaTauNpcItemGiven) return AutoIntent.Stop("Dã Tẩu: đã xin đồ nhưng không thấy trong túi. Kiểm tra thưởng chờ nhận.");
                return Act("event_npc", "141", $"Xin đồ từ {Goal.Name}") with { UiArg2 = Goal.Unit };
            }
            if (Quest.DaTauSelector != 0) return Act("shop_slot", "36", "Trả nhiệm vụ Dã Tẩu");
            int m = Quest.DaTauMilestone;
            if ((uint)m < DaTauRules.MilestoneThresholds.Length && Quest.DaTauPoints >= DaTauRules.MilestoneThresholds[m])
                return Act("shop_slot", "38", "Nhận thưởng mốc Dã Tẩu");
            return Act("shop_slot", "36", "Nhận nhiệm vụ Dã Tẩu");
        }
        return Act("da_tau_go", "", $"Tới {Goal.Name}");
    }

    private AutoIntent Act(string kind, string arg, string status)
    {
        Status = status;
        if (_now < _nextAction) return AutoIntent.None(status);
        string step = $"{kind}|{arg}|{Goal.Unit}|{Quest.DaTauMilestone}";
        _tries = step == _lastStep ? _tries + 1 : 1;
        _lastStep = step;
        if (_tries > SuMonAutoTask.MaxSameAction) return AutoIntent.Stop($"Dã Tẩu: không thực hiện được bước {status}.");
        _nextAction = _now + SuMonAutoTask.ActionGapSeconds;
        if (kind == "da_tau_go") _travelUntil = _now + SuMonTravel.CastSeconds + SuMonAutoTask.TravelGraceSeconds;
        return AutoIntent.UiAction(kind, arg, 0, status);
    }
}
