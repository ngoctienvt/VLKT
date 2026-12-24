#if DEBUG
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using VLKT.Core;
using VLKT.Net;
using VLKT.Presentation.Vfx;
using VLKT.Presentation.Vfx.Mdx;
using VLKT.Presentation.Vfx.Native;

namespace VLKT.Tools;

public partial class VfxLab
{
    // boss-sync: two independent scene RPC roots, no login, saves or external listeners.
    private sealed class AttackPeer
    {
        public readonly CoopNetworkManager Net = new() { Name = "Net" };
        public readonly SkillVfxDirector Director = new();
        public readonly Node3D Mob = new();
        public readonly Node3D Hero = new();
        public readonly List<string> SkillArt = new();
        public readonly List<(string Kind, string Payload)> Events = new();
        public readonly List<(Type Type, uint Seed, int Turn, Vector3 Facing, Vector3 Feet, Vector3 Source)> Hits = new();

        public void Receive(string kind, string payload)
        {
            Events.Add((kind, payload));
            Director.OnCombatEvent(kind, payload);
            if (kind != CombatNetEvents.MobHit) return;
            var attacks = Director.MobAttacks;
            if (attacks.GetChild(-1) is MdxEffect { Preset: PetStrikePreset strike } fx)
                Hits.Add((strike.GetType(), strike.StrikeSeed, strike.Blow.Turn, strike.Blow.Facing, fx.GlobalPosition, strike.Blow.Pet));
        }
    }

    private AttackPeer AddAttackPeer(string name, ENetMultiplayerPeer transport, string raw)
    {
        var root = new Node3D { Name = name };
        AddChild(root);
        var api = new SceneMultiplayer();
        GetTree().SetMultiplayer(api, root.GetPath());
        var peer = new AttackPeer();
        root.AddChild(peer.Net);
        peer.Net.SetPhysicsProcess(false);
        root.AddChild(peer.Mob);
        root.AddChild(peer.Hero);
        root.AddChild(peer.Director);
        peer.Director.Setup(_content.Skills, raw, (_, _) => 0,
            id => id == "victim" ? peer.Hero : peer.Mob, () => "victim");
        peer.Director.ChildEnteredTree += node =>
        {
            if (node is MdxEffect { Preset: { } art }) peer.SkillArt.Add(art.GetType().Name);
        };
        peer.Net.OnCombatNetEvent += peer.Receive;
        api.MultiplayerPeer = transport;
        return peer;
    }

