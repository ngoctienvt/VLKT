using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using VLKT.Core.AutoPlay;
using VLKT.Net;
using VLKT.UI;

namespace VLKT.AutoPlay;

/// <summary>Một dòng trong ô chọn chế độ; <c>LeaderId</c> chỉ có khi theo đồng đội.</summary>
public sealed record AutoMode(AutoTaskKind Kind, string LeaderId, string Name)
{
    public string Label => Kind switch
    {
        AutoTaskKind.DaTau => "Tự làm Dã Tẩu",
        AutoTaskKind.SuMon => "Tự làm Sư Môn",
        AutoTaskKind.Follow => $"Theo {Name}",
        _ => "Luyện tại chỗ",
    };
}

/// <summary>Theo đồng đội: xin host cho theo, rồi đưa tình trạng người dẫn vào việc Auto đang làm.</summary>
public partial class AutoPlayDriver
{
    public FollowAutoTask Follow { get; } = new();
    /// <summary>Mã nhân vật của người đang theo; rỗng = không theo ai.</summary>
    public string LeaderId { get; private set; } = "";
    private string _leaderName = "", _askedLeaderId = "", _askedLeaderName = "";

    public bool IsFollowing(string entityId) => ActiveTask == AutoTaskKind.Follow && LeaderId == entityId;

    /// <summary>Nút ở khung đồng đội: theo người này, hoặc thôi theo nếu đang theo.</summary>
    public void ToggleFollow(string entityId, string name)
    {
        if (IsFollowing(entityId)) { StopTask(); return; }
        (_askedLeaderId, _askedLeaderName) = (entityId, name);
        _main.Net.DoUiAction(FollowAutoTask.SetAction, entityId);
    }

    /// <summary>Các chế độ chọn được lúc này: các việc riêng, rồi từng đồng đội trong phòng.</summary>
    public IReadOnlyList<AutoMode> Modes()
    {
        var list = new List<AutoMode> { new(AutoTaskKind.Stay, "", ""), new(AutoTaskKind.SuMon, "", ""), new(AutoTaskKind.DaTau, "", "") };
        foreach (var (id, m) in _main.Net.LocalMates().Mates.OrderBy(p => p.Value.Name).ThenBy(p => p.Key))
            list.Add(new(AutoTaskKind.Follow, id, m.Name));
        // Người dẫn vừa rời phòng: Auto còn chờ một lúc nên vẫn phải hiện đúng tên.
        if (LeaderId.Length > 0 && list.All(m => m.LeaderId != LeaderId)) list.Add(new(AutoTaskKind.Follow, LeaderId, _leaderName));
        return list;
    }

    public int CurrentModeIndex(IReadOnlyList<AutoMode> modes)
    {
        for (int i = 0; i < modes.Count; i++)
            if (modes[i].Kind == Config.Task && modes[i].LeaderId == LeaderId) return i;
        return 0;
    }

    /// <summary>Đang treo máy thì chuyển việc ngay; chưa bật thì nhớ cho lần bật sau. Chọn tên đồng đội thì theo luôn.</summary>
    public void SelectMode(AutoMode mode)
    {
        if (mode.Kind == AutoTaskKind.Follow)
        {
            if (!IsFollowing(mode.LeaderId)) ToggleFollow(mode.LeaderId, mode.Name);
        }
        else if (Config.Tier == AutoPlayTier.Afk) StartTask(mode.Kind);
        else
        {
            Config.Task = mode.Kind;
            SaveConfig();
        }
    }

    private void OnFollowActionResult(UiActionResult r)
    {
        switch (r.Key)
        {
            case FollowAutoTask.SetAction + ".ok" when _askedLeaderId.Length > 0:
                (LeaderId, _leaderName, _askedLeaderId) = (_askedLeaderId, _askedLeaderName, "");
                Follow.Reset();
                StartTask(AutoTaskKind.Follow);
                break;
            case FollowAutoTask.SetAction + ".fail":
                _askedLeaderId = "";
                break;
            case FollowAutoTask.GoAction + ".ok" or FollowAutoTask.GoAction + ".fail":
                Follow.OnGoResult(r.Ok, NowSeconds);
                break;
        }
    }

    /// <summary>Người dẫn chỉ có ý nghĩa trong lúc đang theo: tắt Auto hay đổi việc thì quên luôn.</summary>
    private void EndFollow(PlayerSession s)
    {
        if (s.AutoPlay.Task == AutoTaskKind.Follow) s.AutoPlay.Task = AutoTaskKind.Stay;
        if (LeaderId.Length == 0) return;
        LeaderId = "";
        _main.Net.DoUiAction(FollowAutoTask.SetAction, "");
    }

    private void PrepareFollow()
    {
        var (mates, selfInDungeon) = _main.Net.LocalMates();
        var m = mates.GetValueOrDefault(LeaderId);
        Follow.World = new(m == null ? null : new FollowLeader(LeaderId, m.Name, m.X, m.Z)
        {
            TargetId = m.Target, HpPct = m.HpPct, Alive = m.Alive, Busy = m.Busy, InDungeon = m.Dungeon,
            Destination = m.Dest is { Length: 2 } to ? (to[0], to[1]) : null,
        }, selfInDungeon);
        State.Task = Follow;
    }
}
