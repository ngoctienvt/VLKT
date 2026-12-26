using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VLKT.Core;
using VLKT.Core.AutoPlay;
using Xunit;

namespace VLKT.Core.Tests;

public class AutoPresetTests
{
    private static ContentDatabase LoadRealContent()
    {
        string dir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Content"));
        return ContentDatabase.LoadFromDirectory(dir);
    }

    [Fact]
    public void AllBranchesHaveValidPreset_AllSkillIdsExistAndMatchBranch_AllCombosValid()
    {
        var db = LoadRealContent();
        Assert.True(db.AutoPresets.Count >= 20, $"Expected >= 20 presets, got {db.AutoPresets.Count}");

        foreach (var sect in db.Sects.Values)
        {
            foreach (var branch in sect.Branches)
            {
                string key = AutoPresetLoader.Key(sect.Id, branch.Id);
                Assert.True(db.AutoPresets.TryGetValue(key, out var preset) && preset != null,
                    $"Thiếu preset cho nhánh {key}");

                var branchSet = new HashSet<string>(branch.SkillIds);

                void AssertSkill(string id, string field)
                {
                    Assert.True(db.Skills.ContainsKey(id), $"Preset {key}.{field}: skill '{id}' không tồn tại trong skills.json");
                    Assert.True(branchSet.Contains(id), $"Preset {key}.{field}: skill '{id}' không thuộc nhánh {key}");
                }

                foreach (var (skId, role) in preset!.Roles)
                {
                    AssertSkill(skId, "roles");
                    Assert.True(AutoSkillClassifier.TryParseRole(role, out _), $"Preset {key}: vai trò '{role}' không hợp lệ");
                }
                foreach (var skId in preset.Priority) AssertSkill(skId, "priority");
                foreach (var skId in preset.Spread) AssertSkill(skId, "spread");
                foreach (var skId in preset.ZoneSkills) AssertSkill(skId, "zoneSkills");
                if (preset.HoldResource is { Skill.Length: > 0 } hr) AssertSkill(hr.Skill, "holdResource");

                foreach (var combo in preset.Combos)
                {
                    foreach (var skId in combo.Path) AssertSkill(skId, "combos");
                    Assert.True(AutoComboPlanner.IsValidComboPath(combo.Path, db.Skills),
                        $"Preset {key}: đường chuỗi {string.Join(" -> ", combo.Path)} không khớp RequiresComboFrom");
                }
            }
        }
    }

    [Fact]
    public void ChangingPriorityOrDisablingSkill_ChangesBrainDecision()
    {
        var s1 = new SkillDefinition
        {
            Id = "sk_a", Name = "A", Cooldown = 3, ManaCost = 10, Range = 6,
            Cast = new SkillCastSpec { Targeting = SkillTargeting.Unit },
            Effects = new List<SkillEffectDef> { new() { Kind = SkillEffectKind.Damage, StatScale = 2.0 } }
        };
        var s2 = new SkillDefinition
        {
            Id = "sk_b", Name = "B", Cooldown = 3, ManaCost = 10, Range = 6,
            Cast = new SkillCastSpec { Targeting = SkillTargeting.Unit },
            Effects = new List<SkillEffectDef> { new() { Kind = SkillEffectKind.Damage, StatScale = 2.0 } }
        };
        var mob = new AutoEntityInfo("m1", "Quái", 20, 0, 1000, 1000, false, false, true, 2, 0);
        var snap = new AutoPlaySnapshot
        {
            NowSeconds = 10, CombatTimeSeconds = 10,
            Self = new AutoSelfState
            {
                Id = "p1", CurrentHp = 1000, MaxHp = 1000, CurrentMp = 1000, MaxMp = 1000,
                IsAlive = true, CanCast = true,
                SkillLevels = new Dictionary<string, int> { ["sk_a"] = 10, ["sk_b"] = 10 }
            },
            BranchSkills = new[] { s1, s2 },
            SelectedTarget = mob,
            NearbyEnemies = new[] { mob }
        };

        var cfg1 = new AutoPlayConfig { Tier = AutoPlayTier.Combat, SkillPriorityOrder = new List<string> { "sk_a", "sk_b" } };
        Assert.Equal("sk_a", AutoPlayBrain.Decide(snap, cfg1, null, new AutoPlayState()).SkillId);

        // Đổi thứ tự ưu tiên -> chọn sk_b
        var cfg2 = new AutoPlayConfig { Tier = AutoPlayTier.Combat, SkillPriorityOrder = new List<string> { "sk_b", "sk_a" } };
        Assert.Equal("sk_b", AutoPlayBrain.Decide(snap, cfg2, null, new AutoPlayState()).SkillId);

        // Tắt sk_b -> quay về sk_a
        cfg2.SetSkillDisabled("sk_b", true);
        Assert.Equal("sk_a", AutoPlayBrain.Decide(snap, cfg2, null, new AutoPlayState()).SkillId);
    }

