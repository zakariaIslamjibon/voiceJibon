#if VOICEJIBON_UI_TEST && VOICEJIBON_DESIGN_REVIEW
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using NAudio.Wave;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    async Task VerifyNoiseProfile(Action<string> mark,Action<string> visit,Func<string,FrameworkElement?,Task> capture)
    {
        if(!freshReview || !reviewing) throw new IOException("Use an isolated noise review.");
        void Check(bool test,string message)
        {
            if(!test) throw new IOException(message);
            mark(message+" passed");
        }
        T Control<T>(string name) where T:FrameworkElement =>
            DescendantsOf<T>(Body).Single(c=>AutomationProperties.GetName(c)==name);
        static short[] Samples(Item item)
        {
            using var wav=new WaveFileReader(item.FileName);
            var bytes=new byte[wav.Length];
            wav.ReadExactly(bytes);
            var pcm=new short[bytes.Length/2];
            Buffer.BlockCopy(bytes,0,pcm,0,bytes.Length);
            return pcm;
        }
        visit("Create speech");
        var original=await Speak("আমাদের গ্রামে একটি নদী আছে। আগামীকাল সকাল দশটায় আমরা সেখানে যাব।",null,narrator:"swara");
        var speech=Samples(original);
        var clean=new short[speech.Length+Track.Rate*2];
        speech.CopyTo(clean,Track.Rate);
        var random=new Random(57);
        var mixed=clean.Select(s=>(short)Math.Clamp(s+random.Next(-1250,1251),short.MinValue,short.MaxValue)).ToArray();
        var noisy=new Item{Kind="import",Title="River narration",Voice="Mono"};
        using(var writer=new WaveFileWriter(noisy.FileName,new WaveFormat(Track.Rate,16,1)))
            writer.WriteSamples(mixed,0,mixed.Length);
        db.Items.Add(noisy);
        db.SaveChanges();
        await Preview(noisy);
        visit("Voice isolator");
        await Task.Delay(500);
        var apply=Control<Button>("Reduce steady noise");
        Check(!apply.IsEnabled,"The entire recording cannot be a noise profile");
        Control<NumberBox>("Noise sample end").Value=.8;
        Control<CheckBox>("Also save removed sound").IsChecked=true;
        await Task.Delay(300);
        Check(apply.IsEnabled,"Valid noise-only interval enabled processing");
        await capture("NoiseSelection",null);
        ((IInvokeProvider)new ButtonAutomationPeer(apply).GetPattern(PatternInterface.Invoke)).Invoke();
        for(int i=0;i<160 && (current?.Kind!="edit" || active!=null);i++) await Task.Delay(100);
        await Task.Delay(450);
        var kept=current!;
        Check(kept.Kind=="edit" && kept.Title.StartsWith("Clean speech") && db.Items.Count()==4,
            "Both copies saved and speech selected");
        var noise=db.Items.Single(x=>x.Title.StartsWith("Removed sound"));
        var a=Samples(kept);
        var b=Samples(noise);
        Check(a.Length==mixed.Length && b.Length==mixed.Length && Samples(noisy).SequenceEqual(mixed) &&
            Enumerable.Range(0,a.Length).All(i=>a[i]+b[i]==mixed[i]),"Pair reconstructs every original sample");
        static double Error(short[] a,short[] b,int first,int end)=>
            Enumerable.Range(first,end-first).Sum(i=>Math.Pow(a[i]-b[i],2));
        double Gain(int first,int end)=>10*Math.Log10(Error(clean,mixed,first,end)/Error(clean,a,first,end));
        var quiet=Gain(a.Length-Track.Rate/2,a.Length);
        var words=Gain(Track.Rate,a.Length-Track.Rate);
        mark($"Frames {a.Length}, held-out noise reduction {quiet:F3} dB, speech interval error reduction {words:F3} dB");
        Check(quiet>4 && words>1,"Held-out noise and speech-interval errors both decreased");
        await ExportTake(kept,session.ExportContext!,Path.Combine(App.Root,"review","Clean.flac"));
        await capture("NoiseResult",null);
        await Preview(noise);
        await ExportTake(noise,session.ExportContext!,Path.Combine(App.Root,"review","Residual.wav"));
        mark("Finished noise profile checks");
    }
}
#endif
