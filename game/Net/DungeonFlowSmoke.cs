#if DEBUG
using System;
using System.IO;
using System.Linq;
using Godot;
using VLKT.Core;

namespace VLKT.Net;

public partial class CoopNetworkManager
{
    /// <summary>dungeon-smoke: mở từng phụ bản có luật thời gian, rương, quái ra lẻ hoặc luật thua riêng và tua đồng hồ để kiểm tra.</summary>
    internal bool RunDungeonFlowSmoke(PlayerSession hero)
    {
        bool ok = true;
        void Check(string name, bool pass) { ok &= pass; GD.Print($"[FlowSmoke] {(pass ? "PASS" : "FAIL")} {name}"); }
        void Open(string id, int stage) { ActionLeaveDungeon(hero.PeerId); GD.Print("[FlowSmoke] " + ActionStartDungeon(hero.PeerId, id, stage - 1)); }
        void Skip(double s) { for (double t = 0; t < s && ActiveDungeon is { IsFailed: false }; t += 0.5) TickDungeonMechanics(0.5); }
        int Alive(string unit) => Mobs.Values.Count(m => m.entity.IsAlive && m.entity.UnitTypeId == unit && m.zoneId == ActiveDungeonZoneId);
        void KillAll(string prefix)
        {
            foreach (var e in Mobs.Values.Where(m => m.entity.IsAlive && m.entity.Id.StartsWith(prefix)).Select(m => m.entity).ToList())
                Combat!.Sink.Apply(hero.Entity, e, 1e15, "");
        }

        EnsureCombatWorld();
        hero.IsDebugTestMode = true;
        hero.Entity.BaseStats.MaxHp = hero.Entity.CurrentHp = 1e12;

        Open("tang_kiem", 1);
        Check($"Tàng Kiếm ải 1: 15 quái, rương có sẵn ({CountAliveDungeonMobs("dg_mob_")}, {Alive("n066")})", CountAliveDungeonMobs("dg_mob_") == 15 && Alive("n066") == 1);
        for (int i = 0; i < 2; i++) { KillAll("dg_mob_"); Skip(6); }
        Check($"đủ 20 thì ra boss, quái vẫn hồi sinh ({CountAliveDungeonMobs("dg_mob_")})", AliveDungeonBoss()?.UnitTypeId == "n05S" && CountAliveDungeonMobs("dg_mob_") == 15);
        KillAll("dg_boss_");
        Check("hạ boss thì qua ải, rương không bị dọn", ActiveDungeon!.WaitingForNextStage && Alive("n066") == 1);
        Open("tang_kiem", 6);
        Check($"mê cung chỉ có 5 rương ({Alive("n066")})", Alive("n066") == 5 && CountAliveDungeonMobs("dg_mob_") + CountAliveDungeonMobs("dg_add_") == 0);

        Open("quang_minh_dinh", 2);
        Check("Quang Minh ải 2: 6 giây đầu trống", CountAliveDungeonMobs("dg_add_") == 0 && AliveDungeonBoss() == null);
        Skip(6.5);
        Check($"sau 6 giây ra 10 quái và boss ({CountAliveDungeonMobs("dg_add_")})", CountAliveDungeonMobs("dg_add_") == 10 && AliveDungeonBoss()?.UnitTypeId == "n0ET");

        Open("luong_son_bac", 2);
        Check("Lương Sơn đợt cọp: chờ 10 giây", CountAliveDungeonMobs("dg_mob_") == 0);
        Skip(10.5);
        Check("ra 10 cọp", CountAliveDungeonMobs("dg_mob_") == 10);
        KillAll("dg_mob_");
        Check("hạ đủ thì qua đợt", ActiveDungeon!.WaitingForNextStage || ActiveDungeon.CurrentStageIndex > 1);

        Open("luong_son_bac", 7);
        void KillUnit(string unit) => Combat!.Sink.Apply(hero.Entity, Mobs.Values.First(m => m.entity.IsAlive && m.entity.UnitTypeId == unit).entity, 1e15, "");
        Skip(50);
        KillUnit("n07Y");
        Skip(1);
        Check("Lý Quỳ ngã sớm thì Lỗ Trí Thâm ra ngay", Alive("n07Z") == 1 && Alive("n080") == 0);
        Skip(230);
        Check("Lâm Xung chưa ra sau 231 giây", Alive("n080") == 0);
        KillUnit("n07Z");
        Skip(1);
        Check("cả hai ngã thì Lâm Xung ra ngay", Alive("n080") == 1);

        Open("tan_lang", 1);
        Check("Tần Lăng ải 1 có boss", AliveDungeonBoss() != null);
        KillAll("dg_mob_");
        Skip(839);
        Check("839 giây boss còn", AliveDungeonBoss() != null && ActiveDungeon is { IsFailed: false });
        Skip(2);
        Check("840 giây boss biến mất và thua", ActiveDungeon == null || ActiveDungeon.IsFailed);

        Open("nhat_pham_duong", 1);
        Check($"Nhất Phẩm: 5 Cổ Đỉnh, chưa có quái ({Alive("n0DL")}, {Alive("n0DJ")})", Alive("n0DL") == 5 && Alive("n0DJ") == 0);
        Skip(10);
        Check($"mỗi 5 giây một quái ({Alive("n0DJ")})", Alive("n0DJ") == 2);
        Skip(100);
        Check($"tối đa 16 ({Alive("n0DJ")})", Alive("n0DJ") == 16);
        var urn = Mobs.Values.First(m => m.entity.UnitTypeId == "n0DL").entity;
        (hero.Entity.X, hero.Entity.Z) = (urn.X, urn.Z);
        TickFixtureAura(1);
        Check("đứng gần Cổ Đỉnh bị làm chậm", hero.Entity.Buffs.ActiveBuffs.Any(b => b.Def.Id == "bi_to_thanh_phong"));
        for (int i = 0; i < 3 && !ActiveDungeon!.WaitingForNextStage && ActiveDungeon.CurrentStageIndex == 0; i++) { KillAll("dg_mob_"); Skip(80); }
        Check("hạ 30 thì qua ải, Cổ Đỉnh còn", (ActiveDungeon!.WaitingForNextStage || ActiveDungeon.CurrentStageIndex > 0) && Alive("n0DL") == 5);

        Open("yen_tiec_long_mon", 1);
        KillAll("dg_mob_");
        for (int i = 0; i < 20; i++) TickStageGather(0.5);
        Check($"Yến Tiệc: vượt đợt 1 ra 10 nguyên liệu cấp 5 ({GroundLoots.Keys.Count(k => k.StartsWith(StageGatherPrefix))})",
            GroundLoots.Values.Count(l => l.LootId.StartsWith(StageGatherPrefix) && l.DisplayName.EndsWith("cấp 5")) == 10);

        Open("mat_that_su_mon", 1);
        int golems = CountAliveDungeonMobs("dg_add_");
        KillAll("dg_add_");
        Check($"Mật Thất: 25 mộc nhân, hạ hết vẫn chưa kết thúc ({golems})", golems == 25 && ActiveDungeon is { IsCompleted: false, WaitingForNextStage: false });
        ActiveDungeon!.Tick(600);
        Check("đủ 600 giây thì kết thúc, không thua", ActiveDungeon.TimedOut && !ActiveDungeon.IsFailed);

        ActionLeaveDungeon(hero.PeerId);
        hero.Progression.YeuThapCleared = 2;
        hero.IsDebugTestMode = false;
        hero.Entity.Level = 150;
        hero.Entity.ChuyenSinh = 1;
        string refused = ActionStartDungeon(hero.PeerId, "cuu_tang_yeu_thap", 0);
        Check($"Yêu Tháp: CS1 bị từ chối ({refused})", ActiveDungeon == null);
        hero.Entity.ChuyenSinh = 12;
        GD.Print("[FlowSmoke] " + ActionStartDungeon(hero.PeerId, "cuu_tang_yeu_thap", 0));
        Check($"nối tiếp tầng 3 ({ActiveDungeon?.CurrentStageIndex + 1})", ActiveDungeon is { CurrentStageIndex: 2 } && Math.Abs(ActiveDungeon.RemainingSeconds - 600) < 1);
        KillAll("dg_boss_");
        Check("vượt tầng thì lưu tiến độ", hero.Progression.YeuThapCleared == 3);
        ActionLeaveDungeon(hero.PeerId);
        Check("rời phụ bản thì sạch quái", !Mobs.Keys.Any(k => k.StartsWith("dg_")));
        hero.IsDebugTestMode = true;
        CheckStageVoteTimer(hero, Check);
        CheckInPlaceStage(hero, Check);
        CheckEventModels(hero, Check);
        CheckTuLinhTree(hero, Check);
        return ok;
    }

