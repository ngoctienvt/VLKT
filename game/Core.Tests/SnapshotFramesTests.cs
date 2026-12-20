using System.Text;
using Xunit;
namespace VLKT.Core.Tests;

public class SnapshotFramesTests
{
    [Theory]
    [InlineData(0)] [InlineData(1024)] [InlineData(11716)]
    public void OnlyCompleteFramesReachRenderer(int size)
    {
        var receiver = new SnapshotFrames();
        string text = size>1024 ? new string('a',1023)+"Đường Môn|Rương Tài Nguyên;"+new string('b',size) : new string('x',size);
        var bytes=Encoding.UTF8.GetBytes(text);
        var parts=SnapshotFrames.Split(bytes).ToArray();
        for (int i=parts.Length-1;i>=0;i--)
        {
            Assert.True(parts[i].Length<=1024);
            Assert.Equal(i==0?text:null,receiver.Receive(1,bytes.Length,i,parts[i]));
            Assert.Null(receiver.Receive(1,bytes.Length,i,parts[i]));
        }
    }

    [Fact]
    public void LossAndMalformedPacketsDoNotMixFrames()
    {
        var r=new SnapshotFrames();
        Assert.Null(r.Receive(1,1025,0,new byte[1024]));
        Assert.Null(r.Receive(2,1025,1,[65]));
        Assert.Null(r.Receive(1,1025,1,[66]));
        Assert.Null(r.Receive(2,1,0,[67]));
        Assert.Null(r.Receive(3,int.MaxValue,0,[65]));
        Assert.Null(r.Receive(3,1,int.MaxValue,[65]));
        Assert.Null(r.Receive(3,1024,0,[65]));
        Assert.Equal(new string('B',1024)+"A",r.Receive(2,1025,0,Enumerable.Repeat((byte)66,1024).ToArray()));
        Assert.Null(r.Receive(3,1,0,[255]));
        Assert.Equal("C",r.Receive(4,1,0,[67]));
    }
}
