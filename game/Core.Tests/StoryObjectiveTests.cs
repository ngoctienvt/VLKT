using System;
using System.IO;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>
/// Mục tiêu từng bước cốt truyện suy từ cây lệnh JASS (StoryObjectives) và các bước đặc biệt:
/// trigger vùng (Vvb), Tháp Canh / Kho Lương Thực chạy zfw, đại phá Thiên Môn Trận (zKY).
/// </summary>
public class StoryObjectiveTests
{
    private static readonly Lazy<StoryQuestCatalog> Cat = new(() =>
        StoryQuestCatalog.Parse(File.ReadAllText(Path.Combine(TestPaths.ContentDir, "story-quests.json"))));

    private sealed class FixedRandom : Random
    {
        public override double NextDouble() => 0;
    }

    private static RepeatableQuestEnv Env()
    {
        var hero = new CombatEntity { Id = "h", Name = "Hiệp Khách", IsPlayer = true, Level = 200, ChuyenSinh = 12 };
        var inv = new Inventory { Silver = 0, Gold = 0 };
        inv.MaxBagSlots = 400;
        return new RepeatableQuestEnv
        {
            Prog = new ProgressionState(),
            Inv = inv,
            Hero = hero,
            Rng = new FixedRandom(),
            ResolveItem = i => $"it{i}",
        };
    }

    private static StoryWorld World() => new() { Spawn = _ => true, SpawnAlive = _ => false };

    private static StoryObjectiveContext Ctx(RepeatableQuestEnv env) => new()
    {
        UnitName = id => id,
        ItemName = i => $"#{i}",
        ItemCount = i => env.CountItem(i),
    };

    /// <summary>
    /// Đi hết từng chuỗi chỉ bằng những gì bảng mục tiêu nói: gom vật phẩm, hạ quái đủ số, gặp NPC, tới vùng, vượt phụ bản.
    /// Bước nào bảng mục tiêu không chỉ ra được cách qua thì người chơi cũng sẽ kẹt ở đó.
    /// </summary>
    [Fact]
    public void Every_chain_can_be_finished_by_following_its_objectives()
    {
        var cat = Cat.Value;
        foreach (var (chain, def) in cat.Chains)
        {
            if (chain == 15) continue;
            var env = Env();
            env.State.TanThuStage = 11;
            // điều kiện nhận chuỗi: chuỗi trước đã xong (vd Lần Theo Dấu Vết cần Hành Hiệp Trượng Nghĩa = 14)
            foreach (var t in cat.Goals[(chain, 0)].Talks)
                foreach (var (c, s) in t.Prereq.Where(x => x.Chain != 15)) env.Prog.Story.Step[c] = s;
            for (int guard = 0; StoryQuestRules.GetStep(env, chain) < def.Steps; guard++)
            {
                int step = StoryQuestRules.GetStep(env, chain);
                Assert.True(guard < 400, $"chuỗi {chain} lặp mãi ở bước {step}");
                Assert.True(cat.Goals.TryGetValue((chain, step), out var g), $"chuỗi {chain} bước {step}: không có mục tiêu");
                var lines = StoryObjectives.Describe(cat, chain, env.Prog, env.Hero.Level, env.Hero.ChuyenSinh, Ctx(env));
                Assert.True(lines.Count > 0, $"chuỗi {chain} bước {step}: bảng theo dõi trống");

                foreach (var t in g.Talks) foreach (var (item, n) in t.Items) env.Inv.AddItem($"it{item}", n);
                foreach (var c in g.Counters)
                    for (int i = 0; i < c.Need && StoryQuestRules.GetStep(env, chain) == step; i++)
                        StoryQuestRules.OnKill(cat, env, World(), c.Targets[0]);
                foreach (var s in g.Spawns.Where(s => s.ByNpc != null)) StoryQuestRules.Talk(cat, env, World(), s.ByNpc!);
                foreach (var k in g.Kills) if (StoryQuestRules.GetStep(env, chain) == step) StoryQuestRules.OnKill(cat, env, World(), k.Targets[0]);
                foreach (var t in g.Talks) if (StoryQuestRules.GetStep(env, chain) == step) StoryQuestRules.Talk(cat, env, World(), t.Npc);
                if (g.Region is { } r && StoryQuestRules.GetStep(env, chain) == step)
                    StoryQuestRules.OnEnterRegion(cat, env, World(), r.CenterWorld.X, r.CenterWorld.Z);
                if (g.Dungeon != null && StoryQuestRules.GetStep(env, chain) == step) StoryQuestRules.ThienMonTranCleared(cat, env);

                Assert.True(StoryQuestRules.GetStep(env, chain) > step,
                    $"chuỗi {chain} bước {step} kẹt: {string.Join(" | ", lines.Select(l => l.Text))}");
            }
        }
    }

