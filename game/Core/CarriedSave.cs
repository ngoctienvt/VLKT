using System;

namespace VLKT.Core;

/// <summary>
/// Mang nhân vật của máy khách vào phòng người khác: khi vào phòng, máy khách gửi save của chính mình lên host
/// (nén, xem NetCodec); host dùng bản đó thay cho save trên đĩa của host (nếu host cũng có bản cùng mã nhân vật
/// thì lấy bản lưu sau cùng). Trong lúc chơi, máy khách tự ghi lại bản mới nhất host gửi về vào máy mình.
/// </summary>
public static class CarriedSave
{
    /// <summary>Giới hạn kích thước save gửi lên (byte sau giải nén).</summary>
    public const int MaxJsonBytes = 4 * 1024 * 1024;

    public static byte[] Pack(CharacterSaveData data) => NetCodec.Pack(SaveSystem.Serialize(data));

    /// <summary>Giải gói save khách gửi; null nếu hỏng, quá lớn hoặc không đúng mã nhân vật.</summary>
    public static CharacterSaveData? Unpack(byte[]? packed, string expectedPlayerId)
    {
        string? json = NetCodec.Unpack(packed, MaxJsonBytes);
        if (json == null) return null;
        try
        {
            var data = SaveSystem.DeserializeAndMigrate(json);
            return string.Equals(data.PlayerId, expectedPlayerId, StringComparison.Ordinal) ? data : null;
        }
        catch (Exception) { return null; }
    }

    /// <summary>Bản dùng khi đăng ký người chơi: bản lưu sau cùng giữa save khách mang tới và save trên máy host.</summary>
    public static CharacterSaveData? Choose(CharacterSaveData? carried, CharacterSaveData? hostDisk)
    {
        if (carried == null) return hostDisk;
        if (hostDisk == null) return carried;
        return hostDisk.SavedAtUtc > carried.SavedAtUtc ? hostDisk : carried;
    }

    /// <summary>
    /// Máy khách: bản save để ghi vào máy mình từ save host gửi kèm trạng thái sống mới nhất
    /// (kinh nghiệm, bạc/vàng, máu/nội lực đi theo trạng thái sống nên mới hơn bản đầy đủ).
    /// </summary>
    public static CharacterSaveData ForClientDisk(CharacterSaveData fromHost, LiveSelfDto? live, double? posX = null, double? posZ = null)
    {
        if (live != null && live.Level > 0)
        {
            fromHost.Level = live.Level;
            fromHost.Exp = live.Exp;
            fromHost.Inventory.Silver = live.Silver;
            fromHost.Inventory.Gold = live.Gold;
            fromHost.CurrentHp = live.Hp;
            fromHost.CurrentMp = live.Mp;
        }
        if (posX is { } x && posZ is { } z) { fromHost.PosX = x; fromHost.PosZ = z; }
        return fromHost;
    }
}
