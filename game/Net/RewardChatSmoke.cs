#if DEBUG
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using VLKT.Core;

namespace VLKT.Net;

/// <summary>Tạo thưởng thật (hạ boss, hạ quái, vượt ải) để "ui-capture audit only=chat" chụp và kiểm khung chat.</summary>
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

        // Mở rộng: Tinh Anh sự kiện có 20% cho Hồi Sinh Đan, rương ẩn luôn cho 1 viên.
        int Pills() => s.Inventory.CountOf(DeathRules.ReviveItemId);
        int kills = 0, pills = Pills();
        for (; kills < 200 && Pills() == pills; kills++)
            HandleMobKilled(s, new CombatEntity { Id = $"elite_demo_{kills}", UnitTypeId = "n0DY", Name = "★ Tinh Anh Thử", IsElite = true, Level = 90, X = s.Entity.X, Z = s.Entity.Z });
        GD.Print($"[RevivePill] Tinh Anh cho đan sau {kills} con");
        if (Pills() != pills + 1) errors.Add("Tinh Anh sự kiện không cho Hồi Sinh Đan");
        ClaimDiscovery(s, new DiscoverySpot("demo_ruong", "bien_kinh", DiscoverySpot.Chest, "Rương ẩn thử", s.Entity.X, s.Entity.Z, null));
        GD.Print($"[RevivePill] {string.Join(" | ", lines.TakeLast(2).Select(l => l.Text))}");
        if (Pills() != pills + 2) errors.Add("Rương ẩn không cho Hồi Sinh Đan");
        lines.Clear();

        const string summonUnit = "n0DY";
        KillBoss("boss triệu hồi", new CombatEntity { Id = "summon_demo", UnitTypeId = summonUnit, Name = "Boss Triệu Hồi Thử", IsBoss = true, Level = 90,
            DropTableId = Content.Sandbox!.Units[summonUnit].DropTableId, X = s.Entity.X, Z = s.Entity.Z });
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
        ResultRewards = [.. Content.DropTables["drop_tl_sub_co_quan"].Entries.Select(e => e.ItemId).Distinct().Where(Content.Items.ContainsKey)
                .Select((id, i) => new RewardEntry(id, Content.Items[id].Name, i + 1, Dropped: i % 4 == 3))];
        var run = new DungeonDamageMeter();
        var tag = new DamageTag(DamageOrigin.Skill, "", ElementMult: 1.25);
        run.Record(s.PlayerId, s.Entity.Name, 38_400_000, tag, 0);
        run.Record("b", "Hoa Mộc Lan Tiên Tử Ngàn Năm", 21_700_000, tag with { ElementMult = 1 }, 4);
        run.Record("c", "Phong", 9_300_000, tag with { ElementMult = .75 }, 8);
        run.Join("d", "Lan");
        ResultDamage = run.Snapshot();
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
