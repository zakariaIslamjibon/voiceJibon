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
        mark("Finished paragraph checks");
    }
}
#endif
