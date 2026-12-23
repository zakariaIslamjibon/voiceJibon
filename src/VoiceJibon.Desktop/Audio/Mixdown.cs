using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace VoiceJibon;

// Anchor the curve to source samples so trim, split and join cannot move it.
public sealed record GainLine(long First,long Last,double StartDb,double EndDb)
{
    internal double Adjustment(long sample)
    {
        if(sample<=First)return StartDb;
        if(sample>=Last)return EndDb;
        return StartDb+(EndDb-StartDb)*(sample-First)/(Last-First);
    }
    internal void Validate(double baseline)
    {
        if(First<0 || First>=Last || Last>int.MaxValue || !double.IsFinite(StartDb+EndDb)
            || StartDb is <-60 or >12 || EndDb is <-60 or >12 ||
            baseline+StartDb is <-60 or >12 || baseline+EndDb is <-60 or >12)
            throw new IOException("Keep each adjustment and its combined gain between -60 and +12 dB.");
    }
}

public record Track(string Id,double Offset=0,double Db=0,bool Muted=false,bool Solo=false,bool Locked=false,double Trim=0,double Length=0,double Fade=0,double? FadeOut=null,GainLine? Ramp=null)
{
    internal MixSource Source(string file)=>new(file,Offset,Db,Trim,Length,Fade,FadeOut,Ramp);

    internal Track Automate(double start,double end,double sourceSeconds)
    {
        if(Locked)throw new IOException("Unlock this track before changing volume automation.");
        var first=Frames(Trim);
        var line=new GainLine(first,first+Frames(Duration(sourceSeconds))-1,start,end);
        line.Validate(Db);
        return this with {Ramp=start==0 && end==0?null:line};
    }

