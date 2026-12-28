using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using VLKT.Core;

namespace VLKT.Net;

public sealed class GroundLoot
{
    public string? DungeonInstanceId { get; init; }
    public int DungeonStage { get; init; }
    public bool IsResourceChest { get; init; }
    /// <summary>Điểm thu thập kỹ năng sống: đứng yên mãi, lấy xong không mất.</summary>
    public string? GatherNodeId { get; init; }
    public bool IsGatherNode => GatherNodeId != null;
    /// <summary>Điểm khám phá của nội dung "Mở rộng": mỗi người tự tìm thấy một lần.</summary>
    public DiscoverySpot? Discovery { get; init; }
    public SpiritVein? Vein { get; init; }
    /// <summary>Người đứng chờ nói chuyện của một sự kiện dọc đường; 0 = không phải.</summary>
    public int RoadEventId { get; init; }
    /// <summary>0 = party/world loot; otherwise only this peer may see and pick it.</summary>
    public long OwnerPeerId { get; set; }
    public string LootId { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string ZoneId { get; set; } = "bien_kinh";
    public string ItemId { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public ItemRarity Rarity { get; set; } = ItemRarity.Common;
    public int Quantity { get; set; } = 1;
    public int Silver { get; set; } = 0;
    public double X { get; set; }
    public double Z { get; set; }
    public double DespawnTimer { get; set; } = 90.0;
    /// <summary>Món do người chơi thả xuống, giữ nguyên cường hoá và ngọc; null = đồ rơi thường.</summary>
    public ItemInstance? Thrown { get; init; }
}

public sealed class PlayerSession
{
    internal string? OpeningChest;
    /// <summary>Cấp bang hội đã tính vào chỉ số; -1 khi chưa so lần nào.</summary>
    internal int GuildLevelSeen = -1;
    internal TownScroll? ReturnScroll;
    /// <summary>Chuyến thuyền đang đi.</summary>
    internal FerryRide? Ferry;
    /// <summary>Thử thách chạy của cao nhân đang làm, và lúc được gặp lại từng cao nhân (giờ mô phỏng của host).</summary>
    internal CoopNetworkManager.HermitRun? Run;
    /// <summary>Linh mạch đang tọa thiền, thiên kiếp đang độ, chuyến ngự kiếm đang bay.</summary>
    internal SpiritVein? Meditating;
    internal double MeditateSeconds;
    internal long MeditateGain;
    internal Tribulation? Tribulation;
    internal bool TribulationBulk;
    internal SwordFlight? Flight;
    internal readonly Dictionary<string, double> HermitWaits = new();
    /// <summary>Sự kiện dọc đường: chờ bao lâu nữa mới gặp tiếp, loại vừa gặp, hướng đang đi.</summary>
    internal double RoadEventWait = RoadEventRules.FirstWait, RoadHeadX, RoadHeadZ, LastRoadX, LastRoadZ;
    internal RoadEventKind? LastRoadEvent;
    internal double ReturnSeconds;
    /// <summary>Đích chạy tiếp sau khi xuống xe (nút đi nhanh của Sư Môn).</summary>
    internal (double X, double Z)? ReturnRunTo;
    /// <summary>Trường ngoại hình của snapshot, tính lại khi hết hạn (Time.GetTicksMsec).</summary>
    internal (string Player, string Pet)? LookTokens;
    internal ulong LookExpiresAt;
    /// <summary>Cổng Biện Kinh (1..4) / Phượng Tường (1..3) nơi lên xe Xa Phu gần nhất — JASS b9/bw.</summary>
    internal int XaPhuBienKinhGate, XaPhuPhuongTuongGate;
    internal double ChestSeconds;
    /// <summary>Tổng thời gian và nhãn thanh tiến độ của việc đang làm (<see cref="OpeningChest"/>).</summary>
    internal double ChestTotal;
    internal string ChestLabel = "";
    internal readonly HeroRecovery Recovery = new();
    /// <summary>Lệnh đi tới trong lúc còn chờ hồi tìm đường (giữ chuột phải): áp khi hết RepathCooldown, chỉ giữ lệnh mới nhất.</summary>
    internal (double x, double z)? PendingMove;
    public long PeerId { get; set; }
    public string PlayerId { get; set; } = "";
    public Guid CharacterId { get; init; } = Guid.NewGuid();
    internal string DungeonOwnerKey => $"{CharacterId:N}/{PlayerId}/{IsDebugTestMode}";
    public string ZoneId { get; set; } = "bien_kinh";
    private CombatEntity _entity = new();
    private Inventory _inventory = new();
    public CombatEntity Entity { get => _entity; set { _entity = value; _entity.Inventory = _inventory; _entity.CoMau = _progression.CoMau; _entity.LinhDieu = _progression.LinhDieu; } }
    public Inventory Inventory { get => _inventory; set { _inventory = value; _entity.Inventory = value; } }
    private ProgressionState _progression = new();
    public ProgressionState Progression { get => _progression; set { _progression = value; _entity.CoMau = value.CoMau; _entity.LinhDieu = value.LinhDieu; } }
    public Vector3 TargetMovePos { get; set; }
    public bool HasMoveOrder { get; set; }
    public Queue<(double x, double z)> MoveWaypoints { get; } = new();
    public double RepathCooldown { get; set; }
    /// <summary>Đồng hồ 1 giây của Cổ Mẫu (rFmo/iIu9).</summary>
    public double CoMauClock { get; set; }
    /// <summary>Đồng hồ 15s tiếp tế ám khí / Cơ Quan của Đường Môn (DuongMonSupply).</summary>
    public double DuongMonClock { get; set; }
    /// <summary>Đồng hồ 1 giây của Linh Điêu (mquh).</summary>
    public double LinhDieuClock { get; set; }
    public Vector2 LastPathGoal { get; set; }
    /// <summary>Thời gian liên tục gần như không tiến được (cọ vào tường); quá ngưỡng thì tìm đường lại / dừng.</summary>
    public double StuckTimer { get; set; }
    /// <summary>Đường đi A* của đồng hành tới chỗ đứng cạnh chủ.</summary>
    public FollowMover CompanionFollow { get; } = new();
    public string AutoAttackTargetMobId { get; set; } = "";
    /// <summary>Quái vừa bị ra chiêu gần nhất, để người theo sau biết đang đánh con nào.</summary>
    internal (string MobId, double At) LastCast = ("", double.NegativeInfinity);
    /// <summary>Mã nhân vật đang được Auto của người này theo sau; rỗng = không theo ai.</summary>
    internal string FollowingId = "";
    /// <summary>Đích của lệnh tấn công-di chuyển (A-click đất), null = không có lệnh. Xem CoopAttackMove.</summary>
    public (double x, double z)? AttackMoveDest { get; set; }
    /// <summary>Kỹ năng đang bật tự động dùng khi đánh thường ("" = đánh thường trơn), xem HeroBasicAttackRules.</summary>
    public string AutoCastSkillId { get; set; } = "";
    /// <summary>Cấu hình chế độ Auto riêng của nhân vật.</summary>
    public Core.AutoPlay.AutoPlayConfig AutoPlay { get; set; } = new();
    /// <summary>Chu kỳ vung đòn đánh thường (damage point/backswing gốc).</summary>
    public BasicAttackSwing AttackSwing { get; } = new();
    public CombatEntity? Companion { get; set; }
    public bool IsDebugTestMode { get; set; }
    /// <summary>Trạng thái trọng thương (xem CoopDeathRespawn.cs).</summary>
    public DeathState Death { get; } = new();
}

/// <summary>
/// Host-Authoritative Co-op Networking & Simulation (max 4 players, Radmin VPN ready).
/// Handles: movement, WC3 auto-attack, skills, mob AI + respawn, ground loot drops,
/// NPC shop/quest/progression actions, 15-dungeon runner, companion AI, and host saves.
/// </summary>
public partial class CoopNetworkManager : Node
{
    public const string GameVersion = "0.3.1-vlkt";
    /// <summary>Host và client phải dùng cùng bố cục map, nếu không vị trí hai bên lệch nhau.</summary>
    private static string HandshakeVersion => $"{GameVersion}/p{NetProtocol.Version}" + (WorldLayout.Active is { } l ? $"/{l.Id}" : "");
    public const int DefaultPort = 7777;
    public const int MaxPlayers = 4;

    [Export] public string SaveRootDir { get; set; } = Path.Combine(ProjectPaths.SaveRootDir, "_personal");
    [Export] public string RawDataDir { get; set; } = ProjectPaths.RawDataDir;
    [Export] public float SnapshotRateHz { get; set; } = 20f;
    [Export] public float AutoSaveIntervalSeconds { get; set; } = 2f;
    [Export] public double SnapshotRadiusMeters { get; set; } = 135.0;
    [Export] public double AiActiveRadiusMeters { get; set; } = 45.0;

    public Vector2 ViewFocusPos { get; set; } = new(-316f, 328f);
    public ContentDatabase Content { get; set; } = new();
    public PathingMap? Pathing { get; private set; }
    public CombatWorld? Combat { get; private set; }
    public Dictionary<string, MobCatalogEntry> MobCatalog { get; private set; } = new();
    public bool IsHost => IsNetworkConnected && Multiplayer.IsServer();
    public bool IsNetworkConnected => Multiplayer.MultiplayerPeer != null &&
                                      Multiplayer.MultiplayerPeer.GetConnectionStatus() == MultiplayerPeer.ConnectionStatus.Connected;

    public Dictionary<long, PlayerSession> Sessions { get; } = new();
    public Dictionary<string, (CombatEntity entity, MobAiController ai, string zoneId, double respawnTimer)> Mobs { get; } = new();
    public Dictionary<string, GroundLoot> GroundLoots { get; } = new();
    public DungeonInstance? ActiveDungeon { get; private set; }
    public string ActiveDungeonZoneId { get; private set; } = "";

    public event Action<string>? OnSystemMessage;
    public event Action<string, string>? OnChatMessage;
    public event Action<string>? OnStateSnapshotReceived;

    /// <summary>Máy khách vừa đoán trước động tác ra chiêu của mình: (trạng thái hoạt ảnh, điểm nhắm x, z).</summary>
    public event Action<string, float, float>? OnLocalCastPredicted;

    /// <summary>Thời điểm mô phỏng của host (giây) ứng với snapshot đang được phát qua <see cref="OnStateSnapshotReceived"/>.</summary>
    public double LastSnapshotHostTime { get; private set; }

    /// <summary>Đồng hồ mô phỏng của host: cộng dồn bước vật lý cố định, nên đều nhau kể cả khi FPS host tụt.</summary>
    private double _hostSimTime;
    public event Action<string, float, float, float, bool>? OnCombatVfxEvent;
    public event Action<string>? OnAudioEvent;
    /// <summary>Sự kiện chiến đấu chi tiết (cast/hit/buff/trap/summon) dạng JSON cho lớp VFX.</summary>
    public event Action<string, string>? OnCombatNetEvent;

    private readonly Random _rng = new();
    private double _snapshotAccum;
    private double _autoSaveAccum;

    public override void _Ready()
    {
        Multiplayer.PeerConnected += OnPeerConnected;
        Multiplayer.PeerDisconnected += OnPeerDisconnected;
        Multiplayer.ConnectedToServer += OnConnectedToServer;
        Multiplayer.ConnectionFailed += OnConnectionFailed;

        VLKT.World.SeamlessWorldSwitch.Apply();
        var (viewX, viewZ) = WorldLayout.Map(ViewFocusPos.X, ViewFocusPos.Y);
        ViewFocusPos = new Vector2((float)viewX, (float)viewZ);
        LoadMapPortals();
        Pathing = PathingMap.LoadFromRaw(RawDataDir);
        if (WorldLayout.Active is { } layout && Pathing is { } map)
            System.Threading.Tasks.Task.Run(() => SeamlessRoads.Prepare(map, layout));
        if (Pathing != null)
        {
            GD.Print($"[VLKT] PathingMap loaded: {Pathing.Width}x{Pathing.Height} ({Pathing.CellMeters:F2}m/cell)");
            Pathing.RegionSize(0); // dựng vùng liên thông ngay lúc nạp, tránh khựng ở lần sinh quái phụ bản đầu tiên
        }
        else
        {
            GD.PushWarning($"[CoopNetworkManager] Failed to load PathingMap from {RawDataDir}");
        }
    }

    private void EnsureCombatWorld()
    {
        if (Combat != null) return;
        Combat = new CombatWorld(Content.Skills, _rng)
        {
            Pathing = Pathing,
            LeapLanding = (e, x, z) => SessionOfEntity(e.Id) is null ? null : Exploration?.Landing(e.X, e.Z, x, z),
            EntitySource = () => Sessions.Values.Select(p => p.Entity).Concat(Mobs.Values.Select(m => m.entity)).Concat(StressEntities())
        };
        Combat.OnCast += r => BroadcastCombatEvent(CombatNetEvents.Cast, CombatNetEvents.Serialize(CombatNetEvents.ToDto(r)));
        Combat.OnBuff += b => BroadcastCombatEvent(CombatNetEvents.Buff, CombatNetEvents.Serialize(CombatNetEvents.ToDto(b)));
        Combat.OnTrap += (t, phase) => BroadcastCombatEvent(CombatNetEvents.Trap, CombatNetEvents.Serialize(CombatNetEvents.ToDto(t, phase)));
        Combat.OnSummon += (t, phase) => BroadcastCombatEvent(CombatNetEvents.Summon, CombatNetEvents.Serialize(CombatNetEvents.ToDto(t, phase)));
        Combat.OnZoneEnd += z => BroadcastCombatEvent(CombatNetEvents.ZoneEnd, CombatNetEvents.Serialize(z));
        Combat.OnProcText += p => BroadcastCombatEvent(CombatNetEvents.ProcText, CombatNetEvents.Serialize(p));
        Combat.OnBuffProc += p =>
        {
            // Chỉ để vẽ: cùng buff trên cùng người tối đa một sự kiện mỗi BuffProcSendGapMs, đỡ lưu lượng khi bị đánh dồn.
            ulong now = Time.GetTicksMsec();
            var key = (p.EntityId, p.BuffId);
            if (_lastBuffProcSent.TryGetValue(key, out ulong last) && now - last < BuffProcSendGapMs && p.Kind != BuffProcKind.ControlNegated) return;
            _lastBuffProcSent[key] = now;
            if (_lastBuffProcSent.Count > 512) _lastBuffProcSent.Clear();
            BroadcastCombatEvent(CombatNetEvents.BuffProc, CombatNetEvents.Serialize(CombatNetEvents.ToDto(p)));
        };
        Combat.OnNotice += (e, msg) => { if (SessionOfEntity(e.Id) is { } ns) SendSystemMsgToPeer(ns.PeerId, msg); };
        Combat.HasBagSpace = _ => true;
        Combat.GrantThiPhu = GrantThiPhu;
        Combat.GiveJassItem = GiveJassItem;
        Combat.OfferRevive = OfferReviveNear;
        Combat.RawUnitIdOf = e => e.UnitTypeId;
        Combat.OnChannel += c => BroadcastCombatEvent(CombatNetEvents.Channel, CombatNetEvents.Serialize(CombatNetEvents.ToDto(c)));
        Combat.OnStopOrder += entity =>
        {
            foreach (var session in Sessions.Values)
            {
                if (!ReferenceEquals(session.Entity, entity)) continue;
                session.HasMoveOrder = false;
                session.MoveWaypoints.Clear();
                session.AutoAttackTargetMobId = "";
                session.AttackMoveDest = null;
                break;
            }
        };
        Combat.OnMissileLaunch += launch =>
            BroadcastCombatEvent(CombatNetEvents.Launch, CombatNetEvents.Serialize(launch));
        Combat.OnGroundWarning += warning =>
            BroadcastCombatEvent(CombatNetEvents.Hit, CombatNetEvents.Serialize(warning));
        Combat.OnStrike += strike =>
        {
            BroadcastCombatEvent(CombatNetEvents.Hit, CombatNetEvents.Serialize(CombatNetEvents.ToDto(strike, Combat.FindEntity)));
            var casterEnt = Combat.FindEntity(strike.CasterId);
            foreach (var hit in strike.Hits)
            {
                var victim = Combat.FindEntity(hit.VictimId);
                if (victim == null) continue;
                EmitCombatVfx(strike.SkillId, (float)victim.X, (float)victim.Z, (float)hit.Damage, hit.IsCrit);
                if (hit.Damage > 0) ApplyBossDamageReflectIfActive(casterEnt, victim, hit.Damage);
            }
        };
        // Mọi nguồn sát thương (đòn trễ, DoT, bẫy, thú triệu hồi) đều qua Sink nên tính kill và thưởng ở một chỗ.
        AttachPlaytest(Combat);
        Combat.Sink.OnReported += OnDamageReported;
        Combat.Sink.OnReported += NoteOwnerHit;
        Combat.Sink.OnDamaged += (credited, victim, _, _) => { if (!victim.IsPlayer) OnMobDamaged(victim, credited); };
        Combat.Sink.OnKilled += (credited, victim, _) =>
        {
            if (victim.IsPlayer && credited != null) BossRageRules.OnKilledHero(credited);
            if (victim.Team != 1 || victim.DeathCorpseTimer > 0 || credited == null) return;
            var killer = Sessions.Values.FirstOrDefault(p => p.Entity.Id == credited.Id);
            if (killer != null) HandleMobKilled(killer, victim);
        };
    }

    /// <summary>Quái nhận sát thương: đổi mục tiêu sang kẻ đánh gần hơn, và luật boss (Cuồng Bạo, 3% chiêu Điểm nhắm nguồn sát thương).</summary>
    private void OnMobDamaged(CombatEntity mob, CombatEntity? source)
    {
        if (!Mobs.TryGetValue(mob.Id, out var m)) return;
        if (m.ai.OnDamagedBy(mob, source, _rng, (b, skill, t) => Combat != null && Combat.TryMobCast(b, skill, t)))
            Combat?.NotifyBossRage(mob);
    }

    /// <summary>Gửi sự kiện chiến đấu tới mọi client và phát cục bộ cho host.</summary>
    private const ulong BuffProcSendGapMs = 300;
    private readonly Dictionary<(string, string), ulong> _lastBuffProcSent = new();

    private void BroadcastCombatEvent(string kind, string json)
    {
        OnCombatNetEvent?.Invoke(kind, json);
        if (Multiplayer.MultiplayerPeer != null && Multiplayer.GetPeers().Length > 0)
            Rpc(MethodName.RpcCombatEvent, kind, json);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RpcCombatEvent(string kind, string json)
    {
        if (kind == CombatNetEvents.Channel && _mirrorSession is { } session &&
            CombatNetEvents.Deserialize<ChannelEventDto>(json) is { Phase: "start" } channel &&
            channel.CasterId == session.Entity.Id)
            LocalMove.Cancel();
        if (kind == CombatNetEvents.Summon) MirrorWallPiece(CombatNetEvents.Deserialize<SummonEventDto>(json));
        OnCombatNetEvent?.Invoke(kind, json);
    }

    private void AssignMovePath(PlayerSession s, double goalX, double goalZ, bool forceRecompute)
    {
        s.TargetMovePos = new Vector3((float)goalX, 0, (float)goalZ);
        s.HasMoveOrder = true;

        if (Pathing == null)
        {
            s.MoveWaypoints.Clear();
            s.MoveWaypoints.Enqueue((goalX, goalZ));
            return;
        }

        var newGoal = new Vector2((float)goalX, (float)goalZ);
        if (s.LastPathGoal.DistanceSquaredTo(newGoal) > 1.0f) s.StuckTimer = 0.0; // lệnh mới, bỏ đếm kẹt cũ
        if (!forceRecompute) _portalPendingGoal.Remove(s.PeerId); // lệnh mới (đuổi quái...) bỏ đích chờ qua cổng
        if (!forceRecompute && s.RepathCooldown > 0 && s.MoveWaypoints.Count > 0 && s.LastPathGoal.DistanceSquaredTo(newGoal) < 1.0f)
            return;

        s.MoveWaypoints.Clear();
        var path = SeamlessRoads.FindPath(Pathing, WorldLayout.Active, s.Entity.X, s.Entity.Z, goalX, goalZ);
        if (path.Count > 0)
        {
            foreach (var pt in path) s.MoveWaypoints.Enqueue(pt);
        }
        else
        {
            s.HasMoveOrder = false;
        }
        s.RepathCooldown = 0.12;
        s.LastPathGoal = newGoal;
    }

    /// <summary>Biến môi trường VLKT_PORT cho phép chạy kiểm thử song song với bản game đang mở (cổng mặc định đã bị chiếm).</summary>
    private static int PortOverride(int port) => port == DefaultPort && int.TryParse(OS.GetEnvironment("VLKT_PORT"), out var p) ? p : port;

    private readonly RoomDiscovery _rooms = new(false, msg => GD.Print(msg));
    private double _nextBeacon;
    public bool AdvertiseRoom { get; set; }
    public int RoomPort { get; private set; }

    /// <summary>Chế độ chơi của phòng này; đặt trước <see cref="HostRoom"/>. Chỉ máy chủ phòng dùng, vì mọi sát thương tính ở đó.</summary>
    public GameDifficulty Difficulty { get; set; } = GameDifficulty.HiepKhach;

    private void ApplyDifficulty()
    {
        if (Combat != null) Combat.Sink.Difficulty = Difficulty;
        GD.Print($"[Room] difficulty={Difficulty.Id}");
    }

    public Error HostRoom(int port = DefaultPort, bool solo = false, bool dedicated = false)
    {
        if (solo)
        {
            Multiplayer.MultiplayerPeer = new OfflineMultiplayerPeer();
            EnsureCombatWorld();
            ApplyDifficulty();
            SpawnInitialMobs();
            return Error.Ok;
        }
        port = PortOverride(port);
        var peer = new ENetMultiplayerPeer();
        Error err = Error.Failed;
        int usedPort = port;
        for (int p = port; p < port + 5; p++)
        {
            _snapEncoders.Clear();
            err = peer.CreateServer(p, dedicated ? MaxPlayers : MaxPlayers - 1);
            if (err == Error.Ok) { usedPort = p; break; }
        }
        if (err != Error.Ok)
        {
            OnSystemMessage?.Invoke($"Không thể tạo phòng (port {port}): {err}");
            return err;
        }
        Multiplayer.MultiplayerPeer = peer;
        RoomPort = usedPort;
        AdvertiseRoom = dedicated;
        GD.Print($"[Room] UDP {usedPort} dedicated={dedicated}");
        EnsureCombatWorld();
        ApplyDifficulty();
        SpawnInitialMobs();
        OnSystemMessage?.Invoke($"Đã tạo phòng co-op trên cổng {usedPort} (tối đa {MaxPlayers} người).");
        return Error.Ok;
    }

    public Error JoinRoom(string ipAddress, int port = DefaultPort)
    {
        port = PortOverride(port);
        var peer = new ENetMultiplayerPeer();
        _frames = new SnapshotFrames();
        _snapDecoder = new SnapshotDelta.Decoder();
        _snapEncoders.Clear();
        var err = peer.CreateClient(ipAddress, port);
        if (err != Error.Ok)
        {
            OnSystemMessage?.Invoke($"Không thể kết nối tới {ipAddress}:{port}: {err}");
            return err;
        }
        Multiplayer.MultiplayerPeer = peer;
        OnSystemMessage?.Invoke($"Đang kết nối tới {ipAddress}:{port}...");
        return Error.Ok;
    }

    private Guid _activityMatchId = Guid.NewGuid();

    public void Disconnect()
    {
        if (IsHost) SaveAllPlayers();
        FlushSaves();
        _slot = null;
        _checkpoints.Clear();
        _lastPushedSignature.Clear();
        _lastLiveSelf = null;
        Multiplayer.MultiplayerPeer?.Close();
        Multiplayer.MultiplayerPeer = null;
        RoomPort = 0;
        _rooms.Dispose();
        Sessions.Clear();
        _dungeonInvite = null;
        ActiveDungeon = null;
        ActiveDungeonZoneId = "";
        _dungeonMembers.Clear();
        _disconnectedMembers.Clear();
        _stageMessenger = null;
        _stageVote = null;
        GroundLoots.Clear();
        _nextChests = ResourceChests.Period;
        _activityMatchId = Guid.NewGuid();
        _mirrorSession = null;
        StopClientChase();
        Pathing?.ClearBlockers();
        _mirrorDungeon = null;
    }

    public PlayerSession CreateOrLoadLocalHostPlayer(string playerId, string charName, string sectId, string branch, bool testMaxLevel = true)
        => RegisterPlayerInternal(1, playerId, charName, sectId, branch, testMaxLevel);

    private void SpawnInitialMobs()
    {
        Mobs.Clear();
        _wbMobs.Clear();
        _wbSlotMob.Clear();
        _wbMobSlot.Clear();
        _wbSched = new WorldBossScheduler(Content.WorldBosses, _rng);
        _tombBoss = null;
        _tombSchedule = new();
        _itemSummons.Clear();
        _itemSummonCounts.Clear();
        _summonedWorldBosses.Clear();
        var opts = new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        // 1. Load exact original map mob/boss stat catalog (z85 + zLS formulas)
        string catPath = Path.Combine(RawDataDir, "mob-catalog.json");
        if (Content.Sandbox is { } sandbox) MobCatalog = sandbox.Units;
        else if (File.Exists(catPath))
        {
            try
            {
                MobCatalog = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, MobCatalogEntry>>(
                    File.ReadAllText(catPath), opts) ?? new();
            }
            catch (Exception ex)
            {
                GD.PushWarning($"[CoopNetworkManager] Failed to load mob-catalog.json: {ex.Message}");
            }
        }

        // 2. Load ALL 1,138 open-world creeps (dfvn/zqo) + 54 pre-placed bosses (iroz) from world-spawns.json
        string wsPath = Path.Combine(RawDataDir, "world-spawns.json");
        if (File.Exists(wsPath))
        {
            try
            {
                var ws = System.Text.Json.JsonSerializer.Deserialize<VLKT.World.WorldSpawnsFile>(
                    File.ReadAllText(wsPath), opts);
                if (ws != null)
                {
                    IndexSuMonMasters(ws.Npcs);
                    int creepIdx = 0;
                    foreach (var sp in ws.WorldCreeps)
                    {
                        var ent = BuildMobEntity($"creep_{sp.UnitId}_{creepIdx++}", sp, isPreplacedBoss: false);
                        var ai = BuildMobAi(sp.UnitId);
                        Mobs[ent.Id] = (ent, ai, "world", 0.0);
                    }

                    int bossIdx = 0;
                    foreach (var sp in ws.WorldBosses)
                    {
                        // Boss theo lịch do host tạo (CoopWorldBosses), không đặt sẵn.
                        if (Content.WorldBosses.IsScheduled(sp.UnitId)) continue;
                        // Boss cốt truyện chỉ hiện khi nói chuyện đúng bước nhiệm vụ (CoopStoryQuests.SpawnStoryBoss).
                        if (Content.Story?.IsQuestSummoned(sp.UnitId) == true) continue;
                        // NPC trung lập hiện theo giờ (CoopTimedNpcs), không phải quái.
                        if (TimedEventNpcs.IsTimedNpc(sp.UnitId)) continue;
                        var ent = BuildMobEntity($"boss_{sp.UnitId}_{bossIdx++}", sp, isPreplacedBoss: true);
                        var ai = BuildMobAi(sp.UnitId);
                        Mobs[ent.Id] = (ent, ai, "world", 0.0);
                    }

                    ApplyWorldBossEvents(_wbSched.Advance(0), opening: true);
                    GD.Print($"[VLKT] Spawned map-accurate world mobs: {creepIdx} creeps (dfvn/zqo) + {bossIdx} bosses (iroz) + {_wbMobs.Count} scheduled bosses = {Mobs.Count} total (catalog={MobCatalog.Count})");
                    return;
                }
            }
            catch (Exception ex)
            {
                GD.PushWarning($"[CoopNetworkManager] Failed to load world-spawns.json: {ex.Message}");
            }
        }

        GD.PushError("[CoopNetworkManager] world-spawns.json not found: the world has no mobs.");
    }

    private CombatEntity BuildMobEntity(string id, VLKT.World.SpawnEntry sp, bool isPreplacedBoss)
    {
        MobCatalog.TryGetValue(sp.UnitId, out var cat);
        // Vị trí đặt quái lấy từ map gốc có thể nằm sát/đè khối chặn đường: đẩy ra ô đi được gần nhất.
        var (gx, gz) = ResolveWalkablePos(sp.X / 64.0, -sp.Y / 64.0);
        double maxHp = cat?.MaxHp ?? Math.Max(300.0, sp.Hp);
        double atk = cat?.Attack ?? Math.Max(20.0, sp.Level * 6.0);
        double defPhy = cat?.NgoaiPhong ?? Math.Max(5.0, sp.Level * 1.5);
        double defInt = cat?.NoiPhong ?? defPhy;
        bool isInternal = cat?.IsInternalAttack ?? false;
        bool isDummy = cat?.IsStaticDummy ?? false;
        bool isBoss = cat?.IsBoss ?? (isPreplacedBoss && !isDummy);

        return new CombatEntity
        {
            Id = id,
            Name = !string.IsNullOrWhiteSpace(cat?.Name) ? cat.Name : sp.Name,
            UnitTypeId = sp.UnitId,
            IsBoss = isBoss,
            IsStaticDummy = isDummy,
            IsInternalAttack = isInternal,
            Team = 1,
            Level = cat?.Level ?? Math.Max(1, sp.Level),
            ChuyenSinh = cat?.ChuyenSinh ?? 0,
            X = gx,
            Z = gz,
            HomeX = gx,
            HomeZ = gz,
            FacingDeg = sp.FacingDeg,
            CollisionRadius = cat?.CollisionRadius ?? 0.5,
            RespawnSeconds = MobRespawnRules.Seconds(sp.UnitId, isBoss, MobRespawnRules.MatThatSuMon.Contains(sp.UnitId)),
            DropTableId = isDummy ? "" : (cat?.DropTableId ?? ""),
            BaseStats = new CombatStats
            {
                MaxHp = maxHp,
                NgoaiCong = isInternal ? 10 : atk,
                NoiKich = isInternal ? atk : 0,
                NgoaiPhong = defPhy,
                NoiPhong = defInt,
                Element = cat?.RollElement(_rng) ?? ElementType.VoHe,
                BaseAttackCooldown = cat?.AttackCooldown > 0 ? cat.AttackCooldown : 1.35,
                TocChay = cat?.MoveSpeed ?? (isDummy ? 0 : 240)
            }.WithJassMobStats(cat?.RawLevel ?? Math.Max(1, sp.Level), cat?.ChuyenSinh ?? 0, isBoss, scaled: false, bossBase: cat?.JassCombatStats),
            CurrentHp = maxHp
        };
    }

    private MobAiController BuildMobAi(string unitId)
    {
        if (MobCatalog.TryGetValue(unitId, out var cat))
        {
            var ai = new MobAiController
            {
                AggroRange = cat.AcquireRange,
                LeashRange = MobAiController.LeashFor(cat.AcquireRange),
                // Tầm vũ khí gốc (rangeN1/64); AI cộng bán kính va chạm hai bên như WC3 đo mép-tới-mép.
                AttackRange = cat.AttackRange,
                Skills = MobSkillCatalog.For(unitId) is { } kit ? new MobSkillBrain(kit) : null
            };
            ai.Swing.DamagePoint = cat.DamagePoint;
            ai.Swing.Backswing = cat.Backswing;
            ai.Swing.RangeBuffer = cat.RangeBuffer;
            ai.BasicAttack = MobAttackCatalog.For(unitId);
            return ai;
        }
        return new MobAiController();
    }

    /// <summary>Quái đang hoạt động trong tick hiện tại (trong tầm AI của người chơi), dùng cho tách va chạm.</summary>
    private readonly List<CombatEntity> _activeMobs = new();

    public override void _PhysicsProcess(double delta)
    {
        if (!IsHost) return;
        PlaytestTickBegin();
        _hostSimTime += delta;
        if (AdvertiseRoom && RoomPort != 0 && _hostSimTime >= _nextBeacon)
        {
            _nextBeacon = _hostSimTime + 1;
            _rooms.Tick(_hostSimTime, RoomPort, Sessions.Count, Sessions.GetValueOrDefault(1)?.Entity.Name ?? "Phòng độc lập");
        }
        EnsureCombatWorld();
        Combat?.Tick(delta);
        TickChestWave(delta);
        EnsureGatherNodes();
        TickWorldClock(delta);
        TickExploration(delta);
        TickCultivation(delta);
        TickRoadEvents(delta);
        TickCastAll(delta);
        TickStress(delta);

        // 1. Players: movement, auto-attack, companion, regen, death respawn
        foreach (var s in Sessions.Values)
        {
            s.Entity.Tick(delta);
            TickCoMau(s, delta);
            { double c = s.DuongMonClock; DuongMonSupply.Tick(s.Entity, ref c, delta); s.DuongMonClock = c; }
            TickLinhDieu(s, delta);
            TrackGuildLevel(s);
            if (s.RepathCooldown > 0) s.RepathCooldown = Math.Max(0, s.RepathCooldown - delta);
            if (s.PendingMove is { } pm && s.RepathCooldown <= 0)
            {
                s.PendingMove = null;
                if (!s.Death.IsDead && s.OpeningChest == null && s.Ferry == null && s.Flight == null && !s.Entity.IsDancing && string.IsNullOrEmpty(s.AutoAttackTargetMobId))
                    IssueMoveOrder(s, pm.x, pm.z, forceRecompute: false);
            }
            if (TickPlayerDeath(s, delta))
            {
                s.OpeningChest = null;
                s.ReturnScroll = null;
                s.Ferry = null;
                EndFlight(s);
                s.Recovery.Advance(delta); // Keep the clock running but discard ticks while dead.
                continue;
            }

            // Passive HP/MP regen
            var curStats = s.Entity.GetEffectiveStats();
            if (Content.Sandbox is { } sandbox)
                s.Recovery.Tick(s.Entity, curStats, sandbox, delta);
            else
            {
                // Legacy content packs do not contain branch recovery tables.
                s.Entity.CurrentHp = Math.Min(curStats.MaxHp, s.Entity.CurrentHp + curStats.MaxHp * 0.015 * delta);
                s.Entity.CurrentMp = Math.Min(curStats.MaxMp, s.Entity.CurrentMp + curStats.MaxMp * 0.03 * (1.0 + curStats.MpRegenPct) * delta);
            }

            // Đang gồng: đứng yên, không đánh thường, không đi (mọi lệnh mới đã huỷ gồng ở Handle*).
            bool aboard = TickFerry(s, delta) || TickFlight(s, delta);
            bool ordersPaused = aboard || TickReturnScroll(s, delta) || TickChest(s,delta) || s.Entity.IsSteering || s.Entity.IsDisplaced || Combat?.IsChanneling(s.Entity) == true || s.Entity.IsDancing;
            TickPlayerConfuse(s, delta);
            if (!ordersPaused) TickAttackMove(s);

            // Đánh thường kiểu WC3: đuổi tới tầm vũ khí gốc của nhánh, vung đòn, trúng ở damage point.
            if (!ordersPaused && !string.IsNullOrEmpty(s.AutoAttackTargetMobId))
            {
                if (Mobs.TryGetValue(s.AutoAttackTargetMobId, out var mt) && mt.entity.IsAlive && (mt.zoneId == "world" || ZoneSpace.Same(mt.zoneId, s.ZoneId)))
                    TickHeroBasicAttack(s, mt.entity, mt.ai, curStats, delta);
                else
                {
                    s.AutoAttackTargetMobId = "";
                    s.AttackSwing.Cancel();
                }
            }
            else if (s.AttackSwing.IsBusy)
            {
                s.AttackSwing.Cancel();
            }

            // Movement along A* waypoints with wall-sliding collision
            bool playerMoved = false;
            if (!ordersPaused && s.HasMoveOrder && s.Entity.Buffs.CanMove)
            {
                while (s.MoveWaypoints.Count > 0)
                {
                    var wp = s.MoveWaypoints.Peek();
                    if (double.Hypot(wp.x - s.Entity.X, wp.z - s.Entity.Z) < LocalMovePredictor.WaypointReach)
                        s.MoveWaypoints.Dequeue();
                    else
                        break;
                }

                if (s.MoveWaypoints.Count == 0)
                {
                    s.HasMoveOrder = false;
                }
                else
                {
                    var (tx, tz) = s.MoveWaypoints.Peek();
                    double dx = tx - s.Entity.X;
                    double dz = tz - s.Entity.Z;
                    double dist = double.Hypot(dx, dz);
                    if (dist >= 0.02)
                    {
                        double speedMeters = curStats.EffectiveMoveSpeed / 64.0;
                        double step = Math.Min(dist, speedMeters * delta);
                        double nx = s.Entity.X + (dx / dist) * step;
                        double nz = s.Entity.Z + (dz / dist) * step;

                        if (Pathing != null)
                        {
                            bool resolved = Pathing.TryResolveStep(s.Entity.X, s.Entity.Z, nx, nz, PathingMap.DefaultActorRadius, out double rx, out double rz);
                            double movedDist = resolved ? double.Hypot(rx - s.Entity.X, rz - s.Entity.Z) : 0.0;
                            if (movedDist > 1e-4)
                            {
                                // Quay mặt theo hướng đi tới waypoint, không theo hướng trượt tường (tránh giật mặt khi cọ tường).
                                s.Entity.FaceTowards(tx, tz);
                                s.Entity.X = rx;
                                s.Entity.Z = rz;
                                playerMoved = true;
                            }
                            // Tiến < 30% bước dự kiến = đang cọ tường/góc: sau 0.35s tìm đường lại, lần 2 vẫn kẹt thì dừng hẳn
                            // thay vì đứng "đi bộ tại chỗ" vào tường.
                            s.StuckTimer = movedDist < step * 0.3 ? s.StuckTimer + delta : 0.0;
                            if (s.StuckTimer > 0.7)
                            {
                                s.MoveWaypoints.Clear();
                                s.HasMoveOrder = false;
                                s.StuckTimer = 0.0;
                                playerMoved = false;
                            }
                            else if (s.StuckTimer > 0.35 && s.RepathCooldown <= 0)
                            {
                                IssueMoveOrder(s, s.TargetMovePos.X, s.TargetMovePos.Z, forceRecompute: true);
                                s.RepathCooldown = 0.5;
                            }
                        }
                        else
                        {
                            s.Entity.FaceTowards(nx, nz);
                            s.Entity.X = nx;
                            s.Entity.Z = nz;
                            playerMoved = true;
                        }
                    }
                }
            }

            if (s.Entity.ActionLockTimer <= 0)
            {
                s.Entity.AnimState = s.Ferry != null ? FerryRide.AnimState : s.Flight != null ? SwordFlight.AnimState : playerMoved ? "Walk" : "Stand";
            }
            if (playerMoved) TickMapPortals(s);

            if (!aboard) TickCompanion(s, delta);
        }

        TickPets(delta);
        TickSuMonElites(delta);
        TickWorldBosses(delta);

        // 2. Mobs AI & Respawn (spatially culled for 60 FPS with 1,192+ world mobs)
        var allPlayers = Sessions.Values.Where(p => p.Flight == null).Select(p => p.Entity).ToList();
        allPlayers.AddRange(PlayerMinions().Where(p => !p.Invulnerable));
        double aiRadiusSq = AiActiveRadiusMeters * AiActiveRadiusMeters;
        _activeMobs.Clear();
        _mobIds.Clear();
        _mobIds.AddRange(Mobs.Keys);
        foreach (var mobId in _mobIds)
        {
            var (mob, ai, zId, respawnTimer) = Mobs[mobId];
            if (!mob.IsAlive)
            {
                mob.Tick(delta); // ticks DeathCorpseTimer so Death anim plays before despawn
                if (!mobId.StartsWith("dg_")) // normal world mobs & world bosses respawn at home
                {
                    respawnTimer += delta;
                    if (respawnTimer >= mob.RespawnSeconds)
                    {
                        mob.CurrentHp = mob.GetEffectiveStats().MaxHp;
                        mob.X = mob.HomeX;
                        mob.Z = mob.HomeZ;
                        mob.AnimState = "Stand";
                        mob.DeathCorpseTimer = 0;
                        mob.CorpseSealed = false;
                        ai.Missiles.Clear();
                        respawnTimer = 0.0;
                        OnWorldMobRespawned(mobId, mob);
                    }
                    Mobs[mobId] = (mob, ai, zId, respawnTimer);
                }
                continue;
            }

            if (allPlayers.Count == 0) continue;

            // Spatial check: only tick buffs/AI for mobs within AiActiveRadiusMeters of any player
            bool nearAnyPlayer = false;
            for (int i = 0; i < allPlayers.Count; i++)
            {
                var pe = allPlayers[i];
                double dx = pe.X - mob.X;
                double dz = pe.Z - mob.Z;
                if (dx * dx + dz * dz <= aiRadiusSq)
                {
                    nearAnyPlayer = true;
                    break;
                }
            }
            if (!nearAnyPlayer && zId == ActiveDungeonZoneId && _dgEscortEntity != null && _dgEscortEntity.IsAlive)
            {
                double edx = _dgEscortEntity.X - mob.X;
                double edz = _dgEscortEntity.Z - mob.Z;
                if (edx * edx + edz * edz <= aiRadiusSq) nearAnyPlayer = true;
            }
            // Quái đang đuổi / về nhà vẫn chạy AI khi người chơi đã đi xa, để nó về tới chỗ đứng
            // thay vì bị bỏ lại giữa đường, đứng im mà vẫn phát hoạt ảnh đi.
            if (!nearAnyPlayer && !ai.NeedsTickWithoutPlayers) continue;

            mob.Tick(delta);
            UpdatePartyScaling(mob);
            _activeMobs.Add(mob);
            if (!mob.IsStaticDummy) TickMobAi(mob, ai, zId, allPlayers, delta);
        }

        // 2b. Va chạm unit: quái không đứng chồng lên nhau hay lên anh hùng (WC3 collision).
        if (_activeMobs.Count > 1 || (_activeMobs.Count > 0 && allPlayers.Count > 0))
        {
            var blockers = new List<CombatEntity>(allPlayers);
            if (_dgEscortEntity != null && _dgEscortEntity.IsAlive) blockers.Add(_dgEscortEntity);
            UnitSeparation.Resolve(_activeMobs, blockers, Pathing);
        }

        // 3. Đồ Dã Tẩu / bình máu / mana tự vào túi; rồi đếm ngược biến mất
        TickAutoPickup();
        if (GroundLoots.Count > 0) foreach (var lid in GroundLoots.Keys.ToList())
        {
            GroundLoots[lid].DespawnTimer -= delta;
            if (GroundLoots[lid].DespawnTimer <= 0) GroundLoots.Remove(lid);
        }

        TickDungeonInvite(delta);

        // 4. Active Dungeon Timer & Stage Mechanics
        if (ActiveDungeon != null && !ActiveDungeon.IsCompleted && !ActiveDungeon.IsFailed)
        {
            ActiveDungeon.Tick(delta);
            if (ActiveDungeon.IsFailed)
            {
                FailDungeon("Đã hết thời gian");
            }
            else if (ActiveDungeon.TimedOut)
            {
                if (Sessions.Values.FirstOrDefault(p => p.ZoneId == ActiveDungeonZoneId) is { } someone) AdvanceOrCompleteDungeonStage(someone, "");
            }
            else
            {
                TickDungeonMechanics(delta);
                TickStageVote(delta);
                if (ActiveDungeon is { ReadyForNextStage: true }) PerformAdvanceToNextDungeonStage();
            }
        }

        TickDungeonChests(delta);
        TickStageGather(delta);
        TickQuyMon(delta);

        TickClientSync(delta);

        // 5. Broadcast 20 Hz snapshots
        _snapshotAccum += delta;
        if (_snapshotAccum >= 1.0 / SnapshotRateHz)
        {
            _snapshotAccum = 0;
            BroadcastSnapshots();
        }

        // 6. Auto-save
        TickTuLuyen(delta);
        _autoSaveAccum += delta;
        if (_autoSaveAccum >= AutoSaveIntervalSeconds)
        {
            _autoSaveAccum = 0;
            foreach (var player in Sessions.Values) Checkpoint(player);
        }
        PlaytestTickEnd(delta);
    }

    private readonly List<string> _mobIds = new();

    /// <summary>
    /// AI của một quái đang hoạt động. Để riêng khỏi vòng lặp của _PhysicsProcess: các lambda ở đây giữ biến mob/ai,
    /// nằm trong vòng lặp thì mỗi nhịp phải cấp phát cho cả hơn 1.200 quái trên bản đồ, kể cả con đứng ngoài tầm.
    /// </summary>
    private void TickMobAi(CombatEntity mob, MobAiController ai, string zId, List<CombatEntity> allPlayers, double delta)
    {
        var zonePlayers = zId == "world"
            ? allPlayers
            : Sessions.Values.Where(p => ZoneSpace.Same(p.ZoneId, zId)).Select(p => p.Entity).Concat(MinionsInZone(zId)).ToList();
        if (zId == ActiveDungeonZoneId && _dgEscortEntity != null && _dgEscortEntity.IsAlive)
            zonePlayers.Add(_dgEscortEntity);
        if (mob.Id.StartsWith(RoadEventPrefix) && _roadEvents.FirstOrDefault(e => mob.Id.StartsWith(e.Tag)) is { Done: false } ev)
            zonePlayers = zonePlayers.Concat(ev.Friends).ToList();
        if (zonePlayers.Count > 0 || ai.NeedsTickWithoutPlayers)
        {
            ai.Update(
                mob,
                zonePlayers,
                delta,
                _rng,
                onHit: (victim, dmgRes) =>
                {
                    EmitCombatVfx("mob_attack", (float)victim.X, (float)victim.Z, (float)dmgRes.FinalDamage, dmgRes.IsCrit);
                    if (!dmgRes.IsDodged)
                        BroadcastCombatEvent(CombatNetEvents.MobHit, CombatNetEvents.Serialize(
                            MobHitDto.From(mob, victim, dmgRes.IsCrit)));
                },
                pathing: Pathing,
                onAttacked: (attacker, victim) => Combat?.ReactToBasicAttack(attacker, victim),
                tryCast: (m, skill, t) => Combat != null && Combat.TryMobCast(m, skill, t),
                attackProc: (m, skill, t) => Combat != null && Combat.TryMobAttackProc(m, skill, t),
                onMissile: victim => BroadcastCombatEvent(CombatNetEvents.MobShot, CombatNetEvents.Serialize(
                    new MobShotDto(mob.Id, mob.UnitTypeId, victim.Id))),
                onEffects: (victim, def) => Combat?.ApplyMobAttackEffects(mob, victim, def));
        }
    }

    // Chuỗi snapshot của từng thực thể dựng một lần mỗi lượt gửi rồi dùng chung cho mọi người chơi
    // (trước đây mỗi người chơi lại tính GetEffectiveStats của từng quái, tốn CPU host theo số người).
    private readonly Dictionary<CombatEntity, string> _snapTokenCache = new(ReferenceEqualityComparer.Instance);

    private void BroadcastSnapshots()
    {
        _snapTokenCache.Clear();
        foreach (var (peerId, session) in Sessions)
        {
            var parts = new List<string>();
            foreach (var p in Sessions.Values.Where(p => ZoneSpace.Same(p.ZoneId, session.ZoneId)))
            {
                if (_snapTokenCache.TryGetValue(p.Entity, out var ptok)) parts.Add(ptok);
                else parts.Add(_snapTokenCache[p.Entity] = FormattableString.Invariant($"P|{p.PeerId}|{p.Entity.Name}|{p.Entity.SectId}|{p.Entity.Level}|{p.Entity.X:F2}|{p.Entity.Z:F2}|{p.Entity.CurrentHp:F0}|{p.Entity.GetEffectiveStats().MaxHp:F0}|{p.Entity.CurrentMp:F0}|{p.Entity.FacingDeg:F0}|{p.Entity.AnimState}|{p.Entity.ActionSeq}|{p.Entity.Branch}|{(Combat?.StaminaProgressOf(p.Entity) ?? CombatEntity.StaminaMax):F2}|{(p.Entity.Buffs.IsStealthed ? 1 : 0)}|{LookTokens(p).Player}"));
                if (p.Companion != null)
                {
                    parts.Add(FormattableString.Invariant($"C|{p.Companion.Id}|{p.Companion.Name}|{p.Entity.Level}|{p.Companion.X:F2}|{p.Companion.Z:F2}|1|0|{p.Companion.FacingDeg:F0}|{p.Companion.AnimState}|{p.Companion.ActionSeq}|{LookTokens(p).Pet}"));
                }
            }
            AppendPetSnapshot(parts, session.ZoneId);
            AppendLinhDieuSnapshot(parts, session.ZoneId);
            if (session.ZoneId != ActiveDungeonZoneId) AppendRoadEventSnapshot(parts, session);
            if (session.ZoneId == ActiveDungeonZoneId && _dgEscortEntity != null && _dgEscortEntity.IsAlive)
            {
                parts.Add(FormattableString.Invariant($"C|{_dgEscortEntity.Id}|{_dgEscortEntity.Name}|{_dgEscortEntity.Level}|{_dgEscortEntity.X:F2}|{_dgEscortEntity.Z:F2}|{_dgEscortEntity.CurrentHp:F0}|{_dgEscortEntity.GetEffectiveStats().MaxHp:F0}|{_dgEscortEntity.FacingDeg:F0}|{_dgEscortEntity.AnimState}|{_dgEscortEntity.ActionSeq}|{_dgEscortEntity.UnitTypeId}"));
            }
            double snapRadiusSq = SnapshotRadiusMeters * SnapshotRadiusMeters;
            double bossSnapRadiusSq = (SnapshotRadiusMeters * 1.8) * (SnapshotRadiusMeters * 1.8);
            bool useViewFocus = peerId == 1;
            foreach (var m in Mobs.Values)
            {
                if (!m.entity.IsAlive && m.entity.DeathCorpseTimer <= 0) continue;
                if (m.zoneId != "world" && !ZoneSpace.Same(m.zoneId, session.ZoneId)) continue;
                double limitSq = m.entity.IsBoss ? bossSnapRadiusSq : snapRadiusSq;
                double dx = m.entity.X - session.Entity.X;
                double dz = m.entity.Z - session.Entity.Z;
                // Boss thế giới luôn được gửi cho người chơi cùng map để minimap có thể đánh dấu vị trí.
                bool inHeroRange = (m.entity.IsBoss && ZoneSpace.Same(m.zoneId, session.ZoneId))
                    || dx * dx + dz * dz <= limitSq;
                bool inCamRange = false;
                if (!inHeroRange && useViewFocus)
                {
                    double cdx = m.entity.X - ViewFocusPos.X;
                    double cdz = m.entity.Z - ViewFocusPos.Y;
                    inCamRange = cdx * cdx + cdz * cdz <= limitSq;
                }
                if (!inHeroRange && !inCamRange) continue;
                if (!_snapTokenCache.TryGetValue(m.entity, out var tok))
                {
                    var stats = m.entity.GetEffectiveStats();
                    tok = FormattableString.Invariant(
                        $"M|{m.entity.Id}|{m.entity.Name}|{m.entity.Level}|{m.entity.X:F2}|{m.entity.Z:F2}|{m.entity.CurrentHp:F0}|{stats.MaxHp:F0}|{(m.entity.IsBoss ? 1 : 0)}|{m.entity.LookModel ?? m.entity.UnitTypeId}|{m.entity.FacingDeg:F0}|{m.entity.ChuyenSinh}|{m.entity.AnimState}|{m.entity.ActionSeq}|{(int)stats.Element}");
                    _snapTokenCache[m.entity] = tok;
                }
                parts.Add(tok);
            }
            foreach (var l in GroundLoots.Values.Where(l => CanSeeLoot(session,l)))
            {
                if (l.IsGatherNode)
                {
                    double gdx = l.X - session.Entity.X, gdz = l.Z - session.Entity.Z;
                    bool near = gdx * gdx + gdz * gdz <= snapRadiusSq;
                    if (!near && useViewFocus)
                    {
                        double cdx = l.X - ViewFocusPos.X, cdz = l.Z - ViewFocusPos.Y;
                        near = cdx * cdx + cdz * cdz <= snapRadiusSq;
                    }
                    if (!near) continue;
                }
                string lootItemKey = l.IsResourceChest ? "I06W" : !string.IsNullOrEmpty(l.ItemId) ? l.ItemId : "silver";
                parts.Add(FormattableString.Invariant($"L|{l.LootId}|{l.DisplayName}|{(int)l.Rarity}|{l.X:F2}|{l.Z:F2}|0|0|{lootItemKey}"));
            }

            string payload = string.Join(";", parts);
            if (peerId == 1)
            {
                LastSnapshotHostTime = _hostSimTime;
                OnStateSnapshotReceived?.Invoke(payload);
            }
            else
            {
                long sequence = ++_frameSequence;
                if (!_snapEncoders.TryGetValue(peerId, out var encoder))
                    _snapEncoders[peerId] = encoder = new SnapshotDelta.Encoder();
                byte[] bytes = NetCodec.Pack(encoder.Encode(sequence, payload));
                if (bytes.Length > SnapshotFrames.MaxBytes)
                {
                    GD.PushError($"[Snapshot] Oversized frame ({bytes.Length} bytes) for peer {peerId}");
                    continue;
                }
                PlaytestRecorder.Active?.SnapshotSent(bytes.Length);
                int index = 0;
                foreach (byte[] part in SnapshotFrames.Split(bytes))
                    RpcId(peerId, MethodName.RpcReceiveSnapshot, sequence, _hostSimTime, bytes.Length, index++, part);
            }
        }
    }

    // ---- Handshake & Registration ----

    private void OnPeerConnected(long id)
    {
        if (IsHost) OnSystemMessage?.Invoke($"Người chơi #{id} đã kết nối (chờ xác thực phiên bản...).");
    }

    private void OnPeerDisconnected(long id)
    {
        if (IsHost && Sessions.TryGetValue(id, out var s))
        {
            RememberDungeonMember(s);
            _checkpoints.Remove(id);
            Sessions.Remove(id);
            _lastPushedSignature.Remove(id);
            _snapEncoders.Remove(id);
            HandlePeerDisconnectDuringStageVote(id);
            HandlePeerDisconnectDuringDungeonInvite(id);
            OnSystemMessage?.Invoke($"{s.Entity.Name} đã thoát.");
        }
    }

    private void OnConnectedToServer() { OnSystemMessage?.Invoke("Đã kết nối máy chủ! Đang xác thực..."); OnJoinConnected?.Invoke(); }
    private void OnConnectionFailed() { OnSystemMessage?.Invoke("Kết nối thất bại. Kiểm tra IP Radmin và cổng 7777."); OnJoinFailed?.Invoke("connection"); }

    public void SendJoinHandshake(string playerId, string charName, string sectId, string branch, bool testMaxLevel = true, string? versionOverride = null)
    {
        byte[] packet = Array.Empty<byte>();
        _slot = null;
        if (!testMaxLevel)
        {
            try
            {
                var data = ReadLocal(playerId);
                if (data != null) packet = NetCodec.Pack(PersonalSave.Snapshot(data));
                _slot = playerId;
            }
            catch (Exception ex)
            {
                GD.PushWarning($"[Save] Join: {ex.GetType().Name}");
                OnHandshakeResult?.Invoke(false, "Không đọc được bản lưu cá nhân. Hãy kiểm tra file lưu.");
                return;
            }
        }
        RpcId(1, MethodName.RpcHandshake, versionOverride ?? HandshakeVersion, Content.ContentHash, playerId, charName, sectId, branch, testMaxLevel, packet, ClientSessionId);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RpcHandshake(string clientVersion, string clientHash, string playerId, string charName, string sectId, string branch, bool testMaxLevel, byte[] packet, string clientSessionId)
    {
        if (!IsHost) return;
        long sender = Multiplayer.GetRemoteSenderId();
        if (clientVersion != HandshakeVersion || (!string.IsNullOrEmpty(Content.ContentHash) && clientHash != Content.ContentHash))
        {
            RpcId(sender, MethodName.RpcHandshakeResult, false, $"Sai phiên bản/giao thức/dữ liệu! Host={HandshakeVersion}/{Content.ContentHash}, bạn={clientVersion}/{clientHash}");
            return;
        }
        if (Sessions.ContainsKey(sender)) return;
        PlayerSession s;
        try
        {
            var data = packet.Length == 0 ? null : PersonalSave.Read(packet, playerId);
            if (!CharacterNameValidator.AvailableForJoin(playerId, Array.Empty<string>()) ||
                CharacterNameValidator.Validate(charName) != null ||
                !Content.Sects.TryGetValue(sectId, out var sect) || !sect.Branches.Any(b => b.Id == branch) ||
                data != null && (testMaxLevel || data.SectId != sectId || data.Branch != branch || data.CharacterName != charName))
                throw new InvalidDataException();
            if (!Guid.TryParseExact(clientSessionId, "N", out var key) || key == Guid.Empty) throw new InvalidDataException();
            if (data != null && data.CharacterId != Guid.Empty) key = data.CharacterId;
            if (Sessions.Values.Any(p => p.CharacterId == key && p.PlayerId == playerId && p.IsDebugTestMode == testMaxLevel))
                throw new InvalidDataException();
            s = RegisterPlayerInternal(sender, playerId, charName, sectId, branch, testMaxLevel, data, key);
        }
        catch (Exception ex)
        {
            GD.PushWarning($"[Save] Rejected peer {sender}: {ex.GetType().Name}");
            RpcId(sender, MethodName.RpcHandshakeResult, false, "Không thể nạp nhân vật này vào phòng.");
            return;
        }
        RpcId(sender, MethodName.RpcHandshakeResult, true, $"Chào mừng {s.Entity.Name} gia nhập giang hồ! Chế độ {Difficulty.Name}: {Difficulty.Summary}");
        PushPlayerState(sender);
        SendEventNpcsTo(sender);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RpcHandshakeResult(bool ok, string msg) { OnSystemMessage?.Invoke(msg); OnHandshakeResult?.Invoke(ok, msg); }

    private PlayerSession RegisterPlayerInternal(long peerId, string playerId, string charName, string sectId, string branch,
        bool testMaxLevel = true, CharacterSaveData? loaded = null, Guid characterId = default)
    {
        if (peerId == 1 && !testMaxLevel) loaded = ReadLocal(playerId);
        var session = new PlayerSession
        {
            PeerId = peerId,
            PlayerId = playerId,
            CharacterId = loaded != null && loaded.CharacterId != Guid.Empty ? loaded.CharacterId
                : characterId != Guid.Empty ? characterId : Guid.NewGuid(),
            ZoneId = loaded?.ZoneId ?? "bien_kinh",
            Inventory = loaded?.Inventory ?? new Inventory(),
            Progression = loaded?.Progression ?? new ProgressionState(),
            IsDebugTestMode = testMaxLevel,
            AutoCastSkillId = loaded?.AutoCastSkillId ?? "",
            AutoPlay = loaded?.AutoPlay ?? new Core.AutoPlay.AutoPlayConfig()
        };

        session.Inventory.AddSilver(0); // file lưu cũ có thể còn dồn bạc chưa đổi sang vàng

        if (loaded != null && Content.Sandbox is { } saveCatalog)
        {
            saveCatalog.RestoreShopThiPhu(session.Inventory);
            // Đá cũ phải về đúng hai lỗ trước, nếu không trang bị cũ nhiều lỗ sẽ không đổi được mã.
            GemRules.RestoreLegacy(session.Inventory, session.Progression, Content);
            var restored = saveCatalog.RestoreLegacyGear(session.Inventory);
            if (restored.Converted + restored.Unresolved > 0)
                GD.Print($"[VLKT] Legacy gear: converted={restored.Converted}, preserved={restored.Unresolved}");
        }
        session.Progression.EnterActivityMatch(_activityMatchId);
        var sect = Content.Sects.GetValueOrDefault(loaded?.SectId ?? sectId);
        var resolvedBranchDef = sect?.Branches.FirstOrDefault(b => b.Id == (loaded?.Branch ?? branch)) ?? sect?.Branches.FirstOrDefault();
        if (loaded != null) SkillIdMigration.MigrateForBranch(loaded.SkillLevels, resolvedBranchDef, Content.Skills);

        session.Entity = new CombatEntity
        {
            Id = $"player_{peerId}",
            Name = loaded?.CharacterName ?? charName,
            SectId = loaded?.SectId ?? sectId,
            Branch = loaded?.Branch ?? branch,
            IsPlayer = true,
            Team = 0,
            Level = loaded?.Level ?? 1,
            Exp = loaded?.Exp ?? 0,
            ChuyenSinh = session.Progression.ChuyenSinh,
            SkillPoints = loaded?.SkillPoints ?? SkillPointRules.StartingPoints,
            X = (loaded != null && (Math.Abs(loaded.PosX) > 0.1 || Math.Abs(loaded.PosZ) > 0.1)) ? loaded.PosX : -316.0,
            Z = (loaded != null && (Math.Abs(loaded.PosX) > 0.1 || Math.Abs(loaded.PosZ) > 0.1)) ? loaded.PosZ : 328.0,
            Potentials = loaded?.Potentials ?? new PotentialStats { UnspentPoints = 4 } /* map gốc: cấp 1 có 4 điểm (qJ), trần 2 (qt) */,
            SkillLevels = loaded?.SkillLevels ?? new Dictionary<string, int>(),
            BaseStats = new CombatStats
            {
                // Khởi tạo anh hùng như map gốc (dòng ~84365): EL 100, E6 100, E7 1,5; unit anh hùng 0 mana, 0 công gốc.
                // 10 điểm sẵn mỗi tiềm năng cộng ở CombatEntity (JassCombatCurves.StartingPotential).
                MaxHp = 100,
                MaxMp = 0,
                NgoaiCong = 0,
                NoiKich = 0,
                NgoaiPhong = 0,
                NoiPhong = 0,
                ChinhXac = 100,
                StBaoKichPct = 1.5,
                Element = sect?.Element ?? ElementType.Kim,
                // Tốc chạy gốc anh hùng: unit H000..H00I umvs 280, JASS SaveReal(oh, $118); trần đi bộ 522 ($20A, z8K).
                TocChay = JassCombatCurves.HeroBaseMoveSpeed
            }
        };

        if (testMaxLevel)
        {
            DebugLoadout.ApplyDebugLevel100(session.Entity, session.Inventory, session.Progression, Content, sectId, branch, out string summary);
            SendSystemMsgToPeer(peerId, summary);
        }
        else
        {
            var branchDef = sect?.Branches.FirstOrDefault(b => b.Id == session.Entity.Branch) ?? sect?.Branches.FirstOrDefault();
            if (branchDef != null && branchDef.SkillIds.Count > 0 && !session.Entity.SkillLevels.ContainsKey(branchDef.SkillIds[0]))
            {
                session.Entity.SkillLevels[branchDef.SkillIds[0]] = 1;
            }
            if (loaded != null && SkillPointRules.RestoreMissing(session.Entity, Content.Skills, StartingSkillId(session.Entity)) is > 0 and var restored)
                SendSystemMsgToPeer(peerId, $"Đã bù {restored} điểm kỹ năng bị thiếu từ những lần tẩy điểm trước.");
            SyncCompanion(session);
            RefreshEntityModifiers(session);
            session.Entity.CurrentHp = loaded?.CurrentHp > 0 ? loaded.CurrentHp : session.Entity.GetEffectiveStats().MaxHp;
            session.Entity.CurrentMp = loaded?.CurrentMp > 0 ? loaded.CurrentMp : session.Entity.GetEffectiveStats().MaxMp;
        }

        // Bản lưu cũ có thể đứng trong tường mới (khối chặn đường của map): đẩy ra ô đi được gần nhất.
        (session.Entity.X, session.Entity.Z) = ResolveWalkablePos(session.Entity.X, session.Entity.Z);
        RestoreDungeonPosition(session);
        Sessions[peerId] = session;
        // Trước Checkpoint, nếu không bản lưu đầu phiên sẽ ghi đè mất bậc Cương Thi.
        EnsureCombatWorld();
        Combat!.RestoreCuongThi(session.Entity, loaded?.CuongThiTier ?? 0);
        Checkpoint(session);
        return session;
    }

    public void SendSwitchSectDebug(string sectId, string branchId)
    {
        if (IsHost)
        {
            string msg = ActionSwitchSectDebug(1, sectId, branchId);
            SendSystemMsgToPeer(1, msg);
        }
        else
        {
            RpcId(1, MethodName.RpcRequestSwitchSectDebug, sectId, branchId);
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RpcRequestSwitchSectDebug(string sectId, string branchId)
    {
        if (!IsHost) return;
        long sender = Multiplayer.GetRemoteSenderId();
        string msg = ActionSwitchSectDebug(sender, sectId, branchId);
        SendSystemMsgToPeer(sender, msg);
    }

    public string ActionSwitchSectDebug(long peerId, string sectId, string branchId)
    {
        if (!Sessions.TryGetValue(peerId, out var s)) return "Không có phiên.";
        if (!s.IsDebugTestMode) return "Chỉ hỗ trợ đổi môn phái nhanh trong bản Debug Test Level 100.";
        if (!DebugLoadout.ApplyDebugLevel100(s.Entity, s.Inventory, s.Progression, Content, sectId, branchId, out string summary))
            return summary;
        s.AutoAttackTargetMobId = "";
        OnAudioEvent?.Invoke("levelup");
        return summary;
    }

    public void RefreshEntityModifiers(PlayerSession s)
    {
        s.Entity.ExternalModifiers.Clear();
        s.Entity.ExternalModifiers.AddRange(s.Inventory.CollectEquipmentModifiers(Content.Items, Content.Sets, s.Entity));
        s.Entity.BaseStats.IsDuongMonMountedWithoutKyThuat = s.Entity.SectId == "duong_gia";
        s.Entity.ExternalModifiers.AddRange(s.Progression.GetProgressionModifiers(s.Entity.SectId, s.Entity.Branch));
        s.Entity.BaseStats.IsMounted = s.Inventory.Equipped.ContainsKey(EquipSlot.Mount);
        ApplyStableMount(s);
        s.Entity.BaseStats.KyThuat = s.Progression.KyThuat;
        if (s.Entity.BaseStats.IsMounted && s.Progression.KyThuat > 0)
            s.Entity.ExternalModifiers.Add(new StatModifier("ky_thuat", StatKey.TocChay,
                NpcServiceExchange.KyThuatSpeed(s.Progression, s.Entity.SectId == "duong_gia")));
        SyncMatTichSkill(s);
    }

    /// <summary>Đồng bộ cấp kỹ năng ô 14 (DMp) và tầng Mật Tịch Cao Cấp (rl) theo JASS oJ0mi.</summary>
    private void SyncMatTichSkill(PlayerSession s)
    {
        SyncYeuQuyet(s);
        s.Entity.MatTichTier = s.Progression.MatTichTier;
        s.Entity.MatTichCaoCapLevel = s.Progression.MatTichCaoCapLevel;
        if (!Content.Sects.TryGetValue(s.Entity.SectId, out var sect)) return;
        var branch = sect.Branches.FirstOrDefault(b => b.Id == s.Entity.Branch) ?? sect.Branches.FirstOrDefault();
        if (branch == null) return;
        string? mtSkillId = branch.SkillIds.FirstOrDefault(id => Content.Skills.TryGetValue(id, out var sk) && sk.IsMatTich);
        if (mtSkillId == null) return;
        int mtLv = s.Progression.MatTichSkillLevel;
        if (s.Inventory.Equipped.TryGetValue(EquipSlot.Book, out var book))
            mtLv = Math.Max(mtLv, Math.Clamp(1 + book.EnhanceLevel, 1, 10));
        if (mtLv > 0)
            s.Entity.SkillLevels[mtSkillId] = mtLv;
        else if (!s.Entity.FreeCasting)
            s.Entity.SkillLevels.Remove(mtSkillId);
    }

    // ---- Player Movement, Attack, Skills, Loot ----

    /// <summary>Dự đoán di chuyển của nhân vật mình trên máy khách (host không cần: đã đọc thẳng vị trí gốc).</summary>
    public LocalMovePredictor LocalMove { get; } = new();

    public bool SteeringActive => IsHost ? Sessions.TryGetValue(1, out var self) && self.Entity.IsSteering
        : _lastLiveSelf?.IsSteering == true;

    public void SendSteeringAim(float x, float z)
    {
        if (IsHost) ApplySteeringAim(1, x, z);
        else RpcId(1, MethodName.RpcSteeringAim, x, z);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.UnreliableOrdered)]
    private void RpcSteeringAim(float x, float z)
    {
        if (IsHost) ApplySteeringAim(Multiplayer.GetRemoteSenderId(), x, z);
    }

    private void ApplySteeringAim(long peer, float x, float z)
    {
        if (Sessions.TryGetValue(peer, out var s) && s.Entity.IsSteering)
            Combat?.SetSteeringAim(s.Entity, x, z);
    }

    public void SendMoveOrder(float x, float z)
    {
        StopClientChase();
        if (IsHost) HandleMoveOrder(1, x, z);
        else
        {
            RpcId(1, MethodName.RpcRequestMove, x, z);
            if (_mirrorSession is { } ms && !ms.Entity.IsDancing && (_lastLiveSelf?.CanMove ?? true)) LocalMove.Order(Pathing, x, z);
        }
    }

    // Lệnh đi phải tới host: gửi tin cậy trên kênh riêng để mất gói không làm nhân vật bị kéo lùi,
    // và không phải chờ sau các gói tin cậy khác (sự kiện combat, giao diện) trên kênh mặc định.
    public const int MoveOrderChannel = 2;

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable, TransferChannel = MoveOrderChannel)]
    private void RpcRequestMove(float x, float z) { if (IsHost) HandleMoveOrder(Multiplayer.GetRemoteSenderId(), x, z); }

    private void HandleMoveOrder(long peerId, float x, float z)
    {
        if (!Sessions.TryGetValue(peerId, out var s)) return;
        if (s.Flight is { } flight) { SteerFlight(s, flight, x, z); return; }
        if (s.Death.IsDead || BusyWithWork(s) || s.ReturnScroll != null) return;
        // Đang múa (YeC2): map gốc zww/Vjf huỷ mọi lệnh đi/đánh.
        if (s.Entity.IsDancing || s.Entity.IsSteering) return;
        Combat?.InterruptChannel(s.Entity);
        s.AutoAttackTargetMobId = "";
        s.AttackMoveDest = null;
        // Giữ chuột phải gửi lệnh liên tục: mỗi lệnh là một lần A* (cộng dò cổng dịch chuyển nếu không tới được).
        // Trong lúc chờ hồi tìm đường chỉ ghi nhận đích mới nhất, khung vật lý sẽ áp khi hết hồi.
        if (s.RepathCooldown > 0 && s.HasMoveOrder)
        {
            s.PendingMove = (x, z);
            return;
        }
        s.PendingMove = null;
        IssueMoveOrder(s, x, z, forceRecompute: false);
    }

    public void SendAttackMob(string mobId)
    {
        LocalMove.Cancel();
        if (IsHost) HandleAttackMob(1, mobId);
        else
        {
            RpcId(1, MethodName.RpcRequestAttackMob, mobId);
            StartClientChase(mobId);
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RpcRequestAttackMob(string mobId) { if (IsHost) HandleAttackMob(Multiplayer.GetRemoteSenderId(), mobId); }

    private void HandleAttackMob(long peerId, string mobId)
    {
        if (!Sessions.TryGetValue(peerId, out var s)) return;
        if (s.Death.IsDead || BusyWithWork(s) || s.ReturnScroll != null) return;
        // Đang múa (YeC2): map gốc zww/Vjf huỷ mọi lệnh đi/đánh.
        if (s.Entity.IsDancing || s.Entity.IsSteering) return;
        Combat?.InterruptChannel(s.Entity);
        s.AutoAttackTargetMobId = mobId;
        s.AttackMoveDest = null;
        s.PendingMove = null;
    }

    public void SendPickupLoot(string lootId)
    {
        StopClientChase();
        LocalMove.Cancel();
        if (IsHost) HandlePickupLoot(1, lootId);
        else RpcId(1, MethodName.RpcRequestPickupLoot, lootId);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RpcRequestPickupLoot(string lootId) { if (IsHost) HandlePickupLoot(Multiplayer.GetRemoteSenderId(), lootId); }

    private void HandlePickupLoot(long peerId, string lootId)
    {
        if (!Sessions.TryGetValue(peerId, out var s)) return;
        if (s.Death.IsDead || BusyWithWork(s) || s.ReturnScroll != null) return;
        if (string.IsNullOrEmpty(lootId) || !GroundLoots.TryGetValue(lootId, out var loot) || !CanSeeLoot(s,loot)) return;
        Combat?.InterruptChannel(s.Entity);
        s.PendingMove = null;
        if (!(double.Hypot(loot.X - s.Entity.X, loot.Z - s.Entity.Z) <= 6.0))
        {
            AssignMovePath(s, loot.X, loot.Z, forceRecompute: true);
            return;
        }
        if (loot.IsResourceChest) { BeginChest(s,loot); return; }
        if (loot.Discovery is { } spot) { BeginDiscovery(s, spot); return; }
        if (loot.Vein is { } vein) { BeginMeditation(s, vein); return; }
        if (loot.RoadEventId > 0) { TalkOnRoad(s, loot); return; }
        if (loot.IsGatherNode) { BeginGather(s,loot); return; }
        if (!string.IsNullOrEmpty(loot.ItemId))
        {
            var itemDef = Content.Items.GetValueOrDefault(loot.ItemId);
            bool stackable = itemDef == null || itemDef.Slot == EquipSlot.None;
            if (!(loot.Thrown is { } thrown ? ThrownItems.PutInBag(s.Inventory, thrown, stackable) : s.Inventory.AddItem(loot.ItemId, loot.Quantity, stackable)))
            {
                OnAudioEvent?.Invoke("error");
                SendSystemMsgToPeer(peerId, $"Không thể gộp thêm {loot.DisplayName}.");
                return;
            }
        }
        if (loot.Silver > 0) s.Inventory.AddSilver(loot.Silver);
        GroundLoots.Remove(lootId);
        OnAudioEvent?.Invoke(loot.Silver > 0 && string.IsNullOrEmpty(loot.ItemId) ? "gold" : "loot");
        SendRewardToPeer(peerId, loot.Quantity > 1 ? $"Đã nhặt: {loot.DisplayName} ×{loot.Quantity}" : $"Đã nhặt: {loot.DisplayName}");
        PushAllPlayerStates();
        OnPlayerStateChanged?.Invoke();
    }

    public void SendCastSkill(string skillId, string targetId, float tx, float tz)
    {
        StopClientChase();
        // Chiêu gồng / vũ đạo: nhân vật đứng tại chỗ ngay, không chờ host báo CanMove=false.
        if (Content.Skills.TryGetValue(skillId, out var castSk) && (castSk.Cast is { ChannelSeconds: > 0 } || castSk.Dance != null))
            LocalMove.Cancel();
        if (IsHost) HandleCastSkill(1, skillId, targetId, tx, tz);
        else
        {
            if (Content.Skills.GetValueOrDefault(skillId)?.Cast is { HoldSeconds: > 0 } or { SteerSeconds: > 0 })
                LocalMove.Cancel();
            RpcId(1, MethodName.RpcRequestCastSkill, skillId, targetId, tx, tz);
            // Diễn động tác ngay trên máy mình (host vẫn quyết định; sai thì MainController huỷ khi hết hạn chờ).
            if (_mirrorSession is { } ms && Content.Skills.TryGetValue(skillId, out var predicted)
                && CastAnimationPrediction.PredictAnimState(predicted, ms.Entity, !string.IsNullOrEmpty(targetId)) is { } anim)
            {
                // Bắn ra sau lưng mà không có mục tiêu: người quay ngược với điểm ngắm.
                var (fx, fz) = RearShotRules.IsRearShot(predicted) && string.IsNullOrEmpty(targetId)
                    ? RearShotRules.Opposite(ms.Entity.X, ms.Entity.Z, tx, tz) : (tx, tz);
                OnLocalCastPredicted?.Invoke(anim, (float)fx, (float)fz);
            }
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RpcRequestCastSkill(string skillId, string targetId, float tx, float tz)
    {
        if (IsHost) HandleCastSkill(Multiplayer.GetRemoteSenderId(), skillId, targetId, tx, tz);
    }

    private void HandleCastSkill(long peerId, string skillId, string targetId, float tx, float tz)
    {
        if (!Sessions.TryGetValue(peerId, out var s)) return;
        if (s.Death.IsDead || BusyWithWork(s) || s.ReturnScroll != null) return;
        if (!Content.Skills.TryGetValue(skillId, out var skill)) return;
        EnsureCombatWorld();

        CombatEntity? target = null;
        if (!string.IsNullOrEmpty(targetId) && Mobs.TryGetValue(targetId, out var mt)) target = mt.entity;
        else if (targetId?.StartsWith("player_") == true) target = Sessions.Values.FirstOrDefault(o => o.Entity.Id == targetId)?.Entity;
        else if (!string.IsNullOrEmpty(targetId)) target = Combat?.Summons.FirstOrDefault(p => p.Id == targetId && p.IsAlive);

        string err = "";
        if (Combat != null && Combat.TryCast(s.Entity, skill, target, tx, tz, out var castRes, out err) && castRes != null)
        {
            if (target != null && targetId!.StartsWith("player_") == false) s.LastCast = (target.Id, Combat.Time);
            s.AttackSwing.Cancel(); // lệnh ra chiêu cắt đòn đánh thường đang vung, như WC3
            // Client: gửi snapshot ngay khung sau để động tác ra chiêu hiện sớm (thay vì chờ tới 50ms của chu kỳ 20 Hz).
            if (peerId != 1) _snapshotAccum = 1.0 / SnapshotRateHz;
            if (skill.CommandsPet.Length > 0) CommandPet(s, skill.CommandsPet, target, tx, tz);

            if (Combat.IsChanneling(s.Entity) || s.Entity.IsDancing || s.Entity.IsSteering)
            {
                // Lệnh gồng thay mọi lệnh đi/đánh đang có, kể cả lệnh chờ tìm đường và đích qua cổng.
                if (s.IsDebugTestMode && (s.HasMoveOrder || s.PendingMove.HasValue))
                    GD.Print($"[CAST_MOVE_CANCEL] peer={peerId} skill={skillId} pending={s.PendingMove.HasValue}");
                _portalPendingGoal.Remove(peerId);
                s.PendingMove = null;
                s.HasMoveOrder = false;
                s.MoveWaypoints.Clear();
                s.AutoAttackTargetMobId = "";
                s.AttackMoveDest = null;
            }
            OnAudioEvent?.Invoke("skill");
        }
        else if (!string.IsNullOrEmpty(err))
        {
            SendSystemMsgToPeer(peerId, err);
            OnAudioEvent?.Invoke("error");
        }
    }

    private void HandleMobKilled(PlayerSession killer, CombatEntity mob)
    {
        EndBossMeter(mob);
        mob.AnimState = "Death";
        mob.DeathCorpseTimer = CuongThiRules.CorpseSecondsAfterDeath(mob.UnitTypeId);
        using var rewards = IsNotableKill(mob) ? TrackRewards($"Hạ {mob.Name}") : null;
        GrantEliteKillBonus(killer, mob);
        OnWorldMobKilled(killer, mob);
        OnCaoThuKilled(killer, mob);
        HkhOnKill(killer, mob);
        OnKillGainSatLuc(mob);
        GrantKillExperience(killer, mob, Content.Sandbox?.Units.GetValueOrDefault(mob.UnitTypeId));

        // Static dummy (Cọc Gỗ, Cơ Quan Mộc Nhân, Tháp Canh...) không rớt đồ hay tiền.
        bool currencyAwarded = false;
        var recipients = LootRecipients(killer, mob);
        if (!mob.IsStaticDummy)
        {
            string dropId = mob.DropTableId;
            if (!string.IsNullOrEmpty(dropId) && Content.DropTables.TryGetValue(dropId, out var dt))
            {
                bool isDungeonEntity = mob.Id.StartsWith("dg_mob_") || mob.Id.StartsWith("dg_boss_") || mob.Id.StartsWith("dg_add_") || mob.Id.StartsWith("dg_chest_");
                // JASS already scales these rolls by effective rebirths.
                int effectiveCs = isDungeonEntity && ActiveDungeon != null ? ActiveDungeon.EffectiveChuyenSinh : killer.Entity.ChuyenSinh;
                if (isDungeonEntity && ActiveDungeon != null)
                {
                    foreach (var p in recipients)
                    {
                        if (DungeonRewards.Manual(mob.UnitTypeId, p.Entity.ChuyenSinh, effectiveCs) is not int book
                            || ResolveJassItem(book) is not { } id) continue;
                        DungeonRewards.Give(p.Inventory, id);
                        SayReward(p.PeerId, $"Thưởng phụ bản: {Content.Items[id].Name}.");
                        GD.Print($"[DungeonLoot] unit={mob.UnitTypeId} manual={book} peer={p.PeerId}");
                        currencyAwarded = true;
                    }
                    if (ActiveDungeon.Def.Id == "cuu_tang_yeu_thap" && mob.IsBoss && ResolveJassItem(451) is { } notebook)
                        foreach (var p in recipients.Where(_ => _rng.Next(101) <= 15))
                        {
                            DungeonRewards.Give(p.Inventory, notebook);
                            SayReward(p.PeerId, $"Thưởng phụ bản: {Content.Items[notebook].Name}.");
                            currencyAwarded = true;
                        }
                    if (dropId == "drop_npd_chest")
                    {
                        foreach (var p in recipients)
                        {
                            string reward = DungeonRewards.OpenNhatPhamChest(p.Inventory, p.Progression, _rng);
                            SayReward(p.PeerId, $"Bảo Rương Nhất Phẩm Đường: {reward}.");
                            GD.Print($"[DungeonLoot] chest={dropId} peer={p.PeerId} reward={reward}");
                        }
                        currencyAwarded = true;
                    }
                }
                // Mỗi người có bản riêng nên số lượng tính như đi một mình (playerCount = 1).
                // Trong phụ bản và với boss ngoài bản đồ, mỗi người có một lượt tung riêng; quái khác tung một lần cho cả nhóm.
                var rolls = isDungeonEntity && ActiveDungeon is { } run
                    ? recipients.Select(p => (Group: new List<PlayerSession> { p }, Roll: DungeonRewards.RollKill(run, Content.DropTables, dt,
                        mob.Id.StartsWith("dg_boss_"), mob.Id.StartsWith("dg_mob_"), _rng, 1, p.DungeonOwnerKey))).ToList()
                    : mob.IsBoss
                    ? recipients.Select(p => (Group: new List<PlayerSession> { p },
                        Roll: dt.RollDetailed(p.Entity.GetEffectiveStats().MayMan, _rng, effectiveCs: effectiveCs, playerCount: 1))).ToList()
                    : [(recipients, dt.RollDetailed(killer.Entity.GetEffectiveStats().MayMan, _rng, effectiveCs: effectiveCs, playerCount: 1))];

                bool goldSound = false;
                foreach (var (group, roll) in rolls)
                {
                    if (roll.Silver > 0 || roll.Gold > 0)
                    {
                        // Quái đã mạnh lên theo số người thì ai cũng nhận đủ; quái thường ngoài bản đồ chia đều cho người còn sống.
                        bool fullShare = isDungeonEntity || ScalesWithParty(mob);
                        var paid = fullShare ? group : group.Where(p => p.PeerId == killer.PeerId || !p.Death.IsDead).ToList();
                        int partyCount = fullShare ? 1 : Math.Max(1, paid.Count);
                        int silverEach = roll.Silver > 0 ? Math.Max(1, roll.Silver / partyCount) : 0;
                        int goldEach = roll.Gold > 0 ? Math.Max(1, roll.Gold / partyCount) : 0;

                        foreach (var p in paid)
                        {
                            if (silverEach > 0) p.Inventory.AddSilver(silverEach);
                            if (goldEach > 0) p.Inventory.Gold += goldEach;
                            if (goldEach > 0 || mob.IsBoss)
                            {
                                string rewardText = (silverEach > 0 && goldEach > 0)
                                    ? $"+{silverEach:N0} Bạc, +{goldEach:N0} Vàng"
                                    : goldEach > 0 ? $"+{goldEach:N0} Vàng" : $"+{silverEach:N0} Bạc";
                                SayReward(p.PeerId, $"Chiến lợi phẩm từ {mob.Name}: {rewardText}.");
                            }
                        }
                        goldSound |= goldEach > 0 || mob.IsBoss;
                        currencyAwarded = true;
                    }

                    int k = 0;
                    foreach (var (itemId, qty) in roll.Items)
                    {
                        double angle = isDungeonEntity ? k * Math.Tau / roll.Items.Count : k * 1.5;
                        double radius = isDungeonEntity ? Math.Clamp(roll.Items.Count * 0.45, 1.1, 4) : 1.1;
                        var (x, z) = ResolveWalkablePos(mob.X + Math.Cos(angle) * radius, mob.Z + Math.Sin(angle) * radius);
                        DropForEach(group, killer, mob, itemId, qty, x, z, isDungeonEntity ? ActiveDungeon : null);
                        k++;
                    }
                    if (isDungeonEntity && mob.IsBoss)
                        GD.Print($"[DungeonLoot] boss={mob.UnitTypeId} table={dropId} cs={effectiveCs} peer={group[0].PeerId} pos={mob.X:F1},{mob.Z:F1} drops={string.Join(", ", roll.Items)}");
                }
                if (goldSound) OnAudioEvent?.Invoke("gold");
            }
        }
        if (!mob.IsStaticDummy) DropCreepKillItems(killer, recipients, mob, mob.UnitTypeId);
        if (currencyAwarded || IsRoomWideBoss(mob)) // đồ vào thẳng túi người ở xa cũng phải gửi về máy họ
        {
            PushAllPlayerStates();
            OnPlayerStateChanged?.Invoke();
        }

        using (TrackRewards("Nhiệm vụ", killer)) RecordRepeatableKill(killer, mob);

        // Check active dungeon wave & boss progression
        if (ActiveDungeon != null && !ActiveDungeon.IsCompleted && !ActiveDungeon.IsFailed && ActiveDungeon.CurrentStage != null)
        {
            var curStg = ActiveDungeon.CurrentStage;

            if (mob.Id.StartsWith("dg_mob_") || mob.Id.StartsWith("dg_add_"))
            {
                if (HandleDungeonMobDeathMechanic(mob, killer, curStg))
                {
                    PushAllPlayerStates();
                    OnPlayerStateChanged?.Invoke();
                }
                else if (mob.Id.StartsWith("dg_mob_"))
                {
                    // Hồi sinh quái nếu ải cần nhiều lượt giết hơn số lượng sống đồng thời (vd Tàng Kiếm ải 1: 15/20, Nhất Phẩm Đường: 16/30)
                    if (curStg.MobRespawnSeconds > 0 && (curStg.MobRespawnUntilBossDead || ActiveDungeon.RemainingWaveMobs > 1))
                    {
                        _dgPendingRespawns.Add((_dgStageElapsed + curStg.MobRespawnSeconds, mob.UnitTypeId,
                            curStg.MobCenterX ?? mob.HomeX, curStg.MobCenterZ ?? mob.HomeZ,
                            curStg.MobSpreadRadius, curStg.MobDropTableId));
                    }

                    bool waveDone = ActiveDungeon.RecordWaveMobKilled();
                    if (waveDone)
                    {
                        EndBossMeter(curStg);
                        if (!curStg.HasAnyBoss)
                        {
                            using var stageRewards = TrackRewards($"Vượt {curStg.Name}");
                            // Ải thuần quái (Thái Hư, Sát Thủ Đường 1-5/7-11/13-17, Yến Tiệc Long Môn 1-6, LSB Cọp Rừng...)
                            if (!string.IsNullOrWhiteSpace(curStg.DropTableId) && Content.DropTables.TryGetValue(curStg.DropTableId, out var stgDt))
                            {
                                void GrantStageTable(DropTable table)
                                {
                                    foreach (var p in recipients)
                                    {
                                        var roll = table.RollDetailed(p.Entity.GetEffectiveStats().MayMan, _rng,
                                            effectiveCs: ActiveDungeon.EffectiveChuyenSinh, playerCount: 1, dungeon: ActiveDungeon, owner: p.DungeonOwnerKey);
                                        foreach (var (itemId, qty) in roll.Items) DungeonRewards.Give(p.Inventory, itemId, qty);
                                    }
                                }
                                // zKA rolls the normal stage first, including on the final wave.
                                if (ActiveDungeon.Def.Id == "thai_hu")
                                {
                                    GrantStageTable(Content.DropTables["drop_thai_hu_stage"]);
                                    if (!ActiveDungeon.HasNextStage) GrantStageTable(Content.DropTables["drop_thai_hu_final"]);
                                }
                                else GrantStageTable(stgDt);
                            }
                            AdvanceOrCompleteDungeonStage(killer, mob.UnitTypeId);
                        }
                        else if (!curStg.BossSpawnsWithWave)
                        {
                            // Đã diệt đủ quái -> triệu hồi Boss (cùng quân mai phục nếu có cơ chế JASS)
                            if (curStg.MechanicType == "tmt_ai1_tu_mon")
                            {
                                for (int k = 0; k < 16; k++)
                                    SpawnSingleDungeonMob(ActiveDungeonZoneId, curStg, "n076", curStg.MobCenterX ?? mob.X, curStg.MobCenterZ ?? mob.Z, 12.0, "drop_tmt_mob", "dg_add_");
                            }
                            else if (curStg.MechanicType == "tmt_ai3_te_dan")
                            {
                                for (int k = 0; k < 20; k++)
                                    SpawnSingleDungeonMob(ActiveDungeonZoneId, curStg, "n078", curStg.MobCenterX ?? mob.X, curStg.MobCenterZ ?? mob.Z, 12.0, "drop_tmt_mob", "dg_add_");
                            }
                            else if (curStg.MechanicType == "tvtc_ai3_bao_ruong")
                            {
                                for (int k = 0; k < 15; k++)
                                    SpawnSingleDungeonMob(ActiveDungeonZoneId, curStg, "n07L", curStg.MobCenterX ?? mob.X, curStg.MobCenterZ ?? mob.Z, 12.0, "drop_tvtc_mob", "dg_add_");
                            }
                            SpawnCurrentDungeonStageBoss(ActiveDungeonZoneId);
                        }
                        else if (ActiveDungeon.RemainingBosses == 0)
                        {
                            AdvanceOrCompleteDungeonStage(killer, mob.UnitTypeId);
                        }
                    }
                    else if (ActiveDungeon.RemainingWaveMobs is > 0 and <= 3 || ActiveDungeon.RemainingWaveMobs > 0 && ActiveDungeon.RemainingWaveMobs % 5 == 0)
                    {
                        BroadcastChatAll("[Phụ Bản]", $"{curStg.Name}: còn {ActiveDungeon.RemainingWaveMobs}/{ActiveDungeon.TotalWaveMobs} mục tiêu.");
                    }
                    PushAllPlayerStates();
                    OnPlayerStateChanged?.Invoke();
                }
            }
            else if (mob.Id.StartsWith("dg_boss_"))
            {
                SkipBossClock(mob.UnitTypeId);
                bool stageCleared = ActiveDungeon.RecordBossKilled();

                // Boss hồi sinh nhiều lần trong cùng ải (vd Tử Quang Các ải 2: Bá Kiều x3, L100868-100884)
                if (!stageCleared && curStg.BossRespawnCount > 1 && mob.UnitTypeId == curStg.BossUnitId && ActiveDungeon.RemainingBosses > 0)
                {
                    int nextKillNum = curStg.BossRespawnCount - ActiveDungeon.RemainingBosses + 1;
                    BroadcastChatAll("[Tử Quang Các]", $"{curStg.BossName} hồi sinh! (Lần {nextKillNum}/{curStg.BossRespawnCount})");
                    SpawnDungeonBossEntity(ActiveDungeonZoneId, curStg, curStg.BossUnitId, curStg.BossName, curStg.BossHp,
                        curStg.DropTableId, curStg.BossSpawnX, curStg.BossSpawnZ, nextKillNum);
                }
                else if (stageCleared)
                {
                    AdvanceOrCompleteDungeonStage(killer, mob.UnitTypeId);
                }
                else
                {
                    BroadcastChatAll("[Phụ Bản]", $"{curStg.Name}: còn {ActiveDungeon.RemainingBosses} Boss" + (ActiveDungeon.RemainingWaveMobs > 0 ? $" và {ActiveDungeon.RemainingWaveMobs} quái." : "."));
                }
                PushAllPlayerStates();
                OnPlayerStateChanged?.Invoke();
            }
        }
    }

    private void AdvanceOrCompleteDungeonStage(PlayerSession killer, string killedUnitId)
    {
        if (ActiveDungeon == null || ActiveDungeon.WaitingForNextStage) return;
        var prevStage = ActiveDungeon.CurrentStage;
        string finishedStageName = prevStage?.Name ?? "";
        using var rewards = TrackRewards($"Vượt {finishedStageName}");
        var members = Sessions.Values.Where(p => p.ZoneId == ActiveDungeonZoneId).ToList();
        GrantStageClear(ActiveDungeon, members, killer, killedUnitId);
        if (ActiveDungeon.Def.ResumesProgress) TowerHost(killer).Progression.YeuThapCleared = ActiveDungeon.CurrentStageIndex + 1;
        if (!ActiveDungeon.HasNextStage)
        {
            var remaining = GroundLoots.Values.Where(l => l.DungeonInstanceId == ActiveDungeon.InstanceId
                && l.DungeonStage == ActiveDungeon.CurrentStageIndex && l.ZoneId == ActiveDungeonZoneId).ToList();
            ActiveDungeon.CompleteCurrentStage();
            ClearStageAdvanceNpcAndVote();
            ResetDungeonStageRuntime();
            ClearDungeonMobs(includeBosses: false);
            ClearDungeonFixtures();
            if (prevStage is { ChestAtStart: false }) SpawnStageChests(ActiveDungeonZoneId, prevStage);
            string dgName = ActiveDungeon.Def.Name;
            foreach (var ps in Sessions.Values.Where(p => p.ZoneId == ActiveDungeonZoneId || p.PeerId == killer.PeerId))
            {
                ps.Progression.DungeonClears++;
            }
            BroadcastChatAll("[Phụ Bản]", $"CHÚC MỪNG! Tổ đội đã hoàn thành {dgName}! Bấm 'Rời phụ bản' để về Biện Kinh.");
            BroadcastDungeonResult(dgName, true, (int)ActiveDungeon.ElapsedSeconds, ActiveDungeon.ActiveStages.Count, 0, 0, unclaimed: remaining);
        }
        else
        {
            // Ải kế ở chỗ khác: gọi Sứ Giả Chuyển Ải để người chơi nhặt đồ xong mới biểu quyết. Ải kế ngay tại chỗ: tự nối tiếp, đồ và rương để nguyên.
            ResetDungeonStageRuntime();
            ClearDungeonMobs(includeBosses: true);
            if (prevStage is { ChestAtStart: false }) SpawnStageChests(ActiveDungeonZoneId, prevStage);
            if (prevStage?.GatherBonus is { } bonus) _stageGather.Start(bonus);
            ActiveDungeon.MarkStageClearedPendingAdvance();
            var nextStage = ActiveDungeon.NextStage!;
            if (ActiveDungeon.NextStageInPlace)
            {
                if (ActiveDungeon.NextStageIn > 0)
                    BroadcastChatAll("[Phụ Bản]", $"Đã vượt qua {finishedStageName}! {nextStage.Name} bắt đầu sau {ActiveDungeon.NextStageIn:0} giây.");
                PushAllPlayerStates();
                return;
            }
            var (nx, nz) = ResolveWalkablePos(killer.Entity.X + 2.4, killer.Entity.Z);
            BroadcastDungeonStageNpc(true, (float)nx, (float)nz, $"Sứ Giả Chuyển Ải ({nextStage.Name})");
            BroadcastChatAll("[Phụ Bản]", $"Đã vượt qua {finishedStageName}! Hãy nhặt hết vật phẩm rồi đối thoại với Sứ Giả Chuyển Ải để sang {nextStage.Name} (chuyển khi tất cả đồng ý, hoặc tự chuyển sau {DungeonStageVote.AutoAdvanceSeconds:0} giây).");
            PushAllPlayerStates();
        }
    }

    private void PerformAdvanceToNextDungeonStage()
    {
        if (ActiveDungeon == null || !ActiveDungeon.HasNextStage) return;
        bool inPlace = ActiveDungeon.NextStageInPlace;
        ClearStageAdvanceNpcAndVote();
        ClearDungeonMobs(includeBosses: true);
        if (!inPlace) ClearDungeonChests();
        ActiveDungeon.CompleteCurrentStage();
        var nextStage = ActiveDungeon.CurrentStage!;
        BroadcastChatAll("[Phụ Bản]", $"Tổ đội tiến vào {nextStage.Name} ({ActiveDungeon.CurrentStageIndex + 1}/{ActiveDungeon.ActiveStages.Count}) — {nextStage.ObjectiveText}");
        if (!inPlace)
            TeleportPartyToDungeonStage(ActiveDungeonZoneId, nextStage, $"{ActiveDungeon.Def.Name} — {nextStage.Name}");
        SpawnCurrentDungeonStageWave(ActiveDungeonZoneId, keepGather: inPlace);
        PushAllPlayerStates();
    }

    // ---- Interactive UI / NPC Actions (Host-Authoritative) ----

    public string ActionAllocatePotential(long peerId, string statCode, int amt)
    {
        if (!Sessions.TryGetValue(peerId, out var s)) return "Không có phiên.";
        s.Entity.Potentials.TryAllocate(statCode, amt, out string msg);
        RefreshEntityModifiers(s);
        return msg;
    }

    public string ActionUpgradeSkill(long peerId, string skillId)
    {
        if (!Sessions.TryGetValue(peerId, out var s)) return "Không có phiên.";
        if (!Content.Skills.TryGetValue(skillId, out var sk)) return "Không tìm thấy kỹ năng.";
        if (s.Entity.TryLearnSkill(sk, out string reason, s.Progression.TranPhaiBookLevel))
            return $"Đã nâng {sk.Name} lên cấp {s.Entity.SkillLevels[skillId]}!";
        // Thông báo lý do dùng tên kỹ năng thay cho mã nội bộ
        if (!string.IsNullOrEmpty(sk.PrereqSkillId) && Content.Skills.TryGetValue(sk.PrereqSkillId, out var pre))
            reason = reason.Replace(sk.PrereqSkillId, pre.Name);
        return reason;
    }

    public string ActionBuyItem(long peerId, string itemId)
    {
        if (!Sessions.TryGetValue(peerId, out var s)) return "Không có phiên.";
        if (!Content.Items.TryGetValue(itemId, out var item)) return "Không tìm thấy vật phẩm.";
        if (!s.Inventory.CanAffordSilver(item.BuyPriceSilver)) return $"Không đủ ngân lượng (cần {item.BuyPriceSilver} bạc, tính cả vàng).";
        if (!s.Inventory.AddItem(item.Id, 1, stackable: item.Slot == EquipSlot.None)) return "Không thể thêm vào chồng vật phẩm.";
        s.Inventory.TrySpendSilver(item.BuyPriceSilver);
        OnAudioEvent?.Invoke("gold");
        return $"Đã mua {item.Name} (-{item.BuyPriceSilver} bạc).";
    }

    private bool TickReturnScroll(PlayerSession s, double delta)
    {
        if (s.ReturnScroll is not { } scroll) return false;
        s.ReturnSeconds -= delta;
        if (s.ReturnSeconds > 0) return true;
        string zone = scroll.Name == "Biện Kinh" ? "bien_kinh" : "toan_map";
        var runTo = s.ReturnRunTo;
        MoveSessionTo(s, zone, scroll.X, scroll.Z, scroll.Name);
        ClearEmptyDungeon();
        if (runTo is { } goal) SuMonRunTo(s, goal);
        GD.Print($"[TownScroll] peer={s.PeerId} destination={scroll.Name} pos={s.Entity.X},{s.Entity.Z}");
        return true;
    }

    public string ActionUseOrEquipItem(long peerId, string instanceId)
    {
        if (!Sessions.TryGetValue(peerId, out var s)) return "Không có phiên.";
        var inst = s.Inventory.Bag.FirstOrDefault(i => i.InstanceId == instanceId);
        if (inst == null || !Content.Items.TryGetValue(inst.ItemId, out var def)) return "Không tìm thấy vật phẩm.";
        if (s.ReturnScroll != null) return "Đang dùng Hồi Thành Phù.";
        if (TownScroll.FromIndex(JassIndexOfItem(def.Id)) is { } scroll)
        {
            if (!CanBeginReturn(s)) return "Không thể hồi thành lúc này.";
            if (!s.Inventory.RemoveItem(def.Id)) return "Không còn Hồi Thành Phù.";
            return BeginReturn(s, scroll, TownScroll.Duration);
        }
        if (JassIndexOfItem(def.Id) == 416) return BreakNpdShield(s, def);
        if (JassIndexOfItem(def.Id) is int jass && MapSummon.KindFor(jass) is > 0 and var summon)
            return UseSummonItem(s, def, summon);
        if (JassIndexOfItem(def.Id) is int mapItem && MapItemUse.Handles(mapItem))
        {
            var use = MapItemUse.Use(BuildRepeatableEnv(s), mapItem, def.Name);
            if (use.used) RefreshEntityModifiers(s);
            GD.Print($"[ItemUse] peer={peerId} mapItem={mapItem} used={use.used} result={use.message}");
            return use.message;
        }
        if (JassIndexOfItem(def.Id) == YenTiecRules.TuChanYeuQuyet)
        {
            if (YeuQuyetRules.UseTuChan(s.Progression, s.Inventory, def.Id, out string result))
            {
                RefreshEntityModifiers(s);
                GD.Print($"[ItemUse] peer={peerId} item={def.Id} level={s.Progression.MatTichLevel}");
            }
            return result;
        }
        if (JassIndexOfItem(def.Id) == YeuQuyetRules.TanQuyenMapItem) return def.Description;
        if (def.Id == "mat_tien_lo") return def.Description;
        if (TryUseThiPhu(s, def) is { } thiPhu) return thiPhu;
        if (TryUseLinhDieuItem(s, def) is { } linhDieu) return linhDieu;
        if (TryUseTuLinhItem(s, def) is { } tuLinh) return tuLinh;
        if (TryUseThanhHoaFlame(s, def) is { } flame) return flame;
        if (TryUseToolBagItem(s, def) is { } tool) return tool;
        if (TryUseEventItem(s, def) is { } ev) return ev;
        if (TryUseJianghuUpgradeItem(s, def) is { } jh) return jh;
        if (TryUseBoPhiYenItem(s, def) is { } bpy) return bpy;
        if (JassIndexOfItem(def.Id) is int ej && ElixirRules.Kind(ej) != null)
        {
            var (used, emsg) = ElixirRules.Use(s.Entity.Buffs, ej, def.Name);
            if (used) { s.Inventory.RemoveItem(def.Id, 1); RefreshEntityModifiers(s); }
            return emsg;
        }

        if (def.Potion is { } potion)
            return s.Entity.Potions.Use(s.Entity, s.Inventory, inst, potion);
        if (def.IsConsumable)
        {
            if (def.ExpandKhiHaiAmount > 0)
            {
                if (!s.Progression.TryExpandKhiHai(def.ExpandKhiHaiAmount, out string khMsg)) return khMsg;
                s.Inventory.RemoveItem(def.Id, 1);
                return khMsg;
            }
            if (def.GrantKinhMachPoints > 0)
            {
                int maxUses = def.KinhMachMaxUses > 0 ? def.KinhMachMaxUses : 1;
                if (!s.Progression.TryUseKinhMachPointItem(def.Id, maxUses, out string kmMsg)) return kmMsg;
                s.Inventory.RemoveItem(def.Id, 1);
                return kmMsg;
            }
            if (def.GrantChanKhi > 0)
            {
                EventItemRules.GiveChanKhi(s.Progression, def.GrantChanKhi);
                s.Inventory.RemoveItem(def.Id, 1);
                return $"Bạn nhận được {PointRate.Of(def.GrantChanKhi):N0} chân khí.";
            }

            if (def.RestoreHp <= 0 && def.RestoreMp <= 0) return "Vật phẩm này không thể dùng trực tiếp.";
            var st = s.Entity.GetEffectiveStats();
            double mul = 1.0 + st.HieuLucThuocPct;
            if (def.RestoreHp > 0) s.Entity.CurrentHp = Math.Min(st.MaxHp, s.Entity.CurrentHp + def.RestoreHp * mul);
            if (def.RestoreMp > 0) s.Entity.CurrentMp = Math.Min(st.MaxMp, s.Entity.CurrentMp + def.RestoreMp * mul);
            s.Inventory.RemoveItem(def.Id, 1);
            return $"Đã dùng {def.Name}.";
        }
        if (s.Inventory.TryEquip(instanceId, s.Entity, Content.Items, out string err))
        {
            if (def.Slot == EquipSlot.Mount) s.Progression.NgoaiHinh.Dismounted = false;
            RefreshEntityModifiers(s);
            return $"Đã trang bị {def.Name}.";
        }
        return err;
    }

    public string ActionEnhanceEquipped(long peerId, EquipSlot slot)
    {
        if (!Sessions.TryGetValue(peerId, out var s)) return "Không có phiên.";
        if (!s.Inventory.Equipped.TryGetValue(slot, out var inst)) return "Ô trang bị trống.";
        return ActionEnhanceWithStone(peerId, inst.InstanceId);
    }

    private (double x, double z) ResolveWalkablePos(double x, double z)
    {
        (x, z) = WorldLayout.Map(x, z);
        return Pathing == null ? (x, z) : Pathing.SnapToWalkable(x, z, 28);
    }

    private void MoveSessionTo(PlayerSession s, string zoneId, double x, double z, string bannerText)
    {
        s.ReturnScroll = null;
        s.ReturnRunTo = null;
        s.OpeningChest = null;
        s.Ferry = null;
        EndFlight(s);
        (x, z) = ResolveWalkablePos(x, z);
        if (InDungeon(s) && zoneId != ActiveDungeonZoneId) _dungeonMembers.Remove(s.PeerId);
        s.ZoneId = zoneId;
        s.Entity.X = x;
        s.Entity.Z = z;
        s.HasMoveOrder = false;
        s.MoveWaypoints.Clear();
        s.StuckTimer = 0.0;
        s.CompanionFollow.Reset();
        s.AutoAttackTargetMobId = "";
        s.AttackMoveDest = null;
        s.Entity.AnimState = "Stand";
        if (s.Companion != null)
        {
            var (cx, cz) = ResolveWalkablePos(x - 1.8, z - 1.8);
            s.Companion.X = cx;
            s.Companion.Z = cz;
        }
        NotifyPeerTeleported(s.PeerId, zoneId, (float)x, (float)z, bannerText);
        if (s.PeerId != 1) PushPlayerState(s.PeerId);
    }

    // ClearDungeonMobs được định nghĩa trong CoopDungeonMechanics.cs

    private void TeleportPartyToDungeonStage(string zoneId, DungeonStageDef stage, string bannerText)
    {
        int idx = 0;
        foreach (var ps in Sessions.Values.Where(IsDungeonMember))
        {
            var (tx, tz) = StageEntry(stage, idx);
            MoveSessionTo(ps, zoneId, tx, tz, bannerText);
            idx++;
        }
    }

    /// <summary>Đưa cả phòng vào ngay, không hỏi. Chỉ dành cho kịch bản thử; người chơi đăng ký qua <see cref="RequestDungeon"/>.</summary>
    public string ActionStartDungeon(long peerId, string dungeonId, int startStageIndex = 0)
    {
        if (!Sessions.TryGetValue(peerId, out var s)) return "Không có phiên.";
        if (!Content.Dungeons.TryGetValue(dungeonId, out var def)) return "Không tìm thấy phụ bản.";
        return def.OpenZone ? EnterOpenZone(s, def) : StartDungeon(s, def, Sessions.Values.ToList(), startStageIndex);
    }

    private static bool NeedsMatThatToken(PlayerSession s, DungeonDefinition def) => def.Id == "mat_that_su_mon" && !s.IsDebugTestMode;

    /// <summary>Dựng lượt phụ bản cho nhóm <paramref name="goers"/>, chưa đổi gì trong phòng. Trả lý do nếu chưa vào được.</summary>
    private string? PrepareDungeon(PlayerSession s, DungeonDefinition def, IReadOnlyCollection<PlayerSession> goers, int startStageIndex, int chosenCs, out DungeonInstance inst)
    {
        int partyCs = DungeonRewards.PartyCs(goers.Select(p => p.Entity.ChuyenSinh), def.ReqChuyenSinh);
        int highestCs = goers.Max(p => p.Entity.ChuyenSinh);
        if (s.IsDebugTestMode)
        {
            int maxStageCs = DungeonDifficulty.HighestStageCs(def);
            partyCs = Math.Max(partyCs, maxStageCs);
            highestCs = Math.Max(highestCs, maxStageCs);
        }
        inst = null!;
        if (!s.IsDebugTestMode && def.ResumesProgress && goers.FirstOrDefault(p => p.Entity.ChuyenSinh < def.ReqChuyenSinh) is { } low)
            return $"{low.Entity.Name} chưa đạt Chuyển Sinh {def.ReqChuyenSinh}, tổ đội chưa thể khiêu chiến {def.Name}.";
        // Người đăng ký chọn thẳng độ khó thì không áp thêm lệnh giảm cấp ở NPC.
        partyCs = chosenCs >= 0 ? chosenCs : DungeonRewards.ReducedCs(partyCs, def.ReqChuyenSinh, _dgReduction.GetValueOrDefault(def.Id));
        inst = new DungeonInstance(def, partyCs, highestCs);
        if (!inst.CanEnter(s.Entity, out string reason, bypassRequirements: s.IsDebugTestMode)) return $"Chưa đủ điều kiện vào {def.Name}: {reason}";
        if (s.IsDebugTestMode && startStageIndex > 0 && inst.ActiveStages.Count > 0)
            inst.JumpToStage(Math.Clamp(startStageIndex, 0, inst.ActiveStages.Count - 1));
        else if (def.ResumesProgress)
            inst.JumpToStage(TowerProgress.StartStage(TowerHost(s).Progression.YeuThapCleared, inst.ActiveStages.Count));
        return inst.CurrentStage == null ? $"Phụ bản {def.Name} chưa có dữ liệu ải." : null;
    }

    private string StartDungeon(PlayerSession s, DungeonDefinition def, IReadOnlyCollection<PlayerSession> goers, int startStageIndex,
        int chosenCs = DungeonDifficulty.Auto)
    {
        // Mở lượt mới sẽ xoá lượt cũ, nên không được bỏ lại ai ở trong đó.
        if (Sessions.Values.FirstOrDefault(p => InDungeon(p) && !goers.Contains(p)) is { } inside)
            return $"{inside.Entity.Name} còn ở trong {ActiveDungeon!.Def.Name}, chưa thể mở {def.Name}.";
        if (PrepareDungeon(s, def, goers, startStageIndex, chosenCs, out var inst) is { } refusal) return refusal;
        if (NeedsMatThatToken(s, def))
        {
            // zXp: cần nhiệm vụ Sư Môn đang làm + tiêu hao 1 Lệnh Bài Sư Môn
            var gate = SuMonRules.EnterMatThat(BuildRepeatableEnv(s));
            if (!gate.Ok) return gate.Message;
        }

        ClearStageAdvanceNpcAndVote();
        ResetDungeonStageRuntime();
        ClearDungeonRun();
        string targetZoneId = !string.IsNullOrWhiteSpace(def.ZoneId) ? def.ZoneId : "tang_kiem_son_trang";
        ActiveDungeon = inst;
        ActiveDungeonZoneId = targetZoneId;
        _dungeonMembers.Clear();
        _disconnectedMembers.Clear();
        _dungeonMembers.UnionWith(goers.Select(p => p.PeerId));
        BeginDungeonLedgers();
        ClearBossMeters();
        _dgReduction.Remove(def.Id);

        var stg = inst.CurrentStage!;
        TeleportPartyToDungeonStage(targetZoneId, stg, $"{def.Name} — {stg.Name}");
        SpawnCurrentDungeonStageWave(targetZoneId);
        PushAllPlayerStates();

        string objective = !string.IsNullOrWhiteSpace(stg.ObjectiveText)
            ? stg.ObjectiveText
            : (inst.TotalWaveMobs > 0
                ? $"Tiêu diệt {inst.TotalWaveMobs} quái để triệu hồi Boss {stg.BossName}!"
                : $"Đánh bại Boss {stg.BossName}!");
        BroadcastChatAll("[Phụ Bản]", $"Đã mở {def.Name} (CS{inst.EffectiveChuyenSinh})! {stg.Name} ({inst.CurrentStageIndex + 1}/{inst.ActiveStages.Count}) — {objective}");
        return $"Đã vào phụ bản {def.Name} — {stg.Name}!";
    }

    public string ActionJumpDungeonStage(long peerId, int stageIndex)
    {
        if (!Sessions.TryGetValue(peerId, out var s)) return "Không có phiên.";
        if (!s.IsDebugTestMode) return "Chỉ hỗ trợ ở chế độ Test Nhanh.";
        if (ActiveDungeon == null) return "Bạn chưa ở trong phụ bản nào.";
        if (!ActiveDungeon.JumpToStage(stageIndex))
            return $"Ải không hợp lệ (chọn từ 1 đến {ActiveDungeon.ActiveStages.Count}).";

        var stg = ActiveDungeon.CurrentStage!;
        ClearStageAdvanceNpcAndVote();
        ResetDungeonStageRuntime();
        ClearDungeonRun();
        TeleportPartyToDungeonStage(ActiveDungeonZoneId, stg, $"{ActiveDungeon.Def.Name} — {stg.Name}");
        SpawnCurrentDungeonStageWave(ActiveDungeonZoneId);
        PushAllPlayerStates();

        string objective = !string.IsNullOrWhiteSpace(stg.ObjectiveText)
            ? stg.ObjectiveText
            : (ActiveDungeon.TotalWaveMobs > 0
                ? $"Tiêu diệt {ActiveDungeon.TotalWaveMobs} quái để triệu hồi Boss {stg.BossName}!"
                : $"Đánh bại Boss {stg.BossName}!");
        BroadcastChatAll("[Phụ Bản]", $"[Test] Nhảy tới {stg.Name} ({ActiveDungeon.CurrentStageIndex + 1}/{ActiveDungeon.ActiveStages.Count}) — {objective}");
        return $"Đã nhảy tới {stg.Name} ({ActiveDungeon.CurrentStageIndex + 1}/{ActiveDungeon.ActiveStages.Count})!";
    }

    public string ActionLeaveDungeon(long peerId)
    {
        if (!Sessions.TryGetValue(peerId, out var s)) return "Không có phiên.";
        if (ActiveDungeon == null || !IsDungeonMember(s)) return "Bạn không ở trong phụ bản nào.";
        string name = ActiveDungeon.Def.Name;
        string dgZone = ActiveDungeonZoneId;
        _disconnectedMembers.Clear();
        ClearStageAdvanceNpcAndVote();
        ResetDungeonStageRuntime();
        ClearDungeonRun();
        ActiveDungeon = null;
        ActiveDungeonZoneId = "";
        foreach (var ps in Sessions.Values.Where(p => p.ZoneId == dgZone || p.PeerId == peerId))
            MoveSessionTo(ps, "bien_kinh", -316.0, 328.0, UiTextFormatter.Zone("bien_kinh"));
        PushAllPlayerStates();
        BroadcastChatAll("[Phụ Bản]", $"Tổ đội đã rời khỏi {name} và trở về Biện Kinh.");
        return $"Đã rời {name} về Biện Kinh.";
    }

    private static string ResolveDungeonMobUnitId(string dungeonId) => dungeonId switch
    {
        "tang_kiem" => "n05M",        // Tàng Kiếm Gia Đinh
        "thai_hu" => "n069",          // Thái Hư Kiếm Sát
        "tu_quang_cac" => "n06O",     // Li Yên Nữ Tướng
        "thu_vien_thach_co" => "n07H",// Hoa Tặc
        "luong_son_bac" => "n07V",    // Lương Sơn Hảo Hán
        _ => "n00Y"                   // Đao Khách
    };

    /// <summary>ui action "companion": a = deploy | recall | dissolve | forget, n = ô Chân Nguyên hoặc ô kỹ năng.</summary>
    public string ActionCompanion(long peerId, string op, int slot)
    {
        if (!Sessions.TryGetValue(peerId, out var s)) return "Không có phiên.";
        if (!s.Entity.IsAlive) return "Không thể thao tác khi đang trọng thương !";
        var training = s.Progression.CompanionTraining;
        var bag = s.Progression.CompanionEssences;
        string result = op switch
        {
            "deploy" => training.Deploy(bag, slot),
            "recall" => training.Recall(bag),
            "dissolve" => CompanionTraining.Dissolve(bag, slot),
            "forget" => training.Forget(BuildRepeatableEnv(s), slot),
            _ => "Thao tác không hợp lệ.",
        };
        SyncCompanion(s);
        s.LookTokens = null;
        RefreshEntityModifiers(s);
        return result;
    }

    /// <summary>Đồng hành chỉ có mặt khi một Chân Nguyên đang xuất chiến.</summary>
    private static void SyncCompanion(PlayerSession s)
    {
        if (s.Progression.CompanionTraining.Active == null) s.Companion = null;
        else if (s.Companion == null) SpawnCompanion(s);
    }

    private static void SpawnCompanion(PlayerSession s)
    {
        s.Companion = new CombatEntity
        {
            Id = $"comp_{s.PeerId}",
            Name = CompanionSpecies.Get(s.Progression.CompanionTraining.Active?.Type ?? 0)?.Name ?? "Đồng Hành",
            Team = 0,
            Level = s.Entity.Level,
            X = s.Entity.X - 2.0,
            Z = s.Entity.Z - 2.0,
            Invulnerable = true,
            BaseStats = new CombatStats { MaxHp = 240, TocChay = 280 },
            CurrentHp = 240
        };
    }

    // ---- Chat & Commands ----

    public void SendChatOrCommand(string text)
    {
        if (IsHost) HandleChatOrCommand(1, text);
        else RpcId(1, MethodName.RpcChatOrCommand, text);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RpcChatOrCommand(string text) { if (IsHost) HandleChatOrCommand(Multiplayer.GetRemoteSenderId(), text); }

    private void HandleChatOrCommand(long peerId, string text)
    {
        if (!Sessions.TryGetValue(peerId, out var s)) return;
        string trimmed = text.Trim();
        if (trimmed.StartsWith("/") && TryHandleTestCommand(peerId, s, trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries))) return;
        if (trimmed.StartsWith("-"))
        {
            var parts = trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            // Map gốc zzX: "-sm max" (hoặc "-smmax") cộng hết điểm còn lại, vẫn bị cắt ở trần mỗi thuộc tính.
            string? maxCode = parts.Length == 2 && parts[1].Equals("max", StringComparison.OrdinalIgnoreCase) ? parts[0]
                : parts.Length == 1 && parts[0].Length == 6 && parts[0].EndsWith("max", StringComparison.OrdinalIgnoreCase) ? parts[0][..3]
                : null;
            if (maxCode != null && PotentialStats.NormalizeCode(maxCode) != null)
            {
                SendSystemMsgToPeer(peerId, ActionAllocatePotential(peerId, maxCode, s.Entity.Potentials.UnspentPoints));
                return;
            }
            if (parts.Length == 2 && int.TryParse(parts[1], out int amt))
            {
                SendSystemMsgToPeer(peerId, ActionAllocatePotential(peerId, parts[0], amt));
                return;
            }
            if (trimmed == "-save")
            {
                SavePlayer(s);
                SendSystemMsgToPeer(peerId, s.IsDebugTestMode ? "Test Nhanh không lưu tiến trình." : "Đang lưu nhân vật trên máy bạn.");
                return;
            }
            if (parts.Length >= 2 && parts[0].Equals("-phai", StringComparison.OrdinalIgnoreCase))
            {
                string targetSect = parts[1].ToLowerInvariant();
                string targetBranch = parts.Length >= 3 ? parts[2].ToLowerInvariant() : "";
                SendSystemMsgToPeer(peerId, ActionSwitchSectDebug(peerId, targetSect, targetBranch));
                return;
            }
        }
        BroadcastChatAll(s.Entity.Name, trimmed);
    }

    private long _frameSequence;
    private SnapshotFrames _frames = new();
    /// <summary>Host: bộ mã hoá delta theo từng máy khách. Máy khách: bộ dựng lại khung đủ.</summary>
    private readonly Dictionary<long, SnapshotDelta.Encoder> _snapEncoders = new();
    private SnapshotDelta.Decoder _snapDecoder = new();

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Unreliable)]
    private void RpcAckSnapshot(long sequence)
    {
        if (IsHost && _snapEncoders.TryGetValue(Multiplayer.GetRemoteSenderId(), out var encoder)) encoder.Ack(sequence);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Unreliable)]
    private void RpcReceiveSnapshot(long sequence, double hostTime, int size, int index, byte[] part)
    {
        if (_frames.ReceiveBytes(sequence,size,index,part) is not { } packed || NetCodec.Unpack(packed) is not { } packet) return;
        string? payload = _snapDecoder.Decode(sequence, packet, out bool accepted);
        if (accepted) RpcId(1, MethodName.RpcAckSnapshot, sequence);
        PlaytestRecorder.Active?.SnapshotReceived(sequence);
        if (payload == null) return;
        LastSnapshotHostTime = hostTime;
        OnStateSnapshotReceived?.Invoke(payload);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RpcCombatVfx(string skillId, float x, float z, float dmg, bool isCrit)
        => OnCombatVfxEvent?.Invoke(skillId, x, z, dmg, isCrit);

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RpcChatBroadcast(string sender, string msg) => OnChatMessage?.Invoke(sender, msg);

    private void EmitCombatVfx(string skillId, float x, float z, float dmg, bool isCrit)
    {
        OnCombatVfxEvent?.Invoke(skillId, x, z, dmg, isCrit);
        if (Multiplayer.MultiplayerPeer != null && Multiplayer.GetPeers().Length > 0)
            Rpc(MethodName.RpcCombatVfx, skillId, x, z, dmg, isCrit);
    }

    /// <summary>Cảnh báo vùng nguy hiểm trên mặt đất trong phụ bản: shape ("rect"|"circle"), tâm (cx,cz), kích thước (sizeX,sizeZ hoặc bán kính), thời lượng (giây), mã màu hex, và có gây sát thương không (false = chỉ đánh dấu chỗ cần đứng hoặc cần chú ý).</summary>
    public event Action<string, float, float, float, float, float, string, bool>? OnDungeonTelegraph;

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RpcDungeonTelegraph(string shape, float cx, float cz, float sizeX, float sizeZ, float duration, string colorHex, bool danger)
        => OnDungeonTelegraph?.Invoke(shape, cx, cz, sizeX, sizeZ, duration, colorHex, danger);

    private void BroadcastDungeonTelegraph(string shape, float cx, float cz, float sizeX, float sizeZ, float duration, string colorHex = "#ff2222", bool danger = true)
    {
        OnDungeonTelegraph?.Invoke(shape, cx, cz, sizeX, sizeZ, duration, colorHex, danger);
        if (Multiplayer.MultiplayerPeer != null && Multiplayer.GetPeers().Length > 0)
            Rpc(MethodName.RpcDungeonTelegraph, shape, cx, cz, sizeX, sizeZ, duration, colorHex, danger);
    }

    /// <summary>Kết quả phụ bản (thắng/hết giờ): tên, thành công?, giây đã dùng, số ải, vàng và chân khí mỗi người nhận.</summary>
    public event Action<string, bool, int, int, int, int, string>? OnDungeonResult;

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RpcDungeonResult(string name, bool success, int seconds, int stages, int gold, int chanKhi, string reason, string rewards, string damage, Vector2 target)
    {
        ResultDamage = BossMeterDto.Deserialize(damage).FirstOrDefault();
        ResultRewards = RewardEntry.Unpack(rewards);
        ResultDropTarget = target;
        OnDungeonResult?.Invoke(name, success, seconds, stages, gold, chanKhi, reason);
    }

    /// <summary>Mọi thứ nhận được trong cả lượt phụ bản, kèm đồ còn dưới đất.</summary>
    public RewardEntry[] ResultRewards { get; private set; } = [];
    public BossMeterDto? ResultDamage { get; internal set; }
    public Vector2 ResultDropTarget { get; private set; }

    private void BroadcastDungeonResult(string name, bool success, int seconds, int stages, int gold, int chanKhi, string reason = "", IReadOnlyList<GroundLoot>? unclaimed = null)
    {
        if (!success) ClearStageAdvanceNpcAndVote();
        var loots = unclaimed ?? Array.Empty<GroundLoot>();
        string damage = PackDungeonDamage();
        var (drops, target) = UnclaimedDrops(loots, 1);
        if (SeesDungeonResult(1)) RpcDungeonResult(name, success, seconds, stages, gold, chanKhi, reason, PackDungeonRewards(1, drops), damage, target);
        if (Multiplayer.MultiplayerPeer == null) return;
        foreach (int peer in Multiplayer.GetPeers().Where(p => SeesDungeonResult(p)))
        {
            (drops, target) = UnclaimedDrops(loots, peer);
            RpcId(peer, MethodName.RpcDungeonResult, name, success, seconds, stages, gold, chanKhi, reason, PackDungeonRewards(peer, drops), damage, target);
        }
    }

    // ---- NPC Chuyển Ải & Biểu quyết toàn đội đồng ý mới qua ải ----

    public event Action<bool, float, float, string>? OnDungeonStageNpcChanged;
    public event Action<int, string, string, int, int>? OnDungeonStageVoteStarted;
    public event Action<int, int, int>? OnDungeonStageVoteUpdated;
    public event Action<int, bool, string>? OnDungeonStageVoteEnded;

    private DungeonStageVote? _stageVote;
    private int _stageVoteId;

    private void ClearStageAdvanceNpcAndVote()
    {
        if (_stageVote is { } vote)
        {
            _stageVote = null;
            BroadcastDungeonStageVoteEnd(vote.Id, false, "");
        }
        BroadcastDungeonStageNpc(false, 0f, 0f, "");
    }

    private void BroadcastDungeonStageNpc(bool active, float x, float z, string npcName)
    {
        _stageMessenger = active ? (x, z, npcName) : null;
        OnDungeonStageNpcChanged?.Invoke(active, x, z, npcName);
        if (Multiplayer.MultiplayerPeer != null && Multiplayer.GetPeers().Length > 0)
            Rpc(MethodName.RpcDungeonStageNpc, active, x, z, npcName);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RpcDungeonStageNpc(bool active, float x, float z, string npcName)
        => OnDungeonStageNpcChanged?.Invoke(active, x, z, npcName);

    public void RequestDungeonStageAdvanceVote()
    {
        if (IsHost) HandleDungeonStageAdvanceVoteRequest(1);
        else RpcId(1, MethodName.RpcRequestDungeonStageAdvanceVote);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RpcRequestDungeonStageAdvanceVote()
    {
        if (IsHost) HandleDungeonStageAdvanceVoteRequest(Multiplayer.GetRemoteSenderId());
    }

    private void HandleDungeonStageAdvanceVoteRequest(long peerId)
    {
        if (ActiveDungeon == null || !ActiveDungeon.WaitingForNextStage || !ActiveDungeon.HasNextStage)
        {
            SendSystemMsgToPeer(peerId, "Hiện chưa hoàn thành ải để chuyển sang ải tiếp theo.");
            return;
        }
        if (ActiveDungeon.NextStageInPlace)
        {
            SendSystemMsgToPeer(peerId, "Ải tiếp theo tự bắt đầu ngay tại đây, không cần đề nghị.");
            return;
        }
        if (_stageVote != null)
        {
            SendSystemMsgToPeer(peerId, "Đang có cuộc biểu quyết chuyển ải, vui lòng chờ các thành viên xác nhận.");
            return;
        }
        if (!Sessions.TryGetValue(peerId, out var initiator)) return;

        var voters = Sessions.Values.Where(p => p.ZoneId == ActiveDungeonZoneId).ToList();
        if (voters.Count == 0) voters.Add(initiator);

        var vote = _stageVote = new DungeonStageVote(++_stageVoteId, ActiveDungeon.NextStage?.Name ?? "Ải tiếp theo", peerId, voters.Select(v => v.PeerId));
        BroadcastChatAll("[Phụ Bản]", $"{initiator.Entity.Name} đề nghị chuyển sang {vote.NextStageName}. Tự chuyển sau {DungeonStageVote.AutoAdvanceSeconds:0} giây, hoặc ngay khi tất cả đồng ý.");
        foreach (long voterPeer in vote.Voters)
        {
            if (voterPeer == 1)
                OnDungeonStageVoteStarted?.Invoke(vote.Id, initiator.Entity.Name, vote.NextStageName, 0, vote.Total);
            else
                RpcId(voterPeer, MethodName.RpcDungeonStageVoteStart, vote.Id, initiator.Entity.Name, vote.NextStageName, 0, vote.Total);
        }
    }

    public void SendDungeonStageVoteResponse(int voteId, bool agree)
    {
        if (IsHost) HandleDungeonStageVoteResponse(1, voteId, agree);
        else RpcId(1, MethodName.RpcSubmitDungeonStageVoteResponse, voteId, agree);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RpcSubmitDungeonStageVoteResponse(int voteId, bool agree)
    {
        if (IsHost) HandleDungeonStageVoteResponse(Multiplayer.GetRemoteSenderId(), voteId, agree);
    }

    private void HandleDungeonStageVoteResponse(long peerId, int voteId, bool agree)
    {
        if (_stageVote is not { } vote || voteId != vote.Id || !vote.CanVote(peerId)) return;
        string voterName = Sessions.TryGetValue(peerId, out var ps) ? ps.Entity.Name : $"Người chơi {peerId}";
        var outcome = vote.Vote(peerId, agree);
        if (vote.Total > 1)
            BroadcastChatAll("[Phụ Bản]", agree ? $"{voterName} đồng ý sang {vote.NextStageName} ({vote.Agreed}/{vote.Total})."
                : outcome == DungeonStageVote.Outcome.Cancelled ? $"{voterName} rút lại đề nghị chuyển ải."
                : $"{voterName} chưa đồng ý; vẫn tự chuyển ải sau {Math.Ceiling(vote.Remaining):0} giây.");
        ResolveStageVote(vote, outcome);
    }

    private void HandlePeerDisconnectDuringStageVote(long peerId)
    {
        if (_stageVote is { } vote && vote.CanVote(peerId)) ResolveStageVote(vote, vote.Leave(peerId));
    }

    /// <summary>Hết giờ chờ thì sang ải kế, kể cả khi còn người chưa đồng ý.</summary>
    private void TickStageVote(double delta)
    {
        if (_stageVote is { } vote && vote.Tick(delta) is var outcome && outcome != DungeonStageVote.Outcome.Pending) ResolveStageVote(vote, outcome);
    }

    private void ResolveStageVote(DungeonStageVote vote, DungeonStageVote.Outcome outcome)
    {
        if (outcome == DungeonStageVote.Outcome.Pending)
        {
            BroadcastDungeonStageVoteUpdate(vote.Id, vote.Agreed, vote.Total);
            return;
        }
        bool advance = outcome == DungeonStageVote.Outcome.Advance;
        _stageVote = null;
        BroadcastDungeonStageVoteEnd(vote.Id, advance, "");
        if (advance) PerformAdvanceToNextDungeonStage();
    }

    private void BroadcastDungeonStageVoteUpdate(int voteId, int agreed, int total)
    {
        OnDungeonStageVoteUpdated?.Invoke(voteId, agreed, total);
        if (Multiplayer.MultiplayerPeer != null && Multiplayer.GetPeers().Length > 0)
            Rpc(MethodName.RpcDungeonStageVoteUpdate, voteId, agreed, total);
    }

    private void BroadcastDungeonStageVoteEnd(int voteId, bool approved, string reason)
    {
        OnDungeonStageVoteEnded?.Invoke(voteId, approved, reason);
        if (Multiplayer.MultiplayerPeer != null && Multiplayer.GetPeers().Length > 0)
            Rpc(MethodName.RpcDungeonStageVoteEnd, voteId, approved, reason);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RpcDungeonStageVoteStart(int voteId, string initiatorName, string nextStageName, int agreedCount, int totalCount)
        => OnDungeonStageVoteStarted?.Invoke(voteId, initiatorName, nextStageName, agreedCount, totalCount);

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RpcDungeonStageVoteUpdate(int voteId, int agreedCount, int totalCount)
        => OnDungeonStageVoteUpdated?.Invoke(voteId, agreedCount, totalCount);

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RpcDungeonStageVoteEnd(int voteId, bool approved, string reason)
        => OnDungeonStageVoteEnded?.Invoke(voteId, approved, reason);

    private void BroadcastChatAll(string sender, string msg)
    {
        OnChatMessage?.Invoke(sender, msg);
        if (Multiplayer.MultiplayerPeer != null && Multiplayer.GetPeers().Length > 0)
            Rpc(MethodName.RpcChatBroadcast, sender, msg);
    }

    /// <summary>Cổ Mẫu sinh sản mỗi giây theo bộ đếm khi đã học bị động nuôi Cổ (NDCS ô 2).</summary>
    private void TickCoMau(PlayerSession s, double delta)
    {
        if (CoMauRules.IntervalFor(s.Entity, Content.Skills) is not { } interval) { s.CoMauClock = 0; return; }
        s.CoMauClock += delta;
        if (s.CoMauClock < 1.0) return;
        s.CoMauClock -= 1.0;
        var say = new List<string>();
        CoMauRules.Second(s.Progression.CoMau, interval, _rng, say, CoMauRules.KingBreed(s.Entity));
        if (say.Count == 0) return;
        foreach (var line in say) SendSystemMsgToPeer(s.PeerId, line);
        PushPlayerState(s.PeerId);
    }

    private void SendSystemMsgToPeer(long peerId, string msg)
    {
        if (peerId == 1) OnSystemMessage?.Invoke(msg);
        else RpcId(peerId, MethodName.RpcChatBroadcast, ChatFeed.SystemSender, msg);
    }

    internal static CharacterSaveData Capture(PlayerSession s)
    {
        var (saveX, saveZ) = s.Flight is { } flight ? WorldLayout.ForSave(flight.TakeoffX, flight.TakeoffZ) : WorldLayout.ForSave(s.Entity.X, s.Entity.Z);
        return new()
        {
            PlayerId = s.PlayerId, CharacterId = s.CharacterId, CharacterName = s.Entity.Name, SectId = s.Entity.SectId,
            Branch = s.Entity.Branch, ZoneId = s.ZoneId, PosX = saveX, PosZ = saveZ,
            Level = s.Entity.Level, Exp = s.Entity.Exp, SkillPoints = s.Entity.SkillPoints,
            CurrentHp = s.Entity.CurrentHp, CurrentMp = s.Entity.CurrentMp,
            Potentials = s.Entity.Potentials, SkillLevels = s.Entity.SkillLevels,
            Inventory = s.Inventory, Progression = s.Progression,
            AutoCastSkillId = s.AutoCastSkillId, AutoPlay = s.AutoPlay, SavedAtUtc = default
        };
    }

    private readonly SaveWriteQueue _saveWrites = new((playerId, ex) => GD.PushError($"[Save] Lưu nhân vật {playerId} thất bại: {ex.Message}"));

    /// <summary>Chờ các lần lưu đang ghi dở xong (ngắt kết nối, thoát game).</summary>
    public void FlushSaves()
    {
        if (!_saveWrites.Flush(TimeSpan.FromSeconds(10)))
            GD.PushError("[Save] Quá 10 giây vẫn chưa ghi xong file lưu.");
    }

    public override void _ExitTree()
    {
        if (Sessions.TryGetValue(1, out var local)) Checkpoint(local);
        _rooms.Dispose();
        FlushSaves();
    }

    public void SaveAllPlayers() { foreach (var s in Sessions.Values) SavePlayer(s); }
}
