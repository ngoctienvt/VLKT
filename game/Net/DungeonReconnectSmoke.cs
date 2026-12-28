#if DEBUG
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using VLKT.Core;

namespace VLKT.Net;

public partial class CoopNetworkManager
{
    // Hai tiến trình Godot cùng VLKT_PORT: dungeon-reconnect-smoke server và dungeon-reconnect-smoke client.
    internal async void RunDungeonReconnectSmoke(bool server)
    {
        SaveRootDir = Path.Combine(ProjectSettings.GlobalizePath("res://"), "..", "_tmp", "rejoin-" + Guid.NewGuid().ToString("N"));
        async Task Wait(double seconds) => await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
        async Task Until(Func<bool> ready, string step)
        {
            for (int i = 0; i < 600 && !ready(); i++) await Wait(.1);
            if (!ready()) throw new Exception(step);
        }
        void Check(bool pass, string step)
        {
            if (!pass) throw new Exception(step);
            GD.Print($"[RejoinSmoke] OK {step}");
        }

        try
        {
            if (server)
            {
                Check(HostRoom() == Error.Ok, "host");
                var me = CreateOrLoadLocalHostPlayer("owner", "Chu Phong", "thieu_lam", "tuc_gia", true);
                me.Entity.Invulnerable = true;
                PlayerSession? Guest() => Sessions.Values.FirstOrDefault(p => p.PeerId != 1);
                await Until(() => Guest() != null, "join");
                var guest = Guest()!;
                guest.Entity.Invulnerable = true;
                ActionStartDungeon(1, "tang_kiem");
                var run = ActiveDungeon!;
                Check(InDungeon(guest), "stage one");
                await Until(() => Guest() == null, "disconnect");
                run.MarkStageClearedPendingAdvance();
                PerformAdvanceToNextDungeonStage();
                var ids = Mobs.Keys.Where(id => id.StartsWith("dg_")).ToHashSet();
                double before = run.RemainingSeconds;
                await Until(() => Guest() != null, "reconnect");
                var back = Guest()!;
                back.Entity.Invulnerable = true;
                Check(back.PeerId != guest.PeerId && back.CharacterId == guest.CharacterId, "new peer, same character");
                Check(run == ActiveDungeon && run.CurrentStageIndex == 1 && run.RemainingSeconds <= before, "same run and timer");
                Check(InDungeon(back) && IsDungeonMember(back) && double.Hypot(back.Entity.X - me.Entity.X, back.Entity.Z - me.Entity.Z) < 5, "current stage entry");
                Check(ids.Count > 0 && ids.SetEquals(Mobs.Keys.Where(id => id.StartsWith("dg_"))), "no wave reset");
                run.MarkStageClearedPendingAdvance();
                BroadcastDungeonStageNpc(true, (float)me.Entity.X, (float)me.Entity.Z, "Sứ Giả Chuyển Ải");
                await Until(() => Guest() == null, "second disconnect");
                await Until(() => Guest() != null, "reconnect between stages");
                Check(InDungeon(Guest()!) && run.WaitingForNextStage, "pending advance");
                await Until(() => Guest() == null, "third disconnect");
                ActionLeaveDungeon(1);
                ActionStartDungeon(1, "tang_kiem");
                await Until(() => Guest() != null, "join different run");
                Check(!InDungeon(Guest()!) && !IsDungeonMember(Guest()!), "old save excluded from new run");
                await Wait(2);
            }
            else
            {
                Multiplayer.ConnectedToServer += () => SendJoinHandshake("guest", "Khach", "thieu_lam", "tuc_gia", false);
                for (int i = 0; i < 4; i++)
                {
                    Check(JoinRoom("127.0.0.1") == Error.Ok, "connect");
                    await Until(() => LocalSession != null, "character state");
                    if (i == 3)
                    {
                        Check(LocalDungeonState == null && LocalSession!.ZoneId == "bien_kinh", "no stale dungeon");
                        break;
                    }
                    await Until(() => LocalDungeonState?.Stage == Math.Min(2, i + 1), "stage sync");
                    if (i == 2) Check(LocalDungeonState is { WaitingForNextStage: true, StageNpcName.Length: > 0 }, "messenger sync");
                    Check(LocalSession!.ZoneId == LocalDungeonState!.ZoneId, $"client stage {LocalDungeonState.Stage}");
                    await Wait(1);
                    Multiplayer.MultiplayerPeer.DisconnectPeer(1);
                    await Wait(.3);
                    Disconnect();
                    await Wait(2);
                }
            }
            GD.Print("[RejoinSmoke] PASS");
            GetTree().Quit();
        }
        catch (Exception e) { GD.Print("[RejoinSmoke] FAIL " + e); GetTree().Quit(1); }
    }
}
#endif
