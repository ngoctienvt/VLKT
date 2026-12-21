using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using VLKT.Core;

namespace VLKT.Net;

/// <summary>
/// Đồng bộ host → client (pha 9): phiên gương của client trước đây chỉ được dựng lại sau thao tác UI,
/// nên hồi chiêu, buff, kinh nghiệm, nhặt đồ… không hiện cho tới lần bấm kế tiếp.
/// Host đẩy trạng thái sống 10 lần/giây và đẩy lại toàn bộ nhân vật khi chữ ký trạng thái đổi (kiểm 2 lần/giây).
/// </summary>
public partial class CoopNetworkManager
{
    public const double LiveSelfInterval = 0.1, DirtyCheckInterval = 0.5;
    private double _liveSelfAccum, _dirtyAccum, _hoangKimAccum;
    private readonly Dictionary<int, (double Seconds, bool Alive, ulong At)> _clientHoangKim = new();
    private readonly Dictionary<long, (string? Major, string? Minor, ulong At)> _lastPushedSignature = new();

    private void TickClientSync(double delta)
    {
        if (!IsHost || Multiplayer.MultiplayerPeer == null) return;
        _liveSelfAccum += delta;
        _dirtyAccum += delta;
        if (_liveSelfAccum >= LiveSelfInterval)
        {
            _liveSelfAccum = 0;
            foreach (var (peer, s) in Sessions)
                if (peer != 1) RpcId(peer, MethodName.RpcLiveSelf, JsonSerializer.Serialize(LiveSelfSync.Build(s.Entity, (_hostBuffIcons ??= new BuffIcons(Content)).For)));
        }
        _hoangKimAccum += delta;
        if (_hoangKimAccum >= 1.0 && WorldBossSchedule is { } sched)
        {
            _hoangKimAccum = 0;
            Rpc(MethodName.RpcHoangKim, JsonSerializer.Serialize(sched.Remaining()));
        }
        if (_dirtyAccum >= DirtyCheckInterval)
        {
            _dirtyAccum = 0;
            ulong now = Time.GetTicksMsec();
            foreach (var (peer, s) in Sessions.ToList())
            {
                if (peer == 1) continue;
                var (major, minor) = PersistentSignature(s);
                var last = _lastPushedSignature.GetValueOrDefault(peer);
                if (last.Major == major && last.Minor == minor) continue;
                // Túi đồ / kỹ năng / cấp… đổi: đẩy ngay. Chỉ tiến trình, nhiệm vụ đổi (đếm quái mỗi lần giết): gom lại tối đa 1 lần / MinorPushInterval.
                if (last.Major == major && last.Major != null && (now - last.At) / 1000.0 < MinorPushInterval) continue;
                PushPlayerState(peer);
            }
        }
    }

    /// <summary>Khoảng tối thiểu giữa hai lần đẩy cả nhân vật khi chỉ tiến trình / nhiệm vụ đổi.</summary>
    public const double MinorPushInterval = 2.0;

    /// <summary>
    /// Chữ ký mọi thứ lưu được của nhân vật, bỏ máu/nội lực/vị trí, kinh nghiệm và bạc/vàng (đã đi theo trạng thái sống
    /// và snapshot). Major = túi đồ, kỹ năng, tiềm năng, cấp…; Minor = tiến trình + nhiệm vụ (đổi mỗi lần giết quái).
    /// Dùng JSON nên không sót trường mới thêm vào ProgressionState.
    /// </summary>
    private (string Major, string Minor) PersistentSignature(PlayerSession s)
    {
        var e = s.Entity;
        var inv = JsonSerializer.SerializeToNode(s.Inventory)!.AsObject();
        inv.Remove(nameof(Inventory.Silver));
        inv.Remove(nameof(Inventory.Gold));
        string major = JsonSerializer.Serialize(new
        {
            Inventory = inv, e.SkillLevels, e.Potentials, e.Level, e.SkillPoints,
            s.ZoneId, s.AutoCastSkillId, Dead = s.Death.IsDead, Companion = s.Companion != null, s.IsDebugTestMode,
            Dungeon = ActiveDungeon?.InstanceId, Stage = ActiveDungeon?.CurrentStageIndex, Done = ActiveDungeon?.IsCompleted,
        });
        string minor = JsonSerializer.Serialize(new { s.Progression, s.Quests });
        return (major.Length + ":" + major.GetHashCode(), minor.Length + ":" + minor.GetHashCode());
    }

