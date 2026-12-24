#if VOICEJIBON_UI_TEST && VOICEJIBON_DESIGN_REVIEW
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using System.Diagnostics;
using System.Text.Json;
namespace VoiceJibon;

public sealed partial class MainWindow
{
    async Task VerifyPolish(Action<string> mark, Action<string> visit, Func<string,FrameworkElement?,Task> capture)
    {
        if(!freshReview || !reviewing) throw new IOException("A new review profile is required.");
        void Check(bool ok,string test)
        {
            mark($"{test} {ok}");
            if(!ok)throw new IOException(test);
        }
        async Task Resize(int width,int height)
        {
            AppWindow.Resize(new(width,height)); await Task.Delay(420);Root.UpdateLayout();
        }
        var watch=Stopwatch.StartNew();
        var memory=Process.GetCurrentProcess();
        void Sample(string title)
        {
            memory.Refresh();
            mark($"{title} · {watch.ElapsedMilliseconds} ms · working set {memory.WorkingSet64/1048576d:F1} MiB");
        }
        const string words="শ্রদ্ধা, প্রজ্ঞা ও স্বাধীনতা। নদীর তীরে ১২৩৪৫৬৭৮৯০!";
        var longName=string.Join(" ",Enumerable.Repeat("বাংলাদেশের নদী ও সংস্কৃতি",4));
        await Resize(1340,850);
        vm.Voice="en";
        visit("Create speech");
        scriptBox!.Text=words;
        await Task.Delay(400);
        await capture("Polish-MatchingVoice",null);
        var change=DescendantsOf<Button>(Body).First(b=>AutomationProperties.GetName(b)=="Use Tiny Swara F");
        Check(change.ActualWidth>0 && !generateButton!.IsEnabled,"English voice mismatch offers an installed Bengali choice");
        ((IInvokeProvider)new ButtonAutomationPeer(change).GetPattern(PatternInterface.Invoke)).Invoke();
        await Task.Delay(380);
        Check(vm.Voice=="swara" && generateButton!.IsEnabled && scriptBox.Text==words,"Voice fix retained the script");
        var field=DescendantsOf<TextBox>(Body).First(b=>AutomationProperties.GetName(b)=="Script title");
        field.Text=longName;
        var story=string.Join("\r",Enumerable.Repeat(words+"   ·   Chapter 7",240));
        watch.Restart();
        scriptBox.Text=story;
        visit("Home");
        visit("Create speech");
        Check(scriptBox!.Text.ReplaceLineEndings("\n")==story.ReplaceLineEndings("\n") &&
            options.Title==longName && db.Get("draft").ReplaceLineEndings("\n")==story.ReplaceLineEndings("\n"),
            $"Immediate navigation retained {story.Length} UTF-16 units and a long Bengali title");
        Sample("Set, persist and reopen script");
        await capture("Polish-LongScript",null);
        scriptBox.Text=words;
        var audio=Path.Combine(AppContext.BaseDirectory,"fixtures","dub.wav");
        await Import(false,audio);
        visit("Create speech");
        var take=session.ExportContext;
        Root.RequestedTheme=ElementTheme.Dark;
        await Resize(640,360);
        Check(generateButton!.ActualWidth>0 && generateButton.IsEnabled && scriptBox!.Text==words &&
            Scroll.ViewportHeight>90 && Scroll.ScrollableWidth<=1,"Minimum speech view has a generate button and a writing viewport");
        await capture("Polish-Minimum",null);
        await Resize(1440,920);
        Root.RequestedTheme=ElementTheme.Light;
        Check(session.ExportContext==take && take!=null,"Restore preserved selection");
        var data=Enumerable.Range(1,200).Select(i=>ScriptProject.New($"{i:D3} · {longName}","Speech",words,"swara"))
            .Select(p=>("project/"+p.Id,JsonSerializer.Serialize(p))).ToArray();
        db.PutTogether(data);
        watch.Restart();visit("Projects");
        Sample("Open 200 scripts");
        await capture("Polish-Projects",null);
        var search=DescendantsOf<TextBox>(Body).First(b=>b.PlaceholderText=="Search projects and scripts");
        search.Text="117 ·";
        await Task.Delay(350);
        Check(DescendantsOf<TextBlock>(Body).Any(t=>t.Text.StartsWith("117 ·")) &&
            !DescendantsOf<TextBlock>(Body).Any(t=>t.Text.StartsWith("118 ·")),"Bilingual title search");
        await capture("Polish-Search",null);
        watch.Restart();
        for(int i=0;i<4;i++)
        {
            Root.RequestedTheme=i%2==0?ElementTheme.Dark:ElementTheme.Light;
            visit("Settings");visit("Regional voices");visit("Create speech");
            await Task.Yield();
        }
        Sample("12 visits and 4 theme switches including layout");
        Check(scriptBox!.Text==words && session.ExportContext==take,"Repeated navigation preserves draft and export target");
        mark("Finished polish checks");
    }
}
#endif
