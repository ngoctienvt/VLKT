using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;

namespace VLKT.Net;

/// <summary>Trồng Cây Tứ Linh (JASS z18/mU91/cnbo/z1V/z1z), cây hiện như NPC sự kiện "n08W" của từng người.</summary>
public partial class CoopNetworkManager
{
    private readonly Dictionary<long, TuLinhTree> _tuLinhTrees = new();
    private const string TuLinhUnit = "n08W";

    private static string TuLinhNpcId(long peerId) => $"tulinh_{peerId}";

    private void TickTuLinh(double delta)
    {
        foreach (var (peer, tree) in _tuLinhTrees.ToList())
        {
            var (notice, died) = TuLinhRules.Tick(tree, delta);
            bool auto = Sessions.TryGetValue(peer, out var owner) && owner.Progression.TuLinhAuto;
            if (notice != null) SendSystemMsgToPeer(peer, auto ? notice + " (A)" : notice);
            if (!died && owner != null && TuLinhRules.AutoTick(tree, auto, delta))
            {
                if (BuildRepeatableEnv(owner).TakeItem(TuLinhRules.TienLo))
                {
                    SendSystemMsgToPeer(peer, Nourish(owner, tree));
                }
                continue;
            }
            if (!died) continue;
            _tuLinhTrees.Remove(peer);
            RemoveEventNpc(TuLinhNpcId(peer));
            SendSystemMsgToPeer(peer, "Cây Tứ Linh đã chết do không được chăm sóc đầy đủ!");
        }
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
                double wx = s.Entity.X * 64.0, wy = -s.Entity.Z * 64.0;
                if (TuLinhRules.CanPlant(_tuLinhTrees.GetValueOrDefault(s.PeerId), wx, wy) is { } err) return err;
                inv.RemoveItem(def.Id, 1);
                _tuLinhTrees[s.PeerId] = new TuLinhTree { X = s.Entity.X, Z = s.Entity.Z };
                SetEventNpc(new EventNpc(TuLinhNpcId(s.PeerId), TuLinhUnit, $"Cây Tứ Linh ({s.Entity.Name})",
                    (float)s.Entity.X, (float)s.Entity.Z));
                return "Cây Tứ Linh đã được trồng và tồn tại trong 15 phút!";
            }
            case TuLinhRules.ThanhLongQua:
            {
                inv.RemoveItem(def.Id, 1);
                long bac = TuLinhRules.ThanhLongQuaBac(cs);
                BuildRepeatableEnv(s).GiveBac(bac);
                return $"Sử dụng Thanh Long Quả nhận được {bac / RepeatableQuestConst.Fh} lượng vàng.";
            }
            case TuLinhRules.HoaPhuongHoa:
            case TuLinhRules.BachHoDiep:
            {
                if (inv.Bag.Count >= inv.MaxBagSlots) return "Cần tối thiểu 1 ô trống trong hành trang!";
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
        if (op == "auto")
        {
            s.Progression.TuLinhAuto = !s.Progression.TuLinhAuto;
            return s.Progression.TuLinhAuto ? "Bật tự động trồng cây Tứ Linh!" : "Tắt tự động trồng cây Tứ Linh!";
        }
        if (op == "exchange")
        {
            if (!env.HasFreeSlot) return "Cần tối thiểu 1 ô trống trong hành trang!";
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
        if (h is not { } r) return $"Độ phát triển: {tree.Growth}/5";
        _tuLinhTrees.Remove(s.PeerId);
        RemoveEventNpc(TuLinhNpcId(s.PeerId));
        env.GiveBac(r.Bac);
        env.GiveExp(r.Exp);
        s.Progression.ChanKhi = (long)Math.Min(TuLinhRules.ChanKhiCap, s.Progression.ChanKhi + r.ChanKhi);
        env.GiveItem(r.FruitItem);
        env.GiveItem(r.ExtraItem);
        env.GiveHoatBat(r.HoatBat);
        RefreshEntityModifiers(s);
        return $"Độ phát triển: 5/5. Cây Tứ Linh đã trưởng thành, thu thập được thành quả! +{r.Bac / RepeatableQuestConst.Fh} lượng, +{r.Exp:N0} kinh nghiệm, +{r.ChanKhi:N0} chân khí.";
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
        s.Progression.EventPoints += r.EventPoints;
        string msg = $"Sử dụng {def.Name}: +{r.Exp:N0} kinh nghiệm, +{r.EventPoints} điểm sự kiện.";
        if (r.MadeNguSac && env.GiveItem(ThanhHoaDanRules.NguSacFlame)) msg += " Nhận được Ngọn Lửa Ngũ Sắc!";
        return msg;
    }

    internal string ActionThanhHoaTurnIn(PlayerSession s)
    {
        var env = BuildRepeatableEnv(s);
        if (!env.TakeItem(ThanhHoaDanRules.NguSacFlame)) return "Cần 1 Ngọn Lửa Ngũ Sắc.";
        var r = ThanhHoaDanRules.TurnIn();
        env.GiveBac(r.Bac);
        s.Progression.ChanKhi = (long)Math.Min(TuLinhRules.ChanKhiCap, s.Progression.ChanKhi + r.ChanKhi);
        s.Progression.EventPoints += r.EventPoints;
        s.Progression.NguSacChiTinh += r.NguSacChiTinh;
        return $"Nhận được phần thưởng Ngũ Sắc Thánh Hỏa: +{r.Bac / RepeatableQuestConst.Fh} lượng, +{r.ChanKhi:N0} chân khí, +{r.EventPoints} điểm sự kiện, +1 Ngũ Sắc Chi Tinh.";
    }
}
