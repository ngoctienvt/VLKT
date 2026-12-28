#if DEBUG
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using Godot;
using VLKT.Core;
using VLKT.Core.AutoPlay;

namespace VLKT;

public partial class MainController
{
    /// <summary>
    /// auto-sumon-smoke quests=20 speed=4 points=0 sect=thieu_lam branch=tuc_gia: để Auto tự làm Sư Môn trong thế giới thật
    /// rồi in số nhiệm vụ, số lần chết, số lần đứng im. Nhân vật thử được cho sức đánh vì không có trang bị.
    /// </summary>
    private void RunAutoSuMonSmoke(string[] args)
    {
        string Arg(string k, string d) => args.FirstOrDefault(a => a.StartsWith(k + "="))?[(k.Length + 1)..] ?? d;
        double Num(string k, double d) => double.Parse(Arg(k, d.ToString(CultureInfo.InvariantCulture)), CultureInfo.InvariantCulture);
        int quests = (int)Num("quests", 20);
        Net.SaveRootDir = Path.Combine(Path.GetTempPath(), "vlkt-autosumon-" + Guid.NewGuid().ToString("N"));
        string sect = Arg("sect", "thieu_lam");
        var s = PrepareHost("autosumon", "TuLamSuMon", sect, Arg("branch", Content.Sects[sect].Branches[0].Id), false, solo: true)!;
        LoadWorldFor(s);
        EnterWorld(s);
        s.Entity.Level = (int)Num("level", 60);
        s.Entity.BaseStats.MaxHp += Num("hp", 2_000_000);
        s.Entity.BaseStats.NgoaiCong += Num("attack", 200_000);
        s.Entity.BaseStats.NoiKich += Num("attack", 200_000);
        s.Entity.BaseStats.MaxMp += Num("mp", 500_000);
        s.Entity.CurrentHp = s.Entity.GetEffectiveStats().MaxHp;
        s.Entity.CurrentMp = s.Entity.GetEffectiveStats().MaxMp;
        s.Progression.Repeatable.TanThuStage = TanThuRules.FinalStage;
        s.Progression.Repeatable.SuMonPoints = (int)Num("points", 0);
        foreach (var id in Content.Sects[sect].Branches.First(b => b.Id == s.Entity.Branch).SkillIds.Take((int)Num("skills", 12)))
            s.Entity.SkillLevels[id] = 1;
        Engine.TimeScale = Num("speed", 4);
        if (args.Contains("controls"))
        {
            RunAutoOffSmoke(s);
            return;
        }
        if (args.Contains("sweep")) s.AutoPlay.SuMonChoice = SuMonChoice.SweepOnly;
        s.AutoPlay.AutoPullAoe = !args.Contains("nopull");
        // auto-sumon-smoke datau selector=12 (quái), 74 (NPC), 0 (nhận mới).
        if (args.Contains("datau"))
        {
            var q = s.Progression.Repeatable;
            q.DaTauSelector = (int)Num("selector", 0);
            q.DaTauPoints = (int)Num("points", 0);
            int goal = q.DaTauPoints + quests;
            double began = AutoPlay.NowSeconds;
            AutoPlay.StartTask(AutoTaskKind.DaTau);
            var probe = new Timer { WaitTime = 0.5, Autostart = true };
            AddChild(probe);
            string previous = "";
            probe.Timeout += () =>
            {
                string step = $"{q.DaTauSelector} {AutoPlay.DaTau.Status} điểm={q.DaTauPoints}";
                if (step != previous) GD.Print($"[AUTODATAU] {step} ({s.Entity.X:F0},{s.Entity.Z:F0})");
                previous = step;
                bool pass = q.DaTauPoints >= goal;
                if (!pass && AutoPlay.ActiveTask == AutoTaskKind.DaTau && AutoPlay.NowSeconds - began < Num("limit", 600)) return;
                GD.Print($"[AUTODATAU] {(pass ? "PASS" : "FAIL")} {step}");
                probe.Stop();
                GetTree().Quit(pass ? 0 : 1);
            };
            return;
        }
        AutoPlay.StartTask(AutoTaskKind.SuMon);
        if (args.Contains("pulloff"))
            GetTree().CreateTimer(15).Timeout += () =>
            {
                var button = GetTree().Root.FindChildren("*", "Button", true, false).OfType<Button>().First(x => x.Text == "Gom quái: Bật" && x.IsVisibleInTree());
                button.EmitSignal(BaseButton.SignalName.Pressed);
            };

        double start = AutoPlay.NowSeconds, lastChange = start, limit = Num("limit", 7200);
        string last = "";
        int stuck = 0, pulls = 0;
        double shown = 0;
        bool shot = false;
        var stage = AutoPullStage.None;
        var timer = new Timer { WaitTime = 0.5, Autostart = true };
        AddChild(timer);
        timer.Timeout += () =>
        {
            var task = AutoPlay.SuMon;
            double now = AutoPlay.NowSeconds;
            string sign = $"{task.Status}|{s.Entity.X:F0}|{s.Entity.Z:F0}|{s.Progression.Repeatable.SuMonRemaining}|{task.Completed}|{AutoPlay.State.Log.Entries.LastOrDefault(e => e.Result == "đã tung")?.TimeSeconds}|{task.Completed}";
            if (AutoPlay.State.Pull.Stage != stage && (stage = AutoPlay.State.Pull.Stage) == AutoPullStage.Gather) pulls++;
            if (sign.Split('|')[^1] != last.Split('|')[^1])
                GD.Print($"[AUTOSUMON] {now - start:F0}s xong={task.Completed} chết={task.DeathCount} hủy={task.CancelCount} gom={pulls} máu={100 * s.Entity.CurrentHp / s.Entity.GetEffectiveStats().MaxHp:F0}% {task.Status}");
            if (args.Contains("shot") && !shot && AutoPlay.Stats.Seconds(now) > 45)
            {
                GD.Print($"[AUTOSUMON] nút gom quái: {AutoPlay.PullOn}");
                shot = true;
                GetViewport().GetTexture().GetImage().SavePng(ProjectSettings.GlobalizePath("res://") + "../_tmp/auto-status.png");
            }
            if (task.Status.StartsWith("Nghỉ")) lastChange = now;   // nghỉ hồi máu là đúng việc, không phải kẹt
            if (args.Contains("log"))
                foreach (var e in AutoPlay.State.Log.Entries.Where(e => e.TimeSeconds > shown)) GD.Print($"[AUTOLOG] {e.TimeSeconds:F1} {e.Action}: {e.Reason} [{e.Result}]");
            shown = now;
            if (sign != last) (last, lastChange) = (sign, now);
            else if (now - lastChange > 30)
            {
                stuck++;
                lastChange = now;
                GD.Print($"[AUTOSUMON] ĐỨNG IM 30s: {task.Status} sảnh={Hud.IsLobbyVisible} npc={Ui.Windows.IsOpen("npc")} sống={s.Entity.IsAlive} zone={s.ZoneId} ({s.Entity.X:F0},{s.Entity.Z:F0}) " +
                    string.Join(" / ", AutoPlay.State.Log.Entries.TakeLast(4).Select(e => $"{e.Action}: {e.Reason} [{e.Result}]")));
            }
            bool off = AutoPlay.ActiveTask != AutoTaskKind.SuMon;
            if (task.Completed < quests && !off && now - start < limit && stuck < 2) return;
            bool pass = task.Completed >= quests && stuck == 0;
            GD.Print($"[AUTOSUMON] {(pass ? "PASS" : "FAIL")} xong={task.Completed}/{quests} chết={task.DeathCount} hủy={task.CancelCount} đứng im={stuck} gom={pulls} còn={s.Progression.Repeatable.SuMonRemaining} TB trúng={AutoPlay.State.Pull.AverageHits:F1} "
                + $"trong {now - start:F0}s, {task.Completed * 3600 / Math.Max(1, now - start):F1} nhiệm vụ/giờ, tắt giữa chừng={off}");
            var cost = AutoPlay.TickCost.Select(c => c.Ms).OrderBy(m => m).ToList();
            var crowded = AutoPlay.TickCost.Where(c => c.Mobs >= 48).Select(c => c.Ms).DefaultIfEmpty().Average();
            if (cost.Count > 0) GD.Print($"[AUTOSUMON] mỗi nhịp: giữa {cost[cost.Count / 2]:F2} ms, 99% dưới {cost[(int)(cost.Count * 0.99)]:F2} ms, đông từ 48 quái {crowded:F2} ms ({cost.Count} nhịp)");
            timer.Stop();
            GetTree().Quit(pass ? 0 : 1);
        };
    }

