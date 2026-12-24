using NAudio.Wave;
using Xunit;

namespace VoiceJibon;

public sealed class CuePlaybackTests
{
    [Theory]
    [InlineData(22050,16,1)]
    [InlineData(22050,32,1)]
    [InlineData(48000,32,2)]
    public void ClipsByFramesWithoutReadingTheFollowingCue(int rate,int bits,int channels)
    {
        var format=new WaveFormat(rate,bits,channels);
        var bytes=new byte[format.BlockAlign*rate*2];
        for(int i=0;i<bytes.Length;i++) bytes[i]=(byte)(i%251);
        using var wave=new RawSourceWaveStream(new MemoryStream(bytes),format);
        var clip=new CuePlayback(wave,.25,.4996);
        int first=(int)Math.Round(rate*.25)*format.BlockAlign;
        int end=(int)Math.Round(rate*.4996)*format.BlockAlign;
        Assert.Equal(first,wave.Position);
        var target=new byte[bytes.Length+12];
        int offset=5;
        for(int i=0;i<100;i++)
        {
            int read=clip.Read(target,offset,4096);
            if(read==0) break;
            offset+=read;
        }
        Assert.Equal(end-first,offset-5);
        Assert.Equal(bytes[first..end],target[5..offset]);
        Assert.Equal(0,clip.Read(target,0,4096));
        Assert.Equal(end,wave.Position);
        clip.Release();
        Assert.Equal(4096,clip.Read(target,0,4096));
        Assert.Equal(bytes[end..(end+4096)],target[..4096]);
    }

    [Fact]
    public void RejectsInvalidRangesAndClampsTheTail()
    {
        using var stream=new RawSourceWaveStream(new MemoryStream(new byte[44100]),new WaveFormat(22050,16,1));
        foreach(var (start,stop) in new[]{(double.NaN,.3),(.2,double.PositiveInfinity),(-1d,1d),(1d,2d),(.3,.1),(0d,.000001)})
            Assert.Throws<IOException>(()=>new CuePlayback(stream,start,stop));
        var clip=new CuePlayback(stream,.9,2);
        Assert.Equal(4410,clip.Read(new byte[9000],0,9000));
        Assert.Equal(0,clip.Read(new byte[64],0,64));
    }
}
