using System.Security.Cryptography;
using System.Runtime.InteropServices;
using NAudio.Wave;

namespace VoiceJibon;

internal static class AudioCrop
{
    // End is exclusive. The three-decimal editor can round the full duration down.
    internal static (long First,long End) Bounds(long frames,double start,double end)
    {
        var duration=frames/(double)Track.Rate;
        if(frames<=0 || !double.IsFinite(start) || !double.IsFinite(end) || start<0 ||
            start>=end || end>duration+.0005)
            throw new IOException("Select a range inside the recording.");
        var first=Track.Frames(start);
        var stop=end==Math.Round(duration,3)?frames:Math.Min(Track.Frames(end),frames);
        if(stop<=first) throw new IOException("Select at least one audio sample.");
        return (first,stop);
    }

    internal static bool Compatible(WaveFileReader wav) =>
        wav.WaveFormat.Encoding==WaveFormatEncoding.Pcm && wav.WaveFormat.SampleRate==Track.Rate &&
        wav.WaveFormat.Channels==1 && wav.WaveFormat.BitsPerSample==16 && wav.Length%2==0;

    internal static bool CanEmphasize(ScriptProject? project,Item source) =>
        project is {Options.Profile:null} && source is {Kind:"speech",PrivatePath:null} &&
        Guid.TryParseExact(source.Id,"N",out _) && project.Takes.Contains(source.Id) &&
        source.Script==project.Script && !string.IsNullOrWhiteSpace(source.Script) && LocalVoice.Get(source.Voice)!=null;

    // Fade in and out inside the selection. Limit the boost progressively near
    // full scale without reducing existing peaks or moving any samples.
    static bool Emphasize(Span<byte> bytes,long index,long frames,int db)
    {
        double boost=Math.Pow(10,db/20d)-1;
        double ramp=Math.Min(Track.Frames(.015),(frames-1)/2d);
        bool changed=false;
        foreach(ref short sample in MemoryMarshal.Cast<byte,short>(bytes))
        {
            var edge=Math.Min(1,Math.Min(index,frames-1-index)/ramp);
            var scale=1+boost*edge*edge*(3-2*edge);
            int level=Math.Abs((int)sample);
            double target=level*scale;
            if(target>24576) target=32766-8190*Math.Exp((24576-target)/8190);
            if((int)Math.Round(target)>level)
            {
                sample=(short)(Math.Sign(sample)*Math.Round(target));
                changed=true;
            }
            index++;
        }
        return changed;
    }

    internal static Media.ScanResult Write(string source,string target,string expected,double start,double end,
        CancellationToken token,PassageInsert? passage=null,int emphasis=0)
    {
        token.ThrowIfCancellationRequested();
        using var wav=new WaveFileReader(source);
        if(!Compatible(wav) || expected.Length!=64)
            throw new IOException("Select a verified mono recording first.");
        var (first,stop)=Bounds(wav.Length/2,start,end);
        if(emphasis!=0 && (emphasis is not (2 or 4 or 6) || passage!=null ||
            stop-first<Track.Frames(.02) || stop-first==wav.Length/2))
            throw new IOException("Select at least 20 ms of the reading and leave some audio outside the selection.");
        bool changed=false;
        if(passage!=null && stop-first==wav.Length/2)
            throw new IOException("Select just the passage to replace.");
        using var replacement=passage==null ? null : new PassageInsert.Reader(passage,stop-first);
        var temp=Path.Combine(Path.GetDirectoryName(target)!,Guid.NewGuid().ToString("N")+".partial");
        using var all=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        using var selected=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var file=File.Open(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None);
        try
        {
            using(file)
            using(var output=new WaveFileWriter(file,new WaveFormat(Track.Rate,16,1)))
            {
                var buffer=new byte[65536];
                long offset=0;
                int count;
                while((count=wav.Read(buffer,0,buffer.Length))>0)
                {
                    token.ThrowIfCancellationRequested();
                    all.AppendData(buffer,0,count);
                    long left=Math.Max(offset,2*first);
                    long right=Math.Min(offset+count,2*stop);
                    if(replacement!=null || emphasis!=0)
                    {
                        if(right>left)
                        {
                            var region=buffer.AsSpan((int)(left-offset),(int)(right-left));
                            if(replacement!=null) replacement.Replace(region);
                            else changed|=Emphasize(region,left/2-first,stop-first,emphasis);
                        }
                        output.Write(buffer,0,count);
                        selected.AppendData(buffer,0,count);
                    }
                    else if(right>left)
                    {
                        int index=(int)(left-offset),length=(int)(right-left);
                        output.Write(buffer,index,length);
                        selected.AppendData(buffer,index,length);
                    }
                    offset+=count;
                }
                replacement?.Verify();
                if(offset!=wav.Length || Convert.ToHexString(all.GetHashAndReset())!=expected)
                    throw new IOException("The source changed. Review the original recording first.");
                if(emphasis!=0 && !changed) throw new IOException("Select audible speech with room for emphasis.");
            }
            var scan=Media.Scan(temp,token);
            long frames=passage==null && emphasis==0 ? stop-first : wav.Length/2;
            if(Track.Frames(scan.seconds)!=frames || scan.PcmHash!=Convert.ToHexString(selected.GetHashAndReset()))
                throw new IOException("Cannot verify the selected audio.");
            token.ThrowIfCancellationRequested();
            File.Move(temp,target,false);
            return scan;
        }
        finally { File.Delete(temp); }
    }
}
