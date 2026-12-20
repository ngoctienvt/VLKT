#if DEBUG
using System;
using System.Linq;
using Godot;
using VLKT.Core;

namespace VLKT.Net;

public partial class CoopNetworkManager
{
    // Isolate test characters. Use real wave generation, snapshots, pickup RPC and host ticks.
    internal void RunChestSmoke(bool host)
    {
        SaveRootDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(),"vlkt-chest-"+Guid.NewGuid().ToString("N"));
        GetTree().CreateTimer(host?45:25).Timeout += () => GetTree().Quit(2);
        if (host)
        {
            if (HostRoom()!=Error.Ok) { GetTree().Quit(3); return; }
            GD.Print("[ChestSmoke] listening");
            var probe=GetTree().CreateTimer(0.25);
            void Check()
            {
                var player=Sessions.Values.FirstOrDefault(x=>x.PlayerId=="chest_probe");
                if (player==null) { GetTree().CreateTimer(0.25).Timeout+=Check; return; }
                TickChestWave(_nextChests);
                var chest=GroundLoots.Values.First(x=>x.IsResourceChest);
                player.Entity.X=chest.X;
                player.Entity.Z=chest.Z;
                GD.Print("[ChestSmoke] connected; placed at chest");
                GetTree().CreateTimer(10).Timeout+=()=> {
                    var stock=player.Progression.MilitarySupplies.Values.Sum();
                    int left=GroundLoots.Values.Count(x=>x.IsResourceChest);
                    GD.Print($"[ChestSmoke] stock={stock} remaining={left}");
                    GetTree().Quit(stock==1 && left==11?0:4);
                };
            }
            probe.Timeout+=Check;
            return;
        }
        bool requested=false,received=false;
        OnChatMessage+=(_,msg)=> { if (msg.Contains("Quân Dụng")) { received=true; GD.Print("[ChestSmoke] "+msg); } };
        OnStateSnapshotReceived+=payload=> {
            var chests=payload.Split(';').Where(row=>row.StartsWith("L|") && row.EndsWith("|I06W")).ToArray();
            if (!requested && chests.Length==12)
            {
                requested=true;
                GD.Print("[ChestSmoke] received 12 chests");
                var id=chests[0].Split('|')[1];
                SendPickupLoot(id);
                SendPickupLoot(id);
            }
            if (received && chests.Length==11 && LocalSession?.Progression.MilitarySupplies.Values.Sum()==1) { GD.Print("[ChestSmoke] reward and removal confirmed"); GetTree().Quit(0); }
        };
        Multiplayer.ConnectedToServer+=()=>SendJoinHandshake("chest_probe","Khach","con_lon",Content.Sects["con_lon"].Branches[0].Id,true);
        if (JoinRoom("127.0.0.1")!=Error.Ok) GetTree().Quit(3);
    }
}
#endif