    private LiveSelfDto? _lastLiveSelf;

    // ---- Máy khách tự giữ save của mình (mang nhân vật qua phòng người khác) ----
    public const double ClientSaveInterval = 15.0;
    private string _clientPlayerId = "";
    private CharacterSaveData? _clientLatestSave;
    private bool _clientSaveDirty;
    private double _clientSaveAccum;

    /// <summary>Máy khách: nhận bản nhân vật đầy đủ từ host, đánh dấu để ghi vào máy mình.</summary>
    internal void NoteClientSave(CharacterSaveData save, bool debugTest)
    {
        if (IsHost || debugTest || save.PlayerId != _clientPlayerId) return;
        _clientLatestSave = save;
        _clientSaveDirty = true;
    }

    public override void _Process(double delta)
    {
        if (IsHost || _clientLatestSave == null) return;
        _clientSaveAccum += delta;
        if (_clientSaveAccum < ClientSaveInterval) return;
        _clientSaveAccum = 0;
        WriteClientSave();
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest && !IsHost) WriteClientSave();
    }

    /// <summary>Ghi save mới nhất của mình (kèm kinh nghiệm/bạc/vị trí sống) vào thư mục save trên máy này.</summary>
    private void WriteClientSave()
    {
        if (IsHost || _clientLatestSave == null || (!_clientSaveDirty && _lastLiveSelf == null)) return;
        try
        {
            bool havePos = LocalMove.HasPosition;
            var data = CarriedSave.ForClientDisk(_clientLatestSave, _lastLiveSelf, havePos ? LocalMove.X : null, havePos ? LocalMove.Z : null);
            SaveSystem.SaveWithBackup(SaveRootDir, data);
            _clientSaveDirty = false;
        }
        catch (Exception ex) { GD.PushWarning($"[CarriedSave] Không ghi được save về máy: {ex.Message}"); }
    }
    private BuffIcons? _hostBuffIcons;
    /// <summary>Trạng thái sống mới nhất host gửi (client), null trên host.</summary>
    public LiveSelfDto? LastLiveSelf => _lastLiveSelf;

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.UnreliableOrdered)]
    private void RpcLiveSelf(string json)
    {
        if (IsHost) return;
        try
        {
            _lastLiveSelf = JsonSerializer.Deserialize<LiveSelfDto>(json);
            if (_lastLiveSelf != null && _mirrorSession != null) LiveSelfSync.Apply(_mirrorSession.Entity, _lastLiveSelf);
        }
        catch (Exception ex)
        {
            GD.PushWarning($"[CoopClientSync] Bỏ qua trạng thái sống lỗi: {ex.Message}");
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.UnreliableOrdered)]
    private void RpcHoangKim(string json)
    {
        if (IsHost) return;
        try
        {
            var list = JsonSerializer.Deserialize<List<HoangKimRemaining>>(json);
            if (list == null) return;
            ulong now = Time.GetTicksMsec();
            foreach (var r in list) _clientHoangKim[r.Slot] = (r.Seconds, r.Alive, now);
        }
        catch (Exception ex)
        {
            GD.PushWarning($"[CoopClientSync] Bỏ qua lịch Hoàng Kim lỗi: {ex.Message}");
        }
    }

    /// <summary>Client: thời gian còn lại của ô Hoàng Kim theo lịch host gửi (null nếu chưa nhận).</summary>
    public (long Remaining, bool Alive)? ClientHoangKimRemaining(int slot)
    {
        if (!_clientHoangKim.TryGetValue(slot, out var r)) return null;
        double left = r.Seconds - (Time.GetTicksMsec() - r.At) / 1000.0;
        return ((long)Math.Ceiling(Math.Max(0, left)), r.Alive);
    }
}
