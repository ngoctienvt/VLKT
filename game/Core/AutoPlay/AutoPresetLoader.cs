using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace VLKT.Core.AutoPlay;

public static class AutoPresetLoader
{
    private static readonly JsonSerializerOptions Opts = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static string Key(string sectId, string branch) => $"{sectId}/{branch}";

    public static Dictionary<string, AutoBranchPreset> LoadFromJson(string json)
    {
        var raw = JsonSerializer.Deserialize<Dictionary<string, AutoBranchPreset>>(json, Opts);
        var result = new Dictionary<string, AutoBranchPreset>(StringComparer.OrdinalIgnoreCase);
        if (raw == null) return result;
        foreach (var (k, v) in raw)
            if (v != null) result[k] = v;
        return result;
    }

    public static Dictionary<string, AutoBranchPreset> LoadFromFile(string path)
    {
        if (!File.Exists(path)) return new Dictionary<string, AutoBranchPreset>(StringComparer.OrdinalIgnoreCase);
        return LoadFromJson(File.ReadAllText(path));
    }
}
