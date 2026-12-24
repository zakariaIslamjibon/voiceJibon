using Microsoft.EntityFrameworkCore;
using NAudio.Dsp;
using NAudio.Wave;

namespace VoiceJibon;

// A selected noise-only interval estimates a stationary spectrum. No speaker or music model.
internal static class SteadyNoise
{
    const int Bits=10,N=1<<Bits,Hop=N/4;
    static readonly float[] Window=Enumerable.Range(0,N)
        .Select(i=>(float)Math.Sin(Math.PI*(i+.5)/N)).ToArray();

    internal static bool Valid(double start,double end,double duration) =>
        double.IsFinite(start) && double.IsFinite(end) && start>=0 && end<=duration+.0005 &&
        end-start>=.25-1e-9 && end-start<=15+1e-9 && duration-(end-start)>=.1-1e-9;

    static float Power(Complex x)=>x.X*x.X+x.Y*x.Y;
    static void Transform(short[] signal,Complex[] spectrum)
    {
        for(int i=0;i<N;i++) spectrum[i]=new Complex{X=Window[i]*signal[i]/32768f};
        FastFourierTransform.FFT(true,Bits,spectrum);
    }

    static void Read(WaveFileReader reader,short[] signal,int offset,int count,byte[] bytes)
    {
        int read=reader.Read(bytes,0,2*count);
        if(read!=2*count) throw new IOException("Incomplete audio. Import the recording again.");
        Buffer.BlockCopy(bytes,0,signal,offset*2,read);
    }

    internal static void Reduce(string path,double start,double end,int strength,
        WaveFileWriter clean,WaveFileWriter? removed,CancellationToken token)
    {
        using var reader=new WaveFileReader(path);
        var format=reader.WaveFormat;
        if(format.SampleRate!=Track.Rate || format.BitsPerSample!=16 || format.Channels!=1 ||
            format.Encoding!=WaveFormatEncoding.Pcm || reader.Length%2!=0)
            throw new IOException("Choose a local 22,050 Hz mono PCM recording.");
        long total=reader.Length/2;
        if(!Valid(start,end,(double)total/Track.Rate))
            throw new IOException("Select 0.25 to 15 seconds of background noise without speech. Leave at least 0.1 seconds outside the selection.");
        float amount=strength switch {0=>.85f,1=>1.6f,2=>2.5f,_=>throw new IOException("Choose a reduction level.")};
        var input=new short[N];
        var data=new byte[N*2];
        var fft=new Complex[N];
        var noise=new float[N];
        int windows=0;
        var last=Math.Min(total,Track.Frames(end));
        for(long i=Track.Frames(start);i+N<=last;i+=Hop)
        {
            token.ThrowIfCancellationRequested();
            reader.Position=2*i;
            Read(reader,input,0,N,data);
            Transform(input,fft);
            for(int b=0;b<N;b++) noise[b]+=Power(fft[b]);
            windows++;
        }
        if(windows==0 || noise.Sum()/windows<1e-9f)
            throw new IOException("This selection is silent. Select a sample of the noise you can hear.");
        for(int b=0;b<N;b++) noise[b]/=windows;

        // Four overlapping sine windows sum to a gain of two after analysis and synthesis.
        // Pad both edges. Keep the original sample count, including any partial final hop.
        reader.Position=0;
        Array.Clear(input);
        var output=new float[N];
        var kept=new short[Hop];
        var residual=new short[Hop];
        var gains=new float[N];
        for(long at=Hop-N;at<total;at+=Hop)
        {
            token.ThrowIfCancellationRequested();
            Array.Copy(input,Hop,input,0,N-Hop);
            Array.Clear(input,N-Hop,Hop);
            var count=(int)Math.Min(Hop,total-reader.Position/2);
            if(count>0) Read(reader,input,N-Hop,count,data);
            Transform(input,fft);
            for(int b=0;b<N;b++)
                gains[b]=MathF.Sqrt(Math.Clamp(1-amount*noise[b]/Math.Max(1e-20f,Power(fft[b])),.01f,1f));
            for(int b=0;b<N;b++)
            {
                var gain=.5f*gains[b]+.25f*(gains[(b+1)%N]+gains[(b+N-1)%N]);
                fft[b].X*=gain;
                fft[b].Y*=gain;
            }
            FastFourierTransform.FFT(false,Bits,fft);
            for(int i=0;i<N;i++) output[i]+=fft[i].X*Window[i]*16384f;
            if(at>=0)
            {
                int frames=(int)Math.Min(Hop,total-at);
                for(int i=0;i<frames;i++)
                {
                    int dry=input[i];
                    // Both tracks fit in 16 bits and their integer sum reconstructs the source.
                    int sample=Math.Clamp((int)MathF.Round(output[i]),
                        Math.Max(short.MinValue,dry-short.MaxValue),Math.Min(short.MaxValue,dry-short.MinValue));
                    kept[i]=(short)sample;
                    residual[i]=(short)(dry-sample);
                }
                clean.WriteSamples(kept,0,frames);
                removed?.WriteSamples(residual,0,frames);
            }
            Array.Copy(output,Hop,output,0,N-Hop);
            Array.Clear(output,N-Hop,Hop);
        }
    }

    internal static async Task<Item[]> Run(Library db,string id,string expected,double start,double end,
        int strength,bool keepNoise,CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var original=AudioFlow.Input(db,id);
        Item Copy(string title)=>new(){Kind="edit",Voice="Mono",Title=title+" · "+original.Title};
        var clean=Copy("Clean speech");
        Item[] results=keepNoise ? [clean,Copy("Removed sound")] : [clean];
        var prefs=new List<Preference>();
        var created=new List<string>();
        using var guard=File.Open(original.FileName,FileMode.Open,FileAccess.Read,FileShare.Read);
        try
        {
            await Task.Run(()=>
            {
                if(Media.Scan(original.FileName,token).PcmHash!=expected)
                    throw new IOException("The source changed. Open the recording again.");
                WaveFileWriter Writer(Item item)
                {
                    var stream=new FileStream(item.FileName,FileMode.CreateNew,FileAccess.Write,FileShare.None);
                    created.Add(item.FileName);
                    try {return new WaveFileWriter(stream,new WaveFormat(Track.Rate,16,1));}
                    catch {stream.Dispose();throw;}
                }
                using(var kept=Writer(clean))
                using(var other=keepNoise?Writer(results[1]):null)
                    Reduce(original.FileName,start,end,strength,kept,other,token);
                foreach(var item in results)
                {
                    var scan=Media.Scan(item.FileName,token);
                    prefs.Add(new(AudioRecovery.Key(item),scan.PcmHash));
                    prefs.Add(new("take-"+item.Id,FormattableString.Invariant(
                        $"Steady noise · level {strength+1} · sample {start:0.000}–{end:0.000} s")));
                }
            },token);
            AudioFlow.Input(db,id);
            token.ThrowIfCancellationRequested();
            db.Items.AddRange(results);
            db.Preferences.AddRange(prefs);
            db.SaveChanges();
            return results;
        }
        catch
        {
            foreach(var entry in prefs) db.Entry(entry).State=EntityState.Detached;
            foreach(var item in results) db.Entry(item).State=EntityState.Detached;
            foreach(var path in created) File.Delete(path);
            throw;
        }
    }
}
