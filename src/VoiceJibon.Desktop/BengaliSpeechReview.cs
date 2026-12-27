#if VOICEJIBON_UI_TEST && VOICEJIBON_DESIGN_REVIEW
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using NAudio.Wave;
using System.Diagnostics;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    async Task CheckTitleReading(string folder,Action<string> mark,bool restart)
    {
        void Check(bool ok,string label)
        {
            if(!ok)throw new IOException("Failed title reading "+label);
            mark("Pass "+label);
        }
        muted=true;
        const string text="ডা. মো. করিম এসেছেন। আজ ১০০ জন মানুষ এসেছেন। দূরত্ব ৫০০ মিটার।";
        const string units="মো. হাসান ৩ কি.মি. হেঁটেছেন। তিনি ২০০টি বই এনেছেন।";
        var proof=Path.Combine(folder,"titles.txt");
        Check(Has("swara"),"Tiny Swara installed");
        if(!restart)
        {
            Check(freshReview && !db.Items.Any(),"Clean Bengali speech library");
            var ids=new List<string>();
            foreach(var (script,voice) in new[]{(text,"swara"),(units,"swara_m")})
            {
                var p=ScriptProject.New("Bengali reading","Speech",script,voice);
                await UseProject(p with {Options=p.Options with {Pause=420,ParagraphPause=650}});
                await Task.Delay(390);
                Check(generateButton!.IsEnabled && Readiness(script)==SpeechState.Ready &&
                    scriptBox!.Text==script && pause==420,"Original title and pause ready");
                await Generate(script+" River");
                Check(current==null && db.Items.Count()==ids.Count,"No audio for incompatible input");
                await Generate(script);
                Check(current?.Voice==voice && current.Script==script && Documents.Read(p.Id)!.Selected==current.Id,
                    voice+" original title saved");
                ids.Add(p.Id);
            }
            SaveDraft();
            File.WriteAllLines(proof,ids);
            mark("Finished title generation");
            return;
        }
        var projects=File.ReadAllLines(proof);
        await ResumeSpeech();
        for(int i=1;i>=0;i--)
        {
            if(i==0)await UseProject(Documents.Read(projects[i])!);
            await Task.Delay(400);
            var voice=i==0?"swara":"swara_m";
            var draft=i==0?text:units;
            Check(Documents.Active==projects[i] && scriptBox!.Text==draft && current?.Script==draft &&
                current.Voice==voice && pause==420 && options.ParagraphPause==650 &&
                generateButton!.IsEnabled && db.Items.Count()==2,"Reopened "+voice+" with original punctuation");
            var target=Path.Combine(folder,"titles-"+voice+".wav");
            await ExportTake(current!,session.ExportContext!,target);
            Check(Media.Scan(target).PcmHash==Media.Scan(current!.FileName).PcmHash,"Matched "+voice+" export");
        }
        mark("Finished title restart");
    }

    async Task VerifyProjectRules(Action<string> mark,Func<string,FrameworkElement?,Task> capture)
    {
        if(!freshReview || !reviewing || !Has("swara") || !Has("asr_bn"))
            throw new IOException("Use an isolated Swara and Zipformer preview.");
        void Check(bool success,string text)
        {
            if(!success) throw new IOException(text);
            mark(text+" passed");
        }
        const string line="আমাদের গ্রামে একটি VJ আছে।";
        const string river="আমাদের গ্রামে একটি নদী আছে।";
        const string shared="VJ=স্কুল";
        var owner=ScriptProject.New("River pronunciation","Speech",line,"swara");
        var other=ScriptProject.New("School pronunciation","Speech",line,"swara");
        db.Put("dict",shared);
        await UseProject(owner);
        await Task.Delay(450);
        reviewDialog=null;
        var run=Pronunciation();
        for(int n=0;n<50 && reviewDialog==null;n++) await Task.Delay(80);
        await Task.Delay(400);
        if(reviewDialog?.Content is not FrameworkElement content) throw new IOException("Pronunciation dialog missing.");
        var scope=DescendantsOf<ComboBox>(content).Single(c=>AutomationProperties.GetName(c)=="Use rules from");
        var field=DescendantsOf<TextBox>(content).Single(c=>c.Header as string=="One rule per line");
        Check(scope.SelectedIndex==0 && field.Text==shared,"Named project defaults to shared rules");
        scope.SelectedIndex=1;
        field.Text="VJ=নদী";
        await Task.Delay(300);
        Check(DescendantsOf<TextBlock>(content).Any(t=>t.Text==river),"Project preview rendered the Bengali rule");
        FrameworkElement panel=content;
        while(panel.Name!="BackgroundElement" && VisualTreeHelper.GetParent(panel) is FrameworkElement parent)
            panel=parent;
        await capture("ProjectRules",panel);
        var saveRules=DescendantsOf<Button>(panel).First(b=>b.Name=="PrimaryButton" || b.Content as string=="Save rules");
        ((IInvokeProvider)new ButtonAutomationPeer(saveRules).GetPattern(PatternInterface.Invoke)).Invoke();
        await run.WaitAsync(TimeSpan.FromSeconds(12));
        Check(ScriptReading(line)==river && Pronounced(line).Contains("স্কুল") && db.Get("dict")==shared,
            "Saved project rule left shared dictionary unchanged");
        async Task<Item> ReadAndCheck(string word,string file)
        {
            await Generate(line);
            if(current is not {Kind:"speech"} item || item.Script!=line) throw new IOException("The script was changed.");
            var track=new CaptionTrack(db,item.Id);
            await RecognizeTrack(item,track,"bn",false);
            var recognized=string.Join(" ",track.Rows.Select(c=>c.Text));
            mark("Recognized "+recognized);
            Check(recognized.Contains(word) && vm.Draft==line && item.Script==line,file+" retained text and spoke the expected word");
            await ExportTake(item,session.ExportContext!,Path.Combine(App.Root,"review",file+".wav"));
            return item;
        }
        var first=await ReadAndCheck("নদী","River");
        await UseProject(other);
        await Task.Delay(400);
        Check(options.ProjectRules==null && ScriptReading(line)==Pronounced(line),"Second project kept the shared rules");
        var second=await ReadAndCheck("স্কুল","School");
        await UseProject(Documents.Read(owner.Id)!);
        Check(ScriptReading(line)==river && current?.Id==first.Id && second.Id!=first.Id,"Returning to the first project restored its rule and audio");
        var destination=Path.Combine(App.Root,"review","Project.vjb");
        var copy=ScriptBackup.Capture(db,owner.Id);
        await Task.Run(()=>copy.Write(destination,default));
        using var pending=await Task.Run(()=>ScriptBackup.Read(destination,default));
        var restored=pending.Commit(db,default);
        await UseProject(restored);
        Check(ScriptReading(line)==river && current?.Id!=first.Id && db.Get("dict")==shared,"Backup restored independent project rules");
        mark("Finished project pronunciation checks");
    }

    async Task VerifyInsert(Action<string> mark,Action<string> visit,Func<string,FrameworkElement?,Task> capture)
    {
        if(!freshReview || !reviewing || !Has("swara")) throw new IOException("Use a fresh Swara preview.");
        void Check(bool ok,string message)
        {
            if(!ok) throw new IOException(message);
            mark(message+" passed");
        }
        const string line="আমাদের গ্রামে একটি নদী আছে।";
        const string script=line+" "+line+" "+line;
        var p=ScriptProject.New("River revision","Speech",script,"swara");
        await UseProject(p with {Options=p.Options with {Pause=500}});
        await Task.Delay(450);
        await Generate(script);
        var full=current!;
        var duration=analysis!.seconds;
        DescendantsOf<Slider>(Body).Single(c=>AutomationProperties.GetName(c)=="Voice pitch").Value=2;
        scriptBox!.Select(line.Length+1,line.Length);
        await Generate(scriptBox.SelectedText,true);
        var clip=current!;
        Check(PassageInsert.Eligible(Documents.Read(p.Id),full,clip) && FromTake(clip).Options.Pitch==2,
            "Selected middle sentence generated as a separate pitched take");
        visit("Studio");
        await Task.Delay(400);
        Button Action(string name)=>DescendantsOf<Button>(Body).Single(b=>AutomationProperties.GetName(b)==name);
        static void Click(Button b)=>((IInvokeProvider)new ButtonAutomationPeer(b).GetPattern(PatternInterface.Invoke)).Invoke();
        Click(Action("Open full reading"));
        for(int n=0;n<120 && current?.Id!=full.Id;n++) await Task.Delay(80);
        await Task.Delay(500);
        var picker=DescendantsOf<ComboBox>(Body).Single(c=>AutomationProperties.GetName(c)=="Passage take");
        Check(picker.SelectedIndex==0 && picker.Items.Count==1 && current?.Id==full.Id,"Full reading retained the chosen passage");
        var replace=Action("Replace passage");
        Check(!replace.IsEnabled,"Entire reading protected");
        var boxes=DescendantsOf<NumberBox>(Body).ToArray();
        var left=boxes.Single(x=>x.Header as string=="Start (s)");
        var right=boxes.Single(x=>x.Header as string=="End (s)");
        left.Value=Math.Round(duration/3,3);
        right.Value=left.Value+.1;
        Check(!replace.IsEnabled,"Short range rejected");
        right.Value=Math.Round(duration*2/3,3);
        Check(replace.IsEnabled,"Middle interval fits");
        mark(FormattableString.Invariant($"Interval {left.Value:F3} {right.Value:F3}"));
        replace.StartBringIntoView();
        await Task.Delay(600);
        await capture("ReplacePassage",null);
        Click(replace);
        for(int n=0;n<120 && (active!=null || current?.Id==full.Id);n++) await Task.Delay(80);
        var revision=current!;
        var updated=Documents.Read(p.Id)!;
        Check(revision.Kind=="edit" && analysis?.seconds==duration && updated.Selected==revision.Id &&
            updated.Takes.SequenceEqual(new[]{full.Id,clip.Id,revision.Id}),"Full-length revision linked without removing originals");
        var backup=full.FileName+".review-original";
        File.Move(full.FileName,backup);
        try
        {
            File.Copy(clip.FileName,full.FileName);
            bool rejected=false;
            try { await Restore(undo,redo); }
            catch(IOException) { rejected=true; }
            Check(rejected && current?.Id==revision.Id && Documents.Read(p.Id)?.Selected==revision.Id &&
                undo.Peek().Id==full.Id && redo.Count==0,"Substituted source refused without losing undo or player selection");
        }
        finally { File.Move(backup,full.FileName,true); }
        await Restore(undo,redo);
        Check(current?.Id==full.Id && Documents.Read(p.Id)?.Selected==full.Id,"Undo selected original");
        await Restore(redo,undo);
        Check(current?.Id==revision.Id && Documents.Read(p.Id)?.Selected==revision.Id,"Redo selected revision");
        await UseProject(ScriptProject.New("Other revision","Speech",script,"swara"));
        Check(current==null,"Other project did not inherit the selection");
        await UseProject(Documents.Read(p.Id)!);
        Check(current?.Id==revision.Id && vm.Draft==script && session.ExportContext?.Id==revision.Id,
            "Project switch restored revision and intact draft");
        await ExportTake(revision,session.ExportContext!,Path.Combine(App.Root,"review","Revision.wav"));
        mark("Finished passage replacement checks");
    }

    async Task VerifyWordPositions(Action<string> mark,Action<string> visit,Func<string,FrameworkElement?,Task> capture)
    {
        if(!freshReview || !reviewing || !Has("asr_bn") || !Has("swara"))
            throw new IOException("Use a fresh review with Tiny Swara and Bangla Zipformer.");
        void Check(bool ok,string name)
        {
            if(!ok) throw new IOException(name);
            mark(name+" passed");
        }
        const string line="আমাদের গ্রামে একটি নদী আছে।";
        var source=await Speak(line,null,narrator:"swara");
        visit(SpeechText);
        await Task.Delay(600);
        TextBox Hints()=>DescendantsOf<TextBox>(Body).Single(c=>AutomationProperties.GetName(c)=="Bengali word hints");
        const string terms="নদী পিন";
        Hints().Text=terms;
        var transcribe=DescendantsOf<Button>(Body).Single(c=>AutomationProperties.GetName(c)=="Transcribe");
        ((IInvokeProvider)new ButtonAutomationPeer(transcribe).GetPattern(PatternInterface.Invoke)).Invoke();
        for(int i=0;i<350 && db.Get(CaptionTrack.HintKey(source.Id))!=terms;i++) await Task.Delay(100);
        await Task.Delay(550);
        Check(db.Get(CaptionTrack.HintKey(source.Id))==terms && Hints().Text==terms,
            "Bengali word hints restored with this recording");
        await capture("WordHints",null);
        var restored=new CaptionTrack(db,source.Id);
        foreach(var format in new[]{".json",".srt",".vtt",".txt"})
            Check(!CaptionFiles.Encode(restored.Rows,format).Contains("পিন"),"Unspoken hint excluded from "+format);
        var row=restored.Rows.Single();
        Check(row.Observed?.Length==5 && row.Words[3]=="নদী","Five real word positions survived transcript reload");
        var segment=row.WordRange(3);
        Check(segment.Start>1 && segment.End<row.End && segment.End>segment.Start,"River word inside the active cue");
        var path=Path.Combine(App.Root,"review","Words.json");
        await File.WriteAllTextAsync(path,CaptionFiles.Encode(restored.Rows,".json"));
        Check(!File.ReadAllText(path).Contains(row.Positions!.Source),"JSON kept positions without source digest");
        visit(SpeechText);
        await Task.Delay(600);
        var picker=DescendantsOf<ComboBox>(Body).Single(c=>AutomationProperties.GetName(c)=="Word position");
        picker.SelectedIndex=3;
        await Task.Delay(180);
        await capture("WordPosition",null);
        var play=DescendantsOf<Button>(Body).Single(c=>AutomationProperties.GetName(c)=="Play word");
        ((IInvokeProvider)new ButtonAutomationPeer(play).GetPattern(PatternInterface.Invoke)).Invoke();
        for(int n=0;n<35 && cuePlayback==null;n++) await Task.Delay(30);
        Check(cuePlayback!=null && current?.Id==source.Id,"Word playback selected the source");
        await Task.Delay(800);
        Check(reader!=null && Math.Abs(reader.CurrentTime.TotalSeconds-segment.End)<.002,"Word playback stopped at the next boundary");
        var split=row.Text.IndexOf("নদী",StringComparison.Ordinal);
        restored.Split(0,split);
        Check(restored.Rows[1].Start==segment.Start && restored.Rows[0].Observed?.Length==3 &&
            restored.Rows[1].Observed?.Length==2,"Split used the observed word boundary");
        restored.Merge(0);
        Check(restored.Rows.Single().Observed?.Length==5,"Merge retained matching observations");
        restored.Undo();restored.Undo();
        restored.Save([row with{Text="পরিবর্তিত লেখা।"}]);
        Check(restored.Rows.Single().Observed==null,"Editing discarded word positions");
        restored.Undo();
        Check(new CaptionTrack(db,source.Id).Rows.Single().Observed?.Length==5,"Undo restored the original word positions");
        visit("Home");visit(SpeechText);
        await Task.Delay(450);
        var wordPicker=DescendantsOf<ComboBox>(Body).Single(c=>AutomationProperties.GetName(c)=="Word position");
        wordPicker.SelectedIndex=3;
        async Task RunCrop(string name,Item prior)
        {
            var action=DescendantsOf<Button>(Body).Single(c=>AutomationProperties.GetName(c)==name);
            ((IInvokeProvider)new ButtonAutomationPeer(action).GetPattern(PatternInterface.Invoke)).Invoke();
            for(int n=0;n<120 && (active!=null || current?.Id==prior.Id || page!="Studio");n++) await Task.Delay(80);
            Check(current is {Kind:"edit"} && current.Id!=prior.Id && session.ExportContext?.Id==current.Id &&
                page=="Studio" && db.Get(AudioRecovery.Key(current))==analysis?.PcmHash,name+" selected a verified new version");
        }
        await RunCrop("Save word clip",source);
        var clip=current!;
        await ExportTake(clip,session.ExportContext!,Path.Combine(App.Root,"review","Word.wav"));
        Check(Track.Frames(analysis!.seconds)==Track.Frames(segment.End)-Track.Frames(segment.Start),
            "Saved word clip matches the observed interval");
        await Restore(undo,redo);
        Check(current?.Id==source.Id && new CaptionTrack(db,source.Id).Rows.Single().Observed?.Length==5,
            "Undo retained source and transcript");
        await Restore(redo,undo);
        Check(current?.Id==clip.Id,"Redo restored the word clip");
        await Task.Delay(450);
        var boxes=DescendantsOf<NumberBox>(Body).ToArray();
        boxes.Single(x=>x.Header as string=="Start (s)").Value=.075;
        boxes.Single(x=>x.Header as string=="End (s)").Value=.335;
        await Task.Delay(200);
        await capture("CropSelection",null);
        await RunCrop("Crop selection",clip);
        await ExportTake(current!,session.ExportContext!,Path.Combine(App.Root,"review","Crop.wav"));
        Check(db.Items.Count()==3 && File.Exists(clip.FileName) && File.Exists(source.FileName),
            "Nested crop retained source and first version");
        mark("Finished word position checks");
    }

    async Task VerifyPair(Action<string> mark,Action<string> visit,Func<string,FrameworkElement?,Task> capture)
    {
        if(!freshReview || !reviewing) throw new IOException("Use a fresh comparison preview.");
        void Check(bool ok,string message)
        {
            if(!ok) throw new IOException(message);
            mark(message+" passed");
        }
        const string line="আমাদের গ্রামে একটি নদী আছে।";
        var project=ScriptProject.New("River readings","Speech",line,"swara");
        await UseProject(project);
        await Task.Delay(500);
        var clips=new List<Item>();
        foreach(var pitch in new[]{-2,0,2})
        {
            DescendantsOf<Slider>(Body).Single(c=>AutomationProperties.GetName(c)=="Voice pitch").Value=pitch;
            await Generate(line);
            if(current?.Script!=line || FromTake(current).Options.Pitch!=pitch) throw new IOException("Expected a separate take.");
            clips.Add(current);
        }
        Check(Documents.Read(project.Id)!.Takes.Length==3,"Three original readings in the active project");
        async Task<(Task Run,FrameworkElement Content)> Open()
        {
            reviewDialog=null;
            var run=Compare();
            for(int n=0;n<50 && reviewDialog==null;n++) await Task.Delay(100);
            await Task.Delay(400);
            if(reviewDialog?.Content is not FrameworkElement content) throw new IOException("Missing comparison.");
            return (run,content);
        }
        static T Control<T>(FrameworkElement root,string name) where T:FrameworkElement=>
            DescendantsOf<T>(root).Single(c=>AutomationProperties.GetName(c)==name);
        var (run,content)=await Open();
        var first=Control<ComboBox>(content,"Take A");
        var second=Control<ComboBox>(content,"Take B");
        first.SelectedIndex=1;
        await Task.Delay(200);
        second.SelectedIndex=1;
        await Task.Delay(200);
        var remember=Control<Button>(content,"Save pair");
        Check(remember.IsEnabled,"Supported pair enabled");
        ((IInvokeProvider)new ButtonAutomationPeer(remember).GetPattern(PatternInterface.Invoke)).Invoke();
        for(int i=0;i<50 && db.Get(TakePair.Key(project.Id))=="";i++) await Task.Delay(100);
        var stored=TakePair.Load(db,Documents.Read(project.Id)!);
        Check(stored?.A==clips[1].Id && stored.B==clips[0].Id && current==clips[2],"Remembered ordered pair without selecting it");
        reviewDialog!.Hide();
        await run.WaitAsync(TimeSpan.FromSeconds(10));
        await UseProject(ScriptProject.New("Other reading","Speech",line,"swara"));
        Check(TakePair.Load(db,Documents.Read(Documents.Active)!)==null,"Same script in a second project has no pair");
        await UseProject(Documents.Read(project.Id)!);
        await Task.Delay(300);
        (run,content)=await Open();
        Check(Control<ComboBox>(content,"Take A").SelectedIndex==1 && Control<ComboBox>(content,"Take B").SelectedIndex==1,
            "Both selections restored after project switch");
        FrameworkElement panel=content;
        while(panel.Name!="BackgroundElement" && VisualTreeHelper.GetParent(panel) is FrameworkElement parent) panel=parent;
        await capture("SavedComparison",panel);
        var play=Control<Button>(content,"Play B");
        ((IInvokeProvider)new ButtonAutomationPeer(play).GetPattern(PatternInterface.Invoke)).Invoke();
        for(int i=0;i<60 && session.ExportContext?.Id!=clips[0].Id;i++) await Task.Delay(100);
        Check(session.ExportContext?.Id==clips[0].Id,"Restored B became the selected take");
        reviewDialog!.Hide();
        await run.WaitAsync(TimeSpan.FromSeconds(10));
        await ExportTake(current!,session.ExportContext!,Path.Combine(App.Root,"review","ComparisonB.wav"));
        mark("Finished pair checks");
    }

    async Task VerifyMetricExport(Action<string> mark,Action<string> visit,Func<string,FrameworkElement?,Task> capture)
    {
        if(!freshReview || !reviewing || !Has("tone") || !Has("swara") || db.Items.Any())
            throw new IOException("Use a fresh synthetic training preview.");
        visit("Create speech");
        var reading=await Speak("আমাদের গ্রামের পাশে একটি নদী আছে। প্রতিদিন সকালে আমরা নদীর ধারে হাঁটতে যাই। সেখানে অনেক পাখি আসে। আজ আকাশ পরিষ্কার।",null,narrator:"swara");
        var source=new Item{Title="Synthetic evaluation",Kind="reference",Voice="Consent confirmed"};
        File.Copy(reading.FileName,source.FileName);
        db.Items.Add(source);db.SaveChanges();
        var history=new CheckpointHistory(source,db);
        history.BeforeChange();
        await Run("Training",new{action="train",profile=source.Id,consent=true,epochs=1,rate=.0001});
        var report=history.Read();
        if(report.Metrics.Length!=1 || report.Metrics[0].Windows is not >0) throw new IOException("Missing validation report.");
        visit(DashboardPage);await Task.Delay(520);
        DescendantsOf<Expander>(Body).Single(b=>AutomationProperties.GetName(b)=="Details").IsExpanded=true;
        await Task.Delay(450);
        var export=DescendantsOf<Button>(Body).Single(b=>AutomationProperties.GetName(b)=="Export metrics");
        export.StartBringIntoView();await Task.Delay(500);
        await capture("TrainingMetrics",null);
        var file=Path.Combine(App.Root,"review","training-metrics.csv");
        await history.ExportMetrics(file,history.Revision(),report.Metrics);
        var data=File.ReadAllLines(file);
        if(data.Length!=2 || data[1].Split(',').Length!=7 || data[1].Contains(source.Id))
            throw new IOException("Unexpected metric columns.");
        mark("Finished training metrics checks");
    }

    async Task VerifyPrivateSearch(Action<string> mark,Action<string> visit,Func<string,FrameworkElement?,Task> capture)
    {
        var store=sets.Store;
        if(!freshReview || !reviewing || !Has("swara") || !Has("tone") || store.List().Length!=0 || db.Items.Any())
            throw new IOException("Use an empty synthetic preview with Swara and OpenVoice.");
        void Check(bool ok,string name)
        {
            if(!ok) throw new IOException(name);
            mark(name+" passed");
        }
        visit("Create speech");
        const string script="আমাদের গ্রামে একটি নদী আছে। ভোরে সেখানে নৌকা চলতে শুরু করে।";
        var synthetic=await Speak(script,null,narrator:"swara_m");
        var grant=new VoiceRights{Confirmed=true,Owner="Licensed dataset",Granted=store.Today,
            Speaker="Synthetic voice",Source="Tiny Swara M test render",Evidence="Synthetic local evaluation",Purposes=Conditioning.Use};
        var set=store.UpdateRights(store.Create("Synthetic river"),grant);
        using(var sample=await PrivateAudio.Prepare(synthetic.FileName,default))
            set=store.Import(set,new[]{sample},default);
        set=store.Save(set with {Step=0},"Synthetic preview");
        var card=new VoiceCard(Guid.NewGuid().ToString("N"),set.Id,set.Revision,[set.Clips.Single().Id],
            "সকালের পাঠ","First","Bengali","Reading","swara",DateTime.UtcNow);
        var bytes=await ConditionAudio(card,null,script,card.Voice,1,0,400);
        store.SaveVoice(card,bytes);
        var other=card with{Id=Guid.NewGuid().ToString("N"),Name="River evening",Tags="Evening",Description="Second"};
        store.SaveVoice(other,bytes);
        SavedVoice Entry()=>store.Profiles().Single(x=>x.Card.Id==card.Id);
        var before=Entry();
        visit("My voices");await Task.Delay(500);
        reviewDialog=null;
        var editing=EditPrivateVoice(before);
        for(int i=0;i<60 && reviewDialog==null;i++) await Task.Delay(70);
        await Task.Delay(450);
        if(reviewDialog?.Content is not FrameworkElement panel) throw new IOException("Edit voice dialog missing.");
        var fields=DescendantsOf<TextBox>(panel).ToDictionary(x=>AutomationProperties.GetName(x));
        fields["Tags"].Text="Story, নদী";
        fields["Description"].Text="Morning narration";
        fields["Speech variety"].Text="সিলেটি";
        while(panel.Name!="BackgroundElement" && VisualTreeHelper.GetParent(panel) is FrameworkElement parent) panel=parent;
        var saveButton=DescendantsOf<Button>(panel).First(b=>b.Name=="PrimaryButton" || b.Content as string=="Save");
        ((IInvokeProvider)new ButtonAutomationPeer(saveButton).GetPattern(PatternInterface.Invoke)).Invoke();
        Check(await editing.WaitAsync(TimeSpan.FromSeconds(12)),"Edited private profile");
        var edited=Entry();
        store.EditVoice(edited,edited.Card.Name,edited.Card.Description,true);
        Check(Entry().Card.Matches("সিলেটি morning",true,"নদী") && store.LoadPreview(Entry().Card).SequenceEqual(bytes),
            "Changed metadata retained preview and permission");
        T Control<T>(string label) where T:FrameworkElement=>DescendantsOf<T>(Body).Single(x=>AutomationProperties.GetName(x)==label);
        string Count()=>Control<TextBlock>("Private voice results").Text;
        foreach(var route in new[]{"Voice library","My voices"})
        {
            visit("Home");visit(route);await Task.Delay(650);
            var search=Control<TextBox>("Search private voices");
            var tags=Control<ComboBox>("Filter by tag");
            var favorite=DescendantsOf<CheckBox>(Body).Single(c=>c.Content as string=="Favorites only");
            Check(Count()=="2 of 2 private voices" && search.Text=="",route+" opened both profiles");
            favorite.IsChecked=true;tags.SelectedItem="নদী";search.Text="MORNING সিলেটি";
            await Task.Delay(250);
            Check(Count()=="1 of 2 private voices" && tags.SelectedIndex>0,route+" filtered by tag, name and favorite");
            await capture(route=="My voices"?"MyPrivate":"LibraryPrivate",null);
            search.Text="Absent";await Task.Delay(160);
            Check(Count()=="No matching private voices.",route+" empty state");
            var reset=Control<Button>("Clear filters");
            ((IInvokeProvider)new ButtonAutomationPeer(reset).GetPattern(PatternInterface.Invoke)).Invoke();
            await Task.Delay(350);
            Check(Count()=="2 of 2 private voices" && tags.SelectedIndex==0 && favorite.IsChecked!=true,route+" reset");
        }
        var research=store.Duplicate(set);
        research=store.UpdateRights(research,grant with {Purposes=Conditioning.Use|VoiceUse.Adaptation});
        research=store.Save(research with {Step=0,Language="Bengali",Varieties="Synthetic test",
            Locations=["Sylhet / Sylhet"],Clips=[research.Clips.Single() with {Transcript=script}]},"Synthetic coverage check");
        division="Sylhet";district="Sylhet";variety="";
        visit("Regional voices");await Task.Delay(450);
        var emptyRegion=DescendantsOf<TextBlock>(Body).First(t=>t.Text=="No verified regional voice for this selection");
        Check(division=="Sylhet" && district=="Sylhet" && Control<Button>("Browse general Bengali voices").IsEnabled,
            "Sylhet has no verified regional voice");
        emptyRegion.StartBringIntoView();await Task.Delay(450);
        await capture("Sylhet",null);
        async Task<string> Inventory()
        {
            Control<Expander>("Regional dataset coverage").IsExpanded=true;
            await Task.Delay(450);
            var inspect=Control<Button>("Check local datasets");
            ((IInvokeProvider)new ButtonAutomationPeer(inspect).GetPattern(PatternInterface.Invoke)).Invoke();
            await Task.Delay(250);
            var result=Control<TextBlock>("Regional dataset counts");
            for(int i=0;i<60 && !result.Text.Contains("Distinct clips");i++) await Task.Delay(80);
            result.StartBringIntoView();await Task.Delay(450);
            return result.Text;
        }
        var inventory=await Inventory();
        Check(inventory.Contains("Distinct clips  1") && inventory.Contains("With transcripts  1"),"Regional coverage matched synthetic clip");
        await capture("RegionalInventory",null);
        store.UpdateRights(research,research.Rights,true);
        Check((await Inventory()).Contains("Distinct clips  0"),"Withdrawn regional dataset excluded");
        visit("Home");visit("My voices");await Task.Delay(600);
        var use=DescendantsOf<Button>(Body).Where(b=>AutomationProperties.GetName(b)=="Use in speech").ToArray();
        Check(use.Length==2 && use.All(b=>!b.IsEnabled),"Withdrawal disabled both saved voices");
        bool denied=false;
        try {store.LoadPreview(Entry().Card);} catch(IOException){denied=true;}
        Check(denied,"Withdrawal blocked stored audio");
        mark("Finished private discovery checks");
    }

    async Task VerifyPauses(Action<string> mark,Func<string,FrameworkElement?,Task> capture)
    {
        if(!freshReview || !reviewing || !Has("swara") || !Has("en"))
            throw new IOException("Use a fresh preview with Tiny Swara and Piper.");
        Slider Gap(string name)=>DescendantsOf<Slider>(Body).Single(c=>AutomationProperties.GetName(c)==name+" pause (ms)");
        async Task Expand()
        {
            await Task.Delay(450);
            DescendantsOf<Expander>(Body).Single(c=>AutomationProperties.GetName(c)=="Advanced settings").IsExpanded=true;
            await Task.Delay(450);
        }
        var projects=new List<string>();
        foreach(var (voice,script) in new[]{
            ("swara","আজ নদী শান্ত। নৌকা চলে।\rআমাদের গ্রামে একটি নদী আছে।"),
            ("en","The river is calm. A boat sails by.\rThe bridge is open."),
            ("bilingual","আজ নদী শান্ত। A boat sails by.\rআমাদের গ্রামে একটি নদী আছে।")})
        {
            var project=ScriptProject.New("River pauses · "+voice,"Speech",script,voice);
            projects.Add(project.Id);
            await UseProject(project);
            await Expand();
            var match=DescendantsOf<CheckBox>(Body).Single(c=>c.Content as string=="Match sentence pause");
            var sentence=Gap("Sentence");
            var paragraph=Gap("Paragraph");
            sentence.Value=400;
            if(match.IsChecked!=true || paragraph.IsEnabled || paragraph.Value!=400)
                throw new IOException("Linked pauses did not follow the sentence control.");
            match.IsChecked=false;
            foreach(var (s,p) in new[]{(0,0),(0,400),(200,0),(250,550)})
            {
                sentence.Value=s;
                paragraph.Value=p;
                await Task.Delay(160);
                var prior=current?.Id;
                await Generate(script);
                if(current==null || current.Id==prior || current.Script!=script || current.Voice!=voice ||
                    current.Id!=session.ExportContext?.Id || FromTake(current).Options.Pause!=s ||
                    FromTake(current).Options.ParagraphPause!=p || Documents.Read(project.Id)?.Options.ParagraphPause!=p)
                    throw new IOException($"Unexpected {voice} take for {s} and {p} ms.");
                var name=$"Pauses-{voice}-{s}-{p}";
                await ExportTake(current,session.ExportContext!,Path.Combine(App.Root,"review",name+".wav"));
                mark(name+" exported");
            }
        }
        await UseProject(Documents.Read(projects[0])!);
        await Expand();
        if(!Gap("Paragraph").IsEnabled || Gap("Sentence").Value!=250 || Gap("Paragraph").Value!=550 ||
            current?.Id!=Documents.Read(projects[0])?.Selected) throw new IOException("Pause settings did not reopen.");
        Gap("Paragraph").StartBringIntoView();
        await Task.Delay(550);
        await capture("Pauses",null);
        mark("Finished pause checks");
    }
    async Task VerifyPitch(Action<string> mark,Action<string> visit,Func<string,FrameworkElement?,Task> capture)
    {
        if(!freshReview || !reviewing) throw new IOException("Use a fresh pitch preview.");
        void Check(bool condition,string message)
        {
            if(!condition) throw new IOException(message);
            mark(message+" passed");
        }
        Slider Pitch()=>DescendantsOf<Slider>(Body).Single(c=>AutomationProperties.GetName(c)=="Voice pitch");
        const string script="আমাদের গ্রামে একটি নদী আছে। ভোরে সেখানে নৌকা চলতে শুরু করে।";
        vm.Voice="swara";
        visit("Create speech");
        scriptBox!.Text=script;
        await Task.Delay(350);
        foreach(var pitch in new[]{-3,0,3})
        {
            Pitch().Value=pitch;
            await Task.Delay(150);
            var prior=current?.Id;
            await Generate(script);
            Check(current!=null && current.Id!=prior && current.Script==script && current.Voice=="swara" &&
                current.Id==session.ExportContext?.Id && FromTake(current).Options.Pitch==pitch,
                $"Pitch {pitch} selected with original text and settings");
            await ExportTake(current!,session.ExportContext!,Path.Combine(App.Root,"review",$"Pitch{pitch}.wav"));
        }
        await capture("Pitch",null);
        const string passage="ভোরে সেখানে নৌকা চলতে শুরু করে।";
        scriptBox.Select(script.IndexOf(passage,StringComparison.Ordinal),passage.Length);
        rejectReviewRequest=true;
        try { await Generate(scriptBox.SelectedText,true); }
        finally { rejectReviewRequest=false; Note.IsOpen=false; }
        SaveDraft();
        Check(DraftOptions.Load(db.Get("signature-draft")).Pitch==3 && failedPassage?.Text==passage,
            "Pitch and passage retained after interruption");
        visit("Home");
        failedPassage=null;
        visit("Create speech");
        await Task.Delay(500);
        Check(Pitch().Value==3 && failedPassage?.Text==passage,"Retry reopened with selected pitch");
        var retry=DescendantsOf<Button>(Body).Single(c=>AutomationProperties.GetName(c)=="Retry passage");
        ((IInvokeProvider)new ButtonAutomationPeer(retry).GetPattern(PatternInterface.Invoke)).Invoke();
        for(int i=0;i<200 && current?.Script!=passage;i++) await Task.Delay(100);
        Check(current?.Script==passage && FromTake(current).Options.Pitch==3 && db.Get("draft")==script,
            "Retry kept pitch and generated only selected passage");
        mark("Finished pitch checks");
    }

    async Task VerifyBengaliSpeech(Action<string> mark, Action<string> visit, Func<string,FrameworkElement?,Task> capture)
    {
        if (!freshReview || !reviewing) throw new IOException("Use a fresh speech preview.");
        void Check(bool condition, string name)
        {
            if (!condition) throw new IOException(name);
            mark(name+" passed");
        }
        static void Invoke(Button button) =>
            ((IInvokeProvider)new ButtonAutomationPeer(button).GetPattern(PatternInterface.Invoke)).Invoke();
        const string first="আজ ঢাকায় সকাল ১০টা ৩০ মিনিটে আমাদের বৈঠক শুরু হবে।";
        const string second="বাংলাদেশের আটটি বিভাগের মানুষের কথার ধরনে বৈচিত্র্য আছে।";
        const string mixed="আজকের project update Windows 11-এ save করেছি।";
        var folder=Path.Combine(App.Root,"review");
        Check(Has("swara") && Has("en") && !Has("bn"),"Only the two required speech packs");
        vm.Voice="swara";
        visit("Create speech");
        scriptBox!.Text="  ";
        await Task.Delay(250);
        Check(!generateButton!.IsEnabled,"Empty script blocked");
        async Task<Item> Render(string script,string voice)
        {
            scriptBox!.Text=script;
            await Task.Delay(240);
            Check(generateButton!.IsEnabled && vm.Voice==voice,"Ready "+voice);
            var previous=current?.Id;
            var watch=Stopwatch.StartNew();
            Invoke(generateButton);
            for(int i=0;i<600 && (session.ExportContext==null || current?.Id==previous);i++)
                await Task.Delay(100);
            if(current==null || current.Id==previous || session.ExportContext?.Id!=current.Id)
                throw new IOException("Generation did not select a take.");
            Check(current.Script==script && current.Voice==voice && Narrations.Any(t=>t.Id==current.Id && t.Script==script),
                "Exact script and selected recording "+voice);
            mark($"{voice} command to selected take {watch.ElapsedMilliseconds} ms, {session.ExportContext.Seconds:F3} s");
            return current;
        }
        var a=await Render(first,"swara");
        scriptBox.Text=mixed;
        await Task.Delay(250);
        Check(!generateButton.IsEnabled,"Single-language mismatch blocked");
        await capture("MixedChoice",null);
        var change=DescendantsOf<Button>(Body).First(b=>AutomationProperties.GetName(b)=="Use Tiny Swara + Piper");
        Invoke(change);
        await Task.Delay(250);
        Check(scriptBox.Text==mixed && vm.Voice=="bilingual","Mixed choice kept exact draft");
        var b=await Render(mixed,"bilingual");
        await capture("MixedGenerated",null);
        ToggleAudio();
        await Task.Delay(430);
        Check(output?.PlaybackState==PlaybackState.Playing && reader!.CurrentTime.TotalSeconds>0,"Muted local transport advanced");
        ToggleAudio();
        var longText=string.Join(" ",Enumerable.Repeat(second,40));
        scriptBox.Text=longText;
        await Task.Delay(200);
        var pending=Generate(longText);
        var audio=Path.Combine(App.Root,"audio");
        for(int i=0;i<180 && !pending.IsCompleted && !Directory.EnumerateFiles(audio,"*.partial").Any();i++)
            await Task.Delay(75);
        Check(!pending.IsCompleted && SignatureSession.ConfirmCancellation(active,active,true),"Cancel running job");
        try { await pending; throw new IOException("Cancelled job finished."); }
        catch(OperationCanceledException) { }
        Check(current?.Id==b.Id && session.ExportContext?.Id==b.Id && Narrations.Count()==2 &&
            !Directory.EnumerateFiles(audio,"*.partial").Any() && Directory.EnumerateFiles(audio,"*.wav").Count()==2,
            "Cancellation kept the prior selection and removed partial output");
        visit("Home");
        Root.RequestedTheme=ElementTheme.Dark;
        AppWindow.Resize(new(720,520));
        visit("Create speech");
        await Task.Delay(380);
        Check(scriptBox!.Text==longText && vm.Voice=="bilingual","Navigation and theme kept long draft");
        await Render(second,"bilingual");
        await capture("CompactRetry",null);
        AppWindow.Resize(new(1350,860));
        await Task.Delay(380);
        async Task AcceptDialog(FrameworkElement content, string button, string? image)
        {
            FrameworkElement panel=content;
            while(panel.Name!="BackgroundElement" && VisualTreeHelper.GetParent(panel) is FrameworkElement parent)
                panel=parent;
            if(image!=null) await capture(image,panel);
            var select=DescendantsOf<Button>(panel).First(x=>x.Content as string==button || x.Name=="PrimaryButton");
            Invoke(select);
        }
        async Task SelectAndExport(Item expected,int index,string file)
        {
            reviewDialog=null;
            var history=History();
            for(int i=0;i<40 && reviewDialog==null && !history.IsCompleted;i++) await Task.Delay(100);
            await Task.Delay(380);
            if(reviewDialog?.Content is not ListView list) throw new IOException("Expected speech history.");
            list.SelectedIndex=index;
            Check(AutomationProperties.GetName((ListViewItem)list.SelectedItem).Contains(LocalVoice.Get(expected.Voice)!.Title),
                "History entry identifies the voice "+file);
            await AcceptDialog(list,"Select take",index==2 ? "SelectEarlier" : null);
            await history.WaitAsync(TimeSpan.FromSeconds(12));
            var take=session.ExportContext;
            Check(current?.Id==expected.Id && take?.Id==expected.Id,"History selection "+file);
            var path=Path.Combine(folder,file+".wav");
            // History loads a fresh database instance. Export the active item as the player does.
            await ExportTake(current!,take!,path);
            Check(Media.Scan(expected.FileName).PcmHash==Media.Scan(path).PcmHash,"Selected WAV PCM "+file);
        }
        await SelectAndExport(a,2,"Bengali");
        await SelectAndExport(b,1,"Mixed");
        Check(scriptBox!.Text==second,"History kept the current draft");
        const string original="Dr. রায়, VJ প্রকল্পের কাজ শুরু করেছেন।";
        scriptBox.Text=original;
        reviewDialog=null;
        var rules=Pronunciation();
        await Task.Delay(450);
        if(reviewDialog?.Content is not FrameworkElement content) throw new IOException("Expected pronunciation dialog.");
        var field=DescendantsOf<TextBox>(content).Single(t=>t.Header as string=="One rule per line");
        field.Text="Dr.=ডাক্তার\r\nVJ=জীবন";
        await Task.Delay(220);
        await AcceptDialog(content,"Save rules","Dictionary");
        await rules.WaitAsync(TimeSpan.FromSeconds(12));
        Check(Pronounced(original)=="ডাক্তার রায়, জীবন প্রকল্পের কাজ শুরু করেছেন।" &&
            scriptBox.Text==original,"Both native rules applied to the synthesis copy only");
        vm.Voice="swara";
        visit("Home");
        visit("Create speech");
        Check(scriptBox!.Text==original && vm.Voice=="swara","Rules kept the draft after navigation");
        await Render(original,"swara");
        Check(db.Get("draft")==original,"Dictionary render preserved original draft");
        const string values="তারিখ ২০২৬-১২-২৪। সকাল ১০:৩০, মূল্য ৳ ১,২৫০.৫০।";
        var announcement=await Render(values,"swara");
        var destination=Path.Combine(folder,"Announcement.wav");
        await ExportTake(announcement,session.ExportContext!,destination);
        Check(scriptBox.Text==values && db.Get("draft")==values &&
            Media.Scan(destination).PcmHash==Media.Scan(announcement.FileName).PcmHash,
            "Calendar, time and currency preserved original input and selected PCM");
        await capture("Announcement",null);
        vm.Voice="swara_m";
        visit("Home");
        visit("Create speech");
        var male=await Render(values,"swara_m");
        reviewDialog=null;
        var comparing=Compare();
        for(int i=0;i<40 && reviewDialog==null && !comparing.IsCompleted;i++) await Task.Delay(100);
        await Task.Delay(450);
        if(reviewDialog?.Content is not FrameworkElement comparison) throw new IOException("Expected comparison dialog.");
        Button Command(string name) =>
            DescendantsOf<Button>(comparison).First(button=>AutomationProperties.GetName(button)==name);
        async Task Play(string command,Item expected)
        {
            Invoke(Command(command));
            for(int i=0;i<100 && (session.ExportContext?.Id!=expected.Id || output?.PlaybackState!=PlaybackState.Playing);i++)
                await Task.Delay(60);
            await Task.Delay(300);
            Check(session.ExportContext?.Id==expected.Id && output?.PlaybackState==PlaybackState.Playing &&
                reader!.CurrentTime.TotalSeconds>0,command+" plays "+expected.Voice);
        }
        await Play("Play B",announcement);
        await Play("Switch takes",male);
        ToggleAudio();
        FrameworkElement panel=comparison;
        while(panel.Name!="BackgroundElement" && VisualTreeHelper.GetParent(panel) is FrameworkElement parent)
            panel=parent;
        await capture("Compare",panel);
        Invoke(Command("Prefer selected"));
        await comparing.WaitAsync(TimeSpan.FromSeconds(12));
        Check(db.Get("preferred-take")==male.Id && session.ExportContext?.Id==male.Id,"Preferred take after switching");
        var unavailable=new Item { Script=values, Voice="swara" };
        bool rejected=false;
        try { await Preview(unavailable); }
        catch(IOException) when(!File.Exists(unavailable.FileName)) { rejected=true; }
        Check(rejected && current?.Id==male.Id && session.ExportContext?.Id==male.Id,"Missing take preserved selection");
        destination=Path.Combine(folder,"Compared.wav");
        await ExportTake(current!,session.ExportContext!,destination);
        Check(Media.Scan(destination).PcmHash==Media.Scan(male.FileName).PcmHash &&
            Media.Scan(destination).PcmHash!=Media.Scan(announcement.FileName).PcmHash,"Compared take PCM");
        const string passage="প্রকল্পের অগ্রগতি নিয়ে কথা হবে।";
        const string passageDraft=first+"\r"+passage+"\r"+second;
        scriptBox.Text=passageDraft;
        await Task.Delay(300);
        Button ScriptButton(string name) =>
            DescendantsOf<Button>(Body).First(button=>AutomationProperties.GetName(button)==name);
        async Task RejectPassage(Item prior)
        {
            scriptBox.Select(first.Length+1,passage.Length);
            await Task.Delay(260);
            Check(scriptBox.SelectedText==passage,"Selected Bengali passage with conjuncts");
            rejectReviewRequest=true;
            try
            {
                Invoke(ScriptButton("Generate selected text"));
                for(int i=0;i<50 && generationFailure.Length==0;i++) await Task.Delay(60);
            }
            finally { rejectReviewRequest=false; Note.IsOpen=false; }
            Check(generationFailure.Length>0 && current?.Id==prior.Id && db.Get("draft")==passageDraft,
                "Injected selection failure kept the draft and previous take");
        }
        await RejectPassage(male);
        scriptBox.Select(0,0);
        await Task.Delay(300);
        await capture("PassageRetry",null);
        var retry=ScriptButton("Retry passage");
        Check(retry.IsEnabled && retry.ActualWidth>0,"Passage retry available after moving caret");
        Invoke(retry);
        for(int i=0;i<400 && (session.ExportContext==null || current?.Id==male.Id);i++) await Task.Delay(100);
        Check(current?.Id!=male.Id && current?.Script==passage && session.ExportContext?.Id==current.Id &&
            scriptBox.Text==passageDraft && db.Get("draft")==passageDraft,"Only selected passage rendered on retry");
        destination=Path.Combine(folder,"Passage.wav");
        await ExportTake(current!,session.ExportContext!,destination);
        Check(Media.Scan(destination).PcmHash==Media.Scan(current!.FileName).PcmHash,"Passage export PCM");
        await capture("PassageRendered",null);
        await RejectPassage(current!);
        scriptBox.Text=passageDraft+" ";
        await Task.Delay(220);
        Check(!retry.IsEnabled && generationFailure.Length==0 && failedPassage==null,"Editing cleared stale retry");
        scriptBox.Text=passageDraft;
        SaveDraft();
        foreach(var format in Media.ExportFormats.Where(value=>value!="wav"))
        {
            var encoded=Path.Combine(folder,"Passage."+format);
            await ExportTake(current!,session.ExportContext!,encoded);
            Check(File.Exists(encoded) && new FileInfo(encoded).Length>100,"Selected passage encoded "+format);
        }
        // Simulate a mismatch between the selected analysis and the file read by the encoder.
        foreach(var format in Media.ExportFormats)
        {
            var protectedFile=Path.Combine(folder,"Mismatch."+format);
            var previous=await File.ReadAllBytesAsync(Path.Combine(folder,"Passage."+format));
            await File.WriteAllBytesAsync(protectedFile,previous);
            var expected=analysis;
            bool mismatchRejected=false;
            try
            {
                analysis=Media.Scan(announcement.FileName);
                await ExportTake(current!,session.ExportContext!,protectedFile);
            }
            catch(IOException) { mismatchRejected=true; }
            finally { analysis=expected; }
            var remaining=await File.ReadAllBytesAsync(protectedFile);
            Check(mismatchRejected && previous.SequenceEqual(remaining),
                $"Mismatched {format.ToUpperInvariant()} kept existing destination");
            File.Delete(protectedFile);
        }
        mark("Finished Bengali speech checks");
    }
}
#endif