    [Fact]
    public void RealData_NguDocTaHiep_SummonsCuongThi_AndDoesNotSpamPetBuffs()
    {
        var db = LoadRealContent();
        var branch = db.Sects["ngu_doc"].Branches.First(b => b.Id == "ta_hiep");
        var skills = branch.SkillIds.Select(id => db.Skills[id]).ToList();
        var levels = skills.ToDictionary(s => s.Id, _ => 10);
        var preset = db.GetAutoPreset("ngu_doc", "ta_hiep");
        var mob = new AutoEntityInfo("m1", "Quái", 40, 0, 1000, 1000, false, false, true, 3, 0);
        var cfg = new AutoPlayConfig { Tier = AutoPlayTier.Combat };

        // Chưa có Cương Thi -> gọi ngu_doc_02 (Ngự Thi Thuật) trước
        var snapNoPet = new AutoPlaySnapshot
        {
            NowSeconds = 10, CombatTimeSeconds = 10,
            Self = new AutoSelfState
            {
                Id = "p1", SectId = "ngu_doc", Branch = "ta_hiep",
                CurrentHp = 1000, MaxHp = 1000, CurrentMp = 2000, MaxMp = 2000,
                IsAlive = true, CanCast = true, SkillLevels = levels,
                ActivePetKinds = new HashSet<string>()
            },
            BranchSkills = skills, SelectedTarget = mob, NearbyEnemies = new[] { mob }
        };
        var i1 = AutoPlayBrain.Decide(snapNoPet, cfg, preset, new AutoPlayState());
        Assert.Equal("ngu_doc_02", i1.SkillId);

        // Đã có Cương Thi và thú đã mang buff Thôi Thi + Tà Độc -> không spam lại buff thú
        var snapWithPetBuffs = new AutoPlaySnapshot
        {
            NowSeconds = 10, CombatTimeSeconds = 10,
            Self = new AutoSelfState
            {
                Id = "p1", SectId = "ngu_doc", Branch = "ta_hiep",
                CurrentHp = 1000, MaxHp = 1000, CurrentMp = 2000, MaxMp = 2000,
                IsAlive = true, CanCast = true, SkillLevels = levels,
                ActivePetKinds = new HashSet<string> { "cuong_thi" },
                ActiveBuffs = new[] { new AutoBuffSnapshot(AutoSkillClassifier.PrimaryBuffId(db.Skills["ngu_doc_10"]), 60, false) },
                ActivePetBuffs = new[]
                {
                    new AutoBuffSnapshot("thoi_thi_ta_khi", 200, false),
                    new AutoBuffSnapshot("ta_doc_cong", 150, false)
                }
            },
            BranchSkills = skills, SelectedTarget = mob, NearbyEnemies = new[] { mob }
        };
        var i2 = AutoPlayBrain.Decide(snapWithPetBuffs, cfg, preset, new AutoPlayState());
        Assert.NotEqual("ngu_doc_02", i2.SkillId);
        Assert.NotEqual("ngu_doc_09", i2.SkillId);
        Assert.NotEqual("ngu_doc_11", i2.SkillId);
    }