    // auto-sumon-smoke controls speed=1
    private async void RunAutoOffSmoke(VLKT.Net.PlayerSession s)
    {
        try
        {
            var boss = Net.Mobs.Values.First(m => m.entity.Id.StartsWith("wb_n088_")).entity;
            string key = "M_" + boss.Id;
            s.Entity.Invulnerable = true;
            s.Entity.X = boss.X + 6;
            s.Entity.Z = boss.Z;
            s.Entity.CurrentHp *= 0.2;
            s.Entity.CurrentMp *= 0.2;
            s.Inventory.AddItem("pot_hp_1", 2);
            s.Inventory.AddItem("pot_mp_1", 2);
            int hp = s.Inventory.CountOf("pot_hp_1"), mp = s.Inventory.CountOf("pot_mp_1");
            await ToSignal(GetTree().CreateTimer(2), SceneTreeTimer.SignalName.Timeout);
            bool drinks = s.AutoPlay.Tier == AutoPlayTier.Off && s.Inventory.CountOf("pot_hp_1") == hp - 1
                && s.Inventory.CountOf("pot_mp_1") == mp - 1 && s.AutoAttackTargetMobId == "";
            Wc3Cam.SnapToTarget();
            void Click(MouseButton button)
            {
                var point = Wc3Cam.Camera.UnprojectPosition(_actorNodes[key].GlobalPosition);
                _UnhandledInput(new InputEventMouseButton { ButtonIndex = button, Pressed = true, Position = point });
                Hud.NewHud!.Refresh(s, force: true);
            }
            Click(MouseButton.Left);
            bool left = SelectedEntityId == key && Hud.NewHud!.BossInfo.Visible;
            Click(MouseButton.Right);
            bool right = SelectedEntityId == key && !Hud.NewHud!.BossInfo.Visible && s.AutoAttackTargetMobId == boss.Id;
            GD.Print($"[AutoOff] potions={drinks} left={left} right={right}");
            GetTree().Quit(drinks && left && right ? 0 : 1);
        }
        catch (Exception e) { GD.Print($"[AutoOff] FAIL {e}"); GetTree().Quit(1); }
    }

