using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VLKT.UI;

/// <summary>
/// Bảng phím tắt có thể đổi: hành động → phím, lưu trong <c>user://settings.cfg</c> (mục [keys]).
/// Hành động: "slot_Q".. (ô kỹ năng, chữ cái là mã ô trong dữ liệu), "attack_move", và id cửa sổ ("inventory"...).
/// </summary>
public static class Keybinds
{
    public static readonly (string action, string label, Key key)[] Defaults =
    {
        ("move_up", "Đi lên", Key.W), ("move_left", "Đi sang trái", Key.A), ("move_down", "Đi xuống", Key.S), ("move_right", "Đi sang phải", Key.D),
        ("dodge", "Né (Khinh Công theo hướng đi)", Key.Space),
        ("slot_Q", "Kỹ năng ô Q", Key.Q), ("slot_W", "Kỹ năng ô W", Key.Key3), ("slot_E", "Kỹ năng ô E", Key.E),
        ("slot_R", "Kỹ năng ô R", Key.R), ("slot_D", "Kỹ năng ô D", Key.Key4), ("slot_F", "Kỹ năng ô F", Key.F),
        ("slot_Z", "Kỹ năng ô Z", Key.Z), ("slot_X", "Kỹ năng ô X", Key.X), ("slot_C", "Kỹ năng ô C", Key.C),
        ("slot_T", "Kỹ năng ô T", Key.T), ("slot_G", "Kỹ năng nhóm G", Key.G), ("slot_S", "Kỹ năng nhóm S", Key.Key5),
        ("attack_move", "Tấn công chọn mục tiêu", Key.V),
        ("character", "Nhân Vật", Key.B), ("inventory", "Hành Trang", Key.I), ("skills", "Kỹ Năng", Key.K),
        ("mattich", "Mật Tịch", Key.Y), ("lifeskill", "Kỹ Năng Sống", Key.O), ("quests", "Sổ Nhiệm Vụ", Key.J),
        ("activity", "Thời Gian Hoạt Động", Key.Tab), ("guild", "Bang Hội", Key.H),
        ("kinhmach", "Kinh Mạch", Key.L), ("progression", "Tiến Cấp", Key.U), ("map", "Bản Đồ & Phụ Bản", Key.M),
        ("settings", "Cài Đặt", Key.P),
        ("test_sect", "Đổi Phái (test)", Key.F8),
    };

    private const string Scheme = "wasd1";
    private static readonly Dictionary<string, Key> Map = Defaults.ToDictionary(d => d.action, d => d.key);
    public static event Action? Changed;

    public static Key KeyFor(string action) => Map.TryGetValue(action, out var k) ? k : Key.None;

    public static string Label(string action) => OS.GetKeycodeString(KeyFor(action));

    /// <summary>Hành động đang gắn với phím này, hoặc "" nếu không có.</summary>
    public static string ActionFor(Key key)
    {
        foreach (var (a, k) in Map) if (k == key) return a;
        return "";
    }

    /// <summary>Đổi phím. Nếu phím đã được hành động khác dùng thì không đổi và trả về nhãn hành động đó.</summary>
    public static string? TryRebind(string action, Key key)
    {
        var other = ActionFor(key);
        if (other.Length > 0 && other != action) return Defaults.First(d => d.action == other).label;
        Map[action] = key;
        Changed?.Invoke();
        Save();
        return null;
    }

    public static void ResetAll()
    {
        foreach (var d in Defaults) Map[d.action] = d.key;
        Changed?.Invoke();
        Save();
    }

    public static void Load()
    {
        var cfg = new ConfigFile();
        if (cfg.Load("user://settings.cfg") != Error.Ok) return;
        // Bộ phím WASD (19/12): cấu hình lưu từ bộ phím kiểu WC3 cũ trùng W/A/S/D nên bỏ qua, dùng mặc định mới.
        if ((string)cfg.GetValue("keys", "scheme", "") != Scheme) return;
        foreach (var d in Defaults)
        {
            var name = (string)cfg.GetValue("keys", d.action, "");
            if (name.Length > 0 && OS.FindKeycodeFromString(name) != Key.None) Map[d.action] = OS.FindKeycodeFromString(name);
        }
    }

    private static void Save()
    {
        var cfg = new ConfigFile();
        cfg.Load("user://settings.cfg");   // giữ các mục khác (đồ hoạ, giao diện)
        foreach (var (a, k) in Map) cfg.SetValue("keys", a, OS.GetKeycodeString(k));
        cfg.SetValue("keys", "scheme", Scheme);
        cfg.Save("user://settings.cfg");
    }
}
