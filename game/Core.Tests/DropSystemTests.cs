using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class DropSystemTests
{
    private sealed class ZeroRng : Random
    {
        public override double NextDouble() => 0.0;
        public override int Next(int minValue, int maxValue) => minValue;
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "game", "Content")))
                return dir.FullName;
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("Could not locate repo root containing game/Content.");
    }

    [Fact]
    public void ZeroChance_NeverDrops_EvenWhenRngReturnsZero()
    {
        var dt = new DropTable
        {
            Id = "zero_test",
            SilverChance = 0.0,
            MinSilver = 10,
            MaxSilver = 20,
            GoldChance = 0.0,
            MinGold = 1,
            MaxGold = 5,
            Entries = { new DropEntry { ItemId = "pot_hp_1", BaseChance = 0.0 } }
        };

        var res = dt.RollDetailed(luckStat: 100, new ZeroRng(), dropRateMul: 2.0, currencyMul: 2.0);
        Assert.Equal(0, res.Silver);
        Assert.Equal(0, res.Gold);
        Assert.Empty(res.Items);
    }

    [Fact]
    public void SilverAndGold_RespectChance_Range_And_CurrencyMultiplier()
    {
        var dt = new DropTable
        {
            Id = "currency_test",
            SilverChance = 1.0,
            MinSilver = 100,
            MaxSilver = 200,
            GoldChance = 1.0,
            MinGold = 5,
            MaxGold = 10
        };

        var rng = new Random(12345);
        for (int i = 0; i < 50; i++)
        {
            var normal = dt.RollDetailed(0, rng, dropRateMul: 1.0, currencyMul: 1.0);
            Assert.InRange(normal.Silver, 100, 200);
            Assert.InRange(normal.Gold, 5, 10);

            var hell = dt.RollDetailed(0, rng, dropRateMul: 1.5, currencyMul: 1.6);
            Assert.InRange(hell.Silver, 160, 320);
            Assert.InRange(hell.Gold, 8, 16);
        }
    }

    [Fact]
    public void MaxDrops_CapsOptionalDrops_WithoutDroppingGuaranteedEntries()
    {
        var dt = new DropTable
        {
            Id = "cap_test",
            MaxDrops = 2,
            Entries =
            {
                new DropEntry { ItemId = "guaranteed_item", BaseChance = 0.0, Guaranteed = true },
                new DropEntry { ItemId = "opt_1", BaseChance = 1.0 },
                new DropEntry { ItemId = "opt_2", BaseChance = 1.0 },
                new DropEntry { ItemId = "opt_3", BaseChance = 1.0 },
                new DropEntry { ItemId = "opt_4", BaseChance = 1.0 }
            }
        };

        var res = dt.RollDetailed(0, new Random(7));
        Assert.Equal(3, res.Items.Count); // 1 guaranteed + 2 capped optional
        Assert.Contains(res.Items, x => x.ItemId == "guaranteed_item");
    }

    [Fact]
    public void LuckStat_IncreasesDropRate_AndNegativeLuckDoesNotReduceBelowBase()
    {
        var dt = new DropTable
        {
            Id = "luck_test",
            Entries = { new DropEntry { ItemId = "pot_hp_1", BaseChance = 0.2 } }
        };

        int dropsBase = 0, dropsNeg = 0, dropsHigh = 0;
        var rng1 = new Random(99);
        var rng2 = new Random(99);
        var rng3 = new Random(99);
        for (int i = 0; i < 1000; i++)
        {
            if (dt.RollDetailed(0, rng1).Items.Count > 0) dropsBase++;
            if (dt.RollDetailed(-50, rng2).Items.Count > 0) dropsNeg++;
            if (dt.RollDetailed(100, rng3).Items.Count > 0) dropsHigh++;
        }

        Assert.Equal(dropsBase, dropsNeg);
        Assert.True(dropsHigh > dropsBase + 100, $"Expected high luck ({dropsHigh}) to drop significantly more than base ({dropsBase}).");
    }

    [Fact]
    public void ContentDatabase_AllDropTables_AreValid_AndReferenceExistingItems()
    {
        string contentDir = Path.Combine(FindRepoRoot(), "game", "Content");
        var db = ContentDatabase.LoadFromDirectory(contentDir);

        Assert.NotEmpty(db.DropTables);
        foreach (var dt in db.DropTables.Values)
        {
            Assert.InRange(dt.SilverChance, 0.0, 1.0);
            Assert.InRange(dt.GoldChance, 0.0, 1.0);
            Assert.True(dt.MinSilver >= 0 && dt.MinSilver <= dt.MaxSilver, $"{dt.Id} has invalid silver range");
            Assert.True(dt.MinGold >= 0 && dt.MinGold <= dt.MaxGold, $"{dt.Id} has invalid gold range");
            foreach (var e in dt.Entries)
            {
                bool hasPool = e.PoolItemIds is { Count: > 0 };
                if (hasPool)
                {
                    foreach (var pid in e.PoolItemIds!)
                        Assert.True(db.Items.ContainsKey(pid), $"{dt.Id} pool references missing item '{pid}'");
                }
                else
                {
                    Assert.True(db.Items.ContainsKey(e.ItemId), $"{dt.Id} references missing item '{e.ItemId}'");
                }
                Assert.InRange(e.BaseChance, 0.0, 1.0);
                Assert.True(e.MinQty >= 1 && e.MinQty <= e.MaxQty, $"{dt.Id}/{e.ItemId} has invalid qty range");
            }
        }
    }

    [Fact]
    public void ContentAndMobCatalog_AssignCorrectDropTables_ByMobType()
    {
        string root = FindRepoRoot();
        var db = ContentDatabase.LoadFromDirectory(Path.Combine(root, "game", "Content"));

        // 1. Regular train tables must never drop boss-exclusive equipment
        var bossExclusivePrefixes = new[] { "wpn_tang_kiem", "arm_tang_kiem", "wpn_tuyet_the_cs5", "arm_bach_kim_cs10", "kimxa_" };
        foreach (var trainId in new[] { "drop_train_lv1", "drop_train_lv30", "drop_train_lv60", "drop_train_cs1", "drop_train_cs4", "drop_dg_mob_b0", "drop_dg_mob_cs1", "drop_dg_mob_cs5" })
        {
            Assert.True(db.DropTables.TryGetValue(trainId, out var dt), $"Missing drop table '{trainId}'");
            Assert.Equal(0, dt.MaxGold);
            foreach (var e in dt.Entries)
            {
                Assert.False(
                    bossExclusivePrefixes.Any(p => e.ItemId.StartsWith(p, StringComparison.Ordinal)),
                    $"Non-boss table '{trainId}' should not drop boss item '{e.ItemId}'");
            }
        }

        // 2. Content.Mobs & Content.Dungeons reference valid drop tables
        foreach (var mob in db.Mobs.Values)
            Assert.True(db.DropTables.ContainsKey(mob.DropTableId), $"Mob '{mob.Id}' references missing drop table '{mob.DropTableId}'");

        foreach (var dg in db.Dungeons.Values)
        {
            foreach (var stg in dg.Stages)
            {
                if (!string.IsNullOrWhiteSpace(stg.DropTableId))
                    Assert.True(db.DropTables.ContainsKey(stg.DropTableId), $"Dungeon '{dg.Id}' stage {stg.StageIndex} boss/stage drop '{stg.DropTableId}' missing");
                if (stg.HasAnyBoss && !string.IsNullOrWhiteSpace(stg.BossUnitId))
                    Assert.True(db.DropTables.ContainsKey(stg.DropTableId), $"Dungeon '{dg.Id}' stage {stg.StageIndex} has boss '{stg.BossUnitId}' but missing drop '{stg.DropTableId}'");
                if (stg.ExtraBosses != null)
                {
                    foreach (var eb in stg.ExtraBosses)
                        if (!string.IsNullOrWhiteSpace(eb.DropTableId))
                            Assert.True(db.DropTables.ContainsKey(eb.DropTableId), $"Dungeon '{dg.Id}' stage {stg.StageIndex} extra boss '{eb.UnitId}' missing drop '{eb.DropTableId}'");
                }
                if (!string.IsNullOrWhiteSpace(stg.MobDropTableId))
                {
                    Assert.True(db.DropTables.ContainsKey(stg.MobDropTableId), $"Dungeon '{dg.Id}' stage {stg.StageIndex} mob drop '{stg.MobDropTableId}' missing");
                    if (!string.IsNullOrWhiteSpace(stg.DropTableId))
                        Assert.NotEqual(stg.DropTableId, stg.MobDropTableId);
                }
                if (!string.IsNullOrWhiteSpace(stg.ChestDropTableId))
                    Assert.True(db.DropTables.ContainsKey(stg.ChestDropTableId), $"Dungeon '{dg.Id}' stage {stg.StageIndex} chest drop '{stg.ChestDropTableId}' missing");
            }
        }

        // 3. Raw mob-catalog.json: static dummies have no drop table; every non-dummy has a valid drop table matching boss/creep role
        string catalogPath = Path.Combine(root, "data", "raw", "mob-catalog.json");
        if (File.Exists(catalogPath))
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(catalogPath));
            foreach (var prop in doc.RootElement.EnumerateObject())
            {
                var el = prop.Value;
                bool isDummy = el.GetProperty("isStaticDummy").GetBoolean();
                bool isBoss = el.GetProperty("isBoss").GetBoolean();
                string dropId = el.GetProperty("dropTableId").GetString() ?? "";

                if (isDummy)
                {
                    Assert.Equal("", dropId);
                }
                else
                {
                    Assert.True(db.DropTables.ContainsKey(dropId), $"Catalog unit '{prop.Name}' references missing drop table '{dropId}'");
                    if (!isBoss)
                        Assert.True(dropId.StartsWith("drop_train_") || dropId.StartsWith("drop_tk_") || dropId.StartsWith("drop_tmt_") || dropId.StartsWith("drop_tvtc_") || dropId.StartsWith("drop_std_") || dropId.StartsWith("drop_tqc_") || dropId.StartsWith("drop_npd_"), $"Catalog creep/prop '{prop.Name}' has unexpected drop table '{dropId}'");
                    else
                        Assert.True(dropId.StartsWith("drop_wb_") || dropId == "drop_tang_kiem", $"Catalog boss '{prop.Name}' has unexpected drop table '{dropId}'");
                }
            }
        }
    }
}
