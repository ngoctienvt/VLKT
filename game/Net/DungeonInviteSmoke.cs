#if DEBUG
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using VLKT.Core;
using VLKT.UI;

namespace VLKT.Net;

/// <summary>
/// Thử hỏi đồng ý vào phụ bản qua mạng thật: một tiến trình "dungeon-invite-smoke server" và ba tiến trình
/// "dungeon-invite-smoke role=a|b|c". Khách a đăng ký; b luôn bấm Đồng ý; c từ chối lần đầu rồi im lặng. Mã thoát 0 là đạt.
/// </summary>
public partial class CoopNetworkManager
{
    internal void RunDungeonInviteSmoke(string[] args)
    {
        SaveRootDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "vlkt-invite-" + Guid.NewGuid().ToString("N"));
        GetTree().CreateTimer(90).Timeout += () => { GD.Print("[InviteSmoke] TIMEOUT"); GetTree().Quit(2); };
        if (args.Contains("server")) RunDungeonInviteSmokeHost();
        else RunDungeonInviteSmokeClient(args.First(a => a.StartsWith("role=")).Substring(5), args.FirstOrDefault(a => a.StartsWith("shot="))?.Substring(5));
    }

    private async void RunDungeonInviteSmokeHost()
    {
        bool ok = true;
        void Check(string name, bool pass) { ok &= pass; GD.Print($"[InviteSmoke] {(pass ? "PASS" : "FAIL")} {name}"); }
        async Task Wait(double s) => await ToSignal(GetTree().CreateTimer(s), SceneTreeTimer.SignalName.Timeout);
        async Task Until(Func<bool> done, double max) { for (double t = 0; t < max && !done(); t += 0.1) await Wait(0.1); }
        PlayerSession? Role(string r) => Sessions.Values.FirstOrDefault(p => p.PlayerId == "invite_" + r);

        if (HostRoom(dedicated: true) != Error.Ok) { GetTree().Quit(3); return; }
        GD.Print("[InviteSmoke] listening");
        await Until(() => Role("a") != null && Role("b") != null && Role("c") != null, 40);
        if (Role("a") is not { } a || Role("b") is not { } b || Role("c") is not { } c) { GD.Print("[InviteSmoke] thiếu khách"); GetTree().Quit(4); return; }
        foreach (var p in new[] { a, b, c }) { p.Entity.Invulnerable = true; p.Entity.Level = 150; p.Entity.ChuyenSinh = 10; }
        b.Entity.ChuyenSinh = 4;
        a.IsDebugTestMode = false; // Test Nhanh luôn mở ở bậc cao nhất, không xét người thấp nhất.
        await Wait(1);

        GD.Print("[InviteSmoke] " + RequestDungeon(a.PeerId, "tang_kiem"));
        Check("chưa ai trả lời thì chưa mở", ActiveDungeon == null && _dungeonInvite != null);
        string twice = RequestDungeon(b.PeerId, "tang_kiem");
        Check($"đang hỏi thì không đăng ký chồng ({twice})", _dungeonInvite?.Initiator == a.PeerId);
        await Until(() => _dungeonInvite == null, 15);
        Check("đủ trả lời thì vào ngay, không chờ hết giờ", ActiveDungeon != null);
        Check("a và b vào, c ở lại", InDungeon(a) && InDungeon(b) && !InDungeon(c));
        Check($"không chọn thì theo người thấp nhất (CS{ActiveDungeon?.EffectiveChuyenSinh})", ActiveDungeon?.EffectiveChuyenSinh == 4);
        Check("c không thấy phụ bản", DungeonDtoFor(c) == null && DungeonDtoFor(b) != null);
        string busy = RequestDungeon(c.PeerId, "tang_kiem");
        Check($"c không mở đè được ({busy})", _dungeonInvite == null && InDungeon(a));
        ActionLeaveDungeon(c.PeerId);
        Check("c không đóng được phụ bản của đội", ActiveDungeon != null && InDungeon(a));
        ActiveDungeon!.MarkStageClearedPendingAdvance();
        PerformAdvanceToNextDungeonStage();
        Check("sang ải 2 không kéo c vào", ActiveDungeon.CurrentStageIndex == 1 && InDungeon(b) && !InDungeon(c));
        ActionLeaveDungeon(a.PeerId);
        await Wait(1);

        ulong start = Time.GetTicksMsec();
        GD.Print("[InviteSmoke] " + RequestDungeon(a.PeerId, "tang_kiem", chosenCs: 7));
        await Until(() => _dungeonInvite == null, 40);
        double waited = (Time.GetTicksMsec() - start) / 1000.0;
        Check($"c im lặng: vào sau 30 giây ({waited:0.0})", waited is > 28 and < 33 && InDungeon(a) && InDungeon(b) && !InDungeon(c));
        Check($"độ khó đã chọn được giữ (CS{ActiveDungeon?.EffectiveChuyenSinh})", ActiveDungeon?.EffectiveChuyenSinh == 7);
        ActionLeaveDungeon(a.PeerId);
        await Wait(1);

        RequestDungeon(a.PeerId, "tang_kiem");
        HandleDungeonInviteAnswer(a.PeerId, _dungeonInvite!.Id, false);
        Check("người đăng ký huỷ thì không ai vào", _dungeonInvite == null && ActiveDungeon == null);
        await Wait(1);
        GD.Print($"[InviteSmoke] {(ok ? "HOST PASS" : "HOST FAIL")}");
        GetTree().Quit(ok ? 0 : 1);
    }

    private void RunDungeonInviteSmokeClient(string role, string? shot)
    {
        async Task Wait(double s) => await ToSignal(GetTree().CreateTimer(s), SceneTreeTimer.SignalName.Timeout);
        IEnumerable<Button> Buttons(Node n) => n.GetChildren().SelectMany(c => c is Button b ? new[] { b } : Buttons(c));
        void Say(string m) => GD.Print($"[InviteSmoke] {role}: {m}");
        int round = 0;
        OnDungeonInviteStarted += async (id, from, dungeon, invited, mine) =>
        {
            int r = ++round;
            await Wait(1.5);
            if (r > 2) return;
            var buttons = Buttons(ConfirmDialog.Instance!).ToList();
            Say($"lượt {r} hộp thoại mở={ConfirmDialog.IsOpen} nút={string.Join("|", buttons.Select(b => b.Text + (b.Disabled ? "(khoá)" : "")))}");
            if (shot != null && r == 1) GetViewport().GetTexture().GetImage().SavePng(shot);
            if (mine) return;
            if (role == "b") buttons[0].EmitSignal(BaseButton.SignalName.Pressed);
            else if (r == 1) buttons[1].EmitSignal(BaseButton.SignalName.Pressed);
        };
        OnDungeonInviteEnded += async id => { await Wait(0.2); Say($"lời mời kết thúc, hộp thoại mở={ConfirmDialog.IsOpen}"); };
        Multiplayer.ServerDisconnected += () => GetTree().Quit(round >= 2 ? 0 : 1);
        Multiplayer.ConnectionFailed += () => GetTree().Quit(3);
        Multiplayer.ConnectedToServer += () => SendJoinHandshake("invite_" + role, "Khách " + role.ToUpperInvariant(), "con_lon", Content.Sects["con_lon"].Branches[0].Id, true);
        if (JoinRoom("127.0.0.1") != Error.Ok) GetTree().Quit(3);
    }
}
#endif