    [Fact]
    public void Tracker_says_who_to_meet_instead_of_only_story_text()
    {
        var env = Env();
        env.Prog.Story.Step[1] = 1;   // ảnh chụp: Thân Thế Chi Mê vừa nhận
        var l = StoryObjectives.Describe(Cat.Value, 1, env.Prog, 50, 0, Ctx(env));
        Assert.Equal("Gặp n02A", Assert.Single(l).Text);

        env.Prog.Story.Step[2] = 2;   // Vì Nước Vì Dân: hạ 30 Lưu Manh
        env.Prog.Story.Count[2] = 12;
        Assert.Contains(StoryObjectives.Describe(Cat.Value, 2, env.Prog, 50, 0, Ctx(env)), x => x.Text == "Hạ n00J: 12/30");

        env.Prog.Story.Step[3] = 1;   // Hành Hiệp Trượng Nghĩa: 6 Ngọc Khí rơi từ Lưu Manh rồi mang về
        var h = StoryObjectives.Describe(Cat.Value, 3, env.Prog, 50, 0, Ctx(env));
        Assert.Equal(new[] { "Thu thập #88: 0/6 (rơi từ n00J)", "Mang tới n028" }, h.Select(x => x.Text));
    }

    [Fact]
    public void Level_gate_is_shown_as_blocked()
    {
        var env = Env();
        env.Prog.Story.Step[1] = 13;  // n02G cần cấp 30
        var l = StoryObjectives.Describe(Cat.Value, 1, env.Prog, 20, 0, Ctx(env));
        Assert.Contains(l, x => x.Blocked && x.Text.Contains("cấp 30"));
    }

    [Fact]
    public void Watch_tower_and_granary_count_for_vi_nuoc_vi_dan()
    {
        // n037 Tháp Canh / n038 Kho Lương Thực không có boss stats nhưng chỉ zfw (TAUREN) xét chúng
        var cat = Cat.Value;
        Assert.Contains("n037", cat.BossKillUnits);
        var env = Env();
        env.Prog.Story.Step[2] = 43;
        StoryQuestRules.OnKill(cat, env, World(), "n037");
        Assert.Equal(1, env.Prog.Story.Count[2]);
        StoryQuestRules.OnKill(cat, env, World(), "n037");
        Assert.Equal(44, StoryQuestRules.GetStep(env, 2));
        StoryQuestRules.OnKill(cat, env, World(), "n038");
        Assert.Equal(45, StoryQuestRules.GetStep(env, 2));
    }

    [Fact]
    public void Region_steps_advance_only_inside_the_rect()
    {
        var cat = Cat.Value;
        Assert.Equal(new[] { (5, 15), (6, 31), (7, 13), (18, 42) }, cat.Regions.Select(r => (r.Chain, r.Step)).OrderBy(x => x));
        var r = cat.Regions.Single(x => x.Chain == 5);
        var env = Env();
        env.Prog.Story.Step[5] = 15;
        Assert.False(StoryQuestRules.OnEnterRegion(cat, env, World(), r.CenterWorld.X + 20, r.CenterWorld.Z).Ok);
        Assert.Equal(15, StoryQuestRules.GetStep(env, 5));
        Assert.True(StoryQuestRules.OnEnterRegion(cat, env, World(), r.CenterWorld.X, r.CenterWorld.Z).Ok);
        Assert.Equal(16, StoryQuestRules.GetStep(env, 5));
    }

    [Fact]
    public void Thien_mon_tran_clear_finishes_step_24_with_jass_rewards()
    {
        var env = Env();
        env.Prog.Story.Step[4] = 24;
        int km = env.Prog.KinhMachPoints;
        Assert.True(StoryQuestRules.ThienMonTranCleared(Cat.Value, env).Ok);
        Assert.Equal(25, StoryQuestRules.GetStep(env, 4));
        Assert.Equal(6, env.CountItem(0x18C));
        Assert.Equal(km + 3, env.Prog.KinhMachPoints);
        Assert.False(StoryQuestRules.ThienMonTranCleared(Cat.Value, env).Ok);
    }

    [Fact]
    public void Npc_markers_show_start_and_current_step()
    {
        var cat = Cat.Value;
        var p = new ProgressionState();
        p.Repeatable.TanThuStage = 11;
        Assert.Equal('!', StoryObjectives.Marker(cat, "n029", p, 10, 0));    // Phạm Trọng Yêm giao Thân Thế Chi Mê
        Assert.Equal('\0', StoryObjectives.Marker(cat, "n029", p, 9, 0));    // chưa đủ cấp 10
        p.Story.Step[1] = 1;
        Assert.Equal('?', StoryObjectives.Marker(cat, "n02A", p, 10, 0));    // bước 1: gặp Đường Kỵ
        Assert.Equal('\0', StoryObjectives.Marker(cat, "n029", p, 10, 0));
    }

    [Fact]
    public void Every_chain_has_an_npc_that_can_start_it()
    {
        var missing = Cat.Value.Chains.Keys.Where(c => !Cat.Value.Goals.TryGetValue((c, 0), out var g) || g.Talks.Count == 0);
        Assert.Empty(missing);
    }

    [Fact]
    public void Chain_can_start_only_when_level_and_required_chain_are_met()
    {
        var cat = Cat.Value;
        var p = new ProgressionState();
        Assert.False(StoryObjectives.CanStart(cat, 1, p, 10, 0));   // chưa xong Tân Thủ
        p.Repeatable.TanThuStage = 11;
        Assert.False(StoryObjectives.CanStart(cat, 1, p, 9, 0));
        Assert.True(StoryObjectives.CanStart(cat, 1, p, 10, 0));
        p.Story.Step[1] = 1;
        Assert.False(StoryObjectives.CanStart(cat, 1, p, 10, 0));   // đang làm
    }
}
