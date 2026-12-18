using Godot;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

// Spike 4: host-authoritative ENet. Args (sau "--"): host | join=IP | bots | secs=N | name=X
// Host cũng là một người chơi (peer 1). Bot tự đi tới quái và đánh.
public partial class NetSpike : Node
{
    const int Port = 24565;
    const int MaxPlayers = 4;
    const float Speed = 6f;          // đơn vị/giây
    const float AttackRange = 2.0f;
    const float AttackCooldown = 1.0f;
    const float Damage = 10f;
    const float MonsterMaxHp = 300f;
    const int SnapshotEvery = 3;     // tick vật lý 60Hz -> 20Hz snapshot

    class P { public Vector2 Pos; public Vector2 Dir; public double LastAtk = -99; public int LastSeq; }

    readonly Dictionary<long, P> _players = new();     // host: nguồn sự thật; client: bản sao
    readonly Dictionary<long, Vector2> _mirror = new(); // client: vị trí nhận từ snapshot
    Vector2 _monsterPos = new(10, 0);
    float _monsterHp = MonsterMaxHp;
    int _kills;
    bool _isHost, _bots;
    int _tick;
    double _time, _secs = 20, _frozenAt = -1;
    string _name = "peer";
    long _selfId;
    int _seq;
    readonly Dictionary<int, double> _sentAt = new();
    readonly List<double> _inputLat = new(), _rtt = new();
    int _snapshots, _mismatch, _finalChecked;
    int _hostAttacksAccepted, _hostAttacksRejected;
    double _lastSnapTime; double _maxSnapGap;
    System.IO.StreamWriter _log;

    public override void _Ready()
    {
        var args = OS.GetCmdlineUserArgs();
        string joinIp = null;
        foreach (var a in args)
        {
            if (a == "host") _isHost = true;
            else if (a.StartsWith("join=")) joinIp = a[5..];
            else if (a == "bots") _bots = true;
            else if (a.StartsWith("secs=")) _secs = double.Parse(a[5..], CultureInfo.InvariantCulture);
            else if (a.StartsWith("name=")) _name = a[5..];
        }
        _log = new System.IO.StreamWriter(ProjectSettings.GlobalizePath($"res://log_{_name}.txt")) { AutoFlush = true };
        var peer = new ENetMultiplayerPeer();
        Error err;
        if (_isHost) err = peer.CreateServer(Port, MaxPlayers - 1);
        else err = peer.CreateClient(joinIp ?? "127.0.0.1", Port);
        if (err != Error.Ok) { Log($"FATAL net error {err}"); GetTree().Quit(2); return; }
        Multiplayer.MultiplayerPeer = peer;
        _selfId = Multiplayer.GetUniqueId();
        Multiplayer.PeerConnected += id => { Log($"peer connected {id}"); if (_isHost) _players[id] = new P { Pos = new Vector2(0, id % 4) }; };
        Multiplayer.PeerDisconnected += id => { Log($"peer disconnected {id}"); _players.Remove(id); };
        Multiplayer.ConnectedToServer += () => { _selfId = Multiplayer.GetUniqueId(); Log($"connected as {_selfId}"); };
        Multiplayer.ConnectionFailed += () => { Log("FATAL connection failed"); GetTree().Quit(3); };
        Multiplayer.ServerDisconnected += () => { Log("server disconnected"); Finish(); };
        if (_isHost) _players[1] = new P { Pos = Vector2.Zero };
        Log($"start host={_isHost} bots={_bots} secs={_secs}");
    }

    void Log(string s) { var line = $"[{Time.GetTicksMsec() / 1000.0:F3}] {_name}: {s}"; GD.Print(line); _log?.WriteLine(line); }

    public override void _PhysicsProcess(double dt)
    {
        _time += dt; _tick++;
        if (_isHost) HostTick(dt); else ClientTick(dt);
        if (_time > _secs + 3) Finish();
    }

    // ---------- host ----------
    void HostTick(double dt)
    {
        if (_bots) { _players[1].Dir = Steer(_players[1].Pos); TryHostAttack(1); }
        foreach (var (id, p) in _players)
            p.Pos += p.Dir.LimitLength(1f) * Speed * (float)dt;
        if (_time > _secs && _frozenAt < 0) { _frozenAt = _time; foreach (var p in _players.Values) p.Dir = Vector2.Zero; }
        if (_frozenAt > 0 && _time - _frozenAt > 1.0 && _frozenAt < 1e9)
        {
            Rpc(nameof(Final), _kills, _monsterHp);
            Log($"FINAL kills={_kills} hp={_monsterHp} accepted={_hostAttacksAccepted} rejected={_hostAttacksRejected}");
            _frozenAt = 1e10; // gửi 1 lần
        }
        if (_tick % SnapshotEvery == 0 && Multiplayer.GetPeers().Length > 0)
        {
            var ids = _players.Keys.ToArray();
            var pos = _players.Values.Select(p => p.Pos).ToArray();
            var seqs = _players.Values.Select(p => p.LastSeq).ToArray();
            Rpc(nameof(Snapshot), ids, pos, seqs, _monsterHp, _kills);
        }
    }

