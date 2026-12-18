using System;
using System.Collections.Generic;

namespace VLKT.Core;

/// <summary>Trạng thái "trọng thương" của một người chơi (host tính, đồng bộ qua snapshot và RPC).</summary>
public sealed class DeathState
{
    public bool IsDead { get; set; }
    /// <summary>Giây còn lại trước khi tự về thành.</summary>
    public double Countdown { get; set; }
    public string KillerName { get; set; } = "";
}

/// <summary>
/// Luật chết/hồi sinh của người chơi.
/// Nguồn gốc (war3map.readable.j, quanh zqK/zqX): bản gốc cho chọn "Về thành" (hồi 100% máu và nội lực, thông báo "trọng thương về thành dưỡng sức"),
/// hoặc hồi sinh tại chỗ bằng vật phẩm/kỹ năng; không thấy phạt kinh nghiệm hay rơi đồ nên bản này KHÔNG phạt khi chết.
/// Thời gian chờ gốc là bộ đếm 32 nhịp, chu kỳ nhịp không xác định được từ script nên dùng <see cref="RespawnCountdownSeconds"/> (giá trị chọn, không phải số gốc).
/// </summary>
public static class DeathRules
{
    public const double RespawnCountdownSeconds = 10.0;
    public const string ReviveItemId = "hoi_sinh_dan";

    public static bool ShouldDie(CombatEntity e, DeathState d) => !d.IsDead && !e.IsAlive && !e.Invulnerable;

    public static void MarkDead(CombatEntity e, DeathState d)
    {
        d.IsDead = true;
        d.Countdown = RespawnCountdownSeconds;
        d.KillerName = string.IsNullOrEmpty(e.LastAttackerName) ? "Kẻ vô danh" : e.LastAttackerName;
        e.CurrentHp = 0;
        e.AnimState = "Death";
        e.AttackCooldownTimer = 0;
    }

    /// <summary>Tăng đếm ngược; trả về true khi hết giờ (host tự cho về thành).</summary>
    public static bool Tick(DeathState d, double dt)
    {
        if (!d.IsDead) return false;
        d.Countdown = Math.Max(0, d.Countdown - dt);
        return d.Countdown <= 0;
    }

    /// <summary>Hồi sinh: đầy máu và nội lực, bỏ trạng thái chết. Vị trí do host quyết định.</summary>
    public static void Revive(CombatEntity e, DeathState d, double maxHp, double maxMp)
    {
        d.IsDead = false;
        d.Countdown = 0;
        d.KillerName = "";
        e.LastAttackerName = "";
        e.CurrentHp = maxHp;
        e.CurrentMp = maxMp;
        e.AnimState = "Stand";
        e.DeathCorpseTimer = 0;
        e.ActionLockTimer = 0;
    }

    /// <summary>Hồi sinh tại chỗ cần 1 Hồi Sinh Đan trong túi; trả về false (kèm lý do) nếu không có.</summary>
    public static bool TryConsumeReviveItem(Inventory inv, DeathState d, out string error)
    {
        if (!d.IsDead) { error = "Bạn chưa bị trọng thương."; return false; }
        if (!inv.RemoveItem(ReviveItemId, 1)) { error = "Không có Hồi Sinh Đan trong túi."; return false; }
        error = "";
        return true;
    }

    /// <summary>Cả tổ đội (không rỗng) đều đang trọng thương.</summary>
    public static bool AllDead(IEnumerable<DeathState> party)
    {
        bool any = false;
        foreach (var d in party) { any = true; if (!d.IsDead) return false; }
        return any;
    }
}
