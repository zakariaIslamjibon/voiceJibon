using NAudio.Wave;

namespace VoiceJibon;

// Bound the samples entering the audio device. A UI timer can fire after the next cue has begun.
internal sealed class CuePlayback : IWaveProvider
{
    readonly WaveStream source;
    long end;
    public WaveFormat WaveFormat=>source.WaveFormat;

    internal CuePlayback(WaveStream source,double start,double stop)
    {
        this.source=source;
        var rate=WaveFormat.SampleRate;
        var align=WaveFormat.BlockAlign;
        var duration=(double)(source.Length/align)/rate;
        if(!double.IsFinite(start) || !double.IsFinite(stop) || start<0 || start>=duration || stop<=start)
            throw new IOException("Choose a time range inside the recording.");
        var first=(long)Math.Round(start*rate)*align;
        end=(long)Math.Round(Math.Min(stop,duration)*rate)*align;
        if(end<=first) throw new IOException("Select at least one sample.");
        source.Position=first;
    }

    internal void Release()=>Interlocked.Exchange(ref end,long.MaxValue);

    public int Read(byte[] buffer,int offset,int count)
    {
        var remaining=Interlocked.Read(ref end)-source.Position;
        if(remaining<=0) return 0;
        var allowed=(int)Math.Min(count,remaining);
        return source.Read(buffer,offset,allowed-allowed%WaveFormat.BlockAlign);
    }
}
