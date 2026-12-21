using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace VLKT.Core;

public sealed class SectBranchDef
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string WeaponType { get; set; } = "";
    public DamageKind PrimaryDamageKind { get; set; } = DamageKind.Physical;
    public List<string> SkillIds { get; set; } = new();
    /// <summary>Luật tiềm năng riêng của nhánh (khi khác mã B2 với nhánh chính của phái).</summary>
    public List<PotentialRule> PotentialRules { get; set; } = new();
}

public sealed class SectDefinition
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public ElementType Element { get; set; } = ElementType.Kim;
    public string HomeZoneId { get; set; } = "bien_kinh";
    public List<SectBranchDef> Branches { get; set; } = new();
    /// <summary>Luật tiềm năng riêng của phái (áp mọi lúc).</summary>
    public List<PotentialRule> PotentialRules { get; set; } = new();
}

public sealed class MobDefinition
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string ZoneId { get; set; } = "ngoai_o_bien_kinh";
    public int Level { get; set; } = 1;
    public int TierChuyenSinh { get; set; } = 0;
    public bool IsBoss { get; set; }
    public ElementType Element { get; set; } = ElementType.VoHe;
    public double MaxHp { get; set; } = 300;
    public double Attack { get; set; } = 25;
    public double Defense { get; set; } = 10;
    public long ExpReward { get; set; } = 80;
    public string DropTableId { get; set; } = "";
    public string? RawUnitId { get; set; }
}

public sealed class ContentDatabase
{
    public Dictionary<string, SectDefinition> Sects { get; } = new();
    public Dictionary<string, SkillDefinition> Skills { get; } = new();
    public Dictionary<string, ItemDefinition> Items { get; } = new();
    public Dictionary<string, EquipmentSetDef> Sets { get; } = new();
    public Dictionary<string, DropTable> DropTables { get; } = new();
    public Dictionary<string, MobDefinition> Mobs { get; } = new();
    public Dictionary<string, NpcDefinition> Npcs { get; } = new();
    public Dictionary<string, QuestDefinition> Quests { get; } = new();
    public Dictionary<string, DungeonDefinition> Dungeons { get; } = new();
    public NpcCatalogData NpcCatalog { get; private set; } = new();
    public SandboxData? Sandbox { get; private set; }
    public WorldBossScheduleData WorldBosses { get; private set; } = new();
    /// <summary>Nhiệm vụ cốt truyện trích từ JASS (story-quests.json); null nếu thiếu file.</summary>
    public StoryQuestCatalog? Story { get; private set; }
    public string ContentHash { get; private set; } = "";

    private static readonly JsonSerializerOptions Opts = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
    };

    public static ContentDatabase LoadFromDirectory(string contentDir)
    {
        var db = new ContentDatabase();
        if (!Directory.Exists(contentDir)) return db;

        var hashBuilder = new StringBuilder();
        void LoadList<T>(string file, Action<T> add)
        {
            string p = Path.Combine(contentDir, file);
            if (!File.Exists(p)) return;
            string txt = File.ReadAllText(p);
            hashBuilder.Append(file).Append(':').Append(txt);
            var list = JsonSerializer.Deserialize<List<T>>(txt, Opts);
            if (list == null) return;
            foreach (var item in list) add(item);
        }

        LoadList<SectDefinition>("sects.json", x =>
        {
            db.Sects[x.Id] = x;
            SectPotentialRules.Register(x.Id, x.PotentialRules);
            foreach (var b in x.Branches)
            {
                if (b.PotentialRules is { Count: > 0 })
                    SectPotentialRules.Register(x.Id, b.Id, b.PotentialRules);
            }
        });
        LoadList<SkillDefinition>("skills.json", x => db.Skills[x.Id] = x);
        LoadList<MobSkillKitDef>("mob-skills.json", kit =>
        {
            foreach (var s in kit.All()) db.Skills[s.Id] = s;
            MobSkillCatalog.Register(kit);
        });
        LoadList<ItemDefinition>("items.json", x => db.Items[x.Id] = x);
        LoadList<EquipmentSetDef>("sets.json", x => db.Sets[x.SetId] = x);
        LoadList<DropTable>("drops.json", x => db.DropTables[x.Id] = x);
        LoadList<MobDefinition>("mobs.json", x => db.Mobs[x.Id] = x);
        LoadList<NpcDefinition>("npcs.json", x => db.Npcs[x.Id] = x);
        LoadList<QuestDefinition>("quests.json", x => db.Quests[x.Id] = x);
        LoadList<DungeonDefinition>("dungeons.json", x => db.Dungeons[x.Id] = x);

        string wbPath = Path.Combine(contentDir, "world-bosses.json");
        if (File.Exists(wbPath))
        {
            string txt = File.ReadAllText(wbPath);
            hashBuilder.Append("world-bosses.json").Append(':').Append(txt);
            db.WorldBosses = JsonSerializer.Deserialize<WorldBossScheduleData>(txt, Opts) ?? new();
        }

        string storyPath = Path.Combine(contentDir, "story-quests.json");
        if (File.Exists(storyPath))
        {
            string txt = File.ReadAllText(storyPath);
            hashBuilder.Append("story-quests.json").Append(':').Append(txt);
            db.Story = StoryQuestCatalog.Parse(txt);
        }

        string npcCatPath = Path.Combine(contentDir, "npc-catalog.json");
        if (File.Exists(npcCatPath))
        {
            string txt = File.ReadAllText(npcCatPath);
            hashBuilder.Append("npc-catalog.json").Append(':').Append(txt);
            var cat = JsonSerializer.Deserialize<NpcCatalogData>(txt, Opts);
            if (cat != null) db.NpcCatalog = cat;
        }

        string sandboxPath = Path.Combine(contentDir, "sandbox.json");
        if (File.Exists(sandboxPath))
        {
            string json = File.ReadAllText(sandboxPath);
            db.Sandbox = JsonSerializer.Deserialize<SandboxData>(json, Opts) ?? throw new InvalidDataException(sandboxPath);
            db.Sandbox.Apply(db);
            db.NpcCatalog = db.Sandbox.Npc;
            hashBuilder.Append("sandbox.json:").Append(json);
        }

        // Trang bị zpa(...) của JASS mà sandbox chưa có (tools/extract/src/extract-jass-gear.mjs).
        string jassGearPath = Path.Combine(contentDir, "jass-gear.json");
        if (File.Exists(jassGearPath))
        {
            string txt = File.ReadAllText(jassGearPath);
            hashBuilder.Append("jass-gear.json:").Append(txt);
            var gear = JsonSerializer.Deserialize<JassGearFile>(txt, Opts);
            foreach (var item in gear?.Items ?? new())
                db.Items.TryAdd(item.Id, item);
        }

        byte[] hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(hashBuilder.ToString()));
        db.ContentHash = Convert.ToHexString(hashBytes)[..16];
        return db;
    }
}

public sealed class JassGearFile
{
    public List<ItemDefinition> Items { get; set; } = new();
}
