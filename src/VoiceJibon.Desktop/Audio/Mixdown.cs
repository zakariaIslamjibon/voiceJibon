using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace VoiceJibon;

public record Track(string Id,double Offset=0,double Db=0,bool Muted=false,bool Solo=false,bool Locked=false,double Trim=0,double Length=0,double Fade=0)
{
    internal MixSource Source(string file)=>new(file,Offset,Db,Trim,Length,Fade);
    internal double Duration(double sourceSeconds)=>Source("").Duration(sourceSeconds);
}
public record MixSource(string File,double Offset,double Db,double Trim=0,double Length=0,double Fade=0)
{
    internal double Duration(double sourceSeconds)
    {
        var remaining=sourceSeconds-Trim;
        var duration=Length>0?Math.Min(remaining,Length):remaining;
        if(!double.IsFinite(Trim+Length+Fade+Offset+Db+sourceSeconds) || Offset<0 || Offset>86400 ||
            Db is <-60 or >12 || Trim<0 || Length<0 || Length>remaining+.0005 || duration<.001 ||
            Fade<0 || Fade>duration/2 || duration+Offset>97000)
            throw new IOException("Check track timing, gain and fades. The range must fit inside the source.");
        return duration;
    }
}
internal sealed class TrackReader : ISampleProvider
{
    readonly AudioFileReader file;
    readonly long samples,fade;
    long position;
    readonly float gain;
    public WaveFormat WaveFormat=>file.WaveFormat;
    internal TrackReader(AudioFileReader file,MixSource track)
    {
        this.file=file;
        if(file.WaveFormat.SampleRate!=22050 || file.WaveFormat.Channels!=1)
            throw new IOException("Use imported mono recordings in this mix.");
        var length=track.Duration(file.TotalTime.TotalSeconds);
        samples=(long)Math.Round(length*22050);
        fade=(long)Math.Round(track.Fade*22050);
        gain=(float)Math.Pow(10,track.Db/20);
        file.Position=(long)Math.Round(track.Trim*22050)*WaveFormat.BlockAlign;
    }
    public int Read(float[] buffer,int offset,int count)
    {
        if(position>=samples) return 0;
        int n=file.Read(buffer,offset,(int)Math.Min(samples-position,count));
        for(int i=0;i<n;i++,position++)
        {
            long edge=Math.Min(position,samples-position-1);
            buffer[offset+i]*=gain*(edge<fade?(float)edge/fade:1);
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
                mix.AddMixerInput(new OffsetSampleProvider(gain) { DelayBy = TimeSpan.FromSeconds(t.Offset) });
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
