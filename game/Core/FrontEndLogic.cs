using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.Json;

namespace VLKT.Core;

/// <summary>Kiểm tra tên nhân vật khi tạo mới. Trả về null nếu hợp lệ, ngược lại là câu báo lỗi tiếng Việt.</summary>
public static class CharacterNameValidator
{
    public const int MinLength = 2;
    public const int MaxLength = 16;

    public static string? Validate(string? name)
    {
        string n = (name ?? "").Trim().Normalize();
        if (n.Length == 0) return "Hãy nhập tên nhân vật.";
        if (n.Length < MinLength) return $"Tên quá ngắn (tối thiểu {MinLength} ký tự).";
        if (n.Length > MaxLength) return $"Tên quá dài (tối đa {MaxLength} ký tự).";
        if (n.Contains("  ")) return "Tên không được có hai khoảng trắng liền nhau.";
        foreach (char c in n)
            if (!(char.IsLetterOrDigit(c) || c == ' ' || c == '_'))
                return "Tên chỉ gồm chữ, số, dấu cách hoặc gạch dưới.";
        return null;
    }

    /// <summary>Mã người chơi dùng làm tên thư mục lưu.</summary>
    public static string ToPlayerId(string name) => name.Trim().Normalize().ToLowerInvariant();

    private static readonly string[] Families =
        { "Lâm", "Tạ", "Đường", "Tần", "Diệp", "Tô", "Lục", "Bạch", "Mộ Dung", "Thẩm", "Cố", "Liễu", "Tiêu", "Phó" };
    private static readonly string[] GivenNames =
        { "Vân Khê", "Thanh Phong", "Hàn Giang", "Mộng Dao", "Tử Yên", "Trường An", "Vô Trần", "Nguyệt Hà",
          "Thiên Vũ", "Tuyết Nhi", "Hoài Sơn", "Nhược Lan", "Minh Nguyệt", "Vân Hải", "Tĩnh Huyền", "Kiếm Thu" };

    public static string Suggest(string current, Func<string, bool> occupied)
    {
        int count = Families.Length * GivenNames.Length;
        int start = Random.Shared.Next(count);
        for (int i = 0; i < count; i++)
        {
            int index = (start + i) % count;
            string name = $"{Families[index / GivenNames.Length]} {GivenNames[index % GivenNames.Length]}";
            if (Validate(name) == null && !string.Equals(name, current, StringComparison.OrdinalIgnoreCase) &&
                !occupied(ToPlayerId(name))) return name;
        }
        return "";
    }

    public static bool AvailableForJoin(string? id, IEnumerable<string> activeIds)
    {
        if (string.IsNullOrWhiteSpace(id) || id.Length > 64 || id != id.Trim() ||
            !id.All(c => char.IsLetterOrDigit(c) || c is ' ' or '_' or '-')) return false;
        string key = id.ToUpperInvariant();
        if (key is "CON" or "NUL" or "AUX" or "PRN" ||
            key.Length == 4 && (key.StartsWith("COM") || key.StartsWith("LPT")) && char.IsNumber(key[3]))
            return false;
        return !activeIds.Contains(id, StringComparer.OrdinalIgnoreCase);
    }
}

/// <summary>Kiểm tra IP máy chủ khi vào phòng bạn bè.</summary>
public static class HostAddressValidator
{
    public static string? Validate(string? text)
    {
        string t = (text ?? "").Trim();
        if (t.Length == 0) return "Hãy nhập IP của chủ phòng (ví dụ 26.12.34.56).";
        if (!IPAddress.TryParse(t, out var ip) || ip.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork || t.Count(c => c == '.') != 3)
            return "IP không đúng định dạng. Ví dụ: 26.12.34.56";
        return null;
    }
}

/// <summary>Tóm tắt một nhân vật đã lưu để hiển thị ở màn chọn nhân vật.</summary>
public sealed record SaveSlotSummary(string PlayerId, string Name, string SectId, string Branch, int Level, int ChuyenSinh, string ZoneId, DateTime SavedAtUtc);

/// <summary>Liệt kê / lưu trữ nhân vật trong thư mục saves (mỗi nhân vật một thư mục có character.json).</summary>
public static class SaveSlotCatalog
{
    public static IReadOnlyList<SaveSlotSummary> List(string saveRootDir)
    {
        var result = new List<SaveSlotSummary>();
        if (!Directory.Exists(saveRootDir)) return result;
        foreach (var dir in Directory.GetDirectories(saveRootDir))
        {
            string dirName = Path.GetFileName(dir);
            if (dirName.StartsWith("_deleted_") || dirName == "skill-gallery") continue;
            try
            {
                var d = SaveSystem.LoadPlayerSave(saveRootDir, dirName);
                if (d == null) continue;
                string id = string.IsNullOrWhiteSpace(d.PlayerId) ? dirName : d.PlayerId;
                string name = string.IsNullOrWhiteSpace(d.CharacterName) ? id : d.CharacterName;
                result.Add(new SaveSlotSummary(id, name, d.SectId, d.Branch, d.Level, d.Progression.ChuyenSinh, d.ZoneId, d.SavedAtUtc));
            }
            catch (Exception ex) when (ex is JsonException or IOException or InvalidDataException)
            {
                // Bỏ qua file hỏng: không để một save lỗi chặn cả danh sách
            }
        }
        return result.OrderByDescending(s => s.SavedAtUtc).ToList();
    }

    public static bool Exists(string saveRootDir, string playerId)
        => File.Exists(Path.Combine(saveRootDir, SafeDir(playerId), "character.json")) ||
           File.Exists(Path.Combine(saveRootDir, SafeDir(playerId), "character.bak1.json"));

    /// <summary>Không xoá hẳn: chuyển thư mục sang "_deleted_..." để còn khôi phục được.</summary>
    public static bool Archive(string saveRootDir, string playerId)
    {
        string src = Path.Combine(saveRootDir, SafeDir(playerId));
        if (!Directory.Exists(src)) return false;
        string dst = Path.Combine(saveRootDir, $"_deleted_{SafeDir(playerId)}_{DateTime.UtcNow:yyyyMMddHHmmss}");
        Directory.Move(src, dst);
        return true;
    }

    private static string SafeDir(string playerId) => string.Concat(playerId.Split(Path.GetInvalidFileNameChars()));
}
