#if VOICEJIBON_UI_TEST && VOICEJIBON_DESIGN_REVIEW
using Microsoft.UI.Xaml;

namespace VoiceJibon;

public sealed partial class MainWindow
{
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
        db.Items.AddRange(missing,noFile);
        db.SaveChanges();
        visit("Home");
        visit("Create speech");
        await Task.Delay(400);
        await Audition("swara");
        await Task.Delay(340);
        Check(current?.Id==rendered[2].Id && output?.PlaybackState==NAudio.Wave.PlaybackState.Playing &&
            reader!.CurrentTime.TotalSeconds>0,"Latest available sample played");
        ToggleAudio();
        Check(Note.IsOpen && Note.Message.Contains("earlier"),"Earlier sample identified");
        await capture("EarlierSample",null);
        await Audition("en");
        Check(current?.Id==rendered[2].Id && session.ExportContext?.Id==current.Id && Note.Message.Contains("Asset library"),
            "Absent sample kept the active player and offered recovery");
        mark("Finished paragraph checks");
    }
}
#endif
