using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core.AutoPlay;
using Xunit;

namespace VLKT.Core.Tests;

public class SuMonAutoTaskTests
{
    private const string Me = "player_1";
    private static readonly string Wolf = RepeatableQuestData.SuMonMobs[4];
    private readonly RepeatableQuestState _q = new();
    private readonly SuMonAutoTask _task = new();
    private readonly AutoPlayState _state = new();
    private readonly AutoPlayConfig _cfg = new() { Tier = AutoPlayTier.Afk, Task = AutoTaskKind.SuMon, AutoPullAoe = false };
    private double _hp = 100, _x, _now = 100;
    private bool _potion, _alive = true;
    private string _sect = "thieu_lam";
    private List<AutoEntityInfo> _mobs = new();

    private static readonly Dictionary<string, MobCatalogEntry> Units = RepeatableQuestData.SuMonBosses.Where(b => !string.IsNullOrEmpty(b))
        .Distinct().ToDictionary(b => b, b => new MobCatalogEntry { UnitId = b, Level = 50, IsBoss = true });

    public SuMonAutoTaskTests()
    {
        _task.World = new(_q, (0, 0), Units);
        _state.Task = _task;
    }

    private AutoEntityInfo Mob(string id, double x, string? type = null, string target = "", bool elite = false) =>
        new(id, id, 5, 0, 100, 100, false, elite, true, x, 0, target) { UnitTypeId = type ?? Wolf, AcquireRange = 14 };

    private AutoIntent Tick(double dt = 0.2)
    {
        _now += dt;
        return AutoPlayBrain.Decide(new AutoPlaySnapshot
        {
            NowSeconds = _now, NearbyEnemies = _mobs,
            BagItems = _potion ? new[] { new AutoBagItem("i", "p", 1, new PotionRule("p", "p", 1, 0, true, 100, 0)) } : Array.Empty<AutoBagItem>(),
            Self = new AutoSelfState { Id = Me, SectId = _sect, Level = 40, X = _x, CurrentHp = _hp, MaxHp = 100, IsAlive = _alive, IsMeleeBranch = true }
        }, _cfg, null, _state);
    }

    private void Hunt(int remaining = 20, string boss = "", bool elite = false)
    {
        (_q.SuMonMob, _q.SuMonBoss, _q.SuMonRemaining, _q.SuMonTotal, _q.SuMonEliteHunt) = (boss == "" ? 4 : 0, boss, remaining, Math.Max(20, remaining), elite);
        _q.SuMonAccepted++;
    }

    private static void IsUi(AutoIntent i, string kind, string arg, int n = 0) =>
        Assert.Equal((AutoIntentKind.UiAction, kind, arg, n), (i.Kind, i.UiKind, i.UiArg, i.UiNumber));

    [Fact]
    public void Dying_ExpectsTheZoneChangeOfTheRespawn_UntilThreeSecondsAfterReviving()
    {
        Hunt();
        Tick();
        Assert.False(_task.ExpectsZoneChange);
        _alive = false;
        Tick();
        Assert.True(_task.ExpectsZoneChange);
        Assert.False(_task.Travelling);
        _alive = true;
        _mobs = new() { Mob("w", 3) };
        Tick();
        Assert.True(_task.ExpectsZoneChange);
        Tick(2.9);
        Assert.True(_task.ExpectsZoneChange);
        Tick(0.2);
        Assert.False(_task.ExpectsZoneChange);
    }

    [Fact]
    public void NoSect_StopsWithReason()
    {
        _sect = "";
        Assert.Equal(AutoIntentKind.Stop, Tick().Kind);
    }

    [Fact]
    public void FarFromMaster_GoesBack_ThenWaitsWhileTravelling()
    {
        _x = 6.1;
        IsUi(Tick(), "su_mon_go", "master");
        _task.OnGoResult(true, _now);
        Assert.True(_task.Travelling);
        Assert.Equal(AutoIntentKind.None, Tick().Kind);
        for (int i = 0; i < 40; i++) { _x += 1; Assert.Equal(AutoIntentKind.None, Tick().Kind); }   // còn chạy thì còn chờ
        Tick(1.6);
        Assert.False(_task.Travelling);
    }

