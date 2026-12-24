using VLKT.Core;
using Xunit;
using static VLKT.Core.DungeonStageVote;

namespace VLKT.Core.Tests;

public class DungeonStageVoteTests
{
    private static DungeonStageVote New(params long[] voters) => new(1, "Ải 2", voters[0], voters);

    [Fact]
    public void EveryoneAgreeing_AdvancesAtOnce()
    {
        var v = New(1, 2);
        Assert.Equal(Outcome.Pending, v.Vote(1, true));
        Assert.Equal(Outcome.Pending, v.Vote(9, true)); // người ngoài phụ bản không tính
        Assert.Equal(Outcome.Advance, v.Vote(2, true));
    }

    [Theory]
    [InlineData(false)] // người kia im lặng
    [InlineData(true)]  // người kia bấm Từ chối
    public void AdvancesAfterExactlyTenSeconds_EvenWithoutEveryone(bool refuses)
    {
        var v = New(1, 2);
        v.Vote(1, true);
        if (refuses) Assert.Equal(Outcome.Pending, v.Vote(2, false));
        Assert.Equal(Outcome.Pending, v.Tick(9.75));
        Assert.Equal(Outcome.Advance, v.Tick(0.25));
    }

    [Fact]
    public void InitiatorRefusing_Cancels() => Assert.Equal(Outcome.Cancelled, New(1, 2).Vote(1, false));

    [Fact]
    public void Leaving_StopsWaitingForThatPerson()
    {
        var v = New(1, 2);
        v.Vote(1, true);
        Assert.Equal(Outcome.Advance, v.Leave(2));
        Assert.Equal(Outcome.Cancelled, New(1).Leave(1));
    }
}