    /// <summary>Đề nghị sang ải mà không ai bấm đồng ý: đủ 10 giây thì tự sang.</summary>
    private void CheckStageVoteTimer(PlayerSession hero, Action<string, bool> check)
    {
        ActionStartDungeon(hero.PeerId, "tang_kiem", 0);
        ActiveDungeon!.MarkStageClearedPendingAdvance();
        HandleDungeonStageAdvanceVoteRequest(hero.PeerId);
        TickStageVote(9.5);
        check("biểu quyết 9,5 giây: chưa sang ải", ActiveDungeon is { CurrentStageIndex: 0, WaitingForNextStage: true });
        TickStageVote(0.5);
        check("biểu quyết đủ 10 giây: tự sang ải 2", ActiveDungeon is { CurrentStageIndex: 1, WaitingForNextStage: false } && _stageVote == null);
        ActionLeaveDungeon(hero.PeerId);
    }

    /// <summary>Thái Hư: hạ hết quái thì ải 2 tự bắt đầu sau 10 giây, không có Sứ Giả; rương và nguyên liệu ải trước còn nguyên.</summary>
    private void CheckInPlaceStage(PlayerSession hero, Action<string, bool> check)
    {
        bool npc = false;
        void OnNpc(bool active, float x, float z, string name) => npc |= active;
        OnDungeonStageNpcChanged += OnNpc;
        ActionStartDungeon(hero.PeerId, "thai_hu", 0);
        var at = (hero.Entity.X, hero.Entity.Z);
        AdvanceOrCompleteDungeonStage(hero, "");
        HandleDungeonStageAdvanceVoteRequest(hero.PeerId);
        check("Thái Hư: xong ải 1 không gọi Sứ Giả, không biểu quyết", !npc && _stageVote == null && BuildDungeonDto(ActiveDungeon!).NextStageIn == 10);
        ActiveDungeon!.Tick(10);
        if (ActiveDungeon.ReadyForNextStage) PerformAdvanceToNextDungeonStage();
        check($"đủ 10 giây ra ải 2 ngay tại chỗ ({CountAliveDungeonMobs("dg_mob_")} quái)", ActiveDungeon is { CurrentStageIndex: 1, WaitingForNextStage: false }
            && CountAliveDungeonMobs("dg_mob_") > 0 && at == (hero.Entity.X, hero.Entity.Z));
        ActionLeaveDungeon(hero.PeerId);

        ActionStartDungeon(hero.PeerId, "yen_tiec_long_mon", 0);
        AdvanceOrCompleteDungeonStage(hero, "");
        for (int i = 0; i < 20; i++) TickStageGather(0.5);
        PerformAdvanceToNextDungeonStage();
        check("Yến Tiệc: sang đợt 2 nguyên liệu đợt 1 còn đủ 10", GroundLoots.Keys.Count(k => k.StartsWith(StageGatherPrefix)) == 10);
        ActionLeaveDungeon(hero.PeerId);
        OnDungeonStageNpcChanged -= OnNpc;
    }