    [Fact]
    public void RealData_DuongMonTrapLimit_AndThuyYenDanceBlock_WorkCorrectly()
    {
        var db = LoadRealContent();
        var cfg = new AutoPlayConfig { Tier = AutoPlayTier.Combat };
        var mob = new AutoEntityInfo("m1", "Quái", 40, 0, 1000, 1000, false, false, true, 3, 0);

        // Đường Môn: Tỏa Mệnh Châm (maxActive = 2) đã đặt đủ 2 bẫy -> bị chặn bởi TrapLimitReached
        var toaMenh = db.Skills["duong_mon_11"];
        var snapTrapFull = new AutoPlaySnapshot
        {
            NowSeconds = 10, CombatTimeSeconds = 10,
            Self = new AutoSelfState
            {
                Id = "p1", CurrentHp = 1000, MaxHp = 1000, CurrentMp = 2000, MaxMp = 2000,
                IsAlive = true, CanCast = true,
                SkillLevels = new Dictionary<string, int> { ["duong_mon_11"] = 10 },
                ActiveTrapCounts = new Dictionary<string, int> { ["duong_mon_11"] = 2 }
            },
            BagItems = new[] { new AutoBagItem("i1", "orig_13_co_quan", 50, null) },
            BranchSkills = new[] { toaMenh }, SelectedTarget = mob, NearbyEnemies = new[] { mob }
        };
        Assert.Equal(CastGateResult.TrapLimitReached, AutoCastGate.Check(toaMenh, snapTrapFull, cfg, mob, true, out _, out _));

        // Thúy Yên Vũ Tiên: đang múa -> Mộng Xà (Dance != null) bị chặn bởi BlockedWhileDancing
        var mongXa = db.Skills["thuy_yen_10"];
        var snapDancing = new AutoPlaySnapshot
        {
            NowSeconds = 10, CombatTimeSeconds = 10,
            Self = new AutoSelfState
            {
                Id = "p1", CurrentHp = 1000, MaxHp = 1000, CurrentMp = 2000, MaxMp = 2000,
                IsAlive = true, CanCast = true, IsDancing = true, DanceSkillId = "thuy_yen_03",
                SkillLevels = new Dictionary<string, int> { ["thuy_yen_10"] = 10 }
            },
            BranchSkills = new[] { mongXa }, SelectedTarget = mob, NearbyEnemies = new[] { mob }
        };
        Assert.Equal(CastGateResult.BlockedWhileDancing, AutoCastGate.Check(mongXa, snapDancing, cfg, mob, true, out _, out _));
    }

    [Fact]
    public void All21Branches_SmokeDecideAtTier2_ProducesValidActionWithoutMoving()
    {
        var db = LoadRealContent();
        var bag = new List<AutoBagItem>
        {
            new("b1", "orig_10_thien_phat_chau", 99, null),
            new("b2", "orig_11_pha_ma_chu", 99, null),
            new("b3", "orig_12_bao_ten", 99, null),
            new("b4", "orig_13_co_quan", 99, null),
            new("b5", "orig_14_am_khi", 99, null),
        };
        var co = Enum.GetValues<CoKind>().ToDictionary(k => k, _ => 50);
        var mob = new AutoEntityInfo("m1", "Quái", 50, 0, 5000, 5000, false, false, true, 2, 0);
        var cfg = new AutoPlayConfig { Tier = AutoPlayTier.Combat };

        foreach (var sect in db.Sects.Values)
        {
            foreach (var branch in sect.Branches)
            {
                var skills = branch.SkillIds.Select(id => db.Skills[id]).ToList();
                var levels = skills.ToDictionary(s => s.Id, _ => 10);
                var preset = db.GetAutoPreset(sect.Id, branch.Id);
                var snap = new AutoPlaySnapshot
                {
                    NowSeconds = 10, CombatTimeSeconds = 10,
                    Self = new AutoSelfState
                    {
                        Id = "p1", SectId = sect.Id, Branch = branch.Id, Level = 100, ChuyenSinh = 4,
                        CurrentHp = 10000, MaxHp = 10000, CurrentMp = 10000, MaxMp = 10000,
                        NoKhi = 10, MaxNoKhi = 10, IsAlive = true, CanCast = true, IsMounted = sect.Id == "duong_gia",
                        SkillLevels = levels, CoMauCounts = co,
                        ActivePetKinds = new HashSet<string> { "cuong_thi" }
                    },
                    BagItems = bag, BranchSkills = skills, SelectedTarget = mob, NearbyEnemies = new[] { mob }
                };

                var intent = AutoPlayBrain.Decide(snap, cfg, preset, new AutoPlayState());
                Assert.NotEqual(AutoIntentKind.Move, intent.Kind);
                Assert.True(intent.Kind is AutoIntentKind.CastSkill or AutoIntentKind.ToggleAutoAttack,
                    $"Nhánh {sect.Id}/{branch.Id} trả về {intent.Kind} ({intent.Reason}) thay vì ra chiêu");
            }
        }
    }
}