    Vector2 Steer(Vector2 pos)
    {
        var d = _monsterPos - pos;
        return d.Length() > AttackRange * 0.8f ? d.Normalized() : Vector2.Zero;
    }

    void TryHostAttack(long id)
    {
        if (_frozenAt > 0) return;
        var p = _players[id];
        if (_time - p.LastAtk < AttackCooldown) { if (id != 1) _hostAttacksRejected++; return; }
        if (p.Pos.DistanceTo(_monsterPos) > AttackRange) { if (id != 1) _hostAttacksRejected++; return; }
        p.LastAtk = _time; _hostAttacksAccepted++;
        _monsterHp -= Damage;
        if (_monsterHp <= 0) { _kills++; _monsterHp = MonsterMaxHp; }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.UnreliableOrdered)]
    void SubmitInput(Vector2 dir, int seq)
    {
        if (!_isHost) return;
        long id = Multiplayer.GetRemoteSenderId();
        if (_players.TryGetValue(id, out var p)) { p.Dir = dir; p.LastSeq = seq; }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    void SubmitAttack()
    {
        if (!_isHost) return;
        long id = Multiplayer.GetRemoteSenderId();
        if (_players.ContainsKey(id)) TryHostAttack(id);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Unreliable)]
    void Ping(double clientTime) { if (_isHost) RpcId(Multiplayer.GetRemoteSenderId(), nameof(Pong), clientTime); }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Unreliable)]
    void Pong(double clientTime) { _rtt.Add((Time.GetTicksMsec() / 1000.0 - clientTime) * 1000); }

    // ---------- client ----------
    double _atkTimer, _pingTimer;
    void ClientTick(double dt)
    {
        if (Multiplayer.MultiplayerPeer.GetConnectionStatus() != MultiplayerPeer.ConnectionStatus.Connected) return;
        if (_bots && _time < _secs)
        {
            var self = _mirror.TryGetValue(_selfId, out var sp) ? sp : Vector2.Zero;
            var dir = Steer(self);
            _seq++;
            _sentAt[_seq] = Time.GetTicksMsec() / 1000.0;
            RpcId(1, nameof(SubmitInput), dir, _seq);
            _atkTimer += dt;
            if (_atkTimer >= 0.25 && (self.DistanceTo(_monsterPos) <= AttackRange)) { _atkTimer = 0; RpcId(1, nameof(SubmitAttack)); }
        }
        _pingTimer += dt;
        if (_pingTimer >= 0.5) { _pingTimer = 0; RpcId(1, nameof(Ping), Time.GetTicksMsec() / 1000.0); }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.UnreliableOrdered)]
    void Snapshot(long[] ids, Vector2[] pos, int[] seqs, float hp, int kills)
    {
        _snapshots++;
        double now = Time.GetTicksMsec() / 1000.0;
        if (_lastSnapTime > 0) _maxSnapGap = Math.Max(_maxSnapGap, now - _lastSnapTime);
        _lastSnapTime = now;
        for (int i = 0; i < ids.Length; i++)
        {
            _mirror[ids[i]] = pos[i];
            if (ids[i] == _selfId && _sentAt.TryGetValue(seqs[i], out var t)) { _inputLat.Add((now - t) * 1000); _sentAt.Remove(seqs[i]); }
        }
        _monsterHp = hp; _kills = kills;
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    void Final(int kills, float hp)
    {
        _finalChecked++;
        bool ok = kills == _kills && Math.Abs(hp - _monsterHp) < 0.01f;
        if (!ok) _mismatch++;
        Log($"FINAL host kills={kills} hp={hp} | local kills={_kills} hp={_monsterHp} -> {(ok ? "SYNC_OK" : "MISMATCH")}");
    }

    static string Stats(List<double> v) => v.Count == 0 ? "n=0" :
        $"n={v.Count} avg={v.Average():F1}ms p95={v.OrderBy(x => x).ElementAt((int)(v.Count * 0.95) - (v.Count > 1 ? 1 : 0)):F1}ms max={v.Max():F1}ms";

    bool _done;
    void Finish()
    {
        if (_done) return; _done = true;
        if (!_isHost) Log($"RESULT snapshots={_snapshots} maxSnapGap={_maxSnapGap * 1000:F0}ms inputLatency[{Stats(_inputLat)}] rtt[{Stats(_rtt)}] finalChecked={_finalChecked} mismatch={_mismatch}");
        else Log($"RESULT host players={_players.Count} kills={_kills}");
        GetTree().Quit();
    }
}
