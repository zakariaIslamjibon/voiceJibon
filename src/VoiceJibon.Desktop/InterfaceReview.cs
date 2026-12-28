#if VOICEJIBON_UI_TEST && VOICEJIBON_DESIGN_REVIEW
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Automation;
using System.Text.Json;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using NAudio.Wave;
namespace VoiceJibon;

public sealed partial class MainWindow
{
    async Task ReviewSpeechInterface(string folder,Action<string> mark,Action<string> visit,
        Func<string,FrameworkElement?,Task> capture,Func<string,Func<Task>,Task> modal,bool restart)
    {
        const string script="আজ নদীর ধারে সকাল ৮টা। Next stop, Sylhet.";
        var proof=Path.Combine(folder,"speech-ready.txt");
        void Ensure(bool pass,string test)
        {
            if(!pass)throw new IOException("Failed speech check: "+test);
            mark("Pass "+test);
        }
        muted=true;
        AppWindow.Resize(new(1382,777));await Task.Delay(440);
        if(restart)
        {
            await ResumeSpeech();await Task.Delay(400);
            Ensure(scriptBox?.Text==script && current?.Id==File.ReadAllText(proof) && vm.Voice=="bilingual" &&
                pause==250 && options.ParagraphPause==550,"Restart script, selected take, voice and pauses");
            var restored=Documents.Read(Documents.Active)!;
            var pair=TakePair.Load(db,restored);
            Ensure(restored.Takes.Length==2 && pair!=null && pair.A==current!.Id &&
                pair.B==restored.Takes[1] && await pair.Verify(db),"Restart comparison verified both recordings");
            if(Environment.GetEnvironmentVariable("VJ_MEDIA_CHECK")=="history-restart")
            {
                var ids=File.ReadAllLines(Path.Combine(folder,"history-check.txt"));
                Ensure(ids.Length==4 && db.Items.Find(ids[0])==null && db.Items.Find(ids[1])==null &&
                    db.Items.Find(ids[2]) is { } retained && File.Exists(retained.FileName) &&
                    Media.Scan(retained.FileName).PcmHash==pair!.FirstHash &&
                    !File.Exists(TakeRemoval.Staged(retained,ids[3])) && db.Get(TakeRemoval.Prefix+retained.Id)=="",
                    "Restart recovered interrupted WAV, kept deleted rows absent and restored pair");
                mark("Finished history restart");
                return;
            }
            await capture("ReopenedSpeech",null);
            await modal("ReopenedComparison",Compare);
            var exported=Path.Combine(folder,"reopened.wav");
            await ExportTake(current!,session.ExportContext!,exported);
            Ensure(current!.Id==pair!.A && Media.Scan(exported).PcmHash==pair.FirstHash,"Restart export matched A");
            foreach(var format in Media.ExportFormats.Where(f=>f!="wav"))
            {
                var target=Path.Combine(folder,"reopened."+format);
                await ExportTake(current!,session.ExportContext!,target);
                Ensure(current!.Id==pair.A && new FileInfo(target).Length>0,"Restart staged export "+format);
            }
            Ensure(!ConfirmedReferences().Any() && db.Items.Any(i=>i.Voice=="Permission withdrawn"),
                "Restart retained withdrawal");
            var linked=current!;
            visit("Generation history");await Task.Delay(320);
            bool protectedTake=false;
            try {await DeleteLocal(linked);} catch(IOException) {protectedTake=true;}
            Ensure(protectedTake && File.Exists(linked.FileName) && current?.Id==pair!.A,"Linked take deletion rejected");
            var spare=new Item {Title="Temporary reading",Voice=linked.Voice,Script=script};
            var missing=new Item {Title="Missing reading",Voice=linked.Voice,Script=script};
            var retainedCopy=new Item {Title="Interrupted reading",Voice=linked.Voice,Script=script};
            File.Copy(linked.FileName,spare.FileName);
            db.Items.AddRange(spare,missing,retainedCopy);
            db.PutTogether(("preferred-take",spare.Id),("take-"+spare.Id,"test"),(AudioRecovery.Key(spare),pair!.FirstHash));
            await Preview(spare);
            await modal("CancelTakeRemoval",()=>DeleteLocal(spare));
            Ensure(File.Exists(spare.FileName) && current?.Id==spare.Id,"Cancel kept history selection");
            DeleteConfirmed(spare);
            Ensure(!File.Exists(spare.FileName) && db.Items.Find(spare.Id)==null && current==null &&
                session.ExportContext==null && db.Get("preferred-take")=="" && db.Get("take-"+spare.Id)=="" &&
                db.Get(AudioRecovery.Key(spare))=="","Deleted selected spare and cleared player and settings");
            await Preview(linked);
            DeleteConfirmed(missing);
            Ensure(db.Items.Find(missing.Id)==null && current?.Id==pair.A && session.ExportContext?.Id==pair.A &&
                vm.Draft==script && TakePair.Load(db,restored)==pair,"Missing entry removed without disturbing pair or draft");
            var token=Guid.NewGuid().ToString("N");
            db.Put(TakeRemoval.Prefix+retainedCopy.Id,token);
            File.Copy(linked.FileName,TakeRemoval.Staged(retainedCopy,token));
            File.WriteAllLines(Path.Combine(folder,"history-check.txt"),[spare.Id,missing.Id,retainedCopy.Id,token]);
            await capture("TakeHistory",null);
            mark("Finished speech restart");
            return;
        }
        Ensure(freshReview && !db.Items.Any() && Has("swara") && Has("en") && Has("tone"),"Isolated model packs");
        vm.Voice="bilingual";visit("Create speech");
        scriptBox!.Text=script;await Task.Delay(300);
        Ensure(Documents.Active=="" && vm.Draft==script,"Started in a new unnamed script");
        pause=250;options=options with {ParagraphPause=550};SaveDraft();visit("Create speech");
        rejectReviewRequest=true;
        try{await Generate(script);Ensure(scriptBox?.Text==script && generationFailure!="","Draft after failure");await capture("GenerationError",null);}
        finally{rejectReviewRequest=false;Note.IsOpen=false;generationFailure="";}
        var generation=Generate(script);
        if(active!=null)await capture("Generating",null);
        await generation;
        var first=current??throw new IOException("First take missing. "+lastMessage);
        vm.Speed=1.08;
        await Generate(script);
        var second=current??throw new IOException("Second take missing.");
        Ensure(first.Id!=second.Id && first.Script==script && second.Script==script,"Two mixed readings");
        var other=await Speak("ভোরের আলোয় নদীর পাড়ে পাখিরা গান গায়।",null,narrator:"swara");
        await Preview(first);
        var owner=Documents.Read(Documents.Active)!;
        Ensure(owner.Takes.SequenceEqual(new[]{first.Id,second.Id}) && owner.Selected==first.Id,"First document owns both takes");
        await TakePair.Save(db,owner.Id,first,second,()=>true);
        await UseProject(ScriptProject.New("Other","Speech","Different script.","en"));
        await UseProject(Documents.Read(owner.Id)!);
        Ensure(current?.Id==first.Id && scriptBox?.Text==script,"Switch restored original selection");
        var selected=session.ExportContext!;
        await Audition("swara");
        Ensure(current==first && session.ExportContext==selected && auditionReader!=null && Documents.Read(Documents.Active)?.Selected==first.Id,
            "Audition kept original export target");
        await capture("Audition",null);StopAudition();
        var wav=Path.Combine(folder,"older.wav");
        await ExportTake(first,selected,wav);
        Ensure(Media.Scan(wav).PcmHash==Media.Scan(first.FileName).PcmHash,"Older take WAV identical");
        SaveDraft();visit("Home");
        var reference=new Item{Kind="reference",Title="Synthetic reference",Voice="Consent confirmed"};
        File.Copy(other.FileName,reference.FileName);db.Items.Add(reference);db.SaveChanges();
        bool denied=false;
        try { CheckPrivateExport(reference); } catch(IOException) {denied=true;}
        Ensure(denied && db.ReferenceAvailable(reference.Id),"Raw reference export blocked");
        void Press(Button button)
        {
            Ensure(button.IsEnabled,AutomationProperties.GetName(button)+" enabled");
            ((IInvokeProvider)new ButtonAutomationPeer(button).GetPattern(PatternInterface.Invoke)).Invoke();
        }
        Button? ActionButton(string name)=>DescendantsOf<Button>(Body).LastOrDefault(b=>AutomationProperties.GetName(b)==name);
        visit(ChangePage);await Task.Delay(350);
        var voice=DescendantsOf<ComboBox>(Body).Single(c=>c.Header as string=="Personal reference");
        voice.SelectedIndex=0;
        var permission=DescendantsOf<CheckBox>(Body).Single(c=>c.Content is string x && x.StartsWith("I have permission"));
        var convert=ActionButton("Convert voice")!;
        Ensure(permission.IsChecked!=true && !convert.IsEnabled,"Conversion permission default off");
        permission.IsChecked=true;await capture("SourceTarget",null);
        Press(convert);
        for(int i=0;i<500 && ActionButton("Play converted")==null;i++)await Task.Delay(100);
        var converted=current;
        Ensure(converted?.Kind=="conversion" && ActionButton("Play converted")!=null,"Conversion controls available");
        Press(ActionButton("Play original")!);await Task.Delay(550);
        var originalOutput=output!;
        Ensure(current?.Id==first.Id && originalOutput.PlaybackState==PlaybackState.Playing,"Original playback");
        Press(ActionButton("Play converted")!);await Task.Delay(550);
        Ensure(current?.Id==converted!.Id && output!=null && output!=originalOutput &&
            output.PlaybackState==PlaybackState.Playing && originalOutput.PlaybackState!=PlaybackState.Playing &&
            File.Exists(first.FileName),"Converted playback replaced original");
        await capture("Converted",null);
        visit("My voices");await Task.Delay(350);
        await modal("WithdrawCancel",()=>WithdrawReference(reference));
        Ensure(db.ReferenceAvailable(reference.Id),"Cancelling withdrawal preserved permission");
        await PlayItem(reference);
        DisableReference(reference);
        Ensure(current==null && !db.ReferenceAvailable(reference.Id) && !ConfirmedReferences().Any() &&
            File.Exists(reference.FileName) && File.Exists(converted!.FileName),"Withdrawal closed player and preserved files");
        denied=false;
        try {await ChangeVoice(first,reference);} catch(IOException) {denied=true;}
        Ensure(denied,"Withdrawn reference blocked conversion");
        denied=false;
        try {await Preview(reference);} catch(IOException) {denied=true;}
        Ensure(denied && current==null,"Withdrawn reference blocked playback");
        visit("My voices");await capture("Withdrawn",null);
        ClearPlayer();visit("Music");
        var music=await ImportReviewTone(folder,"Timing bed",220,true);
        var mix=new ProductionStore(db,"mix");
        mix.Create("Morning by the river");
        db.Put(mix.Active.Key,JsonSerializer.Serialize(new[]{new Track(first.Id,.3,-1),
            new Track(music.Id,0,-12,Length:6.5,Fade:.14,FadeOut:.42)}));
        visit("Timeline");await Task.Delay(350);
        Press(ActionButton("Move 50 ms later")!);await Task.Delay(350);
        Ensure(Math.Abs(tracks[0].Offset-.35)<.0001,"Speech clip moved");
        Press(ActionButton("Undo")!);await Task.Delay(350);
        visit("Music");visit("Timeline");await Task.Delay(300);
        Ensure(tracks[0].Id==first.Id && tracks[1].Id==music.Id && Math.Abs(tracks[0].Offset-.3)<.0001,"Speech and music reopened");
        Press(ActionButton("Render mix")!);
        for(int i=0;i<150 && current?.Kind!="mix";i++)await Task.Delay(100);
        Ensure(current?.Kind=="mix","Speech with timing bed rendered");
        var render=Path.Combine(folder,"speech-mix.wav");
        await ExportTake(current!,session.ExportContext!,render);
        Ensure(Media.Scan(render).PcmHash==Media.Scan(current!.FileName).PcmHash,"Speech mix WAV identical");
        await capture("SpeechMix",null);
        ClearPlayer();visit("Home");
        await ResumeSpeech();
        Ensure(current?.Id==first.Id && scriptBox?.Text==script,"Project resume kept speech");
        File.WriteAllText(proof,first.Id);
        mark("Finished model interface");
    }

