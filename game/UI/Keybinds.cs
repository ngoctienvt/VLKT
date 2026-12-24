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
    private const string Windows = "Mở bảng", Skills = "Thanh kỹ năng", Moves = "Di chuyển và chiến đấu", Auto = "Tự động đánh", Test = "Công cụ test";
    public const string EscapeLabel = "Esc";

    /// <summary>Thứ tự ở đây là thứ tự trong bảng Phím tắt; <c>group</c> là tiêu đề nhóm.</summary>
    public static readonly (string action, string label, Key key, string group)[] Defaults =
    {
        ("character", "Nhân Vật", Key.B, Windows), ("inventory", "Hành Trang", Key.I, Windows), ("skills", "Kỹ Năng", Key.K, Windows),
        ("mattich", "Mật Tịch", Key.Y, Windows), ("kinhmach", "Kinh Mạch", Key.L, Windows), ("progression", "Tiến Cấp (Chuyển Sinh, Hoá Cảnh)", Key.U, Windows),
        ("lifeskill", "Kỹ Năng Sống", Key.O, Windows), ("quests", "Nhiệm Vụ", Key.J, Windows), ("map", "Bản Đồ và Phụ Bản", Key.M, Windows),
        ("activity", "Thời Gian Hoạt Động", Key.Tab, Windows), ("guild", "Bang Hội", Key.H, Windows),
        ("lichduyet", "Lịch Duyệt và Phúc Lợi", Key.N, Windows), ("settings", "Cài Đặt", Key.P, Windows), ("wiki", "Wiki Tra Cứu", Key.F5, Windows),
        ("companion", "Đồng Hành", Key.F9, Windows),
        ("boss_dps", "Sát thương lên boss phụ bản (DPS)", Key.F10, Windows),
        ("slot_Q", "Ô kỹ năng 1", Key.Q, Skills), ("slot_W", "Ô kỹ năng 2", Key.W, Skills), ("slot_E", "Ô kỹ năng 3", Key.E, Skills),
        ("slot_R", "Ô kỹ năng 4", Key.R, Skills), ("slot_D", "Ô kỹ năng 5", Key.D, Skills), ("slot_F", "Ô kỹ năng 6", Key.F, Skills),
        ("slot_Z", "Ô kỹ năng 7", Key.Z, Skills), ("slot_X", "Ô kỹ năng 8", Key.X, Skills), ("slot_C", "Ô kỹ năng 9 (Khinh Công)", Key.C, Skills),
        ("slot_T", "Ô kỹ năng 10", Key.T, Skills), ("slot_G", "Ô kỹ năng 11 (nếu phái có)", Key.G, Skills), ("slot_S", "Ô kỹ năng 12 (nếu phái có)", Key.S, Skills),
        ("jianghu_cast", "Thi triển Mật Tịch Giang Hồ", Key.V, Skills),
        ("attack_move", "Vừa đi vừa đánh (rồi bấm chọn quái hoặc nơi)", Key.A, Moves),
        ("khinh_cong_alt", "Khinh Công (phím phụ)", Key.Space, Moves),
        ("ride", "Lên / xuống thú cưỡi", Key.F3, Moves),
        ("ngu_kiem", "Ngự kiếm phi hành (nội dung Mở rộng)", Key.F4, Moves),
        ("camera_mode", "Camera tự do / khoá theo nhân vật", Key.F2, Moves),
        ("auto_toggle", "Bật / tắt Auto", Key.F6, Auto), ("autoplay", "Cấu hình Auto", Key.F7, Auto),
        ("test_sect", "Đổi phái, vào ải nhanh", Key.F8, Test),
    };

    /// <summary>Phím cố định: chỉ để xem trong bảng Phím tắt và không cho hành động khác chiếm.</summary>
    public static readonly (string keys, string label)[] Fixed =
    {
        ("Chuột phải", "Di chuyển, đánh quái, nhặt đồ"), ("Chuột trái", "Chọn mục tiêu, nói chuyện với NPC"),
        ("1", "Uống thuốc sinh lực"), ("2", "Uống thuốc nội lực"), ("F1", "Đưa camera về nhân vật"),
        ("Enter", "Gõ chat"), (EscapeLabel, "Đóng bảng đang mở, hoặc mở Menu"), ("Ctrl + S", "Tắt / bật toàn bộ âm thanh"), ("Ctrl + M", "Tắt / bật nhạc nền"),
    };

    private static readonly Dictionary<Key, string> Reserved = new()
    {
        [Key.Key1] = "Uống thuốc sinh lực", [Key.Key2] = "Uống thuốc nội lực", [Key.F1] = "Đưa camera về nhân vật",
        [Key.Enter] = "Gõ chat", [Key.KpEnter] = "Gõ chat",
    };

    private static readonly Dictionary<string, Key> Map = Defaults.ToDictionary(d => d.action, d => d.key);
    public static event Action? Changed;

    public static Key KeyFor(string action) => Map.TryGetValue(action, out var k) ? k : Key.None;

    public static string Label(string action) => NameOf(KeyFor(action));

    /// <summary>Tên phím ngắn gọn để in lên nắp phím.</summary>
    public static string NameOf(Key key) => key switch
    {
        Key.None => "", Key.Space => "Cách", Key.Escape => EscapeLabel, Key.Pageup => "PgUp", Key.Pagedown => "PgDn", Key.Delete => "Del", Key.Insert => "Ins",
        _ => OS.GetKeycodeString(key),
    };

    /// <summary>Hành động đang gắn với phím này, hoặc "" nếu không có.</summary>
    public static string ActionFor(Key key)
    {
        foreach (var (a, k) in Map) if (k == key) return a;
        return "";
    }

    /// <summary>Đổi phím. Nếu phím đã được hành động khác dùng thì không đổi và trả về nhãn hành động đó.</summary>
    public static string? TryRebind(string action, Key key)
    {
        if (Reserved.TryGetValue(key, out var used)) return used;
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
        // Bỏ qua phím đã lưu từ bản thử WASD (19/12), vì bản đó dời ô W/D/S sang 3/4/5.
        if ((string)cfg.GetValue("keys", "scheme", "") == "wasd1") return;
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
        cfg.Save("user://settings.cfg");
    }
}
