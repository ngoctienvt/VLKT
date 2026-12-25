using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using VLKT.Core;

namespace VLKT.Net;

/// <summary>Đăng ký phụ bản khi phòng có nhiều người: hỏi từng người, ai đồng ý trong 30 giây mới được đưa vào chung.</summary>
public partial class CoopNetworkManager
{
    /// <summary>Mã lời mời, người đăng ký, tên phụ bản, số người được mời, máy này có phải người đăng ký không.</summary>
    public event Action<int, string, string, int, bool>? OnDungeonInviteStarted;
    /// <summary>Mã lời mời, số người đã đồng ý, số người chưa trả lời.</summary>
    public event Action<int, int, int>? OnDungeonInviteUpdated;
    public event Action<int>? OnDungeonInviteEnded;

    private DungeonInvite? _dungeonInvite;
    private int _dungeonInviteId;

    /// <summary>Người (theo mã nhân vật, để vào lại phòng vẫn nhận ra) thuộc lượt phụ bản đang mở.</summary>
    private readonly HashSet<string> _dungeonMembers = new();

    private bool IsDungeonMember(PlayerSession s) => ActiveDungeon != null && _dungeonMembers.Contains(s.PlayerId);

    /// <summary>Có hiện bảng kết quả cho máy này không. Máy chủ phòng độc lập không có nhân vật vẫn nhận sự kiện.</summary>
    private bool SeesDungeonResult(long peer) => Sessions.TryGetValue(peer, out var s) ? IsDungeonMember(s) : peer == 1;

    private DungeonStateDto? DungeonDtoFor(PlayerSession s) => IsDungeonMember(s) ? BuildDungeonDto(ActiveDungeon!) : null;

    /// <summary>Đăng ký vào phụ bản: chơi một mình thì vào ngay, có người khác trong phòng thì hỏi họ trước.</summary>
    public string RequestDungeon(long peerId, string dungeonId, int startStageIndex = 0, int chosenCs = DungeonDifficulty.Auto)
    {
        if (!Sessions.TryGetValue(peerId, out var s)) return "Không có phiên.";
        if (!Content.Dungeons.TryGetValue(dungeonId, out var def)) return "Không tìm thấy phụ bản.";
        if (def.OpenZone) return EnterOpenZone(s, def);
        if (_dungeonInvite is { } open)
            return $"Đang chờ trả lời lời mời vào {DungeonName(open.DungeonId)}, còn {Math.Ceiling(open.Remaining):0} giây.";
        if (ActiveDungeon is { IsCompleted: false, IsFailed: false } && !InDungeon(s) && Sessions.Values.Any(InDungeon))
            return $"Đồng đội đang ở trong {ActiveDungeon.Def.Name}, hãy chờ họ ra rồi đăng ký.";

        chosenCs = DungeonDifficulty.Resolve(def, chosenCs, s.Entity.ChuyenSinh, s.IsDebugTestMode);
        if (PrepareDungeon(s, def, new[] { s }, startStageIndex, chosenCs, out _) is { } refusal) return refusal;
        if (NeedsMatThatToken(s, def) && SuMonRules.MatThatRefusal(BuildRepeatableEnv(s)) is { } noToken) return noToken;

        // Yêu Tháp đòi cả đội đủ chuyển sinh: người chưa đủ thì không mời.
        var invited = Sessions.Values
            .Where(p => p != s && (s.IsDebugTestMode || !def.ResumesProgress || p.Entity.ChuyenSinh >= def.ReqChuyenSinh))
            .Select(p => p.PeerId).ToList();
        if (invited.Count == 0) return StartDungeon(s, def, new[] { s }, startStageIndex, chosenCs);

        var invite = _dungeonInvite = new DungeonInvite(++_dungeonInviteId, dungeonId, startStageIndex, peerId, invited, chosenCs);
        // Người được mời phải thấy độ khó trước khi đồng ý: nó có thể cao hơn bậc của họ.
        string label = chosenCs == DungeonDifficulty.Auto ? def.Name : $"{def.Name} (độ khó Chuyển Sinh {chosenCs})";
        BroadcastChatAll("[Phụ Bản]", $"{s.Entity.Name} đăng ký vào {label}. Ai muốn đi cùng hãy bấm Đồng ý trong {DungeonInvite.WaitSeconds:0} giây.");
        foreach (long peer in invite.Invited.Prepend(peerId))
        {
            if (peer == 1) RpcDungeonInviteStart(invite.Id, s.Entity.Name, label, invited.Count, peer == peerId);
            else RpcId(peer, MethodName.RpcDungeonInviteStart, invite.Id, s.Entity.Name, label, invited.Count, peer == peerId);
        }
        return $"Đã mời đồng đội vào {label}, chờ tối đa {DungeonInvite.WaitSeconds:0} giây.";
    }