    [Fact]
    public void AtMaster_TurnsIn_ClaimsMilestones_AsksAndPicks()
    {
        _x = 6;
        Hunt(0);
        IsUi(Tick(), "shop_slot", "123");
        Assert.Equal(AutoIntentKind.None, Tick().Kind);   // chờ host trả lời
        (_q.SuMonMob, _q.SuMonPoints) = (0, 10);   // 5 nhiệm vụ = 2 mốc quà
        IsUi(Tick(1), "shop_slot", "125");
        _q.SuMonMilestone = 1;
        IsUi(Tick(1), "shop_slot", "125");
        _q.SuMonMilestone = 2;
        IsUi(Tick(1), "shop_slot", "123");
        _task.Picker.Clear();   // bỏ thời gian vừa học từ nhiệm vụ giả ở trên
        _q.SuMonOffers = new() { new(SuMonKind.Sweep, 4, "", 20, 1), new(SuMonKind.Sweep, 5, "", 20, 1), new(SuMonKind.Elite, 3, "", 3, 1) };
        IsUi(Tick(1), "su_mon_pick", "", 0);   // treo máy ưu tiên quét quái thường dù Tinh Anh ít con hơn
    }

    [Fact]
    public void AtField_FightsOnlyItsTarget_AndWaitsTwelveSecondsForRespawn()
    {
        _x = 200;
        Hunt();
        IsUi(Tick(), "su_mon_go", "target");
        _mobs = new() { Mob("bear", 201, "bear"), Mob("w", 202) };
        Assert.Equal((AutoIntentKind.AttackTarget, "w"), (Tick().Kind, Tick().TargetId));
        _mobs = new();
        Assert.Equal(AutoIntentKind.None, Tick(2).Kind);
        Assert.Equal(AutoIntentKind.None, Tick(9.5).Kind);
        IsUi(Tick(1), "su_mon_go", "target");
    }

    [Fact]
    public void EliteHunt_WaitsBesideThePack_ThenTakesTheElite()
    {
        _x = 200;
        Hunt(3, elite: true);
        _mobs = new() { Mob("w", 202) };
        Assert.Equal(AutoIntentKind.None, Tick().Kind);
        _mobs = new() { Mob("w", 202), Mob("e", 201.5, elite: true) };
        var hit = Tick();
        Assert.True(hit.TargetId == "e", $"{hit.Kind} {hit.Reason} neo {_state.AnchorX}");
    }

    [Fact]
    public void Sweep_FightsNormalMobs_NotTheMidQuestElite()
    {
        _x = 200;
        Hunt(10);
        _mobs = new() { Mob("w", 202), Mob("e", 200.5, elite: true) };
        Assert.Equal("w", Tick().TargetId);
        // Tinh Anh đang đánh mình mà còn quái thường: vẫn đánh quái thường.
        _mobs = new() { Mob("w", 202), Mob("e", 200.5, elite: true, target: Me) };
        Assert.Equal("w", Tick().TargetId);
        // Chỉ còn Tinh Anh đang đánh mình thì tự vệ; nó không đánh mình thì không chủ động đụng.
        _mobs = new() { Mob("e", 200.5, elite: true, target: Me) };
        Assert.Equal("e", Tick().TargetId);
        _mobs = new() { Mob("e", 200.5, elite: true) };
        Assert.NotEqual(AutoIntentKind.AttackTarget, Tick().Kind);
    }

    [Fact]
    public void Sweep_PreferBoss_StillTakesTheMidQuestElite()
    {
        _cfg.SuMonChoice = SuMonChoice.PreferBoss;
        _x = 200;
        Hunt(10);
        _mobs = new() { Mob("w", 202), Mob("e", 201.5, elite: true) };
        Assert.Equal("e", Tick().TargetId);
    }

    [Fact]
    public void KillsAttackersBeforeLeaving_ButNoLongerThanTenSeconds()
    {
        _x = 200;
        Hunt(0);
        _mobs = new() { Mob("w", 201, "bear", Me) };
        Assert.Equal("w", Tick().TargetId);
        Assert.Equal("w", Tick(9.9).TargetId);
        IsUi(Tick(0.2), "su_mon_go", "master");
    }

