using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace VLKT.Core;

public sealed class CharacterSaveData
{
    public int SaveVersion { get; set; } = CurrentSaveVersion;
    public const int CurrentSaveVersion = 2;

    public string PlayerId { get; set; } = "";
    public Guid CharacterId { get; set; }
    public string CharacterName { get; set; } = "";
    public string SectId { get; set; } = "thieu_lam";
    public string Branch { get; set; } = "tuc_gia";
    public string ZoneId { get; set; } = "bien_kinh";
    public double PosX { get; set; }
    public double PosZ { get; set; }

    public int Level { get; set; } = 1;
    public long Exp { get; set; }
    public int SkillPoints { get; set; } = 1;
    public double CurrentHp { get; set; } = 500;
    public double CurrentMp { get; set; } = 200;

    public PotentialStats Potentials { get; set; } = new();
    public Dictionary<string, int> SkillLevels { get; set; } = new();
    public Inventory Inventory { get; set; } = new();
    public ProgressionState Progression { get; set; } = new();
    /// <summary>Kỹ năng bật tự động khi đánh thường (chuột phải ô kỹ năng); "" = tắt.</summary>
    public string AutoCastSkillId { get; set; } = "";
    /// <summary>Cấu hình chế độ Auto riêng của nhân vật.</summary>
    public AutoPlay.AutoPlayConfig AutoPlay { get; set; } = new();
    /// <summary>Bậc Cương Thi đang sống lúc lưu (0 = không có); vào game thì gọi lại, như Dk2 của map gốc.</summary>
    public int CuongThiTier { get; set; }
    public DateTime SavedAtUtc { get; set; } = DateTime.UtcNow;
}

public static class SaveSystem
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public static string Serialize(CharacterSaveData data)
    {
        data.SaveVersion = CharacterSaveData.CurrentSaveVersion;
        data.SavedAtUtc = DateTime.UtcNow;
        return JsonSerializer.Serialize(data, JsonOpts);
    }

    public static CharacterSaveData DeserializeAndMigrate(string json)
    {
        var data = JsonSerializer.Deserialize<CharacterSaveData>(json, JsonOpts)
                   ?? throw new InvalidDataException("Invalid save JSON");
        if (data.SaveVersion > CharacterSaveData.CurrentSaveVersion)
            throw new InvalidDataException("Save thuộc phiên bản mới hơn.");
        if (data.Inventory?.Bag == null || data.Progression == null || data.Potentials == null ||
            data.SkillLevels == null)
            throw new InvalidDataException("Save thiếu dữ liệu nhân vật.");
        if (data.SaveVersion < 1)
        {
            data.SaveVersion = 1;
            data.ZoneId = string.IsNullOrWhiteSpace(data.ZoneId) ? "bien_kinh" : data.ZoneId;
        }
        if (data.SaveVersion < 2) data.SaveVersion = 2;
        data.Inventory.MaxBagSlots = Math.Max(Inventory.DefaultBagSlots, data.Inventory.MaxBagSlots);
        data.Inventory.EnsureCapacity(0);
        data.Progression.NormalizeKinhMachState();
        MatTichRules.RestoreMissing(data.Progression);
        data.AutoPlay ??= new AutoPlay.AutoPlayConfig();
        data.AutoPlay.Normalize();
        return data;
    }

    /// <summary>
    /// Local save with rotating backups (.bak1, .bak2, .bak3) per player directory.
    /// </summary>
    public static void SaveWithBackup(string saveRootDir, CharacterSaveData data, int maxBackups = 3)
        => WriteWithBackup(saveRootDir, data.PlayerId, Serialize(data), maxBackups);

    /// <summary>Ghi chuỗi JSON đã serialize sẵn, xoay vòng bản sao lưu. An toàn khi gọi từ luồng nền.</summary>
    public static void WriteWithBackup(string saveRootDir, string playerId, string json, int maxBackups = 3)
    {
        string safePlayer = string.Concat(playerId.Split(Path.GetInvalidFileNameChars()));
        string playerDir = Path.Combine(saveRootDir, string.IsNullOrEmpty(safePlayer) ? "default" : safePlayer);
        Directory.CreateDirectory(playerDir);

        string mainFile = Path.Combine(playerDir, "character.json");
        if (File.Exists(mainFile))
        {
            for (int i = maxBackups; i >= 1; i--)
            {
                string src = i == 1 ? mainFile : Path.Combine(playerDir, $"character.bak{i - 1}.json");
                string dst = Path.Combine(playerDir, $"character.bak{i}.json");
                if (File.Exists(src)) File.Copy(src, dst, overwrite: true);
            }
        }

        string tempFile = mainFile + ".tmp";
        File.WriteAllText(tempFile, json);
        File.Move(tempFile, mainFile, overwrite: true);
    }

    public static CharacterSaveData? LoadPlayerSave(string saveRootDir, string playerId)
    {
        string safePlayer = string.Concat(playerId.Split(Path.GetInvalidFileNameChars()));
        string dir = Path.Combine(saveRootDir, safePlayer);
        bool damaged = false;
        for (int i = 0; i <= 3; i++)
        {
            string path = Path.Combine(dir, i == 0 ? "character.json" : $"character.bak{i}.json");
            if (!File.Exists(path)) continue;
            try
            {
                var save = DeserializeAndMigrate(File.ReadAllText(path));
                if (!string.Equals(save.PlayerId, playerId, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Mã nhân vật không khớp thư mục.");
                return save;
            }
            catch (JsonException) { damaged = true; }
        }
        if (damaged) throw new InvalidDataException("Không còn bản lưu hợp lệ.");
        return null;
    }
}
