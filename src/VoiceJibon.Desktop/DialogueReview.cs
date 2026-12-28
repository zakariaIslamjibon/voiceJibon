#if VOICEJIBON_UI_TEST && VOICEJIBON_DESIGN_REVIEW
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    async Task VerifyTurnPauses(string folder,Action<string> mark,Action<string> visit,
        Func<string,FrameworkElement?,Task> capture,bool restart)
    {
        void Check(bool ok,string label)
        {
            if(!ok)throw new IOException("Failed timing check "+label);
            mark("Pass "+label);
        }
        var proof=Path.Combine(folder,"turn-timing.txt");
        var selection=File.ReadAllLines(Path.Combine(folder,"turn-selection.txt"));
        var store=new ProductionStore(db,"podcast");
        var episode=store.Active;
        muted=true;
        visit("Podcasts");
        await Task.Delay(550);
        var rows=store.Read(episode.Key);
        Slider? Gap()=>DescendantsOf<Slider>(Body).SingleOrDefault(c=>AutomationProperties.GetName(c)=="Pause after turn (ms)");
        async Task Select(int index)
        {
            var box=DescendantsOf<ComboBox>(Body).Single(c=>AutomationProperties.GetName(c)=="Turn");
            box.SelectedIndex=index;
            await Task.Delay(500);
        }
        if(restart)
        {
            var saved=File.ReadAllLines(proof);
            Check(episode.Key==saved[0] && rows.Select(t=>t.PauseAfterMs).SequenceEqual(new[]{150,350,0}) &&
                Gap()?.Value==350,"Reopened independent speaker pauses");
            await OpenProductionAudio(store,episode.Key,rows,true);
            Check(current?.Id==saved[1] && Media.Scan(current.FileName).PcmHash==saved[2],"Reopened timed episode");
            await ExportTake(current!,session.ExportContext!,Path.Combine(folder,"timed-reopened.wav"));
            await Select(1);
            Gap()!.Value=0;
            await Select(0);
            Gap()!.Value=0;
            await Task.Delay(200);
            var reset=store.Read(episode.Key);
            Check(reset.All(t=>t.PauseAfterMs==0) && ProductionAudio.Find(db,episode.Key,reset,true)==null,
                "Reset invalidated only the timed assembly");
            await RenderSections(store,episode,reset,true);
            await ExportTake(current!,session.ExportContext!,Path.Combine(folder,"timed-reset.wav"));
            mark("Finished timing restart");
            return;
        }
        Check(episode.Key==selection[0] && rows.Length==3 && Gap()?.Value==0 &&
            ProductionAudio.Find(db,episode.Key,rows,true)?.Id==selection[4],"Gapless recording remains available");
        var count=db.Items.Count();
        Gap()!.Value=150;
        await Task.Delay(200);
        Check(ProductionAudio.Find(db,episode.Key,store.Read(episode.Key),true)==null,
            "Prior assembly unavailable after timing edit");
        await Select(1);
        Check(Gap()?.Value==0,"Second turn independent");
        Gap()!.Value=350;
        await Task.Delay(200);
        Gap()!.StartBringIntoView(new BringIntoViewOptions{VerticalAlignmentRatio=.65});
        await Task.Delay(400);
        await capture("SpeakerPause",null);
        await Select(2);
        Check(Gap()==null,"No trailing gap on final turn");
        await Select(1);
        var timed=store.Read(episode.Key);
        Check(timed.Select(c=>c.PauseAfterMs).SequenceEqual(new[]{150,350,0}) &&
            timed.Select(c=>c.Clip).SequenceEqual(rows.Select(c=>c.Clip)),"Two pauses kept the original turns");
        await RenderSections(store,episode,timed,true);
        Check(current?.Kind=="podcast" && db.Items.Count()==count+1,"Only assembly created");
        var mix=current!;
        var hash=Media.Scan(mix.FileName).PcmHash;
        await ExportTake(mix,session.ExportContext!,Path.Combine(folder,"timed.wav"));
        await ExportSections(store,episode,timed,true,Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory,"separate")).FullName);
        var backup=Path.Combine(folder,"timed.vjb");
        ScriptBackup.CaptureProduction(db,episode,"podcast").Write(backup,default);
        using var pending=ScriptBackup.Read(backup,default,"podcast");
        var added=pending.CommitProduction(db,default);
        var copy=store.Read(added.Key);
        var restored=ProductionAudio.Find(db,added.Key,copy,true);
        Check(copy.Select(c=>c.PauseAfterMs).SequenceEqual(new[]{150,350,0}) && restored!=null &&
            restored.Id!=mix.Id && Media.Scan(restored.FileName).PcmHash==hash,"Independent timed backup restored");
        store.Open(episode.Key);
        File.WriteAllLines(proof,[episode.Key,mix.Id,hash,added.Key]);
        mark("Finished timing render");
    }

    async Task VerifyTurnRecovery(string folder,Action<string> mark,Action<string> visit,bool restart)
    {
        void Check(bool pass,string name)
        {
            if(!pass) throw new IOException("Failed turn check "+name);
            mark("Pass "+name);
        }
        var proof=Path.Combine(folder,"turn-selection.txt");
        var store=new ProductionStore(db,"podcast");
        var episode=store.Active;
        muted=true;
        visit("Podcasts");
        await Task.Delay(400);
        if(restart)
        {
            var expected=File.ReadAllLines(proof);
            var restored=store.Read(episode.Key);
            Check(episode.Key==expected[0] && restored.Select(t=>t.Clip).SequenceEqual(expected.Skip(1).Take(3)),
                "Restored three selected turns");
            await OpenProductionAudio(store,episode.Key,restored,true);
            Check(current?.Id==expected[4] && Media.Scan(current.FileName).PcmHash==expected[5],
                "Restored selected assembly");
            var prior=reader;
            var bad=new Item{Title="Incomplete WAV",Voice="swara"};
            var bytes=await File.ReadAllBytesAsync(current!.FileName);
            // Remove a complete sample. The remaining content still has even byte length.
            try
            {
                await File.WriteAllBytesAsync(bad.FileName,bytes[..^2]);
                bool refusedPreview=false;
                try { await Preview(bad); }
                catch(IOException) { refusedPreview=true; }
                Check(refusedPreview && prior!=null && reader==prior && current?.Id==expected[4] &&
                    session.ExportContext?.Id==expected[4],"Incomplete WAV preserved the player and selected export");
            }
            finally { File.Delete(bad.FileName); }
            await ExportTake(current!,session.ExportContext!,Path.Combine(folder,"turn-reopened.wav"));
            Check(store.Read(expected[6]).Length==0,"Other episode still empty");
            mark("Finished turn restart");
            return;
        }
        Check(freshReview && !db.Items.Any() && Has("swara") && Has("en"),"Isolated two-pack project");
        Chapter[] script=[
            new("Host","Good morning and welcome.","en"),
            new("Guest","আজ আমাদের project update নিয়ে কথা হবে। Please stay with us.","bilingual"),
            new("Host","ধন্যবাদ। আবার দেখা হবে।","swara")];
        store.Save(episode.Key,[],script);
        var rows=await RenderSections(store,episode,script,true);
        var original=current!;
        var path=Path.Combine(folder,"turn-original.wav");
        await ExportTake(original,session.ExportContext!,path);
        var hash=Media.Scan(path).PcmHash;
        bool Intact()=>store.Read(episode.Key).SequenceEqual(rows) && current?.Id==original.Id &&
            ProductionAudio.Find(db,episode.Key,rows,true)?.Id==original.Id && Media.Scan(path).PcmHash==hash;
        var cancelled=RenderSections(store,episode,rows,true,1);
        Check(active!=null,"Turn request in flight");
        active!.Cancel();
        bool stopped=false;
        try { await cancelled; }
        catch(OperationCanceledException) { stopped=true; }
        Check(stopped && Intact(),"Cancelled replacement kept old episode and selected audio");
        int count=db.Items.Count();
        var late=RenderSections(store,episode,rows,true,1);
        Check(active!=null,"Replacement started before project change");
        store.Create("Second episode");
        var other=store.Active;
        visit("Podcasts");
        bool refused=false;
        try { await late; }
        catch(IOException ex) when(ex.Message.Contains("unattached take")) { refused=true; }
        Check(refused && Intact() && store.Read(other.Key).Length==0 && db.Items.Count()==count+1,
            "Late result saved separately without replacing playback or either project");
        store.Open(episode.Key);
        visit("Podcasts");
        await Task.Delay(420);
        var replacement=await RenderSections(store,episode,rows,true,1);
        Check(replacement[0]==rows[0] && replacement[2]==rows[2] && replacement[1].Clip!=rows[1].Clip &&
            HasTake(rows[1]) && ProductionAudio.Find(db,episode.Key,replacement,true)==null,
            "Only middle turn changed and old assembly no longer current");
        var final=await RenderSections(store,episode,replacement,true);
        Check(final.SequenceEqual(replacement) && current?.Kind=="podcast" && current.Id!=original.Id &&
            Media.Scan(path).PcmHash==hash,"Reassembly reused every recording");
        var selected=current!;
        await ExportTake(selected,session.ExportContext!,Path.Combine(folder,"turn-revised.wav"));
        File.WriteAllLines(proof,[episode.Key,final[0].Clip!,final[1].Clip!,final[2].Clip!,selected.Id,
            Media.Scan(selected.FileName).PcmHash,other.Key,rows[1].Clip!,original.Id]);
        mark("Finished turn render");
    }

    async Task VerifyLongBook(string folder,Action<string> mark,Action<string> visit,string mode)
    {
        if(!reviewing || !Has("swara") || !Has("en")) throw new IOException("Use an isolated two-pack review.");
        void Check(bool ok,string label)
        {
            if(!ok) throw new IOException("Failed book check: "+label);
            mark("Pass "+label);
        }
        var store=new ProductionStore(db,"book");
        var project=store.Active;
        var proof=Path.Combine(folder,"chapter-checkpoint.txt");
        var receipt=Path.Combine(folder,"complete-book.txt");
        Chapter[] script=Enumerable.Range(1,12).Select(n=>(n%3) switch {
            1=>new Chapter($"Journey {n}",$"আজ আমরা {n} কিমি পথ হেঁটে নদীর কাছে এলাম।","swara"),
            2=>new Chapter($"Journey {n}",$"On day {n} we followed the river to the next village.","en"),
            _=>new Chapter($"Journey {n}",$"Day {n} আজকের যাত্রায় গতি “৮০ km/h” রাখুন।","bilingual")
        }).ToArray();
        if(mode=="book-begin")
        {
            Check(freshReview && !db.Items.Any() && store.Read(project.Key).Length==0,"Fresh preview library");
            store.Save(project.Key,[],script);
            visit("Audiobooks");
            var saved=script;
            for(int i=0;i<4;i++) saved=await RenderSections(store,project,saved,false,i);
            await SetSectionLock(store,project.Key,saved,0,true);
            interruptBeforePreview=true;
            bool interrupted=false;
            try { await RenderSections(store,project,store.Read(project.Key),false); }
            catch(IOException ex) when(ex.Message=="Interrupted before playback.") { interrupted=true; }
            finally { interruptBeforePreview=false; }
            var checkpoint=store.Read(project.Key);
            Check(interrupted && checkpoint[0].Locked && checkpoint.Take(5).All(HasTake) &&
                checkpoint.Skip(5).All(c=>c.Clip==null) && db.Items.Count()==5,"Five saved chapters before interruption");
            File.WriteAllLines(proof,checkpoint.Take(5).Select(c=>c.Clip!));
            mark("Finished book interruption");
            return;
        }
        visit("Audiobooks");
        var rows=store.Read(project.Key);
        Check(rows.Length==12 && rows[0].Locked && rows.Select(c=>c with{Clip=null,Locked=false}).SequenceEqual(script) &&
            rows.Take(5).Select(c=>c.Clip).SequenceEqual(File.ReadAllLines(proof)),"Original manuscript, voices, lock and five IDs reopened");
        if(mode=="book-continue")
        {
            Check(db.Items.Count()==5,"No automatic duplicates");
            var done=await RenderSections(store,project,rows,false);
            Check(db.Items.Count()==13 && current?.Kind=="audiobook" && done.Take(5).SequenceEqual(rows.Take(5)) &&
                done.All(HasTake),"Only seven pending chapters and one master added");
            var master=current!;
            var target=Path.Combine(folder,"Complete.wav");
            var first=db.Items.Find(done[0].Clip!)!;
            File.Copy(first.FileName,target);
            bool refused=false;
            using(var held=File.Open(target,FileMode.Open,FileAccess.Read,FileShare.Read))
            {
                try { await ExportTake(master,session.ExportContext!,target); }
                catch(IOException ex) when(ex.Message.StartsWith("Cannot save the export.")) { refused=true; }
            }
            Check(refused && current==master && active==null && session.ExportContext?.Id==master.Id &&
                Media.Scan(target).PcmHash==Media.Scan(first.FileName).PcmHash,"Locked output retained previous file and selection");
            await ExportTake(master,session.ExportContext!,target);
            File.WriteAllLines(receipt,[master.Id,Media.Scan(master.FileName).PcmHash]);
            mark("Finished book continuation");
            return;
        }
        var expected=File.ReadAllLines(receipt);
        var reopened=await RenderSections(store,project,rows,false);
        Check(db.Items.Count()==13 && reopened.SequenceEqual(rows) && current?.Id==expected[0] &&
            Media.Scan(current.FileName).PcmHash==expected[1],"Reused verified master without another copy");
        await ExportTake(current!,session.ExportContext!,Path.Combine(folder,"Reopened.wav"));
        var original=current!;
        ClearPlayer();
        var previous=await File.ReadAllBytesAsync(original.FileName);
        try
        {
            File.Copy(db.Items.Find(rows[0].Clip!)!.FileName,original.FileName,true);
            var repaired=await RenderSections(store,project,rows,false);
            Check(repaired.SequenceEqual(rows) && db.Items.Count()==14 && current?.Kind=="audiobook" &&
                current.Id!=original.Id && Media.Scan(current.FileName).PcmHash==expected[1],
                "Substitution rebuilt only the master from the twelve intact chapters");
        }
        finally { await File.WriteAllBytesAsync(original.FileName,previous); }
        await ExportTake(current!,session.ExportContext!,Path.Combine(folder,"Rebuilt.wav"));
        mark("Finished long book checks");
    }

    async Task VerifyBookRecovery(Action<string> mark,Action<string> visit,Func<string,FrameworkElement?,Task> capture)
    {
        if(!freshReview || !reviewing) throw new IOException("Use a fresh book review.");
        void Check(bool passed,string name)
        {
            if(!passed) throw new IOException(name);
            mark(name+" passed");
        }
        var books=new ProductionStore(db,"book");
        var project=books.Active;
        Chapter[] chapters=[
            new("The crossing","আমাদের গ্রামে একটি নদী আছে। ভোরে সেখানে নৌকা চলতে শুরু করে।","swara"),
            new("The ticket","The first boat is almost full. We wait by the water for the next crossing.","en"),
            new("A message","আজকের project update আমরা বিকেলে পাঠাব।","bilingual")];
        books.Save(project.Key,[],chapters);
        visit("Audiobooks");
        await Task.Delay(400);
        interruptBeforePreview=true;
        bool interrupted=false;
        try { await RenderSections(books,project,chapters,false); }
        catch(IOException ex) when(ex.Message=="Interrupted before playback.") { interrupted=true; }
        finally { interruptBeforePreview=false; }
        var first=books.Read(project.Key);
        using(var fresh=new Library())
        {
            var reopened=new ProductionStore(fresh,"book").Read(project.Key);
            Check(interrupted && reopened.SequenceEqual(first) && reopened[0].Clip!=null &&
                !await reopened[0].NeedsRender(fresh,0,default) && fresh.Items.Count()==1,
                "First chapter and recording recovered before preview");
        }
        await SetSectionLock(books,project.Key,first,0,true);
        var locked=books.Read(project.Key);
        Check(locked[0].Locked && locked[0].Clip==first[0].Clip,"Verified first chapter locked without replacing audio");
        books.Create("Another book");
        var other=books.Active;
        visit("Home");
        books.Open(project.Key);
        visit("Audiobooks");
        await Task.Delay(400);
        var complete=await RenderSections(books,project,books.Read(project.Key),false);
        Check(complete[0]==locked[0] && complete.All(HasTake) && db.Items.Count()==4 && current?.Kind=="audiobook" &&
            books.Read(other.Key).Length==0,"Only pending chapters generated after switching books");
        await ExportTake(current!,session.ExportContext!,Path.Combine(App.Root,"review","Book.wav"));
        var reordered=new[]{complete[0],complete[2],complete[1]};
        books.Save(project.Key,complete,reordered);
        var result=await RenderSections(books,project,reordered,false);
        Check(result.SequenceEqual(reordered) && db.Items.Count()==5 && current?.Kind=="audiobook",
            "Reordered chapters reused all existing recordings");
        await ExportTake(current!,session.ExportContext!,Path.Combine(App.Root,"review","Reordered.wav"));
        visit("Home");
        visit("Audiobooks");
        await Task.Delay(550);
        await capture("BookRecovery",null);
        var assembled=current!.Id;
        ClearPlayer();
        await OpenProductionAudio(books,project.Key,result,false);
        Check(current?.Id==assembled && session.ExportContext?.Id==assembled,"Reopened reordered book in player");
        using(var reloaded=new Library())
        {
            var persisted=new ProductionStore(reloaded,"book");
            Check(ProductionAudio.Find(reloaded,project.Key,persisted.Read(project.Key),false)?.Id==assembled &&
                ProductionAudio.Find(reloaded,project.Key,complete,false)==null &&
                ProductionAudio.Find(reloaded,other.Key,result,false)==null,"Order and project scope persisted after reopen");
        }
        var bookFile=current!.FileName;
        var chapter=db.Items.Find(result[0].Clip!)!;
        await Preview(chapter);
        var good=await File.ReadAllBytesAsync(bookFile);
        try
        {
            File.Copy(chapter.FileName,bookFile,true);
            bool refused=false;
            try { await OpenProductionAudio(books,project.Key,result,false); }
            catch(IOException ex) when(ex.Message.StartsWith("The saved audio changed")) { refused=true; }
            Check(refused && current?.Id==chapter.Id && session.ExportContext?.Id==chapter.Id,
                "Substituted book rejected without changing the selected chapter");
        }
        finally { await File.WriteAllBytesAsync(bookFile,good); }
        await OpenProductionAudio(books,project.Key,result,false);
        Check(session.ExportContext?.Id==assembled,"Restored book accepted after repair");
        var outputFolder=Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory,"section-check")).FullName;
        var button=DescendantsOf<Button>(Body).Single(x=>AutomationProperties.GetName(x)=="Export chapters");
        Check(button.IsEnabled,"Export chapters action available");
        await ExportSections(books,project,result,false,outputFolder);
        Check(Directory.GetFiles(outputFolder,"*.wav",SearchOption.AllDirectories).Length==3 &&
            session.ExportContext?.Id==assembled && active==null,"Numbered chapters exported without changing the player");
        mark("Finished book recovery checks");
    }

    async Task VerifyDialogue(Action<string> mark, Action<string> visit, Func<string,FrameworkElement?,Task> capture)
    {
        if (!freshReview || !reviewing) throw new IOException("Use a fresh dialogue preview.");
        void Check(bool condition,string name)
        {
            if (!condition) throw new IOException(name);
            mark(name+" passed");
        }
        const string mixed="আজকের project update Windows 11-এ save করেছি।";
        const string script="Host: "+mixed+"\rঅতিথি: ধন্যবাদ। আবার দেখা হবে।\rHost: See you tomorrow.";
        visit("Create speech");
        scriptBox!.Text=script;
        await Task.Delay(300);
        reviewDialog=null;
        var handoff=CreateDialogue(script);
        await Task.Delay(500);
        if(reviewDialog?.Content is not FrameworkElement content) throw new IOException("Expected episode handoff.");
        FrameworkElement panel=content;
        while(panel.Name!="BackgroundElement" && Microsoft.UI.Xaml.Media.VisualTreeHelper.GetParent(panel) is FrameworkElement parent)
            panel=parent;
        var create=DescendantsOf<Button>(panel).First(b=>b.Name=="PrimaryButton");
        ((IInvokeProvider)new ButtonAutomationPeer(create).GetPattern(PatternInterface.Invoke)).Invoke();
        await handoff.WaitAsync(TimeSpan.FromSeconds(12));
        await Task.Delay(600);
        var store=new ProductionStore(db,"podcast");
        var project=store.Active;
        var turns=store.Read(project.Key);
        Check(page=="Podcasts" && turns.Length==3 && turns[0].Text==mixed &&
            turns[0].Voice=="bilingual" && turns[1].Voice=="swara" && turns[2].Voice=="en" &&
            db.Get("draft")==script,"Mixed turn and source draft survived handoff");
        var narrator=DescendantsOf<ComboBox>(Body).Single(x=>AutomationProperties.GetName(x)=="Narrator");
        Check(narrator.SelectedItem as string=="Tiny Swara F + Piper · Mixed","Mixed narrator is visible");
        await capture("MixedTurn",null);
        narrator.SelectedIndex=1;
        await Task.Delay(220);
        var invalid=store.Read(project.Key);
        bool stopped=false;
        try { await RenderSections(store,project,invalid,true); }
        catch(IOException ex) when(ex.Message.Contains("mixed narrator")) { stopped=true; }
        Check(stopped && invalid[0].Voice=="swara" && !db.Items.Any(),"Mismatched narrator stopped before synthesis");
        narrator.SelectedIndex=narrator.Items.Count-1;
        await Task.Delay(220);
        Check(store.Read(project.Key).SequenceEqual(turns),"Mixed narrator saved");
        var rendered=await RenderSections(store,project,turns,true);
        Check(current?.Kind=="podcast" && rendered.All(HasTake) && rendered.All(t=>db.Items.Find(t.Clip!)?.Script==t.Text),
            "Three turns rendered with exact scripts");
        var selected=session.ExportContext!;
        await ExportTake(current!,selected,Path.Combine(App.Root,"review","Dialogue.wav"));
        var rerun=await RenderSections(store,project,rendered,true,1);
        Check(rerun[0]==rendered[0] && rerun[2]==rendered[2] && rerun[1].Clip!=rendered[1].Clip &&
            HasTake(rendered[1]) && rerun.All(HasTake),"Regenerated only the guest and kept the previous take");
        var final=await RenderSections(store,project,rerun,true);
        Check(final.SequenceEqual(rerun) && store.Read(project.Key).SequenceEqual(final) && current?.Kind=="podcast",
            "Episode assembly reused completed turns");
        await ExportTake(current!,session.ExportContext!,Path.Combine(App.Root,"review","Revised.wav"));
        visit("Home");
        visit("Podcasts");
        await Task.Delay(350);
        await capture("Episode",null);
        Check(store.Read(project.Key).SequenceEqual(final) && db.Get("draft")==script,"Reopened episode preserved the speech draft");
        var changes=Chapter.AssignSpeaker(final,0,db.Get("dict"));
        Check(changes[0]==final[0] && changes[1]==final[1] && changes[2].Voice=="bilingual" && changes[2].Clip==null,
            "Speaker assignment affected only the matching changed turn");
        var guest=db.Items.Find(final[1].Clip!)!;
        var first=db.Items.Find(final[0].Clip!)!;
        var previous=await File.ReadAllBytesAsync(guest.FileName);
        var before=db.Items.Count();
        try
        {
            File.Copy(first.FileName,guest.FileName,true);
            var previousSelection=session.ExportContext;
            bool rejectedPlay=false,rejectedLock=false;
            try { await PlaySection(store,project.Key,final,1); }
            catch(IOException ex) when(ex.Message.Contains("section 2 changed")) { rejectedPlay=true; }
            try { await SetSectionLock(store,project.Key,final,1,true); }
            catch(IOException ex) when(ex.Message.Contains("before locking")) { rejectedLock=true; }
            Check(rejectedPlay && rejectedLock && session.ExportContext==previousSelection &&
                store.Read(project.Key).SequenceEqual(final),"Substituted guest refused for listening and locking");
            var locked=final.ToArray();
            locked[1]=final[1] with {Locked=true};
            store.Save(project.Key,final,locked);
            bool blocked=false;
            try { await RenderSections(store,project,locked,true); }
            catch(IOException ex) when(ex.Message.Contains("locked")) { blocked=true; }
            Check(blocked && db.Items.Count()==before && store.Read(project.Key).SequenceEqual(locked),
                "Damaged locked turn stopped assembly without generating audio");
            await SetSectionLock(store,project.Key,locked,1,false);
            Check(store.Read(project.Key).SequenceEqual(final),"Unlock allowed the damaged turn to be repaired");
            var recovered=await RenderSections(store,project,final,true);
            Check(recovered[0]==final[0] && recovered[2]==final[2] && recovered[1].Clip!=guest.Id &&
                db.Items.Count()==before+2 && current?.Kind=="podcast" && db.Get("draft")==script,
                "Assembly replaced only the substituted guest turn");
            await ExportTake(current!,session.ExportContext!,Path.Combine(App.Root,"review","Recovered.wav"));
        }
        finally { await File.WriteAllBytesAsync(guest.FileName,previous); }
        var episode=current!.Id;
        visit("Home");
        visit("Podcasts");
        await Task.Delay(350);
        var savedEpisode=DescendantsOf<Button>(Body).Single(x=>AutomationProperties.GetName(x)=="Open saved episode");
        ClearPlayer();
        ((IInvokeProvider)new ButtonAutomationPeer(savedEpisode).GetPattern(PatternInterface.Invoke)).Invoke();
        for(int i=0;i<80 && current?.Id!=episode;i++) await Task.Delay(80);
        Check(current?.Id==episode && session.ExportContext?.Id==episode,"Saved episode action restored the correct export selection");
        await capture("SavedEpisode",null);
        var outputFolder=Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory,"section-check")).FullName;
        var button=DescendantsOf<Button>(Body).Single(x=>AutomationProperties.GetName(x)=="Export turns");
        Check(button.IsEnabled,"Export turns action available");
        await ExportSections(store,project,store.Read(project.Key),true,outputFolder);
        Check(Directory.GetFiles(outputFolder,"*.wav",SearchOption.AllDirectories).Length==3 &&
            session.ExportContext?.Id==episode && active==null,"Numbered turns exported without changing the player");
        mark("Finished dialogue checks");
    }
}
#endif
