#if VOICEJIBON_UI_TEST && VOICEJIBON_DESIGN_REVIEW
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    bool interruptBeforePreview;
    int interruptParagraphIndex=-1;
    int interruptBeforeParagraphCommit=-1;
    async Task CheckTemperatureVoices(string folder,Action<string> mark,Action<string> visit,
        Func<string,FrameworkElement?,Task> capture,bool restart)
    {
        void Check(bool valid,string name)
        {
            if(!valid)throw new IOException("Failed temperature check "+name);
            mark("Pass "+name);
        }
        ComboBox Menu(string name)=>DescendantsOf<ComboBox>(Body).Single(x=>AutomationProperties.GetName(x)==name);
        var proof=Path.Combine(folder,"temperatures.txt");
        const string text="আজ ঢাকায় তাপমাত্রা ৩২°C।";
        muted=true;
        Check(Has("swara") && !Has("en"),"Bengali pack only");
        if(!restart)
        {
            Check(freshReview && !db.Items.Any(),"Clean isolated library");
            visit("Create speech");
            await Task.Delay(420);
            scriptBox!.Text=text;
            Menu("Language").SelectedItem="Bengali";
            await Task.Delay(350);
            var ids=new List<string>();
            foreach(var voice in new[]{"swara","swara_m"})
            {
                Menu("Voice and model").SelectedItem=LocalVoice.Get(voice)!.Title;
                await Task.Delay(400);
                Check(vm.Voice==voice && vm.Draft==text && Readiness(text)==SpeechState.Ready,
                    voice+" accepts a Bengali temperature");
                Check(Readiness("আজ 32°C River")==SpeechState.WrongLanguage &&
                    Readiness("আজ 10°C/min")==SpeechState.WrongLanguage,"Real English still needs a mixed voice");
                await Generate(text);
                Check(current?.Voice==voice && current.Script==text && db.Items.Count()==ids.Count+1,
                    voice+" original reading saved");
                ids.Add(current!.Id);
            }
            SaveDraft();
            Check(ids.Distinct().Count()==2,"Independent voice takes");
            File.WriteAllLines(proof,ids);
            await capture("BengaliTemperature",null);
            mark("Finished temperature generation");
            return;
        }
        var prior=File.ReadAllLines(proof);
        await ResumeSpeech();
        await Task.Delay(400);
        Check(vm.Draft==text && vm.Voice=="swara_m" && current?.Id==prior[1] && db.Items.Count()==2,
            "Voice, exact text and selection reopened");
        Check(Menu("Voice and model").SelectedItem as string=="Tiny Swara M" && Readiness(text)==SpeechState.Ready,
            "Bengali narrator restored in editor");
        var file=Path.Combine(folder,"temperature-selected.wav");
        await ExportTake(current!,session.ExportContext!,file);
        var chosen=Media.Scan(file).PcmHash;
        Check(chosen==Media.Scan(current!.FileName).PcmHash && chosen!=Media.Scan(db.Items.Find(prior[0])!.FileName).PcmHash,
            "Export matches selected voice only");
        mark("Finished temperature restart");
    }

    async Task CheckLongBatch(string folder,Action<string> mark,Action<string> visit,string mode,
        Func<string,FrameworkElement?,Task> capture)
    {
        void Check(bool valid,string label)
        {
            if(!valid)throw new IOException("Failed long batch "+label);
            mark("Pass "+label);
        }
        muted=true;
        var proof=Path.Combine(folder,"batch30.txt");
        var audio=Path.Combine(App.Root,"audio");
        string[] sample=["আমাদের গ্রামে একটি VJ আছে।","We saw the river.","আমি ৩কি.মি. হাঁটলাম। Next stop.",
            "The morning train arrived.","নদীর ধারে পাখি গান গায়।","ভোরের আলো। It was quiet."];
        var lines=Enumerable.Range(0,30).Select(n=>sample[n%sample.Length]).ToArray();
        // Give the worker enough time to receive a cancellation during actual synthesis.
        lines[25]=string.Join(" ",Enumerable.Repeat("সকাল থেকে বৃষ্টি হচ্ছে। We waited by the river.",14));
        var draft=string.Join("\r",lines);
        var changed=mode=="batch30-rules";
        string Digest(string id)=>Media.Scan(new Item{Id=id}.FileName).PcmHash;
        void Measure(System.Diagnostics.Stopwatch watch)
        {
            using var process=System.Diagnostics.Process.GetCurrentProcess();
            mark($"Batch elapsed {watch.ElapsedMilliseconds} ms, desktop peak working set {process.PeakWorkingSet64/1048576.0:0.0} MiB");
        }
        if(mode=="batch30")
        {
            Check(freshReview && !db.Items.Any() && Has("en") && Has("swara"),"Fresh mixed profile");
            bool Shown(string name)
            {
                var slider=DescendantsOf<Slider>(Body).Single(b=>AutomationProperties.GetName(b)==name);
                for(DependencyObject? node=slider;node!=null;node=Microsoft.UI.Xaml.Media.VisualTreeHelper.GetParent(node))
                    if(node is UIElement{Visibility:Visibility.Collapsed})return false;
                return true;
            }
            foreach(var voice in new[]{"swara","en","bilingual"})
            {
                vm.Voice=voice;visit("Create speech");
                await Task.Delay(350);
                var advanced=DescendantsOf<Expander>(Body).Single(c=>AutomationProperties.GetName(c)=="Advanced settings");
                advanced.IsExpanded=true;
                await Task.Delay(420);
                Check(Shown("Speaking speed") && Shown("Voice pitch")==(voice=="swara"),
                    voice+" supported pitch and speed controls");
                advanced.IsExpanded=false;
            }
            try {await Batch();throw new IOException("Expected empty batch rejection.");}
            catch(IOException e) when(e.Message.StartsWith("Enter one paragraph"))
            {Check(!db.Items.Any(),"Empty batch created no files");}
            scriptBox!.Text=draft;
            await Task.Delay(350);
            options=options with {Title="Thirty passages",ProjectRules="VJ=নদী",ParagraphPause=280};
            pause=120;SaveDraft();
            Check(ScriptReading(lines[0]).Contains("নদী"),"Original dictionary applied");
            var watch=System.Diagnostics.Stopwatch.StartNew();
            var run=Batch();
            while(!run.IsCompleted && watch.Elapsed<TimeSpan.FromSeconds(105))
            {
                if(active!=null && current?.Script==lines[24] && Directory.EnumerateFiles(audio,"*.partial").Any() &&
                    db.Items.Count()==25)
                {
                    Check(Stage.Text.StartsWith("Paragraph 26 of 30") && Progress.Value>=83 && Progress.Value<87 &&
                        AutomationProperties.GetName(Progress)=="Paragraph batch progress","Visible overall progress at line 26");
                    await capture("BatchProgress",null);
                    Check(SignatureSession.ConfirmCancellation(active,active,true),"Requested cancellation during line 26");
                    break;
                }
                await Task.Delay(45);
            }
            try {await run;throw new IOException("Expected cancellation on line 26.");}
            catch(OperationCanceledException){ }
            Measure(watch);
            var saved=Documents.Read(Documents.Active)!;
            Check(saved.Script==draft && saved.Takes.Length==25 && saved.Takes.Distinct().Count()==25 &&
                saved.Selected==saved.Takes[24] && db.Items.Count()==25 && !Directory.EnumerateFiles(audio,"*.partial").Any(),
                "25 ordered takes retained without temporary audio");
            File.WriteAllLines(proof,new[]{saved.Id}.Concat(saved.Takes.Select(id=>id+" "+Digest(id))));
            mark("Finished long batch cancellation");
            return;
        }
        var prior=File.ReadAllLines(proof);
        var ids=prior.Skip(1).Select(row=>row.Split(' ')[0]).ToArray();
        Check(ids.Length==25 && db.Items.Count()==25 && Documents.Active==prior[0],"Restarted interrupted project");
        await ResumeSpeech();
        Check(current?.Id==ids[24] && scriptBox?.Text==draft && options.ProjectRules=="VJ=নদী",
            "Original selection, dictionary and repeated lines reopened");
        if(changed)
        {
            options=options with {ProjectRules="VJ=সুন্দর বিশাল বাগান"};
            SaveDraft();
            Check(ScriptReading(lines[0]).Contains("বিশাল বাগান"),"Replacement dictionary applied");
        }
        var timer=System.Diagnostics.Stopwatch.StartNew();
        var resumed=Batch();
        for(int i=0;i<500 && !resumed.IsCompleted && !Stage.Text.StartsWith("Paragraph ");i++)
            await Task.Delay(30);
        Check(changed ? Stage.Text.StartsWith("Paragraph 1 of 30") && Progress.Value<4 :
            Stage.Text.StartsWith("Paragraph 26 of 30") && Progress.Value>=83,"Correct progress after restart");
        await resumed;
        Check(AutomationProperties.GetName(Progress)=="Job progress","Restored ordinary progress label");
        Measure(timer);
        var project=Documents.Read(prior[0])!;
        var takes=project.Takes.TakeLast(lines.Length).ToArray();
        Check(project.Takes.Length==(changed?55:30) && project.Takes.Distinct().Count()==project.Takes.Length &&
            db.Items.Count()==project.Takes.Length && takes.Select(id=>db.Items.Find(id)!.Script).SequenceEqual(lines),
            "Exact paragraph order and count");
        Check(changed ? !takes.Intersect(ids).Any() && Digest(takes[0])!=Digest(ids[0])
            : takes.Take(25).SequenceEqual(ids),"Only matching requests reused");
        Check(prior.Skip(1).All(line=>Digest(line.Split(' ')[0])==line.Split(' ')[1]),"Earlier files preserved");
        Check(project.Selected==takes[^1] && current?.Id==project.Selected && db.Get(PendingParagraph.Key(project.Id))=="" &&
            db.Get(ParagraphProgress.Key(project.Id))=="" && !Directory.EnumerateFiles(audio,"*.partial").Any() &&
            !Directory.EnumerateFiles(audio,"*.paragraph").Any(),"Selection and checkpoint cleanup");
        var file=Path.Combine(folder,"batch30-selected.wav");
        await ExportTake(current!,session.ExportContext!,file);
        Check(Media.Scan(file).PcmHash==Digest(takes[^1]),"Selected export matches last paragraph");
        mark("Finished long batch "+(changed?"rules":"restart"));
    }

    async Task CheckParagraphCommit(string folder,Action<string> mark,Action<string> visit,bool restart)
    {
        void Check(bool valid,string label)
        {
            if(!valid)throw new IOException("Failed paragraph commit "+label);
            mark("Pass "+label);
        }
        muted=true;
        const string draft="ভোরের আলোয় পাখি ডাকে।\rWe walked to the river.";
        var proof=Path.Combine(folder,"paragraph-proof.txt");
        var audio=Path.Combine(App.Root,"audio");
        if(!restart)
        {
            Check(freshReview && !db.Items.Any() && Has("en") && Has("swara"),"Empty isolated library");
            bool Shown(string name)
            {
                var slider=DescendantsOf<Slider>(Body).Single(b=>AutomationProperties.GetName(b)==name);
                for(DependencyObject? node=slider;node!=null;node=Microsoft.UI.Xaml.Media.VisualTreeHelper.GetParent(node))
                    if(node is UIElement{Visibility:Visibility.Collapsed})return false;
                return true;
            }
            foreach(var voice in new[]{"swara","en","bilingual"})
            {
                vm.Voice=voice;visit("Create speech");
                await Task.Delay(350);
                var advanced=DescendantsOf<Expander>(Body).Single(c=>AutomationProperties.GetName(c)=="Advanced settings");
                advanced.IsExpanded=true;
                await Task.Delay(420);
                Check(Shown("Speaking speed") && Shown("Voice pitch")==(voice=="swara"),
                    voice+" supported pitch and speed controls");
                advanced.IsExpanded=false;
            }
            try {await Batch();throw new IOException("Expected empty batch rejection.");}
            catch(IOException e) when(e.Message.StartsWith("Enter one paragraph"))
            {Check(!db.Items.Any(),"Empty batch created no files");}
            scriptBox!.Text=draft;
            await Task.Delay(350);
            interruptBeforeParagraphCommit=1;
            try {await Batch();throw new IOException("Missing paragraph interruption");}
            catch(IOException e) when(e.Message=="Interrupted before paragraph commit.") { }
            finally {interruptBeforeParagraphCommit=-1;}
            var project=Documents.Active;
            var first=current!;
            var saved=System.Text.Json.JsonSerializer.Deserialize<PendingParagraph>(db.Get(PendingParagraph.Key(project)))!;
            var next=new Item{Id=saved.Take!};
            var unrelated=new Item();
            File.Copy(first.FileName,unrelated.FileName);
            Check(File.Exists(saved.Proof) && File.Exists(next.FileName) && !db.Items.Any(i=>i.Id==next.Id) &&
                db.Items.Count()==1 && first.Id==Documents.Read(project)?.Selected,"WAV completed before database commit");
            File.WriteAllLines(proof,[project,first.Id,next.Id,unrelated.Id,Media.Scan(next.FileName).PcmHash,
                Media.Scan(first.FileName).PcmHash]);
            mark("Finished paragraph interruption");
            return;
        }
        var lines=File.ReadAllLines(proof);
        var damaged=Environment.GetEnvironmentVariable("VJ_MEDIA_CHECK")=="paragraph-damage";
        if(damaged)
        {
            Check(db.Items.Count()==1 && db.Get(PendingParagraph.Key(lines[0])).Contains(lines[2]) &&
                Documents.Read(lines[0])?.Script==draft,"Synthetic interruption fixture");
            var file=new Item{Id=lines[1]}.FileName;
            Check(Media.Scan(file).PcmHash==lines[5],"First fixture identity");
            File.Move(file,Path.Combine(folder,"first-preserved.wav"));
            File.WriteAllBytes(file,"RIFF"u8.ToArray());
        }
        await ResumeSpeech();
        if(damaged)
        {
            Check(Note.IsOpen && Note.Message.Contains("Render paragraphs"),"Damaged selection offers recovery");
            await Batch();
            Check(db.Items.Count()==3 && db.Items.Count(i=>i.Script=="We walked to the river.")==1 &&
                db.Items.Find(lines[2])?.Script=="We walked to the river." &&
                Media.Scan(new Item{Id=lines[2]}.FileName).PcmHash==lines[4] &&
                new FileInfo(new Item{Id=lines[1]}.FileName).Length==4 && db.Get(PendingParagraph.Key(lines[0]))=="" &&
                db.Get(ParagraphProgress.Key(lines[0]))=="","Reused pending paragraph before repairing earlier audio");
            mark("Finished paragraph damage");
            return;
        }
        Check(Note.IsOpen && Note.Message.Contains("Render paragraphs"),"Resume guidance shown");
        Check(scriptBox?.Text==draft && Documents.Active==lines[0] && current?.Id==lines[1],"Draft and first take reopened");
        await Batch();
        var selection=current??throw new IOException("Missing recovered selection.");
        Check(selection.Id==lines[2] && selection.Script==draft.Split('\r')[1] && db.Items.Count()==2 &&
            Documents.Read(lines[0])!.Takes.SequenceEqual(lines[1..3]) &&
            Documents.Read(lines[0])!.Selected==selection.Id,"Recovered original worker output exactly once");
        Check(db.Get(PendingParagraph.Key(lines[0]))=="" && db.Get(ParagraphProgress.Key(lines[0]))=="" &&
            !Directory.EnumerateFiles(audio,"*.paragraph").Any(),"Receipt and pending marker retired");
        Check(Directory.EnumerateFiles(audio,"*.wav").Count()==3 && !db.Items.Any(i=>i.Id==lines[3]) &&
            Media.Scan(new Item{Id=lines[3]}.FileName).PcmHash==lines[5] &&
            Media.Scan(new Item{Id=lines[1]}.FileName).PcmHash==lines[5],"Previous and unlinked audio unchanged");
        var target=Path.Combine(folder,"paragraph-selected.wav");
        await ExportTake(selection,session.ExportContext!,target);
        Check(Media.Scan(target).PcmHash==lines[4],"Recovered recording exported exactly");
        mark("Finished paragraph restart");
    }

    async Task VerifyParagraphs(Action<string> mark, Action<string> visit, Func<string,FrameworkElement?,Task> capture)
    {
        if (!freshReview || !reviewing) throw new IOException("Use a fresh paragraph preview.");
        void Check(bool condition,string name)
        {
            if (!condition) throw new IOException(name);
            mark(name+" passed");
        }
        const string first="আজ ঢাকায় বৈঠক শুরু হবে।";
        const string final="আগামীকাল আবার দেখা হবে।";
        var middle=string.Join(" ",Enumerable.Repeat("বাংলাদেশের আটটি বিভাগের মানুষের কথার ধরনে বৈচিত্র্য আছে।",12));
        string draft=first+"\r\r"+middle+"\r"+final;
        vm.Voice="swara";
        visit("Create speech");
        scriptBox!.Text=draft;
        await Task.Delay(300);
        var task=Batch();
        var audio=Path.Combine(App.Root,"audio");
        for(int i=0;i<300 && !task.IsCompleted;i++)
        {
            if(current?.Script==first && active!=null && Directory.EnumerateFiles(audio,"*.partial").Any()) break;
            await Task.Delay(60);
        }
        Check(!task.IsCompleted && current?.Script==first && SignatureSession.ConfirmCancellation(active,active,true),
            "Cancelled during second paragraph");
        try { await task; throw new IOException("Batch completed unexpectedly."); }
        catch(OperationCanceledException) { }
        var kept=current!.Id;
        Check(Narrations.Count()==1 && !Directory.EnumerateFiles(audio,"*.partial").Any(),"One complete take after cancellation");
        var key=ParagraphProgress.Key(Documents.Active);
        using(var reopened=new Library())
        {
            Check(reopened.Get(key).Contains(kept) && !reopened.Get(key).Contains(first),
                "Partial batch persisted without a script copy");
        }
        visit("Home");
        visit("Create speech");
        await Task.Delay(300);
        Check(scriptBox!.Text==draft,"Exact paragraph draft after navigation");
        await Batch().WaitAsync(TimeSpan.FromSeconds(90));
        var rendered=Narrations.OrderBy(t=>t.Created).ToArray();
        mark($"Speech takes after rerun {rendered.Length}");
        Check(rendered.Length==3 && rendered[0].Id==kept && rendered[1].Script==middle && rendered[2].Script==final &&
            current?.Id==rendered[2].Id && db.Get("draft")==draft,"Only unfinished paragraphs rendered");
        Check(db.Get(key)=="" && !renderingParagraphs,"Completed batch cleared its checkpoint");
        await capture("Resumed",null);
        var missing=new Item { Script="পরীক্ষা", Voice="swara", Title="Unavailable sample" };
        var noFile=new Item { Script="Another reading.", Voice="en", Title="Unavailable English sample" };
        var broken=new Item { Voice="swara", Title="Truncated sample" };
        var changed=new Item { Voice="swara", Title="Replaced sample" };
        await File.WriteAllBytesAsync(broken.FileName,"RIFF"u8.ToArray());
        File.Copy(rendered[0].FileName,changed.FileName);
        db.Items.AddRange(missing,noFile,broken,changed);
        db.Put(AudioRecovery.Key(changed),Media.Scan(rendered[2].FileName).PcmHash);
        db.SaveChanges();
        visit("Home");
        visit("Create speech");
        await Task.Delay(400);
        await Audition("swara");
        await Task.Delay(340);
        Check(current?.Id==rendered[2].Id && output?.PlaybackState==NAudio.Wave.PlaybackState.Playing &&
            auditionReader!.CurrentTime.TotalSeconds>0 && auditionReader.FileName==rendered[2].FileName,"Latest available sample played");
        ToggleAudio();
        Check(Note.IsOpen && Note.Message.Contains("earlier"),"Earlier sample identified");
        await capture("EarlierSample",null);
        await Audition("en");
        Check(current?.Id==rendered[2].Id && session.ExportContext?.Id==current.Id && Note.Message.Contains("Audio files"),
            "Absent sample kept the active player and offered recovery");
        var damaged=new Item{ Title="Invalid test file", Voice="swara" };
        await File.WriteAllBytesAsync(damaged.FileName,"RIFF"u8.ToArray());
        var previousReader=reader;
        bool failed=false;
        try { await Preview(damaged); }
        catch(Exception ex) when(ex is IOException or FormatException or ArgumentException) { failed=true; }
        finally { File.Delete(damaged.FileName); }
        Check(failed && current?.Id==rendered[2].Id && session.ExportContext?.Id==current.Id &&
            reader!=null && reader==previousReader,"Truncated WAV preserved current reader and selection");
        var target=Path.Combine(App.Root,"review","Retained.wav");
        await ExportTake(current!,session.ExportContext!,target);
        Check(Media.Scan(target).PcmHash==Media.Scan(rendered[2].FileName).PcmHash,
            "Previous recording still exported after invalid WAV");
        var older=Preview(rendered[0]);
        var latest=Preview(rendered[1]);
        await Task.WhenAll(older,latest);
        Check(current?.Id==rendered[1].Id && session.ExportContext?.Id==current.Id,"Newest pending selection won");
        var closed=Preview(rendered[0]);
        ClearPlayer();
        await closed;
        Check(current==null && session.ExportContext==null && reader==null,"Closing invalidated pending selection");
        var gap=new Item { Title="Missing middle recording", Voice="swara",
            Created=rendered[1].Created.AddTicks((rendered[2].Created-rendered[1].Created).Ticks/2) };
        db.Items.Add(gap);
        db.SaveChanges();
        await Preview(rendered[2]);
        await Task.Delay(450);
        void Press(string command)
        {
            var control=DescendantsOf<Button>(Player)
                .First(b=>AutomationProperties.GetName(b)==command);
            var peer=new ButtonAutomationPeer(control);
            ((IInvokeProvider)peer.GetPattern(PatternInterface.Invoke)).Invoke();
        }
        async Task Move(string command,Item expected)
        {
            Press(command);
            for(int i=0;i<50 && session.ExportContext?.Id!=expected.Id;i++) await Task.Delay(70);
            Check(current?.Id==expected.Id && session.ExportContext?.Id==expected.Id,command+" skipped missing take");
            await Task.Delay(240);
        }
        await Move("Previous take",rendered[1]);
        await Move("Next take",rendered[2]);
        await capture("Adjacent",null);
        Note.IsOpen=false;
        Press("Next take");
        for(int i=0;i<40 && !Note.IsOpen;i++) await Task.Delay(60);
        Check(Note.IsOpen && Note.Message.Contains("No available recording") &&
            current?.Id==rendered[2].Id && session.ExportContext?.Id==current.Id,
            "No available neighbor retained current take");
        target=Path.Combine(App.Root,"review","Adjacent.wav");
        await ExportTake(current!,session.ExportContext!,target);
        Check(Media.Scan(target).PcmHash==Media.Scan(rendered[2].FileName).PcmHash,"Adjacent selection exported exact PCM");
        const string lead="আমাদের পরবর্তী সভা সোমবার।";
        const string tail="সময় সকাল দশটা।";
        var manuscript=lead+"\r"+tail;
        scriptBox!.Text=manuscript;
        await Task.Delay(250);
        var count=Narrations.Count();
        interruptBeforePreview=true;
        try { await Batch(); throw new IOException("Expected simulated interruption."); }
        catch(IOException ex) when(ex.Message=="Interrupted before playback.") { }
        finally { interruptBeforePreview=false; }
        var savedId=Narrations.Single(i=>i.Script==lead).Id;
        using(var reloaded=new Library())
        {
            Check(reloaded.Get(key).Contains(savedId) && reloaded.Items.Find(savedId) is { } committed &&
                committed.Script==lead && reloaded.Get(AudioRecovery.Key(committed))==Media.Scan(committed.FileName).PcmHash,
                "Take and paragraph checkpoint visible before playback");
        }
        await Batch();
        Check(Narrations.Count()==count+2 && Narrations.Count(i=>i.Script==lead)==1 &&
            current?.Script==tail && db.Get(key)=="" && db.Get("draft")==manuscript,
            "Retry after interrupted playback did not duplicate a saved paragraph");
        string[] parts=["আজ আকাশ পরিষ্কার।","কাল নদীর ধারে যাব।","সভা বিকেলে শুরু হবে।","সকলকে ধন্যবাদ।"];
        scriptBox.Text=string.Join("\r",parts);
        await Task.Delay(250);
        interruptParagraphIndex=2;
        try { await Batch(); throw new IOException("Expected interruption after three takes."); }
        catch(IOException ex) when(ex.Message=="Interrupted before playback.") { }
        finally { interruptParagraphIndex=-1; }
        var originals=parts.Take(3).Select(text=>Narrations.Single(i=>i.Script==text)).ToArray();
        var good=Media.Scan(originals[0].FileName).PcmHash;
        ClearPlayer();
        var prior=await File.ReadAllBytesAsync(originals[1].FileName);
        var third=await File.ReadAllBytesAsync(originals[2].FileName);
        try
        {
            await File.WriteAllBytesAsync(originals[1].FileName,"RIFF"u8.ToArray());
            File.Copy(originals[0].FileName,originals[2].FileName,true);
            await Batch();
            Check(Narrations.Count(i=>i.Script==parts[0])==1 && Media.Scan(originals[0].FileName).PcmHash==good &&
                Narrations.Count(i=>i.Script==parts[1])==2 && Narrations.Count(i=>i.Script==parts[2])==2 &&
                Narrations.Count(i=>i.Script==parts[3])==1 && current?.Script==parts[3] && db.Get(key)=="",
                "Resumed batch reused only the intact paragraph and regenerated both damaged and substituted takes");
            Check(new FileInfo(originals[1].FileName).Length==4 && Media.Scan(originals[2].FileName).PcmHash==good,
                "Recovery preserved the previous files");
        }
        finally
        {
            await File.WriteAllBytesAsync(originals[1].FileName,prior);
            await File.WriteAllBytesAsync(originals[2].FileName,third);
        }
        // Fill only this fresh synthetic profile. Ties, missing chapters and
        // non-original rows must not replace the take selected for export.
        await Preview(rendered[2]);
        var newest=SavedReading.Find(db,"swara",item=>SavedReading.Intact(db,item)).Sample
            ?? throw new IOException("Missing original test reading.");
        using(var fixture=new Library())
        {
            var stamp=DateTime.UtcNow.AddMinutes(1);
            var text=new string('x',2048);
            for(int batch=0;batch<16;batch++)
            {
                fixture.Items.AddRange(Enumerable.Range(0,256).Select(n=>new Item{
                    Kind=(n%8) switch {0=>"reference",1=>"cloned speech",_=>"speech"},
                    Voice=n%8==2?"en":"swara", Created=stamp, Script=text }));
                fixture.SaveChanges();
                fixture.ChangeTracker.Clear();
            }
        }
        var elapsed=System.Diagnostics.Stopwatch.StartNew();
        await Audition("swara");
        elapsed.Stop();
        Check(auditionReader?.FileName==newest.FileName && current?.Id==rendered[2].Id &&
            session.ExportContext?.Id==rendered[2].Id,"4096 additional rows kept original preview and selection");
        mark($"Original sample lookup and player start {elapsed.ElapsedMilliseconds} ms");
        StopAudition();
        target=Path.Combine(App.Root,"review","AfterAudition.wav");
        await ExportTake(current!,session.ExportContext!,target);
        Check(Media.Scan(target).PcmHash==Media.Scan(rendered[2].FileName).PcmHash,
            "Selected export survived large library audition");
        mark("Finished paragraph checks");
    }
}
#endif
