using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class HeroModelsTests
{
    [Theory]
    [InlineData("thieu_lam:vo_tong", "war3mapImported/hero_thieulamquyennew6.glb")]
    [InlineData("thieu_lam:tuc_gia", "war3mapImported/hero_thieulamdao5.glb")]
    [InlineData("vo_dang:dao_gia", "war3mapImported/hero_vodangkiem2.glb")]
    [InlineData("vo_dang:tuc_gia", "war3mapImported/hero_vodangbut2.glb")]
    [InlineData("ngu_doc:co_su", "war3mapImported/hero_ngudoccosu-ride2.glb")]
    [InlineData("con_lon:kiem_ton", "war3mapImported/hero_conlonthiensu6.glb")]
    [InlineData("thuy_yen:linh_nu", "war3mapImported/hero_thuyyenlinhnu4.glb")]
    [InlineData("minh_giao:thanh_chien", "war3mapImported/hero_minhgiaothanhchien2.glb")]
    [InlineData("duong_gia", "war3mapImported/hero_duonggiathuong6.glb")]
    public void BranchModel_FromJassHeroUnits(string key, string glb) => Assert.Equal(glb, HeroModels.For(key));

    [Theory]
    [InlineData("minh_giao:thanh_chien", "Trương Vô Kỵ", true)]
    [InlineData("minh_giao:tran_binh", "Trương Vô Kỵ", false)]
    [InlineData("minh_giao:thanh_chien", "Hiệp Khách", false)]
    public void WujiModelRequiresNameAndBranch(string sect, string name, bool expected)
        => Assert.Equal(expected, HeroModels.IsWuji(sect, name));

    [Fact]
    public void EmptyKey_HasNoModel() => Assert.Null(HeroModels.For(""));
}
