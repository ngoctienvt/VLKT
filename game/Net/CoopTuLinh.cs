using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;

namespace VLKT.Net;

/// <summary>Trồng Cây Tứ Linh (JASS z18/mU91/cnbo/z1V/z1z), cây hiện như NPC sự kiện "n08W" của từng người.</summary>
public partial class CoopNetworkManager
{
    private readonly Dictionary<long, TuLinhTree> _tuLinhTrees = new();

    private static string TuLinhNpcId(long peerId) => $"tulinh_{peerId}";

    /// <summary>Dựng cây (hoặc dựng lại với cỡ mới sau mỗi lần tưới).</summary>
    private void ShowTuLinhTree(PlayerSession s, TuLinhTree tree) =>
        SetEventNpc(new EventNpc(TuLinhNpcId(s.PeerId), TuLinhRules.TreeUnit, $"Cây Tứ Linh ({s.Entity.Name})",
            (float)tree.X, (float)tree.Z, (float)TuLinhRules.Scale(tree.Growth)));

    private void TickTuLinh(double delta)
    {
        foreach (var (peer, tree) in _tuLinhTrees.ToList())
        {
            var (notice, died) = TuLinhRules.Tick(tree, delta);
            Sessions.TryGetValue(peer, out var owner);
            var env = owner == null ? null : BuildRepeatableEnv(owner);
            bool hasTienLo = env?.CountItem(TuLinhRules.TienLo) > 0;
            if (notice != null && owner != null)
                SendSystemMsgToPeer(peer, hasTienLo || tree.NourishCooldown > 0 ? notice : $"{notice} {TuLinhRules.NoTienLoText}");
            if (!died)
            {
                if (owner == null) continue;
                switch (TuLinhRules.AutoTick(tree, hasTienLo, delta))
                {
                    case TuLinhAutoStep.Water when env!.TakeItem(TuLinhRules.TienLo):
                        SendSystemMsgToPeer(peer, "Cây Tứ Linh tự tưới 1 Tiên Lộ. " + Nourish(owner, tree));
                        PushPlayerState(peer);
                        break;
                    case TuLinhAutoStep.WarnNoTienLo:
                        NotifyPeer(peer, "tu_linh.no_tien_lo", TuLinhRules.NoTienLoText);
                        break;
                }
                continue;
            }
            _tuLinhTrees.Remove(peer);
            RemoveEventNpc(TuLinhNpcId(peer));
            SendSystemMsgToPeer(peer, "Cây Tứ Linh đã chết do không được chăm sóc đầy đủ!");
        }
    }

    /// <summary>Báo cho một người bằng thông báo nổi giữa màn hình (kèm dòng nhật ký), như kết quả thao tác UI bị từ chối.</summary>
    private void NotifyPeer(long peer, string key, string text)
    {
        if (peer == 1) OnUiActionResult?.Invoke(new UiActionResult(false, key, text));
        else RpcId(peer, MethodName.RpcUiActionResult, false, key, text);
    }

    /// <summary>Dùng vật phẩm Tứ Linh trong túi; null nếu không phải vật phẩm Tứ Linh.</summary>
    private string? TryUseTuLinhItem(PlayerSession s, ItemDefinition def)
    {
        int? jass = JassIndexOfItem(def.Id);
        if (jass is not (TuLinhRules.Seed or >= TuLinhRules.ThanhLongQua and <= TuLinhRules.HuyenVuCan)) return null;
        var inv = s.Inventory;
        int cs = s.Entity.ChuyenSinh;
        switch (jass)
        {
            case TuLinhRules.Seed:
            {
                // Rect thành thị là toạ độ map gốc, còn người chơi đứng theo bố cục đang dùng.
                var (ox, oz) = WorldLayout.Unmap(s.Entity.X, s.Entity.Z);
                double wx = ox * 64.0, wy = -oz * 64.0;
                if (TuLinhRules.CanPlant(_tuLinhTrees.GetValueOrDefault(s.PeerId), wx, wy) is { } err) return err;
                inv.RemoveItem(def.Id, 1);
                var tree = _tuLinhTrees[s.PeerId] = new TuLinhTree { X = s.Entity.X, Z = s.Entity.Z };
                ShowTuLinhTree(s, tree);
                int have = BuildRepeatableEnv(s).CountItem(TuLinhRules.TienLo);
                return "Cây Tứ Linh đã được trồng và tồn tại trong 15 phút! " + (have >= TuLinhRules.MaxGrowth
                    ? "Cây sẽ tự tưới bằng Tiên Lộ trong hành trang."
                    : $"Cây tự tưới bằng Tiên Lộ trong hành trang, cần {TuLinhRules.MaxGrowth} mà bạn đang có {have}: mua thêm ở Chủ Tiệm Tạp Hóa (Biện Kinh).");
            }
            case TuLinhRules.ThanhLongQua:
            {
                inv.RemoveItem(def.Id, 1);
                long bac = BuildRepeatableEnv(s).GiveBac(TuLinhRules.ThanhLongQuaBac(cs));
                return $"Sử dụng Thanh Long Quả nhận được {bac / RepeatableQuestConst.Fh} lượng vàng.";
            }
            case TuLinhRules.HoaPhuongHoa:
            case TuLinhRules.BachHoDiep:
            {
                inv.RemoveItem(def.Id, 1);
                bool hp = jass == TuLinhRules.HoaPhuongHoa;
                BuildRepeatableEnv(s).GiveItem(hp ? TuLinhRules.DaiNhanSam : TuLinhRules.LinhLucHoan);
                return hp ? "Sử dụng Hỏa Phượng Hoa nhận được Đại Nhân Sâm Quả!" : "Sử dụng Bạch Hổ Diệp nhận được Linh Lực Hoàn!";
            }
            default: // Huyền Vũ Căn
            {
                inv.RemoveItem(def.Id, 1);
                int n = TuLinhRules.HuyenVuCanStones(cs, _rng);
                inv.AddItem(EquipmentEnhanceLogic.StoneThienThachId, n, true);
                return $"Sử dụng Huyền Vũ Căn nhận được {n} Thiên Thạch!";
            }
        }
    }

