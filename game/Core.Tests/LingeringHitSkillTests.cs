using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Đòn bám theo nạn nhân của Chính Khí Tiễn, Cà Sa Phục Ma và nhịp phóng của Vô Thượng Thái Cực Kiếm.</summary>
public class LingeringHitSkillTests
{
    private const double Tick = 0.03125;
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);

    private sealed class FixedRandom(double sample) : Random
    {
        protected override double Sample() => sample;
        public override double NextDouble() => sample;
        public override int Next(int max) => (int)(sample * max);
        public override int Next(int min, int max) => min + (int)(sample * (max - min));
    }

    private const double NoProc = 1 - 1e-9;

    private sealed class Arena
    {
        public readonly CombatEntity Hero = CombatTestKit.Caster();
        public readonly List<CombatEntity> Mobs;
        public readonly CombatWorld World;
        public readonly List<(string Id, int Tick, double Damage)> Hits = new();
        public readonly List<int> Launches = new();

        public Arena(string skill, double sample, params (string Id, double Wc3X)[] mobs)
        {
            Hero.SectId = Db.Skills[skill].SectId; Hero.Branch = Db.Skills[skill].Branch;
            Hero.CurrentMp = 1e6; Hero.FreeCasting = true; Hero.BaseStats.IsMounted = skill.StartsWith("duong_gia");
            Hero.SkillCatalog = Db.Skills; Hero.SkillLevels[skill] = 1;
            Mobs = mobs.Select(m => CombatTestKit.Dummy(m.Id, m.Wc3X / 64, 0, hp: 1e12)).ToList();
            foreach (var m in Mobs) m.BaseStats.KnockbackResistPct = 1;
            var all = Mobs.Prepend(Hero).ToList();
            World = new CombatWorld(Db.Skills, new FixedRandom(sample)) { EntitySource = () => all };
            foreach (var e in all) World.Register(e);
            World.OnStrike += r => Hits.AddRange(r.Hits.Select(h => (h.VictimId, Now, h.Damage)));
            World.OnMissileLaunch += _ => Launches.Add(Now);
            Assert.True(World.TryCast(Hero, Db.Skills[skill], null, 5, 0, out _, out var err), err);
        }

        private int Now => (int)Math.Round(World.Time / Tick);
        public void Run(int ticks) { for (int i = 0; i < ticks; i++) World.Tick(Tick); }
        public int[] TicksOf(string id) => Hits.Where(h => h.Id == id).Select(h => h.Tick).ToArray();
    }

    private static IEnumerable<int> Every(int first, int step, int count) => Enumerable.Range(0, count).Select(k => first + k * step);

    [Fact]
    public void ZoneHitsOnceThenBurnsEightTimesEvenAfterLeaving()
    {
        // il1z0 chạm địch ở bước 10, jhlwc trúng ở nhịp 11, kDh20 thêm 8 đòn mỗi 32 flaj.
        var a = new Arena("duong_gia_ck_07", NoProc, ("m", 460));
        a.Run(20);
        a.Mobs[0].X = 100;
        a.Run(400);
        Assert.Equal(Every(11, 32, 9), a.TicksOf("m"));
        Assert.Single(a.Hits.Select(h => Math.Round(h.Damage, 6)).Distinct());
    }

    [Fact]
    public void ZoneCatchesLateArrivalsUntilItsLastScan()
    {
        // Vùng mở ở nhịp 10, 256 lượt quét: lượt cuối ở nhịp 266.
        var a = new Arena("duong_gia_ck_07", NoProc, ("m", 460), ("vua_kip", 6000), ("tre", 6000));
        a.Run(265);
        a.Mobs[1].X = 400 / 64.0;
        a.Run(1);
        a.Mobs[2].X = 400 / 64.0;
        a.Run(300);
        Assert.Equal(Every(266, 32, 9), a.TicksOf("vua_kip"));
        Assert.Empty(a.TicksOf("tre"));
    }

    [Fact]
    public void ZoneScansAreNotLostInLongFrames()
    {
        var a = new Arena("duong_gia_ck_07", NoProc, ("m", 460));
        for (int i = 0; i < 100; i++) a.World.Tick(0.1);
        Assert.Equal(9, a.Hits.Count);
    }

    [Fact]
    public void BurnOutlivesTheCasterButTheZoneDoesNot()
    {
        var a = new Arena("duong_gia_ck_07", NoProc, ("m", 460), ("sau", 6000));
        a.Run(20);
        a.Hero.CurrentHp = 0;
        a.Mobs[1].X = 400 / 64.0;
        a.Run(400);
        Assert.Equal(9, a.TicksOf("m").Length);
        Assert.Empty(a.TicksOf("sau"));
    }

    [Fact]
    public void ZoneProcAddsTwoBurnsOfLightElement()
    {
        // zEO: lx → 10 đòn hệ T7 (×1); đòn đầu fZ = Vô hệ, đánh Ngũ Hành còn ×0.8.
        var a = new Arena("duong_gia_ck_07", 0, ("m", 460));
        a.Mobs[0].BaseStats.Element = ElementType.Moc;
        a.Run(400);
        Assert.Equal(Every(11, 32, 11), a.TicksOf("m"));
        var d = a.Hits.Select(h => h.Damage).ToArray();
        Assert.All(d.Skip(1), burn => Assert.Equal(0.8, d[0] / burn, 6));
    }

    [Fact]
    public void KasayaProcDoublesOnlyTheContactHitNearTheMissile()
    {
        // iM80c: ×1.5 mọi đòn, riêng đòn chạm × mH = 2 khi cách đầu đạn ≤ 300wc3.
        var a = new Arena("thieu_lam_tt_08", 0, ("m", 320));
        a.Run(60);
        Assert.Equal(new[] { 1, 5, 9, 13 }, a.TicksOf("m"));
        var d = a.Hits.Select(h => h.Damage).ToArray();
        Assert.Equal(2, d[0] / d[1], 6);
        Assert.Equal(d[1], d[2], 6);
        Assert.Equal(d[1], d[3], 6);
    }

    [Fact]
    public void SupremeSwordLaunchesEveryTenTicksFromTheFifthPulse()
    {
        // pD2q: ViW = .3 trừ dần flaj nên nhịp dài 10 flaj; zn1 từ ViG = 66 (nhịp 5) tới 1 (nhịp 70); ovq36 quét sau một flaj.
        var a = new Arena("vo_dang_13", NoProc, ("m", 300));
        a.Run(760);
        Assert.Equal(Every(50, 10, 66), a.Launches);
        Assert.Equal(Every(51, 10, 66), a.TicksOf("m"));
    }

    [Fact]
    public void SupremeSwordStopsInTheSilentPulsesWithoutMana()
    {
        var a = new Arena("vo_dang_13", NoProc, ("m", 300));
        a.Hero.FreeCasting = false;
        a.Hero.CurrentMp = 2 * 300 + 299;
        a.Run(30);
        Assert.False(a.World.IsChanneling(a.Hero));
        a.Run(100);
        Assert.Equal(299, a.Hero.CurrentMp, 6);
        Assert.Empty(a.Launches);
    }

    [Theory]
    // VrK(..., fZ): Vô hệ dù người đánh mang hệ Kim, nên đánh Ngũ Hành ×0.8 thay vì Kim khắc Mộc.
    [InlineData("duong_gia_ck_07", 460)]
    [InlineData("duong_gia_ck_10", 320)]
    public void BowDamageIsElementlessWhateverTheArcherElement(string skill, double wc3X)
    {
        double FirstHit(ElementType victim)
        {
            var a = new Arena(skill, NoProc, ("m", wc3X));
            a.Hero.BaseStats.Element = ElementType.Kim;
            a.Mobs[0].BaseStats.Element = victim;
            a.Hero.FaceTowards(5, 0); // Kỳ Môn Thuẫn bắn theo hướng mặt, không quay về điểm ngắm
            a.Run(40);
            return a.Hits[0].Damage;
        }
        Assert.Equal(0.8, FirstHit(ElementType.Moc) / FirstHit(ElementType.VoHe), 6);
    }
}