    /// <summary>Đầu Bếp, bàn tiệc và vật thể khám phá có đúng file model gốc.</summary>
    private void CheckEventModels(PlayerSession hero, Action<string, bool> check)
    {
        string[] models = { YenTiecRules.ChefModel, YenTiecRules.TableModel, DiscoveryModel(DiscoveryItemPrefix + DiscoverySpot.Vista)!.Value.Model,
            DiscoveryModel(DiscoveryItemPrefix + "linh_mach")!.Value.Model };
        check("đủ model Đầu Bếp, bàn tiệc, bia đá, linh mạch", models.All(m => File.Exists(Path.Combine(ProjectPaths.RawDataDir, "models", m))));
        MoveSessionTo(hero, "bien_kinh", TownSpawn.x, TownSpawn.z, "");
        // Đúng đường của người chơi: một món đã cất vào Túi Dụng Cụ, hai món còn trong Hành Trang, rồi thiết lập ở Đầu Bếp.
        hero.Progression.ToolBag.Clear();
        var env = BuildRepeatableEnv(hero);
        int[] tools = { YenTiecRules.FirstToolItem, YenTiecRules.FirstToolItem + 1, YenTiecRules.FirstToolItem + 2 };
        int[] before = tools.Select(t => env.CountItem(t)).ToArray();
        foreach (int item in tools) env.GiveItem(item);
        ActionUseOrEquipItem(hero.PeerId, hero.Inventory.Bag.First(i => i.ItemId == ResolveJassItem(tools[0])).InstanceId);
        var setup = DoUiAction("yen_tiec", "setup");
        GD.Print($"[FlowSmoke] yến tiệc: thiết lập -> {setup}");
        check("đủ bộ trong hành trang thì gặp Đầu Bếp là mở được yến tiệc", _feasts.ContainsKey(hero.PeerId)
            && hero.Progression.ToolBag.Values.All(v => v == 0) && tools.Select(t => env.CountItem(t)).SequenceEqual(before));
        var feast = _eventNpcs[FeastNpcId(hero.PeerId)];
        (hero.Entity.X, hero.Entity.Z) = (feast.X, feast.Z);
        long exp = hero.Progression.HiepNghia;
        TickYenTiec(YenTiecRules.TickSeconds);
        check("đứng cạnh bàn tiệc thì nhận thưởng mỗi nhịp", hero.Progression.HiepNghia > exp);
        EndFeast(hero.PeerId, null, _feasts[hero.PeerId]);
    }