    // Use the same sample grid as the renderer for every edit, including repeated splits.
    internal const int Rate=22050;
    internal static long Frames(double seconds)=>(long)Math.Round(seconds*Rate);
    internal (Track Left,Track Right) Split(double seconds,double sourceSeconds)
    {
        if(Locked) throw new IOException("Unlock this track before splitting.");
        var duration=Duration(sourceSeconds);
        if(!double.IsFinite(seconds) || seconds<=0 || seconds>=duration)
            throw new IOException("Enter a split time inside the saved clip.");
        var cut=Frames(seconds);
        var rest=Frames(duration)-cut;
        if(cut<23 || rest<23 || cut<Frames(Fade) || rest<Frames(FadeOut??Fade))
            throw new IOException("Keep at least one millisecond on each side and split outside the fades.");
        var left=this with {Length=cut/(double)Rate,FadeOut=0};
        var right=this with {
            Offset=(Frames(Offset)+cut)/(double)Rate,
            Trim=(Frames(Trim)+cut)/(double)Rate,
            Length=rest/(double)Rate,Fade=0,FadeOut=FadeOut??Fade
        };
        left.Duration(sourceSeconds);
        right.Duration(sourceSeconds);
        return (left,right);
    }
    internal Track Join(Track next,double sourceSeconds)
    {
        if(Locked || next.Locked) throw new IOException("Unlock both tracks before joining.");
        var count=Frames(Duration(sourceSeconds));
        if(Id!=next.Id || Ramp!=next.Ramp || Frames(Trim)+count!=Frames(next.Trim) || Frames(Offset)+count!=Frames(next.Offset) ||
            Db!=next.Db || Muted!=next.Muted || Solo!=next.Solo || Frames(FadeOut??Fade)!=0 || Frames(next.Fade)!=0)
            throw new IOException("Join consecutive parts of the same recording with matching settings and no fade at the cut.");
        var joined=this with {Length=(count+Frames(next.Duration(sourceSeconds)))/(double)Rate,FadeOut=next.FadeOut??next.Fade};
        joined.Duration(sourceSeconds);
        return joined;
    }
    internal double Duration(double sourceSeconds)=>Source("").Duration(sourceSeconds);
}
public record MixSource(string File,double Offset,double Db,double Trim=0,double Length=0,double Fade=0,double? FadeOut=null,GainLine? Ramp=null)
{
    internal double Duration(double sourceSeconds)
    {
        Ramp?.Validate(Db);
        var remaining=sourceSeconds-Trim;
        var duration=Length>0?Math.Min(remaining,Length):remaining;
        if(!double.IsFinite(Trim+Length+Fade+Offset+Db+sourceSeconds) || Offset<0 || Offset>86400 || duration+Offset>97000 ||
            Db is <-60 or >12 || Trim<0 || Length<0 || Length>remaining+.0005 || duration<.001 ||
            Fade<0 || Fade>duration+.00005 || (FadeOut??Fade)>duration+.00005 || (FadeOut??Fade)<0 || !double.IsFinite(FadeOut??Fade) ||
            Track.Frames(Fade)+Track.Frames(FadeOut??Fade)>Track.Frames(duration)+1)
            throw new IOException("Check track timing, gain and fades. The range must fit inside the source.");
        return duration;
    }
}
internal sealed class TrackReader : ISampleProvider
{
    readonly AudioFileReader file;
    readonly long samples,fadeIn,fadeOut;
    long position;
    readonly float gain;
    readonly long sourceStart;
    readonly GainLine? ramp;
    public WaveFormat WaveFormat=>file.WaveFormat;
    internal TrackReader(AudioFileReader file,MixSource track)
    {
        this.file=file;
        if(file.WaveFormat.SampleRate!=22050 || file.WaveFormat.Channels!=1)
            throw new IOException("Use imported mono recordings in this mix.");
        var length=track.Duration(file.TotalTime.TotalSeconds);
        samples=Track.Frames(length);
        fadeIn=Track.Frames(track.Fade);
        fadeOut=Track.Frames(track.FadeOut??track.Fade);
        gain=(float)Math.Pow(10,track.Db/20);
        sourceStart=Track.Frames(track.Trim);
        ramp=track.Ramp;
        file.Position=sourceStart*WaveFormat.BlockAlign;
    }
    public int Read(float[] buffer,int offset,int count)
    {
        if(position>=samples) return 0;
        int n=file.Read(buffer,offset,(int)Math.Min(samples-position,count));
        for(int i=0;i<n;i++,position++)
        {
            long tail=samples-position-1;
            var start=position<fadeIn?(float)position/fadeIn:1;
            var end=tail<fadeOut?(float)tail/fadeOut:1;
            var multiplier=ramp==null?1f:(float)Math.Pow(10,ramp.Adjustment(sourceStart+position)/20);
            buffer[offset+i]*=gain*multiplier*Math.Min(start,end);
        }
        return n;
    }
}
internal static class Mixer
{
    public static void Render(MixSource[] tracks, string path, CancellationToken ct)
    {
        var readers = new List<AudioFileReader>();
        var temp = path + ".partial";
        try
        {
            if(tracks.Length==0) throw new IOException("Select at least one track.");
            var mix = new MixingSampleProvider(WaveFormat.CreateIeeeFloatWaveFormat(22050, 1));
            foreach (var t in tracks)
            {
                var r = new AudioFileReader(t.File); readers.Add(r);
                var gain = new TrackReader(r,t);
                mix.AddMixerInput(new OffsetSampleProvider(gain) { DelayBySamples = checked((int)Track.Frames(t.Offset)) });
            }
            using (var writer = new WaveFileWriter(temp, new WaveFormat(22050, 1)))
            {
                var data = new float[16384]; int count;
                while ((count = mix.Read(data, 0, data.Length)) > 0)
                {
                    ct.ThrowIfCancellationRequested();
                    for (int j = 0; j < count; j++) data[j] = Math.Clamp(data[j], -1, 1);
                    writer.WriteSamples(data, 0, count);
                }
            }
            ct.ThrowIfCancellationRequested();
            File.Move(temp, path);
        }
        finally { foreach (var r in readers) r.Dispose(); File.Delete(temp); }
    }
}
