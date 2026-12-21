using System.Net;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class RoomDiscoveryTests
{
    [Fact]
    public void JoinRejectsUnsafeOrActiveCharacterIds()
    {
        string[] active = { "kiếm" };
        Assert.True(CharacterNameValidator.AvailableForJoin("Kiếm 2", active));
        foreach (var id in new[] { "KIẾM", "..", "a/b", "a\\b", "con", "LPT1", "abc ", "" })
            Assert.False(CharacterNameValidator.AvailableForJoin(id, active));
    }

    [Fact]
    public void BeaconUsesPacketSourceAndActualPort()
    {
        var source = IPAddress.Parse("26.1.2.3");
        string prefix = $"VLKT/{NetProtocol.Version}|";
        Assert.Equal("26.255.255.255", RoomDiscovery.Broadcast(source, IPAddress.Parse("255.0.0.0")).ToString());
        Assert.Equal("26.1.2.255", RoomDiscovery.Broadcast(source, IPAddress.Parse("255.255.255.0")).ToString());
        Assert.Equal(new RoomListing("26.1.2.3", 7779, 2, "Kiếm"), RoomDiscovery.Parse(prefix + "7779|2|Kiếm", source));
        Assert.Null(RoomDiscovery.Parse(prefix + "7779|2|Kiếm", IPAddress.Loopback));
        Assert.Null(RoomDiscovery.Parse(prefix + "65536|2|Kiếm", source));
        Assert.Null(RoomDiscovery.Parse(prefix + "7777|5|Kiếm", source));
        Assert.Null(RoomDiscovery.Parse(prefix + "7777|1|26.1.1.2|Kiếm", source));
        Assert.Null(RoomDiscovery.Parse("VLKT/0|7777|2|Kiếm", source));
    }
}
