using System.Linq;
using System.Text.RegularExpressions;
using VLKT.Core;
using VLKT.Core.Wiki;
using Xunit;

namespace VLKT.Core.Tests;

public class WikiBuildTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
    private static readonly WikiContext Ctx = new(Db);
    private static readonly WikiBook Book = WikiBuilder.Build(Ctx);
    private static readonly GearCosts Costs = new(Ctx);

    private static BranchProfile Profile(string sect, string branch) => BuildAdvisor.Profile(Db, Costs, Db.Sects[sect], Db.Sects[sect].Branches.First(b => b.Id == branch));

    [Fact]
    public void EveryPlayableBranch_HasABuildPage_LinkedBothWays()
    {
        int playable = 0;
        foreach (var s in Db.Sects.Values)
            foreach (var b in s.Branches)
            {
                bool hasSkills = Db.Skills.Values.Any(k => k.SectId == s.Id && k.Branch == b.Id);
                var page = Book.Find(WikiBuilder.BuildId(s.Id, b.Id));
                Assert.Equal(hasSkills, page != null);
                if (page == null) continue;
                playable++;
                Assert.Contains(page.Blocks, x => x.Link == $"sect/{s.Id}/{b.Id}");
                Assert.Contains(Book.Find($"sect/{s.Id}/{b.Id}")!.Blocks, x => x.Link == page.Id);
                // Năm bậc đồ môn phái và ít nhất một thẻ cho mỗi mốc.
                Assert.True(page.Blocks.Count(x => x.Kind == WikiBlockKind.GearSet) >= 5 + 7);
                Assert.Equal(5, page.Blocks.First(x => x.Kind == WikiBlockKind.Evolution).Steps.Count);
            }
        Assert.Equal(19, playable);
    }

    [Fact]
    public void GearBlocks_AreFilled_AndLinksWork()
    {
        var blocks = Book.Pages.SelectMany(p => p.Blocks).ToList();
        Assert.All(blocks.Where(b => b.Kind == WikiBlockKind.GearSet), b => { Assert.NotEmpty(b.Title); Assert.NotEmpty(b.Pieces); });
        Assert.All(blocks.Where(b => b.Kind == WikiBlockKind.Evolution), b =>
        {
            Assert.NotEmpty(b.Steps);
            Assert.All(b.Steps, s => { Assert.NotEmpty(s.Pieces); Assert.True(s.Link.Length == 0 || Book.Find(s.Link) != null, s.Link); });
        });
        foreach (string text in blocks.SelectMany(b => b.Steps.SelectMany(s => new[] { s.Title, s.How }).Concat(b.Pieces.Select(p => p.Name))))
            Assert.DoesNotMatch(new Regex(@"map_equip_|null|  |\(\)|: \.|, ,"), text);
    }

    [Theory]
    [InlineData("cai_bang", "tinh_y", DamageKind.Physical, false)]
    [InlineData("thuy_yen", "vu_tien", DamageKind.Physical, false)]
    [InlineData("ngu_doc", "co_su", DamageKind.Internal, true)]
    [InlineData("ngu_doc", "ta_hiep", DamageKind.Physical, true)]
    [InlineData("vo_dang", "dao_gia", DamageKind.Internal, false)]
    public void Profile_ReadsDamageKindFromSkills(string sect, string branch, DamageKind kind, bool poison)
    {
        var p = Profile(sect, branch);
        Assert.Equal(kind, p.Kind);
        Assert.Equal(poison, p.UsesPoison);
    }

    [Theory]
    [InlineData("tu-quang", 14, "Tử Quang Bá Vương Đao")]
    [InlineData("pha-quan", 14, "Độ Nan Tôn Giả Phật Đao")]
    [InlineData("huyet-sat", 13, "Huyết Sát Song Trảo")]
    public void FamilyWeapon_BelongsToTheBranch(string family, int b2, string expected)
        => Assert.Contains(GearFamilies.Get(family).CodesFor(b2).Select(Costs.Item), i => i?.Slot == EquipSlot.Weapon && i.Name == expected);

    [Fact]
    public void UpgradeCosts_MatchTheRunningRecipes()
    {
        var tuQuang = GearFamilies.Get("tu-quang");
        var vienDe = GearFamilies.Of(GearFamilies.All.First(f => f.Name == "Tử Quang Viêm Đế").Base + 1)!;
        var up = Costs.Upgrade(tuQuang.Base + 1, vienDe.Base + 1)!;
        Assert.Equal("600 vàng, 100.000 tích lũy Tử Quang Các, Thất Thải Linh Lung, Viêm Đế Thạch, 25 Thiên Thạch Tinh Thạch", up.Text);
        Assert.Equal(GearCarry.EnhanceAndGems, up.Carry);
        // Hoàng Kim lên Trấn Phái của Thiếu Lâm Tục Gia (nhánh 14).
        var top = Costs.Upgrade(7414, 8614)!;
        Assert.Equal(2000, top.Gold);
        Assert.Equal(GearCarry.EnhanceAndGems, top.Carry);
        Assert.Null(Costs.Upgrade(7414, 8613));
    }

    [Fact]
    public void EveryGearFamily_CanBeObtained()
        => Assert.DoesNotContain(GearFamilies.All.SelectMany(f => Enumerable.Range(1, 19).SelectMany(f.CodesFor)), Costs.Unobtainable);

    [Fact]
    public void EveryUpgradeStep_HasACost()
        => Assert.All(GearFamilies.All.Where(f => GearFamilies.PreviousOf(f) != null), f =>
        {
            var prev = GearFamilies.PreviousOf(f)!;
            Assert.All(f.CodesFor(14), code => Assert.NotNull(Costs.Upgrade(code - f.Base + prev.Base, code)));
        });

    [Fact]
    public void EveryMaterial_HasASource()
    {
        var gear = new GearBook(Ctx, Book.Pages);
        var mats = GearFamilies.All.SelectMany(f => f.CodesFor(14)).Select(gear.CostOf)
            .Concat(Enumerable.Range(1, 19).SelectMany(SectGear.TiersOf).SelectMany(t => t.Codes).Select(Costs.Craft))
            .OfType<GearCost>().SelectMany(k => k.Materials).Where(m => !m.Craft).Select(m => m.Name).Distinct();
        Assert.All(mats, m => Assert.NotEmpty(gear.SourcesOf(m)));
    }

    [Fact]
    public void Advisor_PicksWearableObtainableGear_AndBalancedIsTougher()
    {
        var profile = Profile("thieu_lam", "tuc_gia");
        var advisor = new BuildAdvisor(Db, Costs, profile);
        foreach (int cs in new[] { 0, 3, 5, 8, 12 })
        {
            var attack = advisor.Best(cs, balanced: false);
            var balanced = advisor.Best(cs, balanced: true);
            foreach (var pick in new[] { attack, balanced })
            {
                Assert.Equal(6, pick.Codes.Select(c => Costs.Item(c)!.Slot).Distinct().Count());
                Assert.All(pick.Codes, c => Assert.True(Costs.Item(c)!.ReqChuyenSinh <= cs));
                Assert.DoesNotContain(pick.Codes, Costs.Unobtainable);
            }
            Assert.True(attack.Damage >= balanced.Damage);
            Assert.True(balanced.Damage * balanced.Toughness >= attack.Damage * attack.Toughness);
        }
    }

    [Fact]
    public void SetBonuses_FollowEquippedPieces()
    {
        var gear = new GearBook(Ctx, Book.Pages);
        var armor = GearFamilies.Get("tu-quang").CodesFor(0).ToList();
        Assert.Empty(gear.BonusLines(armor));
        var tier = SectGear.TiersOf(14)[1].Codes;
        Assert.Equal(new[] { "2 món: Chính xác +250", "3 món: Tăng sát thương ngoại +15%" }, gear.BonusLines(tier));
        Assert.Equal(new[] { "2 món: Chính xác +250" }, gear.BonusLines(tier.Take(2)));
    }
}
