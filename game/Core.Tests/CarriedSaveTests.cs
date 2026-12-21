using Xunit;
namespace VLKT.Core.Tests;

public class CarriedSaveTests
{
    private static CharacterSaveData Save(string id, int level, DateTime at) =>
        new() { PlayerId = id, CharacterName = "Khach", Level = level, SavedAtUtc = at, Inventory = new Inventory { Silver = 777 } };

    [Fact]
    public void PackedSaveRoundTripsAndChecksPlayerId()
    {
        var s = Save("p_khach", 42, DateTime.UtcNow);
        s.SkillLevels["tlvt_3"] = 7;
        var packed = CarriedSave.Pack(s);
        var back = CarriedSave.Unpack(packed, "p_khach")!;
        Assert.Equal((42, 777L, 7), (back.Level, back.Inventory.Silver, back.SkillLevels["tlvt_3"]));
        Assert.Null(CarriedSave.Unpack(packed, "nguoi_khac"));
        Assert.Null(CarriedSave.Unpack(new byte[] { 1, 2, 3 }, "p_khach"));
        Assert.Null(CarriedSave.Unpack(null, "p_khach"));
    }

    [Fact]
    public void NewestSaveWinsBetweenCarriedAndHostDisk()
    {
        var t = new DateTime(2026, 12, 21, 3, 0, 0, DateTimeKind.Utc);
        var carried = Save("p", 30, t);
        var hostOld = Save("p", 10, t.AddHours(-5));
        var hostNew = Save("p", 31, t.AddMinutes(1));
        Assert.Same(carried, CarriedSave.Choose(carried, hostOld));
        Assert.Same(hostNew, CarriedSave.Choose(carried, hostNew));
        Assert.Same(carried, CarriedSave.Choose(carried, null));
        Assert.Same(hostOld, CarriedSave.Choose(null, hostOld));
        Assert.Null(CarriedSave.Choose(null, null));
    }

    [Fact]
    public void ClientDiskCopyTakesLiveValues()
    {
        var s = Save("p", 20, DateTime.UtcNow);
        var live = new LiveSelfDto { Level = 21, Exp = 1234, Silver = 99, Gold = 5, Hp = 300, Mp = 40 };
        var d = CarriedSave.ForClientDisk(s, live, 12.5, -3);
        Assert.Equal((21, 1234L, 99L, 5L, 300.0, 40.0, 12.5, -3.0), (d.Level, d.Exp, d.Inventory.Silver, d.Inventory.Gold, d.CurrentHp, d.CurrentMp, d.PosX, d.PosZ));
    }
}