    /// <summary>Option 90 (Nuôi Dưỡng, YndM của cây) và 21 (Đổi Tiên Linh Quả, z1z).</summary>
    internal string ActionTuLinh(PlayerSession s, string op)
    {
        var env = BuildRepeatableEnv(s);
        if (op == "exchange")
        {
            int[] fruits = { TuLinhRules.ThanhLongQua, TuLinhRules.HoaPhuongHoa, TuLinhRules.BachHoDiep, TuLinhRules.HuyenVuCan };
            if (fruits.Any(f => env.CountItem(f) < 1)) return "Cần thu thập đủ 4 loại quả Tứ Linh!";
            foreach (int f in fruits) env.TakeItem(f);
            env.GiveItem(TuLinhRules.TienLinhQua);
            return "Nhận được Tiên Linh Quả!";
        }
        if (!_tuLinhTrees.TryGetValue(s.PeerId, out var tree)) return "Bạn chưa trồng Cây Tứ Linh.";
        if (double.Hypot(tree.X - s.Entity.X, tree.Z - s.Entity.Z) > 8) return "Hãy đến gần Cây Tứ Linh của bạn.";
        if (tree.NourishCooldown > 0) return $"Nuôi Dưỡng đang hồi ({Math.Ceiling(tree.NourishCooldown)} giây).";
        if (!env.TakeItem(TuLinhRules.TienLo)) return "Cần 1 Tiên Lộ để nuôi dưỡng!";
        tree.NourishCooldown = TuLinhRules.NourishCooldownSeconds;
        return Nourish(s, tree);
    }

    /// <summary>cnbo sau khi đã trừ Tiên Lộ.</summary>
    private string Nourish(PlayerSession s, TuLinhTree tree)
    {
        var env = BuildRepeatableEnv(s);
        var h = TuLinhRules.Nourish(tree, s.Entity.ChuyenSinh, _rng);
        if (h is not { } r)
        {
            ShowTuLinhTree(s, tree);
            return $"Độ phát triển: {tree.Growth}/5";
        }
        _tuLinhTrees.Remove(s.PeerId);
        RemoveEventNpc(TuLinhNpcId(s.PeerId));
        env.GiveBac(r.Bac);
        env.GiveExp(r.Exp);
        EventItemRules.GiveChanKhi(s.Progression, (long)r.ChanKhi);
        env.GiveItem(r.FruitItem);
        env.GiveItem(r.ExtraItem);
        env.GiveHoatBat(r.HoatBat);
        RefreshEntityModifiers(s);
        return $"Độ phát triển: 5/5. Cây Tứ Linh đã trưởng thành, thu thập được thành quả! +{GoldRate.Of(r.Bac) / RepeatableQuestConst.Fh} lượng, +{ExperienceRate.Of(r.Exp):N0} kinh nghiệm, +{PointRate.Of(r.ChanKhi):N0} chân khí.";
    }
}

/// <summary>Thánh Hỏa Đàn (JASS z1U $1F1..$1F5 / z1J).</summary>
public partial class CoopNetworkManager
{
    private string? TryUseThanhHoaFlame(PlayerSession s, ItemDefinition def)
    {
        if (JassIndexOfItem(def.Id) is not (>= ThanhHoaDanRules.FirstFlame and <= ThanhHoaDanRules.LastFlame) || JassIndexOfItem(def.Id) is not int j)
            return null;
        s.Inventory.RemoveItem(def.Id, 1);
        var r = ThanhHoaDanRules.UseFlame(s.Progression.ThanhHoaFlames, j);
        var env = BuildRepeatableEnv(s);
        env.GiveExp(r.Exp);
        s.Progression.EarnPoint("su_kien", r.EventPoints);
        string msg = $"Sử dụng {def.Name}: +{ExperienceRate.Of(r.Exp):N0} kinh nghiệm, +{PointRate.Of(r.EventPoints)} điểm sự kiện.";
        if (r.MadeNguSac && env.GiveItem(ThanhHoaDanRules.NguSacFlame)) msg += " Nhận được Ngọn Lửa Ngũ Sắc!";
        return msg;
    }

    internal string ActionThanhHoaTurnIn(PlayerSession s)
    {
        var env = BuildRepeatableEnv(s);
        if (!env.TakeItem(ThanhHoaDanRules.NguSacFlame)) return "Cần 1 Ngọn Lửa Ngũ Sắc.";
        var r = ThanhHoaDanRules.TurnIn();
        env.GiveBac(r.Bac);
        EventItemRules.GiveChanKhi(s.Progression, (long)r.ChanKhi);
        s.Progression.EarnPoint("su_kien", r.EventPoints);
        s.Progression.NguSacChiTinh += r.NguSacChiTinh;
        return $"Nhận được phần thưởng Ngũ Sắc Thánh Hỏa: +{GoldRate.Of(r.Bac) / RepeatableQuestConst.Fh} lượng, +{PointRate.Of(r.ChanKhi):N0} chân khí, +{PointRate.Of(r.EventPoints)} điểm sự kiện, +1 Ngũ Sắc Chi Tinh.";
    }
}
