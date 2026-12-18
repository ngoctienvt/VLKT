using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace VLKT.Core;

public sealed class CharacterSaveData
{
    public int SaveVersion { get; set; } = CurrentSaveVersion;
    public const int CurrentSaveVersion = 1;

    public string PlayerId { get; set; } = "";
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
    public List<QuestProgress> Quests { get; set; } = new();
    /// <summary>Kỹ năng bật tự động khi đánh thường (chuột phải ô kỹ năng); "" = tắt.</summary>
    public string AutoCastSkillId { get; set; } = "";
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
        if (data.SaveVersion < 1)
        {
            data.SaveVersion = 1;
            data.ZoneId = string.IsNullOrWhiteSpace(data.ZoneId) ? "bien_kinh" : data.ZoneId;
        }
        data.Progression.NormalizeKinhMachState();
        return data;
    }

    /// <summary>
    /// Host-side save with rotating backups (.bak1, .bak2, .bak3) per player directory.
    /// </summary>
    public static void SaveWithBackup(string saveRootDir, CharacterSaveData data, int maxBackups = 3)
    {
        string safePlayer = string.Concat(data.PlayerId.Split(Path.GetInvalidFileNameChars()));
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
        File.WriteAllText(tempFile, Serialize(data));
        File.Move(tempFile, mainFile, overwrite: true);
    }

    public static CharacterSaveData? LoadPlayerSave(string saveRootDir, string playerId)
    {
        string safePlayer = string.Concat(playerId.Split(Path.GetInvalidFileNameChars()));
        string mainFile = Path.Combine(saveRootDir, safePlayer, "character.json");
        if (!File.Exists(mainFile)) return null;
        return DeserializeAndMigrate(File.ReadAllText(mainFile));
    }
}