    async Task<Item> ImportReviewTone(string folder,string title,int hz,bool music)
    {
        var path=Path.Combine(folder,title+".wav");
        using(var wav=new WaveFileWriter(path,new WaveFormat(22050,16,1)))
            for(int i=0;i<22050*7;i++)wav.WriteSample((float)(.14*Math.Sin(i*2*Math.PI*hz/22050)*Math.Pow(Math.Sin(i*.00028),2)));
        await Import(false,path,music:music);
        return current!;
    }

    async Task ReviewInterface(string folder,Action<string> mark,Action<string> visit,
        Func<string,FrameworkElement?,Task> capture,Func<string,Func<Task>,Task> modal)
    {
        if(!freshReview || db.Items.Any())throw new IOException("Use an empty review profile.");
        muted=true;
        async Task Size(int w,int h)
        {
            var scale=Root.XamlRoot.RasterizationScale;
            var size=AppWindow.Size;
            AppWindow.Resize(new(size.Width+(int)Math.Round((w-Root.ActualWidth)*scale),
                size.Height+(int)Math.Round((h-Root.ActualHeight)*scale)));
            await Task.Delay(400);Root.UpdateLayout();
        }
        void Check(bool ok,string test)
        {
            if(!ok)throw new IOException("Failed interface check: "+test);
            mark("Pass "+test);
        }
        async Task Invoke(DependencyObject scope,string name)
        {
            var button=DescendantsOf<Button>(scope).FirstOrDefault(b=>AutomationProperties.GetName(b)==name)
                ??throw new IOException("Button missing: "+name);
            if(!button.IsEnabled)throw new IOException("Button disabled: "+name);
            ((IInvokeProvider)new ButtonAutomationPeer(button).GetPattern(PatternInterface.Invoke)).Invoke();
            await Task.Delay(250);Root.UpdateLayout();
        }
        async Task Snap(string id)
        {
            Root.UpdateLayout();
            await capture(id,null);
            if(Scroll.ExtentWidth>Scroll.ViewportWidth+1)mark("Overflow "+id);
        }
        await Size(1366,768);
        await Snap("EmptyHome");
        await Invoke(Body,"Create speech");
        Check(page=="Create speech","Home to speech");
        visit("Home");
        const string script="আজ নদীর ধারে সকাল ৮টা। Next stop, Sylhet.";
        vm.Draft=script;vm.Voice="bilingual";options=options with{Title="Morning by the river"};
        visit("Create speech");
        await Snap("Speech");
        Check(scriptBox!.Text==script,"Mixed draft");
        scriptBox.Select(3,4);
        visit("Voice library");visit("Create speech");await Task.Delay(200);
        Check(scriptBox.Text==script && scriptBox.SelectionStart==3 && scriptBox.SelectionLength==4,"Library return");
        if(!Has("swara"))
        {
            Check(generateButton?.IsEnabled==false,"No model recovery");
            visit("AI models");NavigateBack(BackButton,new RoutedEventArgs());
            Check(page=="Create speech" && scriptBox.Text==script,"Missing pack Back");
            await Snap("MissingPack");
        }
        await modal("NewScript",()=>NewProject());
        visit("Home");await Snap("Home");
        foreach(var target in WorkspaceRoutes.Main)
        {
            await Invoke(Side,target.Name);
            Check(page==target.Route && DescendantsOf<Button>(Side).Count(b=>AutomationProperties.GetItemStatus(b)=="Current page")==1,"Route "+target.Name);
            if(target.Route is not ("Home" or "Create speech" or "Timeline"))
                await Snap(target.Name.Replace(" ",""));
        }
        var last=page;visit("Video Studio");Check(page==last && vm.Draft==script,"Retired link");
        Note.IsOpen=false;
        visit("Music");
        var brief=DescendantsOf<TextBox>(Body).First(b=>AutomationProperties.GetName(b)=="Composition brief");
        await Invoke(Body,"Podcast intro");
        Check(brief.Text.Contains("eight seconds") && DescendantsOf<ComboBox>(Body).Any(b=>b.SelectedItem as string=="Background"),
            "Brief template applies text and arrangement");
        brief.Text="নদীর সুর · Morning by the river";
        visit("Home");visit("Music");
        Check(DescendantsOf<TextBox>(Body).Any(b=>b.Text=="নদীর সুর · Morning by the river"),"Music brief");
        Check(DescendantsOf<TextBlock>(Body).Any(t=>t.Text=="Music generation is unavailable in this build."),"No synthetic generation claim");
        var voice=await ImportReviewTone(folder,"Voice timing test",330,false);
        var bed=await ImportReviewTone(folder,"River bed",220,true);
        Check(MediaType(bed)=="Music" && page=="Music generation","Import music");
        await Invoke(Body,"Library");
        await Snap("MusicTrack");
        await Invoke(Body,"Favorite "+bed.Title);
        await Invoke(Body,"Saved");
        var trackQuery=DescendantsOf<TextBox>(Body).Single(b=>AutomationProperties.GetName(b)=="Search music by title");
        trackQuery.Text="absent";
        await Task.Delay(200);
        Check(DescendantsOf<TextBlock>(Body).Any(x=>x.Text=="No matches"),"Music search empty");
        trackQuery.Text="River";
        await Task.Delay(200);
        Check(DescendantsOf<TextBlock>(Body).Any(x=>x.Text==bed.Title),"Find a saved track");
        await Invoke(Body,"Play or pause");
        for(int wait=0;wait<25 && current?.Id!=bed.Id;wait++)await Task.Delay(80);
        Check(current?.Id==bed.Id && reader!=null,"Select saved music in the player");
        var musicOut=Path.Combine(folder,"saved-music.wav");
        await ExportTake(bed,session.ExportContext!,musicOut);
        Check(Media.Scan(musicOut).PcmHash==Media.Scan(bed.FileName).PcmHash,"Saved music export equals original PCM");
        await Invoke(Body,"Compose");
        Check(brief.Text=="নদীর সুর · Morning by the river" && DescendantsOf<TextBox>(Body).Any(b=>b.Text==brief.Text),
            "Brief survives library and saved views");
        var store=new ProductionStore(db,"mix");
        store.Create("Morning by the river");
        db.Put(store.Active.Key,JsonSerializer.Serialize(new[]{new Track(voice.Id,.42,-3,Trim:.12,Length:4.26,Fade:.175,FadeOut:.31),
            new Track(bed.Id,0,-9,Length:6.5,Fade:.14,FadeOut:.42)}));
        visit("Timeline");await Task.Delay(250);
        await Snap("Studio");
        await Invoke(Body,"Move 50 ms later");
        Check(Math.Abs(tracks[0].Offset-.47)<.0001,"Move selected track");
        await Invoke(Body,"Undo");
        visit("Music");visit("Timeline");
        Check(Math.Abs(tracks[0].Offset-.42)<.0001 && tracks[1].Id==bed.Id,"Undo and reopen");
        await Invoke(Body,"Render mix");
        for(int i=0;i<120 && current?.Kind!="mix";i++)await Task.Delay(100);
        Check(current?.Kind=="mix","Mix rendered");
        var mixed=Path.Combine(folder,"export.wav");
        await ExportTake(current!,session.ExportContext!,mixed);
        Check(Media.Scan(mixed).PcmHash==Media.Scan(current!.FileName).PcmHash,"Mix WAV identical");
        await Snap("MixRendered");
        mixCursor=2;visit("Timeline");await Task.Delay(250);
        await Invoke(Body,"Split here");
        Check(tracks.Count==3,"Split at edit cursor");
        await Invoke(Body,"Undo");Check(tracks.Count==2,"Undo split");
        visit(ClonePage);await Snap("ReferencePreview");
        visit(DatasetPage);await Snap("DatasetRights");
        visit(DashboardPage);await Snap("CheckpointComparison");
        visit("Voice isolator");await Snap("NoiseReduction");
        await Preview(voice);
        var captions=new CaptionTrack(db,voice.Id);
        captions.Save([new(.25,2.25,"নদীর ধারে।"),new(2.5,4,"Next stop.")]);
        visit(SpeechText);await Task.Delay(300);
        var cue=DescendantsOf<TextBox>(Body).First(b=>b.Text=="নদীর ধারে।");
        cue.Text=script;
        visit(DubPage);await Snap("AudioDubbing");
        NavigateBack(BackButton,new RoutedEventArgs());
        var saved=new CaptionTrack(db,voice.Id).Rows;
        Check(page==SpeechText && saved[0].Text==script && saved[0].Start==.25 && saved[0].End==2.25 && saved[1].Text=="Next stop.","Timed cue edit and Back");
        await Snap("Transcript");
        var browse=DescendantsOf<Expander>(Body).Single(x=>AutomationProperties.GetName(x)=="Browse recordings");
        browse.IsExpanded=true;
        await Task.Delay(400);
        var sourceQuery=DescendantsOf<TextBox>(browse).Single(b=>AutomationProperties.GetName(b)=="Search recordings by title");
        sourceQuery.Text="timing";
        DescendantsOf<CheckBox>(browse).Single(x=>x.Content as string=="With transcripts").IsChecked=true;
        await Task.Delay(250);
        Check(DescendantsOf<Button>(browse).Any(b=>AutomationProperties.GetName(b)=="Open recording "+voice.Title),
            "Search local recordings with captions");
        browse.IsExpanded=false;
        await Invoke(Body,"Subtitles");
        Check(page==SubtitlePage && captionSource==voice.Id && transcript?.Rows.Length==2,"Subtitle tab preserves source");
        var cues=DescendantsOf<ListView>(Body).Single(x=>AutomationProperties.GetName(x)=="Timed transcript passages");
        var queryCue=DescendantsOf<TextBox>(Body).Single(x=>AutomationProperties.GetName(x)=="Search transcript");
        queryCue.Text="সকাল";
        await Task.Delay(260);
        Check(cues.Items.Count==1,"Timed Bengali subtitle search");
        queryCue.Text="";
        await Task.Delay(250);
        await Snap("SubtitleTiming");
        await Invoke(Body,"Dubbing");
        Check(page==DubPage && captionSource==voice.Id,"Dubbing tab preserves source");
        await Invoke(Body,"Transcripts");
        Check(page==SpeechText && captionSource==voice.Id,"Transcript tab preserves source");
        foreach(var (width,height) in new[]{(1366,768),(1920,1080),(904,711),(624,451),(624,351)})
        {
            await Size(width,height);
            foreach(var theme in new[]{ElementTheme.Light,ElementTheme.Dark})
            {
                Root.RequestedTheme=theme;await Task.Delay(110);
                foreach(var route in WorkspaceRoutes.Main)
                {
                    visit(route.Route);
                    if(route.Route=="Create speech" && height<520)
                    {
                        scriptBox!.Text="আজ নদীর ধারে সকাল ৮টা।\rNext stop, Sylhet.";
                        scriptBox.Select(0,0);Root.UpdateLayout();
                        mark($"Editor height {width}x{height}: {scriptBox.ActualHeight} DIP");
                    }
                    await Snap($"{theme}-{width}x{height}-{route.Name.Replace(" ","")}");
                }
            }
        }
        Root.RequestedTheme=ElementTheme.Light;
        foreach(int height in new[]{451,351})
        {
            await Size(624,height);
            visit("Create speech");
            scriptBox!.Text="সকালের নদী।\rসূর্যের আলো।";
            scriptBox.Select(0,0);
            await Task.Delay(350);
            var bottom=scriptBox.TransformToVisual(Root).TransformPoint(new(0,scriptBox.ActualHeight)).Y;
            var dock=EditorDock.TransformToVisual(Root).TransformPoint(new(0,0)).Y;
            Check(scriptBox.ActualHeight>=76 && bottom<=dock+1,"Two Bengali lines clear of dock at "+height);
            await Snap("Bengali"+height);
        }
        await Invoke(Side,"Navigation");
        Check(reviewMenu!=null && reviewMenu.Items.OfType<MenuFlyoutItem>().Select(x=>x.Text)
            .SequenceEqual(WorkspaceRoutes.Main.Select(x=>x.Name)),"Labeled compact navigation");
        reviewMenu!.Hide();await Task.Delay(300);
        ClearPlayer();visit("Create speech");
        await Snap("ShortNoPlayer");
        await Size(1366,768);visit("Asset library");
        var missing=new Item{Title="অনুপস্থিত অডিও · Missing sample",Kind="import"};
        db.Items.Add(missing);db.SaveChanges();visit("Asset library");
        await Snap("MissingFile");
        var old=ScriptProject.New("নদীর পাড়ে ভোরের আলো · একটি দীর্ঘ প্রকল্পের নাম","Speech",script,"bilingual");
        Documents.Store(old);visit("Projects");
        await modal("CancelDelete",()=>RemoveProject(old));
        Check(Documents.Read(old.Id)!=null,"Cancel keeps entry");
        visit("Home");Find(Search,new RoutedEventArgs());await Task.Delay(450);
        if(reviewDialog is not {} search)throw new IOException("Search did not open.");
        var query=DescendantsOf<TextBox>(search).First();
        query.Text="Music";await Task.Delay(150);await capture("Search",ReviewDialogFrame(search));
        Check(DescendantsOf<ListView>(search).First().Items.Cast<object>().Contains("Music"),"Search music");
        query.Text="Video Studio";await Task.Delay(100);
        Check(!DescendantsOf<ListView>(search).First().Items.Cast<object>().Contains("Video Studio"),"Stale command excluded");
        search.Hide();await Task.Delay(250);
    }
}
#endif
