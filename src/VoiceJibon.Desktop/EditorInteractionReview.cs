#if VOICEJIBON_UI_TEST && VOICEJIBON_DESIGN_REVIEW
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using NAudio.Wave;
using System.Text.Json;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    async Task VerifyEditorDesk(Action<string> mark, Func<string,FrameworkElement?,Task> capture)
    {
        if(!reviewing||!freshReview)throw new IOException("Use an isolated editor review profile.");
        void Check(bool pass,string text)
        {
            mark("Editor · "+text+" "+pass);
            if(!pass)throw new IOException("Editor check failed · "+text);
        }
        async Task Visit(string route)
        {
            Go(route);Root.UpdateLayout();await Task.Delay(320);
            Check(page==route && DescendantsOf<Button>(Body).Any() &&
                DescendantsOf<TextBlock>(Body).Any(t=>t.Text==(route=="Studio"?"Audio Studio":route)),route+" opened");
        }
        async Task Shot(string name)
        {
            await capture("Editor-"+name,null);
            Check(Scroll.ScrollableWidth<=1,name+" outer viewport");
        }
        async Task Click(string name)
        {
            var button=DescendantsOf<Button>(Body).First(b=>AutomationProperties.GetName(b)==name && b.IsEnabled);
            ((IInvokeProvider)new ButtonAutomationPeer(button).GetPattern(PatternInterface.Invoke)).Invoke();
            await Task.Delay(360);
        }
        NumberBox NumberField(string name)=>DescendantsOf<NumberBox>(Body).First(b=>b.Header as string==name);
        var tone=new Item{Title="নদী · Test tone",Kind="import",Voice="Mono"};
        using(var wave=new WaveFileWriter(tone.FileName,new WaveFormat(Track.Rate,1)))
        {
            for(int i=0;i<4*Track.Rate;i++)
            {
                var t=i/(double)Track.Rate;
                wave.WriteSample((float)(.5*Math.Sin(t*440*Math.PI)*Math.Pow(Math.Sin(t*4),2)));
            }
        }
        db.Items.Add(tone);db.SaveChanges();
        await Preview(tone);
        string hash=analysis!.PcmHash;
        await Visit("Studio");
        reader!.CurrentTime=TimeSpan.FromSeconds(.5);
        await Click("Mark in");
        reader!.CurrentTime=TimeSpan.FromSeconds(3);
        await Click("Mark out");
        Check(NumberField("Start (s)").Value==.5 && NumberField("End (s)").Value==3,"Waveform range mirrored player");
        await Shot("Studio");
        await Click("Hide inspector");
        await Shot("FocusWaveform");
        await Click("Show inspector");
        Check(NumberField("Start (s)").Value==.5 && NumberField("End (s)").Value==3,"Inspector restored selection");
        await Click("Select all");
        Check(NumberField("End (s)").Value==4,"Range reset");
        var clip=new Track(tone.Id,Offset:.25,Trim:.25,Length:3,Fade:.1,FadeOut:.2);
        var trimmed=MoveHandle(clip,GestureMode.TrimStart,.25,4);
        Check(trimmed.Offset==.5 && trimmed.Trim==.5 && trimmed.Length==2.75,"Trim handle preserves end");
        var fade=MoveHandle(MoveHandle(clip,GestureMode.FadeIn,.05,4),GestureMode.FadeOut,-.2,4);
        Check(Math.Abs(fade.Fade-.15)<.00001 && fade.FadeOut==.4 && fade.Duration(4)==3,"Independent fade handles");
        var locked=clip with{Locked=true};
        Check(MoveHandle(locked,GestureMode.Move,1,4)==locked,"Clip lock blocks drag");
        var store=new ProductionStore(db,"mix");
        store.CreateWithData("River · Test mix",JsonSerializer.Serialize(new[]{clip}));
        await Visit("Timeline");
        await Click("Move 50 ms later");
        Check(tracks[0].Offset==.3,"Keyboard alternative moved clip");
        await Click("Undo");Check(tracks[0]==clip,"Undo restored saved clip");
        NumberField("Edit cursor (s)").Value=1.5;
        await Click("Split here");
        Check(tracks.Count==2 && tracks[1].Offset==1.5 &&
            Track.Frames(tracks[0].Length)==Track.Frames(1.5)-Track.Frames(clip.Offset) &&
            tracks[0].Join(tracks[1],4).Length==clip.Length,"Cursor split applied on the exact frame");
        await Shot("Timeline");
        await Click("Undo");
        Check(tracks.Count==1&&tracks[0]==clip,"Split reversed");
        var series=new CaptionTrack(db,tone.Id);
        series.Save([new(.1,1.6,"নদীর ধারে","Narrator"),new(2,3.5,"অপেক্ষা করছি।","Narrator")]);
        new CaptionTrack(db,tone.Id,true).Save([new(.1,1.6,"By the river"),new(2,3.5,"I am waiting.")]);
        await Visit(SpeechText);await Shot("Transcript");
        await Visit(SubtitlePage);
        var text=DescendantsOf<TextBox>(Body).Single(b=>(b.Header as string)?.StartsWith("Cue ")==true);
        text.Text="নদীর ধারে\r\nBy the river";await Task.Delay(810);
        Check(new CaptionTrack(db,tone.Id).Rows[0].Text=="নদীর ধারে\nBy the river","Mixed subtitle draft saved");
        await Shot("Subtitles");
        text.Text="নদীর ধারে ১২৩।\r\nBy the river";
        Go(DubPage);
        Check(new CaptionTrack(db,tone.Id).Rows[0].Text=="নদীর ধারে ১২৩।\nBy the river","Last caption edit survives immediate navigation");
        await Task.Delay(430);
        await Shot("Dialogue");
        var books=new ProductionStore(db,"book");
        books.CreateWithData("River stories",JsonSerializer.Serialize(new Chapter[]{
            new("First light","নদীর ধারে দাঁড়িয়ে আছি।","swara"),new("On the ferry","We waited for the next boat.")}));
        await Visit("Audiobooks");await Shot("Book");
        DescendantsOf<TextBox>(Body).First(b=>b.Header as string=="Manuscript").Text="শ্রাবণের বৃষ্টি ১২৩।";
        Go("Home");
        Check(books.Read(books.Active.Key)[0].Text=="শ্রাবণের বৃষ্টি ১২৩।","Last book edit survives immediate navigation");
        var shows=new ProductionStore(db,"podcast");
        shows.CreateWithData("River notes",JsonSerializer.Serialize(
            Chapter.Import("Script","Host: Welcome to the studio.\nGuest: শুভ সকাল।\nHost: Can you describe the river?",true)));
        await Visit("Podcasts");await Shot("Episode");
        DescendantsOf<TextBox>(Body).First(b=>b.Header as string=="Dialogue").Text="Hello again, বাংলাদেশ।";
        Go("Home");
        Check(shows.Read(shows.Active.Key)[0].Text=="Hello again, বাংলাদেশ।","Last podcast edit survives immediate navigation");
        Check(Media.Scan(tone.FileName).PcmHash==hash,"Synthetic source unchanged");
    }
}
#endif
