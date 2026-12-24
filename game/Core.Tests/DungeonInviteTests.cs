using VLKT.Core;
using Xunit;
using static VLKT.Core.DungeonInvite;

namespace VLKT.Core.Tests;

public class DungeonInviteTests
{
    private static DungeonInvite New(params long[] invited) => new(1, "tang_kiem", 0, 1, invited);

    [Fact]
    public void StartsOnceEveryoneAnswered_OnlyAgreedGo()
    {
        var i = New(2, 3);
        Assert.Equal(Outcome.Pending, i.Answer(2, true));
        Assert.Equal(Outcome.Start, i.Answer(3, false));
        Assert.Equal(new long[] { 1, 2 }, i.Goers);
    }

    [Fact]
    public void SilentPersonIsLeftOut_AfterExactlyThirtySeconds()
    {
        var i = New(2, 3);
        i.Answer(2, true);
        Assert.Equal(Outcome.Pending, i.Tick(29.75));
        Assert.Equal(Outcome.Start, i.Tick(0.25));
        Assert.Equal(new long[] { 1, 2 }, i.Goers);
    }

    [Fact]
    public void AnswerCountsOnce_AndOutsidersAreIgnored()
    {
        var i = New(2, 3);
        i.Answer(2, false);
        Assert.False(i.CanAnswer(2, true));
        Assert.Equal(Outcome.Pending, i.Answer(2, true));
        Assert.Equal(Outcome.Pending, i.Answer(9, true));
        Assert.Equal(new long[] { 1 }, i.Goers);
    }

    [Fact]
    public void InitiatorCanOnlyWithdraw()
    {
        var i = New(1, 2); // người đăng ký không tự mời mình
        Assert.Equal(new long[] { 2 }, i.Invited);
        Assert.Equal(Outcome.Pending, i.Answer(1, true));
        Assert.Equal(Outcome.Cancelled, i.Answer(1, false));
    }

    [Fact]
    public void Leaving_CancelsForInitiator_AndStopsWaitingForOthers()
    {
        Assert.Equal(Outcome.Cancelled, New(2).Leave(1));
        var i = New(2, 3);
        i.Answer(2, true);
        Assert.Equal(Outcome.Pending, i.Leave(2));
        Assert.Equal(Outcome.Start, i.Leave(3));
        Assert.Equal(new long[] { 1 }, i.Goers);
    }
}