    [Fact]
    public void NoPotion_RestsBelowHalf_UntilEighty()
    {
        _x = 200;
        Hunt();
        _hp = 49;
        _mobs = new() { Mob("w", 210) };
        Assert.Equal(AutoIntentKind.Move, Tick().Kind);   // còn trong tầm phát hiện: lùi ra
        _mobs = new() { Mob("w", 220) };
        Assert.Equal(AutoIntentKind.None, Tick().Kind);
        _hp = 79;
        Assert.Equal(AutoIntentKind.None, Tick().Kind);
        _hp = 80;
        Assert.NotEqual(AutoIntentKind.None, Tick().Kind);
    }

    [Fact]
    public void NoPotion_BelowThirtyUnderAttack_RunsAway()
    {
        _x = 200;
        Hunt();
        _mobs = new() { Mob("w", 201, target: Me) };
        _hp = 30;
        Assert.Equal(AutoIntentKind.AttackTarget, Tick().Kind);
        _hp = 29;
        var run = Tick();
        Assert.Equal(AutoIntentKind.Move, run.Kind);
        Assert.Equal(188, run.TargetX, 6);
    }

    [Fact]
    public void RestingNeverHeals_GoesToMasterThenStopsAfterThreeRests()
    {
        _x = 200;
        Hunt();
        _hp = 40;
        Tick();
        IsUi(Tick(90.1), "su_mon_go", "master");
        _x = 0;
        Assert.Equal(AutoIntentKind.None, Tick(1).Kind);
        Assert.Equal(AutoIntentKind.None, Tick(90.1).Kind);
        Assert.Equal(AutoIntentKind.Stop, Tick(90.1).Kind);
    }

    [Fact]
    public void Death_RespawnsInTown_SecondDeathCancels_ThreeCancelsStop()
    {
        for (int quest = 0; quest < 3; quest++)
        {
            Hunt();
            for (int death = 0; death < 2; death++)
            {
                _alive = false;
                Assert.Equal(AutoIntentKind.None, Tick().Kind);
                IsUi(Tick(1), "respawn_town", "");
                _alive = true;
                _x = 300;
                if (death == 0) IsUi(Tick(2), "su_mon_go", "target");
            }
            IsUi(Tick(2), "shop_slot", "124");
            Assert.Contains(Wolf, _task.Picker.TooHard);
            _task.Picker.TooHard.Clear();
            (_q.SuMonMob, _q.SuMonCancels) = (0, _q.SuMonCancels + 1);
            if (quest < 2) Assert.NotEqual(AutoIntentKind.Stop, Tick(2).Kind);
        }
        Assert.Equal((6, 3), (_task.DeathCount, _task.CancelCount + 1));
        var stop = Tick(2);
        Assert.Equal(AutoIntentKind.Stop, stop.Kind);
        Assert.Contains("hủy không làm giảm bậc", stop.Reason);
    }

    [Fact]
    public void GoFailure_RetriesAfterTwoSeconds_ThreeTimesThenCancels()
    {
        _x = 200;
        Hunt(1, boss: Units.Keys.First());
        for (int i = 0; i < 3; i++)
        {
            IsUi(Tick(2.1), "su_mon_go", "target");
            _task.OnGoResult(false, _now);
            if (i < 2) Assert.Equal(AutoIntentKind.None, Tick(1).Kind);
        }
        IsUi(Tick(2.1), "shop_slot", "124");
    }