    private static readonly string FollowSmokeId = "followsmoke_" + Guid.NewGuid().ToString("N")[..8];

    /// <summary>
    /// Hai máy: "auto-follow-smoke host" và "auto-follow-smoke join" (cùng VLKT_PORT). Một bên tự làm Sư Môn khắp bản đồ,
    /// bên kia (follower=host|join, mặc định join) theo sau; bên theo in tỉ lệ thời gian ở gần và lần xa lâu nhất.
    /// </summary>
    private void RunAutoFollowSmoke(string[] args)
    {
        string Arg(string k, string d) => args.FirstOrDefault(a => a.StartsWith(k + "="))?[(k.Length + 1)..] ?? d;
        double Num(string k, double d) => double.Parse(Arg(k, d.ToString(CultureInfo.InvariantCulture)), CultureInfo.InvariantCulture);
        bool host = args.Contains("host");
        bool follower = Arg("follower", "join") == (host ? "host" : "join");
        Net.SaveRootDir = Path.Combine(Path.GetTempPath(), "vlkt-autofollow-" + Guid.NewGuid().ToString("N"));
        if (host) Engine.TimeScale = Num("speed", 4);
        const string sect = "thieu_lam";
        if (host)
        {
            var s = PrepareHost("followhost", "ChuPhong", sect, Content.Sects[sect].Branches[0].Id, false)!;
            LoadWorldFor(s);
            EnterWorld(s);
        }
        else
        {
            BeginJoin("127.0.0.1", FollowSmokeId, "KhachTheo", sect, Content.Sects[sect].Branches[0].Id, true, 40, session =>
            {
                LoadWorldFor(session);
                EnterWorld(session);
                Engine.TimeScale = Num("speed", 4);
            }, message => { GD.Print($"[AUTOFOLLOW] không vào được phòng: {message}"); GetTree().Quit(2); });
        }

        Net.OnUiActionResult += r => GD.Print($"[AUTOFOLLOW] trả lời {r.Key}: {r.Message}");
        // Cấu hình Auto của khách nằm trong user://, không theo SaveRootDir: xoá để lượt sau không đọc lại.
        if (!host) TreeExiting += () => File.Delete(ProjectSettings.GlobalizePath($"user://autoplay/{FollowSmokeId}.json"));
        var boosted = new System.Collections.Generic.HashSet<long>();
        bool started = false;
        double start = 0, samples = 0, together = 0, near = 0, mid = 0, apartSince = -1, longestApart = 0, limit = Num("limit", 180), shown = 0;
        int fights = 0;
        ulong lastMs = 0;
        var timer = new Timer { WaitTime = 0.5, Autostart = true };
        AddChild(timer);
        timer.Timeout += () =>
        {
            double now = AutoPlay.NowSeconds;
            ulong ms = Time.GetTicksMsec();
            if (ms - lastMs > 1000 && lastMs > 0) GD.Print($"[AUTOFOLLOW] máy này khựng {(ms - lastMs) / 1000.0:F1}s lúc {now:F0}s");
            lastMs = ms;
            if (host)
                foreach (var (peer, p) in Net.Sessions)
                    if (boosted.Add(peer))
                    {
                        p.Entity.Level = 60;
                        p.Entity.BaseStats.MaxHp += 2_000_000;
                        p.Entity.BaseStats.MaxMp += 500_000;
                        p.Entity.BaseStats.NgoaiCong += Num("attack", 3000);
                        p.Entity.CurrentHp = p.Entity.GetEffectiveStats().MaxHp;
                        p.Entity.CurrentMp = p.Entity.GetEffectiveStats().MaxMp;
                        p.Progression.Repeatable.TanThuStage = TanThuRules.FinalStage;
                        foreach (var id in Content.Sects[sect].Branches[0].SkillIds.Take(12)) p.Entity.SkillLevels[id] = 1;
                    }
            var me = Net.LocalSession;
            var mates = me == null ? null : Net.LocalMates().Mates;
            if (mates is not { Count: > 0 }) return;
            var (leadId, lead) = mates.First();
            if (!started)
            {
                started = true;
                start = now;
                if (follower) PickFollow(lead.Name);
                else { me!.AutoPlay.SuMonChoice = SuMonChoice.SweepOnly; AutoPlay.StartTask(AutoTaskKind.SuMon); }
                return;
            }
            if (follower)
            {
                double d = double.Hypot(lead.X - me!.Entity.X, lead.Z - me.Entity.Z);
                samples++;
                if (d <= 10) near++;
                if (d <= 20) mid++;
                if (d <= 60) { apartSince = -1; together++; }
                else { if (apartSince < 0) apartSince = now; longestApart = Math.Max(longestApart, now - apartSince); }
                foreach (var e in AutoPlay.State.Log.Entries.Where(e => e.TimeSeconds > shown))
                {
                    if (e.Result == "đã tung" || e.Action.StartsWith("Đánh ")) fights++;
                    if (args.Contains("log")) GD.Print($"[AUTOLOG] {e.TimeSeconds:F1} d={d:F0} {e.Action}: {e.Reason} [{e.Result}]");
                }
                shown = now;
            }
            bool off = follower && !AutoPlay.IsFollowing(leadId) && now - start > 60;
            if (now - start < limit && !off) return;
            timer.Stop();
            if (!follower)
            {
                GD.Print($"[AUTOFOLLOW] người dẫn xong {AutoPlay.SuMon.Completed} nhiệm vụ");
                GetTree().CreateTimer(20).Timeout += () => GetTree().Quit(0);
                return;
            }
            bool pass = !off && mid / Math.Max(1, together) >= 0.7 && longestApart <= 30 && fights > 0;
            GD.Print($"[AUTOFOLLOW] {(pass ? "PASS" : "FAIL")} trong 10m={near / samples:P0} trong 20m={mid / samples:P0} (khi cùng vùng {mid / Math.Max(1, together):P0}) xa>60m lâu nhất={longestApart:F0}s "
                + $"đi xe={AutoPlay.Follow.Trips} lượt đánh={fights} tắt giữa chừng={off} cuối: {AutoPlay.Follow.Status}");
            GetTree().Quit(pass ? 0 : 1);
        };
    }

    /// <summary>Chọn tên đồng đội trong ô chế độ của bảng trạng thái, đúng như người chơi.</summary>
    private void PickFollow(string name)
    {
        var picker = GetTree().Root.FindChildren("*", "OptionButton", true, false).OfType<UI.AutoModePicker>().First();
        picker.Refresh(AutoPlay);
        int at = Enumerable.Range(0, picker.ItemCount).First(i => picker.GetItemText(i) == "Theo " + name);
        GD.Print($"[AUTOFOLLOW] chọn: {string.Join(" | ", Enumerable.Range(0, picker.ItemCount).Select(picker.GetItemText))}");
        picker.EmitSignal(OptionButton.SignalName.ItemSelected, at);
        if (!OS.GetCmdlineUserArgs().Contains("shot")) return;
        GetTree().CreateTimer(14).Timeout += () => picker.ShowPopup();
        GetTree().CreateTimer(15).Timeout += () =>
        {
            GetViewport().GetTexture().GetImage().SavePng(ProjectSettings.GlobalizePath("res://") + "../_tmp/auto-mode.png");
            picker.GetPopup().Hide();
        };
    }
}
#endif
