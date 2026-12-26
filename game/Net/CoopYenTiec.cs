using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;

namespace VLKT.Net;

/// <summary>Yến Tiệc Bang Hội (JASS es51/z1O/z1B/ywtc7/z1n/z1o) và Túi Dụng Cụ.</summary>
public partial class CoopNetworkManager
{
    private readonly Dictionary<long, YenTiecFeast> _feasts = new();
    private double _chefNextAt = YenTiecRules.ChefPeriodSeconds, _chefExpireAt, _yenTiecClock;

    private static string FeastNpcId(long peer) => $"yentiec_{peer}";

    private void TickYenTiec(double delta)
    {
        _yenTiecClock += delta;
        if (_yenTiecClock >= _chefNextAt)
        {
            _chefNextAt += YenTiecRules.ChefPeriodSeconds;
            _chefExpireAt = _yenTiecClock + YenTiecRules.ChefLifetimeSeconds;
            var (cx, cy) = YenTiecRules.LaCenter;
            SetEventNpc(new EventNpc("yentiec_chef", YenTiecRules.ChefUnit, "Đầu Bếp Bang Hội", (float)(cx / 64.0), (float)(-cy / 64.0)));
            BroadcastChatAll(ChatFeed.EventSender, "Đầu Bếp Bang Hội xuất hiện tại Nam Biện Kinh !");
        }
        if (_chefExpireAt > 0 && _yenTiecClock >= _chefExpireAt)
        {
            _chefExpireAt = 0;
            RemoveEventNpc("yentiec_chef");
        }

        foreach (var (peer, f) in _feasts.ToList())
        {
            f.TickTimer -= delta;
            if (f.TickTimer > 0) continue;
            f.TickTimer += YenTiecRules.TickSeconds;
            if (!Sessions.TryGetValue(peer, out var s)) { EndFeast(peer, null, f); continue; }
            // Bàn tiệc lưu toạ độ map gốc, còn người chơi đứng theo bố cục đang dùng.
            var (ox, oz) = WorldLayout.Unmap(s.Entity.X, s.Entity.Z);
            if (double.Hypot(ox * 64 - f.X, -oz * 64 - f.Y) <= YenTiecRules.Range)
            {
                var r = YenTiecRules.TickReward(f, s.Entity.ChuyenSinh, s.Entity.GetEffectiveStats().ExpBonusPct);
                s.Progression.AddExp(s.Entity, r.Exp, out _);
                EventItemRules.GiveChanKhi(s.Progression, (long)r.ChanKhi);
                s.Progression.EarnPoint("hiep_nghia", r.CongHien);
                SendSystemMsgToPeer(peer, $"Thời gian yến tiệc bang hội còn lại: {(f.TicksLeft - 1) * 10} giây{(f.Bonus > 0 ? ". Đã sử dụng Thiên Đao Tửu." : ".")}");
                SendSystemMsgToPeer(peer, $"Từ yến tiệc bang hội nhận được {ExperienceRate.Of(r.Exp):N0} kinh nghiệm, {PointRate.Of(r.ChanKhi):N0} chân khí, {PointRate.Of(r.CongHien)} cống hiến bang.");
            }
            if (--f.TicksLeft <= 0) EndFeast(peer, s, f);
        }
    }

    private void EndFeast(long peer, PlayerSession? s, YenTiecFeast f)
    {
        _feasts.Remove(peer);
        RemoveEventNpc(FeastNpcId(peer));
        if (s == null) return;
        var env = BuildRepeatableEnv(s);
        var r = YenTiecRules.EndReward(f, _rng);
        SendSystemMsgToPeer(peer, "Yến tiệc bang hội đã kết thúc!");
        env.GiveHoatBat(r.HoatBat);
        if (r.Seed && env.GiveItem(YenTiecRules.HatGiongTuLinh)) SendSystemMsgToPeer(peer, "Bạn nhận được 1 Hạt Giống Tứ Linh!");
        if (r.GuildTokens > 0)
        {
            s.Progression.GuildTokens += r.GuildTokens;
            SendSystemMsgToPeer(peer, $"Bạn đã dâng tặng {f.DishCount} món ăn trên bàn tiệc, nhận được {r.GuildTokens} lệnh bài bang hội!");
        }
        if (r.DieuGiay) env.GiveItem(YenTiecRules.DieuGiay);
        PushPlayerState(peer);
    }

    /// <summary>Vật phẩm $B6..$BD: cộng vào Túi Dụng Cụ.</summary>
    private string? TryUseToolBagItem(PlayerSession s, ItemDefinition def)
    {
        if (JassIndexOfItem(def.Id) is not int j || j < YenTiecRules.FirstToolItem || j > YenTiecRules.LastToolItem) return null;
        s.Inventory.RemoveItem(def.Id, 1);
        int slot = j - (YenTiecRules.FirstToolItem - 1);
        s.Progression.ToolBag[slot] = s.Progression.ToolBag.GetValueOrDefault(slot) + 1;
        return $"Đã cất {def.Name} vào Túi Dụng Cụ ({s.Progression.ToolBag[slot]}).";
    }

    /// <summary>Option 74 (z1O), 75..77 (z1o), 78 (z1n).</summary>
    internal string ActionYenTiec(PlayerSession s, string op, int kind)
    {
        var p = s.Progression;
        var env = BuildRepeatableEnv(s);
        switch (op)
        {
            case "setup":
            {
                if (YenTiecRules.TrySetup(p.ToolBag, _feasts.ContainsKey(s.PeerId), item => env.CountItem(item), item => env.TakeItem(item)) is { } err) return err;
                int idx = Math.Clamp(Sessions.Keys.OrderBy(k => k).ToList().IndexOf(s.PeerId) + 1, 1, 6);
                var (x, y) = YenTiecRules.TablePosition(idx);
                var f = new YenTiecFeast { X = x, Y = y };
                if (env.TakeItem(YenTiecRules.ThienDaoTuu)) f.Bonus = .3;
                _feasts[s.PeerId] = f;
                SetEventNpc(new EventNpc(FeastNpcId(s.PeerId), YenTiecRules.TableUnit, $"Yến Tiệc Bang Hội ({s.Entity.Name})",
                    (float)(x / 64.0), (float)(-y / 64.0), YenTiecRules.TableScale));
                return "Yến tiệc bang hội đã thiết lập!";
            }
            case "offer":
            {
                if (!_feasts.TryGetValue(s.PeerId, out var f)) return "Bạn không phải là chủ bàn tiệc!";
                return YenTiecRules.Offer(f, p.ToolBag, item => env.TakeItem(item));
            }
            case "exchange":
            {
                var (cost, kim, first, last) = YenTiecRules.Exchange(kind);
                if (p.GuildTokens < cost) return "Không đủ Lệnh Bài Bang Hội!";
                if (kim && !env.TakeItem(YenTiecRules.KimNgocDiep)) return "Cần Kim Ngọc Diệp!";
                p.GuildTokens -= cost;
                env.GiveItem(_rng.Next(first, last + 1));
                return kind switch
                {
                    1 => "Nhận được bí kíp đồng hành sơ cấp!",
                    2 => "Nhận được bí kíp đồng hành cao cấp!",
                    _ => "Nhận được Tu Chân yếu Quyết!",
                };
            }
        }
        return "Thao tác không hợp lệ.";
    }
}