    [Fact]
    public void Picker_WeighsBossRulesAndPlayerChoice()
    {
        var p = new SuMonOfferPicker();
        string boss = Units.Keys.First();
        var offers = new List<SuMonOffer> { new(SuMonKind.Sweep, 4, "", 40, 5), new(SuMonKind.Boss, 0, boss, 1, 5), new(SuMonKind.Elite, 3, "", 3, 5) };
        int Pick(SuMonChoice c, int level = 60, double hits = 1) => p.Pick(offers, c, level, 0, hits, Units);
        // Boss: 2 ÷ 200 s; Tinh Anh: 1 ÷ 88 s; quét: 1 ÷ 176 s. Tự động vẫn lấy quét quái vì treo máy khó hạ boss, Tinh Anh.
        Assert.Equal(0, Pick(SuMonChoice.Auto));
        Assert.Equal(1, Pick(SuMonChoice.PreferBoss));
        Assert.Equal(2, Pick(SuMonChoice.PreferBoss, level: 49));
        Assert.Equal(0, Pick(SuMonChoice.SweepOnly));
        p.Learn(SuMonKind.Boss, 60);
        Assert.Equal(0, Pick(SuMonChoice.Auto));             // boss nhanh cũng không tự nhận
        p.TooHard.Add(offers[0].UnitId);
        Assert.Equal(2, Pick(SuMonChoice.Auto));             // hết việc quét hợp sức mới tới Tinh Anh
        p.TooHard.Clear();
        p.TooHard.Add(boss);
        Assert.Equal(2, Pick(SuMonChoice.PreferBoss));
        p.Learn(SuMonKind.Boss, 100);
        Assert.Equal(80, p.ExpectedSeconds(SuMonKind.Boss, 1));
    }

    [Fact]
    public void TwentyQuests_RunByThemselvesWithTheRealRules()
    {
        var rng = new Random(11);
        var env = new RepeatableQuestEnv
        {
            Prog = new ProgressionState(), Inv = new Inventory(), Hero = new CombatEntity { Id = Me, Name = "Hiệp Khách", IsPlayer = true, Level = 40 },
            Rng = rng, ResolveItem = i => $"it{i}", UnitName = id => id,
        };
        var q = env.State;
        _task.World = new(q, (0, 0), Units);
        _cfg.Task = AutoTaskKind.SuMon;
        double goAt = -1; string goTo = ""; int seq = 0, stuck = 0;
        for (int i = 0; i < 60000 && _task.Completed < 20; i++)
        {
            if (goAt > 0 && _now >= goAt)
            {
                goAt = -1;
                _x = goTo == "master" ? 1 : 500;
                _mobs = new();
            }
            if (_x > 100 && q is { SuMonActive: true, SuMonRemaining: > 0 })
            {
                while (_mobs.Count < 5) _mobs.Add(Mob("m" + seq++, 500 + _mobs.Count, SuMonRules.TargetUnit(q), elite: _mobs.Count == 0 && SuMonRules.NeedsElite(q)));
                if (SuMonRules.NeedsElite(q) && !_mobs.Exists(m => m.IsElite)) _mobs.Add(Mob("e" + seq++, 503, SuMonRules.TargetUnit(q), elite: true));
            }
            var intent = Tick();
            Assert.NotEqual(AutoIntentKind.Stop, intent.Kind);
            stuck = intent.Kind == AutoIntentKind.None ? stuck + 1 : 0;
            Assert.True(stuck < 100, $"đứng im 20 giây ở bước: {_task.Status}");
            if (intent.Kind == AutoIntentKind.AttackTarget)
            {
                var dead = _mobs.First(m => m.Id == intent.TargetId);
                _mobs = _mobs.Where(m => m != dead).ToList();
                SuMonRules.OnKill(env, dead.UnitTypeId, dead.IsElite);
            }
            else if (intent.Kind == AutoIntentKind.Move) _x = intent.TargetX;
            else if (intent.Kind == AutoIntentKind.UiAction)
                switch (intent.UiKind, intent.UiArg)
                {
                    case ("su_mon_go", _): (goAt, goTo) = (_now + 3, intent.UiArg); _task.OnGoResult(true, _now); break;
                    case ("su_mon_pick", _): Assert.True(SuMonRules.Choose(env, intent.UiNumber).Ok); break;
                    case ("shop_slot", "123"): Assert.True(SuMonRules.Talk(env).Ok); break;
                    case ("shop_slot", "125"): Assert.True(SuMonRules.ClaimMilestone(env).Ok); break;
                    default: Assert.Fail(intent.UiKind + intent.UiArg); break;
                }
        }
        Assert.Equal(20, _task.Completed);
        Assert.Equal(20 * SuMonRules.QuestRate, q.SuMonPoints);
        Assert.True(q.SuMonMilestone >= 3);
        Assert.Equal(0, _task.CancelCount);
    }
}
