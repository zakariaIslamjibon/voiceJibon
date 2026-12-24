using System.Security.Cryptography;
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

    internal static Media.ScanResult Write(string source,string target,string expected,double start,double end,
        CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        using var wav=new WaveFileReader(source);
        if(wav.WaveFormat.Encoding!=WaveFormatEncoding.Pcm || wav.WaveFormat.SampleRate!=Track.Rate ||
            wav.WaveFormat.Channels!=1 || wav.WaveFormat.BitsPerSample!=16 || wav.Length%2!=0 || expected.Length!=64)
            throw new IOException("Select a verified mono recording first.");
        var (first,stop)=Bounds(wav.Length/2,start,end);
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
                    if(right>left)
                    {
                        int index=(int)(left-offset),length=(int)(right-left);
                        output.Write(buffer,index,length);
                        selected.AppendData(buffer,index,length);
                    }
                    offset+=count;
                }
                if(offset!=wav.Length || Convert.ToHexString(all.GetHashAndReset())!=expected)
                    throw new IOException("The source changed. Review the original recording first.");
            }
            var scan=Media.Scan(temp,token);
            if(Track.Frames(scan.seconds)!=stop-first || scan.PcmHash!=Convert.ToHexString(selected.GetHashAndReset()))
                throw new IOException("Cannot verify the selected audio.");
            token.ThrowIfCancellationRequested();
            File.Move(temp,target,false);
            return scan;
        }
        finally { File.Delete(temp); }
    }
}
