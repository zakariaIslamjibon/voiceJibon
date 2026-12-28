#if VOICEJIBON_UI_TEST && VOICEJIBON_DESIGN_REVIEW
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.EntityFrameworkCore;
using NAudio.Wave;
using System.Diagnostics;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    async Task ReviewClone(string folder,bool restarted,Action<string> mark,Action<string> visit,
        Func<string,FrameworkElement?,Task> capture)
    {
        void Verify(bool condition,string label)
        {
            mark(label+" "+condition);
            if(!condition) throw new IOException(label);
        }
        async Task Shot(string name,bool note=false)
        {
            if(!note) Note.IsOpen=false;
            await Task.Delay(460);
            await capture(name,null);
            double left=Body.TransformToVisual(Root).TransformPoint(new Windows.Foundation.Point()).X;
            double right=left+Body.ActualWidth;
            File.AppendAllText(Path.Combine(folder,"bounds.csv"),FormattableString.Invariant($"{name},{Root.ActualWidth},{left},{right},{Scroll.ScrollableWidth}\n"));
            if(left< -1 || right>Root.ActualWidth+1 || Scroll.ScrollableWidth>1) mark("Check layout "+name);
        }
        async Task Resize(int w,int h)
        {
            AppWindow.Resize(new(w,h));await Task.Delay(530);
        }
        async Task WaitForWorker()
        {
            for(int i=0;i<60 && active==null;i++) await Task.Delay(60);
            Verify(active!=null,"Active private job");
            await Task.Delay(400);
        }
        static IEnumerable<T> Controls<T>(DependencyObject node) where T:FrameworkElement
        {
            for(int j=0;j<Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChildrenCount(node);j++)
            {
                var child=Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChild(node,j);
                if(child is T match) yield return match;
                foreach(var descendant in Controls<T>(child)) yield return descendant;
            }
        }
        var store=sets.Store;
        bool mixed=Environment.GetEnvironmentVariable("VJ_MIXED_CLONE")=="1";
        mark("Hardware "+health?.Device+" "+gpuInfo);
        muted=true;
        await Resize(1380,920);
        var marker=Path.Combine(folder,"fixture.txt");
        if(restarted)
        {
            var entry=store.Profiles().Single();
            Verify(File.ReadAllText(marker)==entry.Card.Id && entry.Card.Name=="নদীর সুর","DPAPI cold profile");
            visit("My voices");await Shot("Restart");
            var preview=store.LoadPreview(entry.Card);
            await SelectPrivate(entry.Card,preview,entry.Card.Id,"Saved voice preview");
            ToggleAudio();await Task.Delay(620);ToggleAudio();
            Verify(reader?.CurrentTime.TotalSeconds>0 && output?.PlaybackState==PlaybackState.Paused,"Muted saved preview playback");
            await Shot("SavedPreview");
            visit("Voice library");await Shot("VoiceLibrary");
            UseProfile(entry.Card);
            if(mixed)
            {
                Verify(entry.Card.Voice=="swara_mix" && vm.Voice==entry.Card.Voice &&
                    entry.Card.Samples.Length==2,"Both references and mixed route restored");
                pause=240;
                options=options with {Pause=pause,ParagraphPause=510};
            }
            scriptBox!.Text=mixed?"আজকের meeting একটু দেরিতে শুরু হবে। চায়ের দাম “BDT ২৫.৫০”।\r“Take your time.” গাড়িতে থাকলে চিন্তা করবেন না।":CloneSession.Scripts[2];
            await Shot("Editor");
            var elapsed=Stopwatch.StartNew();
            await Generate(scriptBox.Text);
            mark("Editor elapsed ms "+elapsed.ElapsedMilliseconds);
            Verify(current?.PrivatePath!=null && privateSelection?.SavedId==entry.Card.Id && session.ExportContext?.Script==scriptBox.Text,
                mixed?"New conditioned mixed take":"New conditioned Bengali take");
            await Shot("EditorTake");
            var item=current!;
            var take=session.ExportContext!;
            var sig=Media.Scan(item.FileName);
            if(mixed) Verify(analysis is {SampleRate:22050} && analysis.PcmHash==sig.PcmHash,
                "Selected private take has a verified source");
            foreach(var fmt in Media.ExportFormats)
            {
                string target=Path.Combine(folder,"নির্বাচিত."+fmt);
                try
                {
                    await ExportTake(item,take,target);
                    var decoded=target;
                    using var stage=new AudioStage();
                    if(fmt!="wav")
                    {
                        await Media.Render(target,stage.Output,default);
                        decoded=stage.Output;
                    }
                    var copy=Media.Scan(decoded);
                    Verify(fmt is "mp3" or "ogg"?Math.Abs(sig.seconds-copy.seconds)<.15 && copy.Rms>.001:sig.PcmHash==copy.PcmHash,
                        fmt+" export "+copy.seconds.ToString("F3")+" s");
                    mark(fmt+" bytes "+new FileInfo(target).Length);
                }
                catch(Exception ex) when(!mixed && fmt!="wav") {mark("Export gap "+fmt+" "+ex.Message);}
            }
            Verify(!db.Items.Any(),"No ordinary asset");
            var source=store.Get(entry.Card.Dataset);
            visit(ClonePage);clone.Name="Second preview";
            if(mixed) {clone.Voice=entry.Card.Voice;clone.Text=CloneSession.Scripts[3];}
            ShowClone(3,source);
            await AdvanceClone();cloneConsent!.IsChecked=true;await AdvanceClone();
            var pending=GenerateClone();
            await WaitForWorker();
            active!.Cancel();
            try {await pending;throw new IOException("Cancel failed");}
            catch(OperationCanceledException){Verify(clone.Preview==null,"Cancelled result excluded");}
            var shared=store.Duplicate(source);
            var obsolete=GenerateClone();
            await WaitForWorker();
            store.UpdateRights(shared,shared.Rights,true);
            try {await obsolete;throw new InvalidOperationException();}
            catch(IOException error) {Say(error.Message,true);Verify(clone.Preview==null,"Mid-job withdrawal discarded result");}
            await Shot("Rejected",true);
            visit("My voices");await Shot("Blocked");
            try {store.LoadPreview(entry.Card);throw new InvalidOperationException();}
            catch(IOException){mark("Saved preview denied after withdrawal");}
            visit(DatasetPage);await Shot("Withdrawn");
            mark("Finished V9 restart");return;
        }
        if(store.List().Length!=0 || db.Items.Any()) throw new IOException("Expected an isolated empty workspace.");
        File.WriteAllText(Path.Combine(folder,"bounds.csv"),"view,root,left,right,horizontalScroll\n");
        var fixture=Path.Combine(AppContext.BaseDirectory,"fixtures");
        var paths=new[]{Path.Combine(fixture,"সকাল.wav"),Path.Combine(fixture,"নদী.wav")};
        var grant=new VoiceRights{Confirmed=true,Owner="Licensed dataset",Granted=store.Today,Speaker="Synthetic Bengali test",
            Source="Tiny Swara M test renders",Evidence="Local model evaluation",Purposes=Conditioning.Use|VoiceUse.Redistribution};
        visit(ClonePage);await Shot("Create");
        try {await AdvanceClone();} catch(IOException e) {Say(e.Message,true);}
        await Shot("NameError",true);
        var nameField=Controls<TextBox>(Body).First(t=>t.Header as string=="Voice name");
        nameField.Focus(FocusState.Keyboard);nameField.Text="সকালের পাঠ";
        var language=Controls<ComboBox>(Body).First(t=>t.Header as string=="Preview language");
        Verify(language.Focus(FocusState.Keyboard),"Keyboard language focus");await Shot("Focused");
        var permission=Controls<ComboBox>(Body).First(t=>t.Header as string=="Ownership");
        Verify(permission.SelectedIndex<0 && Controls<CheckBox>(Body).All(x=>x.IsChecked!=true),"No preselected grants");
        permission.SelectedIndex=2;
        foreach(var field in Controls<TextBox>(Body))
        {
            if(field.Header as string=="Speaker identifier") field.Text=grant.Speaker;
            if(field.Header as string=="Recording source") field.Text=grant.Source;
            if(field.Header as string=="Permission reference") field.Text=grant.Evidence;
        }
        Controls<CalendarDatePicker>(Body).First(x=>x.Header as string=="Permission date").Date=DateTimeOffset.Now;
        await Task.Delay(420);
        foreach(var flag in Controls<CheckBox>(Body))
            if(flag.Content is string label && (label.StartsWith("I have permission") || label is "Speech synthesis" or "Reference-based voice conversion"))
                flag.IsChecked=true;
        await AdvanceClone();await Shot("EmptySamples");
        await AddPrivate(paths);
        Verify(clone.Source?.Clips.Length==2 && clone.Source.Rights.Purposes==Conditioning.Use,"New collection via native form and import");
        await AdvanceClone();await AdvanceClone();
        cloneConsent!.IsChecked=true;await AdvanceClone();
        Verify(clone.Step==5 && clone.Source?.Step==0,"New collection confirmed and saved");
        var d=store.UpdateRights(store.Create("বাংলা নমুনা"),grant);
        d=await sets.Add(d,paths,null,false,false,default);
        d=store.Save(d with {Step=0,Description="Two synthetic speech samples for a local preview.",Varieties="Bengali"},"Synthetic evaluation");
        var restricted=store.UpdateRights(store.Create("Listening session"),grant with {Purposes=VoiceUse.None});
        restricted=await sets.Add(restricted,[paths[0]],null,false,false,default);
        restricted=store.Save(restricted with {Step=0},"Review only");
        var old=store.Duplicate(restricted);
        store.UpdateRights(old,grant with {Granted=store.Today.AddDays(-4),Expires=store.Today.AddDays(-1)});
        store.Create("New passages");
        visit(DatasetPage);await Shot("Datasets");
        ShowSet(d,0);await Shot("Details");
        ShowSet(d,2);await Shot("Rights");
        var fold=ChildOf<Expander>(Body)!;fold.IsExpanded=true;await Task.Delay(400);Scroll.ChangeView(null,420,null,true);await Shot("Guidance");
        ShowSet(d,3);await Shot("Recordings");
        var slider=ChildOf<Slider>(Body)!;
        var playSample=Controls<Button>(Body).First(x=>x.CommandParameter is ValueTuple<Slider,Action<double>>);
        slider.Value=1.2;
        await PrivatePlayback(d,d.Clips[0],playSample);
        await Task.Delay(430);
        await PrivatePlayback(d,d.Clips[0],playSample);
        Verify(privateOutput?.PlaybackState==PlaybackState.Paused && privateReader?.CurrentTime.TotalSeconds>1.2,"Sample seek, play and pause");
        await Shot("Seek");
        ShowSet(d,4);await Shot("Signals");
        OpenClone(d);clone.Name="নদীর সুর";clone.Description="A private Bengali reading voice.";clone.Tags="Reading";
        ShowClone(1,d);await Shot("FromDataset");
        if(mixed) Controls<ComboBox>(Body).Single(t=>t.Header as string=="Preview language").SelectedIndex=2;
        await AdvanceClone();await Shot("Samples");
        if(mixed) Verify(clone.Voice=="swara_mix" && clone.Text==CloneSession.Scripts[3],"Mixed language selected");
        try {await AddPrivate([paths[0]]);throw new InvalidOperationException();}
        catch(IOException e){Say(e.Message,true);Verify(e.Message.Contains("Duplicate"),"Duplicate rejected");}
        await Shot("Duplicate",true);
        await AdvanceClone();await Shot("Quality");
        Verify(clone.Selected.Count==2,"Two selected speech samples");
        await AdvanceClone();await Shot("Permission");
        try {await AdvanceClone();throw new InvalidOperationException();}
        catch(IOException e){Say(e.Message,true);Verify(clone.Step==4,"No implicit approval");}
        await Shot("ConsentError",true);
        cloneConsent!.IsChecked=true;await AdvanceClone();
        if(!Has("tone"))
        {
            await Shot("Missing");mark("Finished V9 missing models");return;
        }
        await Shot("Preview");
        var sw=Stopwatch.StartNew();var task=GenerateClone();
        await WaitForWorker();await Shot("Working");await task;
        mark("Native preview elapsed ms "+sw.ElapsedMilliseconds);
        Verify(current?.PrivatePath!=null && clone.Preview!=null,"Conditioned preview available");
        await Shot("Generated");
        var originalButton=Controls<Button>(Body).First(x=>x.CommandParameter is ValueTuple<Slider,Action<double>>);
        Verify(Microsoft.UI.Xaml.Automation.AutomationProperties.GetName(originalButton)=="Play reference",
            "Reference comparison labeled separately");
        await PrivatePlayback(d,d.Clips[0],originalButton);await Task.Delay(420);
        Verify(privateReader?.CurrentTime.TotalSeconds>0,"Original comparison playback");
        ToggleAudio();await Task.Delay(670);ToggleAudio();await Shot("Compare");
        Verify(reader?.CurrentTime.TotalSeconds>0,"Native conditioned playback");
        Root.RequestedTheme=ElementTheme.Dark;await Shot("DarkPreview");
        await SaveClone();
        var saved=store.Profiles().Single();File.WriteAllText(marker,saved.Card.Id);
        Verify(!db.Items.Any(),"No ordinary private take");
        if(mixed)
        {
            Verify(saved.Card.Voice=="swara_mix" && saved.Card.Samples.Length==2,"Saved both references and mixed route");
            mark("Finished mixed clone initial");return;
        }
        await Shot("DarkVoices");
        Root.RequestedTheme=ElementTheme.Light;
        visit("My voices");await Shot("MyVoices");
        visit("Voice library");await Shot("Library");
        visit(ClonePage);
        clone.Name="নদীর সুর";
        ShowClone(4,store.Get(restricted.Id));await Shot("Expired");
        if(AppWindow.Presenter is Microsoft.UI.Windowing.OverlappedPresenter presenter)
        {
            presenter.Maximize();await Task.Delay(540);ShowClone(2,d);await Shot("MaxSamples");
            presenter.Restore();await Task.Delay(550);
        }
        await Resize(640,490);
        foreach(var theme in new[]{ElementTheme.Light,ElementTheme.Dark})
        {
            Root.RequestedTheme=theme;
            visit(ClonePage);clone.Name="নদীর সুর";
            foreach(int n in new[]{1,2,3,4,5}) {ShowClone(n,d);await Shot("Small"+theme+n);}
            visit("My voices");await Shot("Small"+theme+"Voices");
            visit(DatasetPage);await Shot("Small"+theme+"Library");
            ShowSet(d,3);await Shot("Small"+theme+"Audio");
        }
        await Resize(1080,710);
        visit(DatasetPage);await Shot("DarkDatasets");
        mark("Finished V9 initial");
    }
}
#endif