    /// <summary>Dùng Hạt Giống trong Biện Kinh, tưới một lần: cây đúng model, đúng chỗ và lớn lên.</summary>
    private void CheckTuLinhTree(PlayerSession hero, Action<string, bool> check)
    {
        var env = BuildRepeatableEnv(hero);
        MoveSessionTo(hero, "bien_kinh", TownSpawn.x, TownSpawn.z, "");
        env.GiveItem(TuLinhRules.Seed);
        env.GiveItem(TuLinhRules.TienLo);
        string seedId = Content.Sandbox!.Links.First(l => l.ItemId == TuLinhRules.Seed).RuntimeId!;
        string planted = ActionUseOrEquipItem(hero.PeerId, hero.Inventory.Bag.First(i => i.ItemId == seedId).InstanceId);
        string id = TuLinhNpcId(hero.PeerId);
        check($"trồng cây ở ({hero.Entity.X:0}, {hero.Entity.Z:0}): {planted}", _eventNpcs.TryGetValue(id, out var tree)
            && Math.Abs(tree.X - hero.Entity.X) < .01 && Math.Abs(tree.Z - hero.Entity.Z) < .01 && Math.Abs(tree.Scale - .2) < 1e-6);
        var node = GetTree().Root.FindChildren($"NPC_event_{id}*", "Node3D", true, false).OfType<Node3D>().FirstOrDefault(n => !n.IsQueuedForDeletion());
        var model = node?.GetChildren().OfType<Node3D>().FirstOrDefault(n => n is not MeshInstance3D);
        check($"cây dùng model gốc, cỡ {model?.Scale.X:0.00}", File.Exists(Path.Combine(ProjectPaths.RawDataDir, "models", TuLinhRules.TreeModel))
            && model != null && Math.Abs(model.Scale.X - .2 * ActorVisualSize.GlobalScale) < .001);
        for (int i = 0; i < 15; i++) TickTuLinh(1);
        check("có Tiên Lộ thì 15 giây sau cây tự tưới", env.CountItem(TuLinhRules.TienLo) == 0 && _eventNpcs.TryGetValue(id, out tree) && Math.Abs(tree.Scale - .4) < 1e-6);
        string warned = "";
        void Heard(UiActionResult r) => warned += r.Message;
        OnUiActionResult += Heard;
        for (int i = 0; i < 120; i++) TickTuLinh(1);
        OnUiActionResult -= Heard;
        check($"hết Tiên Lộ thì báo đúng một lần: {warned}", warned == TuLinhRules.NoTienLoText);
    }
}
#endif