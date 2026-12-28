using System;
using System.IO;
using System.Linq;
using VLKT.Core.AutoPlay;
using Xunit;

namespace VLKT.Core.Tests;

public class DaTauAutoTaskTests
{
    private readonly DaTauAutoTask _task = new() { HasSpace = true, AtNpc = true };
    private readonly AutoPlayConfig _cfg = new() { Tier = AutoPlayTier.Afk, Task = AutoTaskKind.DaTau };
    private readonly AutoPlayState _state = new();

    private AutoIntent Tick(double now, params AutoLootInfo[] loot)
    {
        _state.Task = _task;
        return AutoPlayBrain.Decide(new AutoPlaySnapshot
        {
            Self = new() { Id = "me", IsAlive = true, CurrentHp = 100, MaxHp = 100 },
            NowSeconds = now, NearbyLoots = loot
        }, _cfg, null, _state);
    }

    [Fact]
    public void AllRequestsHaveRealSourcesAndHeldItemsReturnHome()
    {
        var db = ContentDatabase.LoadFromDirectory(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../Content")));
        var links = db.Sandbox!.Links.ToDictionary(l => l.ItemId, l => l.RuntimeId);
        var env = new RepeatableQuestEnv { Prog = new(), Inv = new(), Hero = new() { Id = "me" }, ResolveItem = i => links[i] };
        for (int i = 12; i <= 89; i++)
        {
            env.State.DaTauSelector = i;
            var g = DaTauGoal.Resolve(env, db.NpcCatalog);
            Assert.True(db.Items.ContainsKey(g.Item), $"selector={i}");
            if (i < 74) Assert.Equal(DaTauRules.ItemIndex(i), StealData.ItemByUnit[g.Unit]);
            else Assert.True(EventNpcRules.DaTauNpcItem(env, db.NpcCatalog.NpcsByUnitId[g.Unit].Name).Ok);
            if (i < 74) Assert.True(env.GiveItem(DaTauRules.ItemIndex(i)));
            Assert.Equal(DaTauGoal.Home, DaTauGoal.Resolve(env, db.NpcCatalog));
            Assert.True(DaTauRules.Talk(env).Ok);
        }
        Assert.Equal(78, env.State.DaTauPoints);
    }

    [Fact]
    public void AcceptFetchDeliverClaimRepeat()
    {
        Assert.Equal("36", Tick(10).UiArg);
        _task.Quest.DaTauSelector = 74;
        _task.Goal = new("n0B9", "Ân Minh", "map_item_460");
        _task.AtNpc = false;
        Assert.Equal("da_tau_go", Tick(11).UiKind);
        Assert.True(AutoTaskRules.KeepsRunningOnZoneChange(_cfg, _task.Travelling));
        _task.AtNpc = true;
        Assert.Equal(AutoIntentKind.None, Tick(12).Kind);
        var ask = Tick(16);
        Assert.Equal(("event_npc", "141", "n0B9"), (ask.UiKind, ask.UiArg, ask.UiArg2));
        _task.Goal = DaTauGoal.Home;
        Assert.Equal("36", Tick(17).UiArg);
        _task.Quest.DaTauSelector = 0;
        _task.Quest.DaTauPoints = 50;
        Assert.Equal("38", Tick(18).UiArg);
        _task.Quest.DaTauMilestone = 1;
        Assert.Equal("36", Tick(19).UiArg);
    }

    [Fact]
    public void ReturnWithItemEvenWhenUnderAttack()
    {
        _task.AtNpc = false;
        _task.Quest.DaTauSelector = 74;
        _state.Task = _task;
        var snap = new AutoPlaySnapshot
        {
            NowSeconds = 10,
            Self = new() { Id = "me", IsAlive = true, CurrentHp = 100, MaxHp = 100 },
            NearbyEnemies = new[] { new AutoEntityInfo("enemy", "", 1, 0, 100, 100, false, false, true, 1, 0, "me") }
        };
        Assert.Equal("da_tau_go", AutoPlayBrain.Decide(snap, _cfg, null, _state).UiKind);
    }

    [Fact]
    public void PickRequiredItemOnlyAndStopWithoutCancelling()
    {
        _task.Quest.DaTauSelector = 12;
        _task.Goal = new("n00I", "Thỏ Xám", "tail", true);
        _cfg.AutoPickupLoot = false;
        var pick = Tick(10, new("other", "junk", 0, 0), new("wanted", "tail", 1, 0));
        Assert.Equal((AutoIntentKind.PickupLoot, "wanted"), (pick.Kind, pick.TargetId));
        _task.HasSpace = false;
        Assert.Equal(AutoIntentKind.Stop, Tick(11).Kind);
        Assert.Equal(12, _task.Quest.DaTauSelector);
    }
}
