#if DEBUG
using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using VLKT.Core;

namespace VLKT.Net;

public partial class CoopNetworkManager
{
    /// <summary>
    /// boss-corpse-smoke: hạ boss thế giới thật, chờ quá 1,6 giây rồi mới Phong Ma Tà Chú; xác phải còn, cho đúng một Thi Phù,
    /// biến mất ngay sau đó; xác không ai phong ấn thì tan khi hết giờ và không cản con boss cùng loại đang sống.
    /// </summary>
    internal async Task<bool> RunBossCorpseSmoke(PlayerSession hero)
    {
        bool ok = true;
        void Check(string name, bool pass) { ok &= pass; GD.Print($"[CorpseSmoke] {(pass ? "PASS" : "FAIL")} {name}"); }
        async Task Wait(double s) => await ToSignal(GetTree().CreateTimer(s), SceneTreeTimer.SignalName.Timeout);

        EnsureCombatWorld();
        hero.Progression.MatTichTier = 2;
        SyncMatTichSkill(hero);
        string snapshot = "";
        OnStateSnapshotReceived += s => snapshot = s;

        CombatEntity Boss(string unit, string id, double away)
        {
            var sp = new VLKT.World.SpawnEntry { UnitId = unit, X = (float)((hero.Entity.X + away) * 64), Y = (float)(-hero.Entity.Z * 64) };
            var b = BuildMobEntity(id, sp, isPreplacedBoss: true);
            b.RespawnSeconds = double.MaxValue;
            Mobs[id] = (b, BuildMobAi(unit), "world", 0.0);
            _wbMobs.Add(id);
            return b;
        }
        int Charms() => hero.Inventory.Bag.Where(i => Content.Items.TryGetValue(i.ItemId, out var d)
            && JassIndexOfItem(d.Id) is { } j && CuongThiData.ByThiPhuItem(j) != null).Sum(i => i.Quantity);

        var boss = Boss("n03X", "wb_n03X_corpse", 2);
        Combat!.Sink.Apply(hero.Entity, boss, 1e15, "");
        Check("boss chết", !boss.IsAlive && boss.AnimState == "Death");
        await Wait(4);
        Check($"xác còn sau 4 giây (còn {boss.DeathCorpseTimer:F0}s)", Mobs.ContainsKey(boss.Id) && boss.DeathCorpseTimer is > 80 and < 88);
        Check("máy khách vẫn nhận xác", snapshot.Contains($"M|{boss.Id}|"));

        var alive = Boss("n03X", "wb_n03X_next", 60);
        int before = Charms();
        hero.Entity.BaseStats.MaxMp = hero.Entity.CurrentMp = 100_000;
        Check("tung Phong Ma Tà Chú", Combat.TryCast(hero.Entity, Content.Skills["ngu_doc_14"], null, boss.X, boss.Z, out _, out var err));
        if (!string.IsNullOrEmpty(err)) GD.Print("[CorpseSmoke] " + err);
        await Wait(2.5);
        Check($"nhận 1 Thi Phù ({Charms() - before})", Charms() - before == 1);
        Check("xác biến mất", !Mobs.ContainsKey(boss.Id) && !snapshot.Contains($"M|{boss.Id}|"));
        Check("boss lượt sau vẫn sống", alive.IsAlive && Mobs.ContainsKey(alive.Id));

        Combat.Sink.Apply(hero.Entity, alive, 1e15, "");
        alive.DeathCorpseTimer = 1; // tua tới giây cuối
        await Wait(2);
        Check("xác hết giờ thì tan", !Mobs.ContainsKey(alive.Id));

        var mob = BuildMobEntity("corpse_creep", new VLKT.World.SpawnEntry { UnitId = "n01A", X = (float)(hero.Entity.X * 64), Y = (float)(-hero.Entity.Z * 64) }, false);
        Mobs[mob.Id] = (mob, BuildMobAi("n01A"), "world", 0.0);
        Combat.Sink.Apply(hero.Entity, mob, 1e15, "");
        Check("quái thường vẫn 1,6 giây", Math.Abs(mob.DeathCorpseTimer - CuongThiRules.MobCorpseSeconds) < 1e-9);
        return ok;
    }
}
#endif
