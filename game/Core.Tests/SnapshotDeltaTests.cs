using Xunit;
namespace VLKT.Core.Tests;

public class SnapshotDeltaTests
{
    private const string F1 = "P|1|An|5|1.00|2.00;M|m1|Soi|3|10.00|0.00;L|l1|Vang|0|4.00|4.00|0|0|silver";
    private const string F2 = "P|1|An|5|1.50|2.00;M|m1|Soi|3|10.00|0.00;M|m2|Ho|4|8.00|1.00";

    [Fact]
    public void FirstFrameIsFullAndRoundTrips()
    {
        var enc = new SnapshotDelta.Encoder();
        var dec = new SnapshotDelta.Decoder();
        string pkt = enc.Encode(1, F1);
        Assert.StartsWith("#F;", pkt);
        Assert.Equal(F1, dec.Decode(1, pkt, out bool ok));
        Assert.True(ok);
    }

    [Fact]
    public void AckedBaseSendsOnlyChangedAddedAndRemovedRows()
    {
        var enc = new SnapshotDelta.Encoder();
        var dec = new SnapshotDelta.Decoder();
        dec.Decode(1, enc.Encode(1, F1), out _);
        enc.Ack(1);
        string pkt = enc.Encode(2, F2);
        Assert.Equal("#D|1;P|1|An|5|1.50|2.00;M|m2|Ho|4|8.00|1.00;-|L|l1", pkt);
        Assert.Equal(F2, dec.Decode(2, pkt, out bool ok));
        Assert.True(ok);
    }

    [Fact]
    public void LostPacketsStillDecodeAgainstAckedBase()
    {
        var enc = new SnapshotDelta.Encoder();
        var dec = new SnapshotDelta.Decoder();
        dec.Decode(1, enc.Encode(1, F1), out _);
        enc.Ack(1);
        enc.Encode(2, F2); // mất gói
        const string f3 = "P|1|An|5|2.00|2.00;M|m1|Soi|3|10.00|0.00";
        string pkt = enc.Encode(3, f3);
        Assert.StartsWith("#D|1;", pkt);
        Assert.Equal(f3, dec.Decode(3, pkt, out _));
    }

    [Fact]
    public void MissingBaseIsRejectedWithoutAck()
    {
        var dec = new SnapshotDelta.Decoder();
        Assert.Null(dec.Decode(5, "#D|4;P|1|x", out bool ok));
        Assert.False(ok);
    }

    [Fact]
    public void OlderFrameIsStoredButNotApplied()
    {
        var enc = new SnapshotDelta.Encoder();
        var dec = new SnapshotDelta.Decoder();
        string p1 = enc.Encode(1, F1), p2 = enc.Encode(2, F2);
        Assert.Equal(F2, dec.Decode(2, p2, out _));
        Assert.Null(dec.Decode(1, p1, out bool ok));
        Assert.True(ok);
    }

    [Fact]
    public void AckOutsideHistoryFallsBackToFull()
    {
        var enc = new SnapshotDelta.Encoder();
        enc.Encode(1, F1);
        enc.Ack(1);
        for (long s = 2; s <= 1 + SnapshotDelta.HistoryFrames; s++) enc.Encode(s, F1);
        Assert.StartsWith("#F;", enc.Encode(100, F2));
        enc.Ack(99); // khung không có trong lịch sử: bỏ qua
        Assert.Equal(1, enc.AckedSeq);
    }

    [Fact]
    public void EmptyFrameRoundTrips()
    {
        var enc = new SnapshotDelta.Encoder();
        var dec = new SnapshotDelta.Decoder();
        Assert.Equal("", dec.Decode(1, enc.Encode(1, ""), out _));
        enc.Ack(1);
        Assert.Equal("#D|1;P|1|a", enc.Encode(2, "P|1|a"));
        Assert.Equal("P|1|a", dec.Decode(2, "#D|1;P|1|a", out _));
    }
}
