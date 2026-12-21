using System.Collections.Generic;

namespace VLKT.Core.AutoPlay;

public sealed class AutoComboPathDef
{
    public List<string> Path { get; set; } = new();
    public string When { get; set; } = "any"; // "any" | "single" | "aoe>=3"
}

public sealed class AutoHoldResourceDef
{
    public string Skill { get; set; } = "";
    public string When { get; set; } = "elite"; // "elite" | "boss" | "always"
}

/// <summary>Preset mặc định cho một nhánh phái (đọc từ game/Content/auto-presets.json).</summary>
public sealed class AutoBranchPreset
{
    public Dictionary<string, string> Roles { get; set; } = new();
    public List<string> Priority { get; set; } = new();
    public List<AutoComboPathDef> Combos { get; set; } = new();
    public AutoHoldResourceDef? HoldResource { get; set; }
    public List<string> Spread { get; set; } = new();
    public List<string> ZoneSkills { get; set; } = new();
    public Dictionary<string, int> ItemWarn { get; set; } = new();
    public string ResourceBar { get; set; } = ""; // "nokhi" | "items" | "pet" | "mount" | "dance" | "comau" | ""
    public bool KeepMobsInZone { get; set; }
}
