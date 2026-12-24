#if VOICEJIBON_UI_TEST && VOICEJIBON_DESIGN_REVIEW
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;

namespace VoiceJibon;

public sealed partial class MainWindow
{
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