    private string DungeonName(string id) => Content.Dungeons.GetValueOrDefault(id)?.Name ?? id;

    public void SendDungeonInviteAnswer(int inviteId, bool agree)
    {
        if (IsHost) HandleDungeonInviteAnswer(1, inviteId, agree);
        else RpcId(1, MethodName.RpcAnswerDungeonInvite, inviteId, agree);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RpcAnswerDungeonInvite(int inviteId, bool agree)
    {
        if (IsHost) HandleDungeonInviteAnswer(Multiplayer.GetRemoteSenderId(), inviteId, agree);
    }

    private void HandleDungeonInviteAnswer(long peerId, int inviteId, bool agree)
    {
        if (_dungeonInvite is not { } invite || invite.Id != inviteId || !invite.CanAnswer(peerId, agree)) return;
        string who = Sessions.TryGetValue(peerId, out var s) ? s.Entity.Name : $"Người chơi {peerId}";
        string name = DungeonName(invite.DungeonId);
        BroadcastChatAll("[Phụ Bản]", peerId == invite.Initiator ? $"{who} đã huỷ đăng ký vào {name}."
            : agree ? $"{who} đồng ý vào {name}." : $"{who} không vào {name}.");
        ResolveDungeonInvite(invite, invite.Answer(peerId, agree));
    }

    private void HandlePeerDisconnectDuringDungeonInvite(long peerId)
    {
        if (_dungeonInvite is { } invite) ResolveDungeonInvite(invite, invite.Leave(peerId));
    }

    private void TickDungeonInvite(double delta)
    {
        if (_dungeonInvite is { } invite && invite.Tick(delta) is var outcome && outcome != DungeonInvite.Outcome.Pending)
            ResolveDungeonInvite(invite, outcome);
    }

    private void ResolveDungeonInvite(DungeonInvite invite, DungeonInvite.Outcome outcome)
    {
        bool remote = Multiplayer.MultiplayerPeer != null && Multiplayer.GetPeers().Length > 0;
        if (outcome == DungeonInvite.Outcome.Pending)
        {
            OnDungeonInviteUpdated?.Invoke(invite.Id, invite.Agreed, invite.Waiting);
            if (remote) Rpc(MethodName.RpcDungeonInviteUpdate, invite.Id, invite.Agreed, invite.Waiting);
            return;
        }
        _dungeonInvite = null;
        OnDungeonInviteEnded?.Invoke(invite.Id);
        if (remote) Rpc(MethodName.RpcDungeonInviteEnd, invite.Id);
        if (outcome == DungeonInvite.Outcome.Cancelled || !Sessions.TryGetValue(invite.Initiator, out var s)
            || !Content.Dungeons.TryGetValue(invite.DungeonId, out var def)) return;
        if (s.Death.IsDead)
        {
            BroadcastChatAll("[Phụ Bản]", $"{s.Entity.Name} đang trọng thương, huỷ đăng ký vào {def.Name}.");
            return;
        }
        var goers = invite.Goers.Select(p => Sessions.GetValueOrDefault(p)).OfType<PlayerSession>().ToList();
        SendSystemMsgToPeer(s.PeerId, StartDungeon(s, def, goers, invite.StartStage, invite.ChosenCs));
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RpcDungeonInviteStart(int inviteId, string initiator, string dungeonName, int invited, bool mine)
        => OnDungeonInviteStarted?.Invoke(inviteId, initiator, dungeonName, invited, mine);

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RpcDungeonInviteUpdate(int inviteId, int agreed, int waiting) => OnDungeonInviteUpdated?.Invoke(inviteId, agreed, waiting);

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RpcDungeonInviteEnd(int inviteId) => OnDungeonInviteEnded?.Invoke(inviteId);
}
