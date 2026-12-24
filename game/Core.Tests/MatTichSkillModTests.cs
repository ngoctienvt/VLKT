using System.Collections.Generic;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Khung hiệu lực yếu quyết trong chiêu: đường dẫn trường, add / mul / set / enable, xác suất, bản sao không đụng bản gốc.</summary>
public class MatTichSkillModTests
{
    private static MatTichMods Mods(int b2, params (int idx, bool cc)[] eq)
    {
        var p = new ProgressionState { MatTichTier = 2, MatTichLevel = 100 };
        foreach (var (idx, cc) in eq)
        {
            p.Repeatable.YeuQuyet.Add(idx);
            if (cc) p.YeuQuyetCaoCap.Add(idx);
            Assert.Equal("", YeuQuyetRules.Equip(p, idx));
        }
        return YeuQuyetRules.Compute(p, b2);
    }

    private static SkillDefinition Skill() => new()
    {
        Id = "x", Slot = 3, Cooldown = 10,
        Effects = new List<SkillEffectDef>
        {
            new() { Kind = SkillEffectKind.Damage, Radius = 2, StatScale = 2,
                    Procs = new List<ProcDef> { new() { ChanceBase = 7 } } },
            new() { Kind = SkillEffectKind.Damage, Enabled = false }
        }
    };

    [Fact]
    public void Apply_ChangesCopy_NotOriginal()
    {
        // B2 1 ô 3 (La Hán Quyền Quyết): qd = 10 + 5 × 5 = 35, qo = 10 + 2 × 5 = 20.
        var m = Mods(1, (2, true));
        var sk = Skill();
        sk.MatTich = new()
        {
            new() { Path = "Effects[0].StatScale", Op = "mul", Scale = 0.01 },
            new() { CaoCap = true, Path = "Effects[0].Procs[0].ChanceBase", Op = "add" },
            new() { Path = "Cooldown", Op = "set", Base = 20, Scale = -0.1 },
            new() { Path = "Effects[1].Enabled", Op = "enable" },
            new() { Slot = 4, Path = "Effects[0].Radius", Op = "add" }   // ô 4 chưa khảm
        };
        var c = MatTichSkillMods.Apply(sk, m, () => 0);
        Assert.NotSame(sk, c);
        Assert.Equal(2 * 1.35, c.Effects[0].StatScale, 9);
        Assert.Equal(27, c.Effects[0].Procs[0].ChanceBase);
        Assert.Equal(20 - 3.5, c.Cooldown, 9);
        Assert.True(c.Effects[1].Enabled);
        Assert.Equal(2, c.Effects[0].Radius);
        // bản gốc giữ nguyên
        Assert.Equal(2, sk.Effects[0].StatScale);
        Assert.Equal(7, sk.Effects[0].Procs[0].ChanceBase);
        Assert.False(sk.Effects[1].Enabled);
        Assert.Equal(10, sk.Cooldown);
    }

    [Fact]
    public void Chance_RollsAgainstValue()
    {
        var m = Mods(1, (2, false));
        var sk = Skill();
        sk.MatTich = new() { new() { Path = "Effects[1].Enabled", Op = "enable", Chance = true } };
        Assert.True(MatTichSkillMods.Apply(sk, m, () => 35).Effects[1].Enabled);
        Assert.Same(sk, MatTichSkillMods.Apply(sk, m, () => 35.01));
        Assert.Same(sk, MatTichSkillMods.Apply(sk, MatTichMods.None, () => 0));
    }
}
