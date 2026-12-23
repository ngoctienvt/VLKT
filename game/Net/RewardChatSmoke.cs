#if DEBUG
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using VLKT.Core;

namespace VLKT.Net;

/// <summary>Tạo thưởng thật (trả nhiệm vụ, hạ boss, hạ quái) để "ui-capture audit only=chat" chụp và kiểm khung chat.</summary>
public partial class CoopNetworkManager
{
    /// <summary>Trả về các lỗi tìm thấy; rỗng là đạt.</summary>
    internal List<string> RunRewardChatDemo()
    {
        var lines = new List<(string Sender, string Text)>();
        void Record(string sender, string text) => lines.Add((sender, text));
        OnChatMessage += Record;
        var errors = new List<string>();
        var s = Sessions[1];
        s.Entity.Invulnerable = true;

        var quest = Content.Quests.Values.OrderByDescending(q => q.RewardItems.Count).ThenByDescending(q => q.RewardGold).First();
        s.Quests.RemoveAll(q => q.QuestId == quest.Id);
        s.Quests.Add(new QuestProgress { QuestId = quest.Id, Completed = true });
        DoUiAction("turnin", quest.Id);
        CheckOnly("trả nhiệm vụ", $"Nhiệm vụ {quest.Title}: nhận ");

        var mapBoss = Mobs.Values.Select(m => m.entity).First(m => m.IsBoss && m.IsAlive && Content.DropTables.ContainsKey(m.DropTableId));
        KillBoss("boss bản đồ", mapBoss);
        // Boss thế giới có thêm bạc, đá và đồ theo bảng thưởng riêng, trả ở nhiều chỗ.
        string unit = Content.WorldBosses!.KillRewards.First(r => r.Value.Party != null && r.Value.KillerSilver > 0).Key;
        var worldBoss = new CombatEntity { Id = $"wb_{unit}_999999", UnitTypeId = unit, Name = "Boss Thế Giới Thử", IsBoss = true, Level = 90, X = s.Entity.X, Z = s.Entity.Z };
        _wbMobs.Add(worldBoss.Id);
        KillBoss("boss thế giới", worldBoss);

        var creep = Mobs.Values.Where(m => m.zoneId == "world" && !m.entity.IsBoss && !m.entity.IsElite && !m.entity.IsStaticDummy && m.entity.IsAlive).Select(m => m.entity).First();
        creep.CurrentHp = 0;
        HandleMobKilled(s, creep);
        if (lines.Any(l => l.Text.StartsWith($"Hạ {creep.Name}"))) errors.Add("quái thường không được báo tổng kết");
        lines.Clear();

        ReportWaveClear();
        OnChatMessage -= Record;
        BroadcastChatAll("[Phụ Bản]", "Đã vượt qua Tàng Kiếm ải 1! Hãy nhặt hết vật phẩm rồi đối thoại với Sứ Giả Chuyển Ải.");
        BroadcastChatAll(ChatFeed.EventSender, "[ Boss Thế Giới ] Như Hoa xuất hiện tại Phục Ngưu Sơn !");
        BroadcastChatAll(s.Entity.Name, "Đi boss [b]không[/b] mọi người?");
        ResultDrops = "Thất Tinh Long Uyên Kiếm, Thiên Thạch Tinh Thạch ×12, Bảo Rương Tử Quang Các ×3, Hoàng Kim Lệnh";
        return errors;

        void KillBoss(string what, CombatEntity boss)
        {
            boss.CurrentHp = 0;
            HandleMobKilled(s, boss);
            CheckOnly(what, $"Hạ {boss.Name}: nhận ");
        }

        void ReportWaveClear()
        {
            var run = new DungeonInstance(Content.Dungeons["tang_kiem"], 1);
            using (TrackRewards("Vượt Tàng Kiếm ải 1")) GrantStageClear(run, new[] { s }, s, "");
            CheckOnly("vượt ải", "Vượt Tàng Kiếm ải 1: nhận ");
        }

        void CheckOnly(string what, string prefix)
        {
            var rewards = lines.Where(l => l.Sender == ChatFeed.RewardSender).Select(l => l.Text).ToList();
            foreach (var line in rewards) GD.Print($"[RewardChat] {what} → {line}");
            if (rewards.Count != 1 || !rewards[0].StartsWith(prefix)) errors.Add($"{what}: cần đúng một dòng \"{prefix}...\", có {rewards.Count}");
            lines.Clear();
        }
    }
}
#endif
