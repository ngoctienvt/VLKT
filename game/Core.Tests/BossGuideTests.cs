using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using VLKT.Core;
using VLKT.Core.Wiki;
using Xunit;

namespace VLKT.Core.Tests;

public sealed class BossGuideTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
    private static IEnumerable<MobCatalogEntry> Bosses => Db.Sandbox!.Units.Values.Where(u => u.IsBoss && MobSkillCatalog.For(u.UnitId) != null);
    private static BossGuide Guide(string id, int? cs = null) => BossGuide.For(Db, id, cs ?? Db.Sandbox!.Units[id].ChuyenSinh, ElementType.VoHe)!;
    private static BossMove Move(string id, string slot) => Guide(id).Moves.Single(m => m.Slot == slot);

    [Fact]
    public void UnknownUnitHasNoGuide() => Assert.Null(BossGuide.For(Db, "zzzz", 0, ElementType.VoHe));

    [Fact]
    public void StatsMatchWhatTheHostBuildsForThatRebirthTier()
    {
        var cat = Db.Sandbox!.Units["n06G"];
        var host = DungeonMobStats.BuildBoss(cat, 7, ElementType.Hoa);
        var g = BossGuide.For(Db, "n06G", 7, ElementType.Hoa)!;
        Assert.Equal((host.MaxHp, host.NgoaiCong, host.NgoaiPhong, host.NeTranh), (g.Stats.MaxHp, g.Attack, g.Stats.NgoaiPhong, g.Stats.NeTranh));
        Assert.True(g.Attack > Guide("n06G").Attack);
    }

    [Fact]
    public void HitDamageFollowsTheSkillFormula_AndRageSkipsBasicAttackProcs()
    {
        var g = Guide("n07W"); // Tức thì k = 16: FE = công × 0,051 × 16
        var slam = g.Moves.Single(m => m.Slot == "Tức thì");
        Assert.Equal(g.Attack * 0.051 * 16, g.HitDamage(slam, false), 3);
        Assert.Equal(g.Attack * 0.051 * 16 * 1.5, g.HitDamage(slam, true), 3);
        var ce = Guide("n0CE");
        var proc = ce.Moves.Single(m => m.Slot == "Đòn đánh");
        Assert.Equal(ce.HitDamage(proc, false), ce.HitDamage(proc, true), 6);
    }

    [Fact]
    public void EveryBossMoveIsExplainedWithoutBlanksOrInternalCodes()
    {
        var bad = new List<string>();
        foreach (var u in Bosses)
        {
            var kit = MobSkillCatalog.For(u.UnitId)!;
            var moves = Guide(u.UnitId).Moves;
            if (moves.Count != kit.All().Count()) bad.Add($"{u.UnitId}: {moves.Count} chiêu");
            foreach (var m in moves)
            {
                string text = string.Join(" ", new[] { m.Title, m.What, m.Avoid }.Concat(m.Dangers));
                if (m.What.Length == 0 || m.Avoid.Length == 0 || Regex.IsMatch(text, @"(?<![\d,.])0 (m|giây|nhịp|viên|tia)\b|wc3|jass|\bn0\w\w\b|NaN", RegexOptions.IgnoreCase)) bad.Add($"{u.UnitId} {m.Slot}: {text}");
            }
        }
        Assert.Empty(bad);
    }

    [Fact]
    public void ShapesAreReadFromTheRealGeometry()
    {
        Assert.Equal("Toả ra mọi hướng", Move("n0DW", "Tức thì").Title);
        Assert.StartsWith("12 tia", Move("n0DW", "Tức thì").What);
        Assert.Equal("Quạt nhiều tia", Move("n0BX", "Tức thì").Title); // 9 tia nhưng chỉ phủ 80°
        Assert.Equal("Đạn tách tia", Move("n0CE", "Theo hướng").Title);
        Assert.Equal("Ẩn thân", Move("n0E0", "Tức thì").Title);
        Assert.Contains("120 giây", Move("n06K", "Theo hướng").What);
        Assert.Contains("4,7 m", Move("n06K", "Theo hướng").What);
        Assert.Contains("Mất 50% sinh lực hiện có", Move("n0FC", "Nhắm vị trí").Dangers);
        Assert.Contains("Rời chỗ đang đứng trong 1,5 giây", Move("n0DR", "Nhắm vị trí").Avoid);
    }

    [Fact]
    public void EveryDungeonMechanicOfABossStageIsExplained()
    {
        // Các ải này không có luật riêng khi đánh boss: chỉ là cách gọi boss đã ghi ở mục tiêu ải.
        var plain = new[] { "tang_kiem_lu_huong", "tvtc_ai1_bon_vo_ruou", "tvtc_ai3_bao_ruong" };
        var stages = Db.Dungeons.Values.SelectMany(d => d.Stages).Where(s => WikiBuilder.StageBosses(s).Any() && s.MechanicType.Length > 0).ToList();
        Assert.Empty(stages.Select(s => s.MechanicType).Except(BossMechanicNotes.KnownMechanics).Except(plain));
        Assert.Empty(BossMechanicNotes.KnownMechanics.Except(stages.Select(s => s.MechanicType)));
        foreach (var s in stages.Where(s => BossMechanicNotes.KnownMechanics.Contains(s.MechanicType)))
            Assert.All(WikiBuilder.StageBosses(s), id => Assert.NotEmpty(Guide(id).Mechanics));
    }

    [Theory]
    [InlineData("n0BQ", "Sau 10 phút")]
    [InlineData("n0BS", "Sau 15 phút")]
    [InlineData("n07Y", "Sau 3 phút")]
    public void TimedNotesUseTheRunningTimers(string unit, string when) => Assert.Contains(Guide(unit).Mechanics, n => n.When == when);

    [Fact]
    public void CommonPhasesQuoteTheRageConstants()
    {
        var text = string.Join(" ", BossGuide.CommonPhases.Select(p => $"{p.When} {p.What}"));
        Assert.Contains("50% sinh lực: Cuồng Bạo", text);
        Assert.Contains("1,5 lần", text);
        Assert.Contains("hồi 15% sinh lực", text);
        Assert.Contains("62 m", text);
    }
}
