using System;
using Godot;
using VLKT.Core;
using VLKT.UI;

namespace VLKT;

/// <summary>Hộp thoại hỏi đồng ý vào phụ bản. Đồng hồ ở đây chỉ để hiển thị; chủ phòng quyết định lúc bắt đầu.</summary>
public partial class MainController
{
    private int _inviteId = -1, _inviteSeconds, _inviteAgreed, _inviteWaiting;
    private bool _inviteMine;
    private string _inviteFrom = "", _inviteDungeon = "";

    private string InvitePrompt() => _inviteMine
        ? $"Đang chờ đồng đội trả lời để vào {_inviteDungeon}.\nĐã đồng ý {_inviteAgreed}, chưa trả lời {_inviteWaiting}.\nCòn {_inviteSeconds} giây, hết giờ sẽ vào với người đã đồng ý."
        : $"{_inviteFrom} đăng ký vào {_inviteDungeon}.\nBạn có muốn vào cùng không?\nCòn {_inviteSeconds} giây, không trả lời thì ở lại.";

    private void InstallDungeonInvite()
    {
        var clock = new Godot.Timer { Name = "DungeonInviteClock", WaitTime = 1.0 };
        AddChild(clock);
        void Forget() { _inviteId = -1; clock.Stop(); }
        clock.Timeout += () =>
        {
            _inviteSeconds = Math.Max(0, _inviteSeconds - 1);
            ConfirmDialog.UpdatePrompt(InvitePrompt());
        };
        Net.OnDungeonInviteStarted += (id, from, dungeon, invited, mine) =>
        {
            (_inviteId, _inviteFrom, _inviteDungeon, _inviteMine) = (id, from, dungeon, mine);
            (_inviteAgreed, _inviteWaiting, _inviteSeconds) = (0, invited, (int)DungeonInvite.WaitSeconds);
            clock.Start();
            // Bấm nút xong hộp thoại đã đóng: quên lời mời để không ghi đè hộp thoại khác mở sau đó.
            ConfirmDialog.Ask(InvitePrompt(),
                onYes: () => { Forget(); Net.SendDungeonInviteAnswer(id, true); },
                yesText: mine ? "Đang chờ..." : "Đồng ý",
                onNo: () => { Forget(); Net.SendDungeonInviteAnswer(id, false); },
                noText: mine ? "Huỷ đăng ký" : "Từ chối",
                clickOnly: true);
            if (mine) ConfirmDialog.UpdatePrompt(InvitePrompt(), yesDisabled: true);
        };
        Net.OnDungeonInviteUpdated += (id, agreed, waiting) =>
        {
            if (id != _inviteId) return;
            (_inviteAgreed, _inviteWaiting) = (agreed, waiting);
            ConfirmDialog.UpdatePrompt(InvitePrompt());
        };
        Net.OnDungeonInviteEnded += id =>
        {
            if (id != _inviteId) return;
            Forget();
            ConfirmDialog.CloseIfOpen();
        };
    }
}
