using NAudio.Wave;

namespace VoiceJibon;

// Version 1 is deterministic within the supported Windows runtime. No external recordings.
internal sealed record SoundPatch(int Preset=0,double Duration=4,int Seed=42,bool Loop=false,int Version=1)
{
    internal static readonly string[] Names=["Soft rain","Coastal wind","Shore wash","Glass chime","Rising sweep","Low impact"];
    const int Rate=22050;
    internal void Validate()
    {
        if(Preset<0 || Preset>=Names.Length || Version!=1 || (Loop && Preset>=3) || Seed is <1 or >999999 ||
            !double.IsFinite(Duration) || Duration is <.25 or >30)
            throw new IOException("Choose an effect, a duration from 0.25 to 30 seconds and a whole variation from 1 to 999999.");
    }
    internal void Render(string path,CancellationToken ct)
    {
        Validate();
        var count=(int)Math.Round(Duration*Rate);
        var overlap=Loop && Preset<3?Math.Min(count/4,Rate/10):0;
        var frames=new float[count+overlap];
        var rng=new Random(Seed);
        var pitch=420+rng.NextDouble()*340;
        double bass=0,low=0,high=0,breath=0;
        for(int i=0;i<frames.Length;i++)
        {
            if((i&2047)==0)ct.ThrowIfCancellationRequested();
            var t=i/(double)Rate;
            var u=i/(double)(frames.Length-1);
            var noise=rng.NextDouble()*2-1;
            bass+=.025*(noise-bass);
            low+=.105*(noise-low);
            high+=.52*(noise-high);
            breath+=.00046*(noise-breath);
            double sample=Preset switch
            {
                0=>(noise-high)*.32+low*.22+(Math.Abs(noise)>.993?high*.42:0),
                1=>(bass+.16*low)*Math.Clamp(.6+breath*13,.24,1),
                2=>(low+.08*noise)*(.52+.38*Math.Sin(Math.Tau*t*.26)+breath*6),
                3=>Math.Exp(-4.6*t)*(Math.Sin(Math.Tau*pitch*t)+.53*Math.Sin(Math.Tau*pitch*2.71*t)
                    +.22*Math.Sin(Math.Tau*pitch*4.17*t)),
                4=>Math.Sin(Math.PI*u)*(.45*Math.Sin(Math.Tau*t*(170+pitch*u))+low),
                _=>Math.Exp(-8*t)*(.9*Math.Sin(Math.Tau*(49*t+pitch*.002*(1-Math.Exp(-35*t))))+low)
            };
            frames[i]=(float)sample;
        }
        // Blend the tail into a pre-roll. The next frame after the last is the loop start.
        if(overlap>0)
        {
            for(int i=0;i<overlap;i++)
            {
                var angle=i*Math.PI/(2*(overlap-1));
                frames[count+i]=(float)(frames[count+i]*Math.Cos(angle)+frames[i]*Math.Sin(angle));
            }
        }
        else
        {
            var edge=Math.Min(441,count/4);
            for(int i=0;i<edge;i++)
            {
                var weight=(float)(.5-.5*Math.Cos(Math.PI*i/edge));
                frames[i]*=weight;frames[count-i-1]*=weight;
            }
        }
        float peak=0;
        for(int i=overlap;i<frames.Length;i++)peak=Math.Max(peak,Math.Abs(frames[i]));
        if(!float.IsFinite(peak) || peak<1e-6f)throw new IOException("No audible output. Choose a different variation.");
        var temp=path+"."+Guid.NewGuid().ToString("N")+".partial";
        try
        {
            using(var writer=new WaveFileWriter(temp,new WaveFormat(Rate,1)))
            {
                for(int i=overlap;i<frames.Length;i+=4096)
                {
                    ct.ThrowIfCancellationRequested();
                    var n=Math.Min(4096,frames.Length-i);
                    for(int j=i;j<i+n;j++)frames[j]*=.45f/peak;
                    writer.WriteSamples(frames,i,n);
                }
            }
            ct.ThrowIfCancellationRequested();
            File.Move(temp,path);
        }
        finally {File.Delete(temp);}
    }
}