    private async Task WaitForAttackPeer(Func<bool> ready)
    {
        ulong deadline = Time.GetTicksMsec() + 8000;
        while (!ready())
        {
            if (Time.GetTicksMsec() > deadline) throw new TimeoutException("No RPC acknowledgement");
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    private async Task CheckSkillEvents(AttackPeer host, AttackPeer remote)
    {
        host.Mob.Position = remote.Mob.Position = Vector3.Zero;
        host.Hero.Position = remote.Hero.Position = new Vector3(6, 0, 0);
        var boss = new CombatEntity { Id = "boss", Team = 1, CurrentHp = 1e6 };
        var target = new CombatEntity { Id = "victim", Team = 0, X = 6, IsStaticDummy = true,
            CurrentHp = 1e6, BaseStats = new CombatStats { MaxHp = 1e6 } };
        var world = new CombatWorld(_content.Skills, new Random(1)) { EntitySource = () => new[] { boss, target } };
        world.Register(target);
        void Send<T>(string kind, T dto) => host.Net.BroadcastForVfxLab(kind, CombatNetEvents.Serialize(dto));
        world.OnCast += c => Send(CombatNetEvents.Cast, CombatNetEvents.ToDto(c));
        world.OnMissileLaunch += m => Send(CombatNetEvents.Launch, m);
        world.OnGroundWarning += h => Send(CombatNetEvents.Hit, h);
        world.OnStrike += s => Send(CombatNetEvents.Hit, CombatNetEvents.ToDto(s, world.FindEntity));
        world.OnZoneEnd += z => Send(CombatNetEvents.ZoneEnd, z);

        foreach (string key in new[] { "n05S_line", "n08B_instant", "n0E9_point", "n0FE_point", "n0FE_line" })
        {
            var skill = _content.Skills["boss_" + key];
            int start = host.Events.Count, before = host.SkillArt.Count;
            if (!world.TryMobCast(boss, skill, target)) throw new InvalidOperationException("Cast rejected " + key);
            // Tick the real combat clock. Compare the peer outputs after all travelling effects have settled.
            for (int tick = 0; tick < 300; tick++)
            {
                world.Tick(1.0 / 30);
                boss.Tick(1.0 / 30);
                target.Tick(1.0 / 30);
                if (tick % 3 == 0) await ToSignal(GetTree().CreateTimer(0.1), SceneTreeTimer.SignalName.Timeout);
            }
            await WaitForAttackPeer(() => remote.Events.Count >= host.Events.Count);
            if (!host.Events.SequenceEqual(remote.Events) || host.SkillArt.Count == before ||
                !host.SkillArt.Order().SequenceEqual(remote.SkillArt.Order()))
                throw new InvalidOperationException($"VFX mismatch {key} host={host.SkillArt.Count} remote={remote.SkillArt.Count}");
            GD.Print($"[SKILL_SYNC] PASS {key} events={host.Events.Count-start} effects={host.SkillArt.Count-before}");
        }
    }

    private async void CheckBossSync(string raw)
    {
        var server = new ENetMultiplayerPeer();
        var client = new ENetMultiplayerPeer();
        int result = 1;
        try
        {
            const int port = 27861;
            server.SetBindIP("127.0.0.1");
            if (server.CreateServer(port, 1) != Error.Ok) throw new InvalidOperationException("Loopback port busy");
            var host = AddAttackPeer("Host", server, raw);
            if (client.CreateClient("127.0.0.1", port) != Error.Ok) throw new InvalidOperationException("Cannot connect");
            var remote = AddAttackPeer("Client", client, raw);
            await WaitForAttackPeer(() => host.Net.Multiplayer.GetPeers().Length == 1 && remote.Net.Multiplayer.GetPeers().Length == 1);
            int count = 0, shots = 0;
            foreach (var unit in _content.Sandbox!.Units.Values.Where(u => u.IsBoss).OrderBy(u => u.UnitId))
            {
                var id = unit.UnitId;
                var def = MobAttackCatalog.For(id);
                var mob = new CombatEntity { Id = id, UnitTypeId = id, Team = 1, X = -2, Z = 1, ActionSeq = count,
                    CurrentHp = 1e6, BaseStats = new CombatStats { MaxHp = 1e6, NgoaiCong = 100, ChinhXac = 1e5, BaseAttackCooldown = 60 } };
                var hero = new CombatEntity { Id = "victim", IsPlayer = true, X = 2, CurrentHp = 1e6, BaseStats = new CombatStats { MaxHp = 1e6 } };
                host.Mob.Position = new Vector3(-2, 0, 1);
                remote.Mob.Position = new Vector3(-2, 0, 1.25f); // delayed transform snapshot
                host.Hero.Position = remote.Hero.Position = new Vector3(2, 0, 0);
                var ai = new MobAiController { AggroRange = 30, AttackRange = 20, BasicAttack = def };
                var rng = new Random(5);
                bool landed = false;
                for (int tick = 0; tick < 250 && !landed; tick++)
                {
                    mob.Tick(0.02);
                    hero.Tick(0.02);
                    ai.Update(mob, new[] { hero }, 0.02, rng,
                        onHit: (v, damage) =>
                        {
                            if (damage.IsDodged) return;
                            host.Net.BroadcastForVfxLab(CombatNetEvents.MobHit, CombatNetEvents.Serialize(MobHitDto.From(mob, v, damage.IsCrit)));
                            landed = true;
                        },
                        onMissile: v => host.Net.BroadcastForVfxLab(CombatNetEvents.MobShot,
                            CombatNetEvents.Serialize(new MobShotDto(mob.Id, id, v.Id))));
                }
                if (!landed) throw new InvalidOperationException($"No hit {id}");
                count++;
                if (MobAttackVfx.MaterialOf(def) != null) shots++;
                await WaitForAttackPeer(() => remote.Events.Count >= host.Events.Count);
                foreach (var peer in new[] { host, remote })
                    if (peer.Director.MobAttacks.SignatureHits != count || peer.Director.MobAttacks.Shots != shots ||
                        peer.Hits.Count != count || peer.Hits[^1].Turn != mob.ActionSeq || peer.Hits[^1].Feet != peer.Hero.Position)
                        throw new InvalidOperationException($"Missing or incorrect VFX {id} on {peer.Net.GetPath()}");
                if (host.Hits[^1] != remote.Hits[^1] || !host.Events.SequenceEqual(remote.Events))
                    throw new InvalidOperationException($"RPC mismatch {id}");
                if (count % 8 == 0) await ToSignal(GetTree().CreateTimer(0.9), SceneTreeTimer.SignalName.Timeout);
            }
            GD.Print($"[BOSS_SYNC] PASS bosses={count} shots={shots} events={host.Events.Count}");
            await CheckSkillEvents(host, remote);
            result = 0;
        }
        catch (Exception e) { GD.PushError($"[BOSS_SYNC] FAIL {e}"); }
        finally
        {
            client.Close();
            server.Close();
            GetTree().Quit(result);
        }
    }
}
#endif
