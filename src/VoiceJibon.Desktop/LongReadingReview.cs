#if VOICEJIBON_UI_TEST && VOICEJIBON_DESIGN_REVIEW
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    async Task ReviewLongReading(string folder,Action<string> mark,Action<string> visit,
        Func<string,FrameworkElement?,Task> capture,bool restart)
    {
        void Check(bool value,string message)
        {
            if(!value) throw new IOException("Failed reading check "+message);
            mark("Pass "+message);
        }
        muted=true;
        var proof=Path.Combine(folder,"reading-proof.txt");
        const string bn="সকালের প্রথম আলোয় আমরা নদীর পাড় ধরে হাঁটছিলাম আর জেলেরা ধীরে ধীরে নৌকা নিয়ে বাজারের দিকে যাচ্ছিলেন";
        const string en="On the way to the station we crossed the bridge and watched the morning boats pass slowly under the trees";
        var pageText=string.Join(", ",Enumerable.Repeat(bn,3))+"।\r"+string.Join(", ",Enumerable.Repeat(en,3))+
            ".\rআজ বইয়ের দাম ১২৫.৫০ টাকা। Next stop, Sylhet.\rসন্ধ্যায় আবার বৃষ্টি হবে। We will be home before dark.\rভোরে পাখি ডাকল। This is the end of the reading.";
        var script=string.Join("\r",Enumerable.Repeat(pageText,6));
        AppWindow.Resize(restart?new(680,480):new(1310,758));
        await Task.Delay(450);
        if(!restart)
        {
            Check(freshReview && !db.Items.Any() && Has("swara") && Has("en"),"Fresh isolated reading library");
            vm.Voice="bilingual";
            visit("Create speech");scriptBox!.Text=script;
            await Task.Delay(350);
            pause=125;options=options with {ParagraphPause=370,Title="Long river reading"};SaveDraft();
            await Generate(script);
            Check(current!=null && current.Script==script && analysis?.seconds>240,"Generated long mixed reading");
            scrub!.Value=72.25;
            Sync();
        }
        else await ResumeSpeech();
        var take=current??throw new IOException("Missing reading");
        var saved=session.ExportContext;
        var initialFrame=reader!.Position/reader.WaveFormat.BlockAlign;
        var expected=restart?long.Parse(File.ReadAllLines(proof)[1]):initialFrame+10L*Track.Rate;
        Check(scriptBox?.Text==script && take.Id==Documents.Read(Documents.Active)?.Selected && CanBookmark(),
            "Original script and selected take");
        var actions=DescendantsOf<Button>(Body).Single(b=>AutomationProperties.GetName(b)=="Script actions");
        var entry=((MenuFlyout)actions.Flyout).Items.OfType<MenuFlyoutItem>().Single(i=>i.Text=="Listening bookmarks");
        Check(entry!=null,"Script actions contain listening bookmarks");
        reviewDialog=null;
        var show=ListeningBookmarks();
        await Task.Delay(550);
        if(reviewDialog is not { } dialog){await show;throw new IOException("Missing bookmark dialog");}
        try
        {
            var root=(FrameworkElement)dialog.Content;
            var input=DescendantsOf<TextBox>(root).Single(t=>t.Header as string=="Bookmark name");
            var list=DescendantsOf<ComboBox>(root).Single(c=>c.Header as string=="Saved positions");
            Button Command(string name)=>DescendantsOf<Button>(root).Single(b=>AutomationProperties.GetName(b)==name);
            async Task Press(string title)
            {
                var b=Command(title);
                for(int i=0;i<15 && !b.IsEnabled;i++) await Task.Delay(60);
                Check(b.IsEnabled,title+" enabled");
                ((IInvokeProvider)new ButtonAutomationPeer(b).GetPattern(PatternInterface.Invoke)).Invoke();
                await Task.Delay(170);
            }
            if(!restart)
            {
                input.Text="First stop";await Press("Add bookmark");
                Check(!Command("Add bookmark").IsEnabled,"Duplicate time blocked");
                await Press("Forward 10 s");
                input.Text="River";await Press("Add bookmark");
                input.Text="নদীর ধারে · Sylhet";await Press("Rename");
                await Press("Forward 10 s");input.Text="Temporary";await Press("Add bookmark");
                await Press("Remove");
            }
            list.SelectedIndex=1;
            await Task.Delay(250);
            Check(list.Items.Count==2 && input.Text=="নদীর ধারে · Sylhet","Two bookmarks in time order");
            if(restart)
            {
                var button=Command("Go to position");
                var bottom=button.TransformToVisual(root).TransformPoint(new(0,button.ActualHeight)).Y;
                Check(bottom>0 && bottom<=root.ActualHeight,"Jump visible without scrolling");
            }
            await capture(restart?"CompactListening":"Listening",ReviewDialogFrame(dialog));
            await Press("Go to position");
        }
        finally {if(!show.IsCompleted)dialog.Hide();}
        await show;
        Check(reader.Position/reader.WaveFormat.BlockAlign==expected && current==take && saved==session.ExportContext,
            "Exact frame jump retained export target");
        if(!restart)
        {
            File.WriteAllLines(proof,[take.Id,expected.ToString()]);
            mark("Finished reading checks");
            return;
        }
        Check(File.ReadAllLines(proof)[0]==take.Id,"Selected take retained after restart");
        var file=Path.Combine(folder,"long-selected.wav");
        await ExportTake(take,saved!,file);
        Check(Media.Scan(file).PcmHash==analysis!.PcmHash,"Jump exported whole original reading");
        mark("Finished reading restart");
    }
}
#endif
