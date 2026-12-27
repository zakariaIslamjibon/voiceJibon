using Microsoft.EntityFrameworkCore;
using Xunit;

namespace VoiceJibon;

public class ParagraphTests
{
    [Fact]
    public void ProgressIncludesReusedLinesAndStaysBelowCompletionUntilSaved()
    {
        var meter=new ParagraphMeter(25,30,25);
        Assert.Equal("Paragraph 26 of 30 · 83%",meter.Label(0));
        Assert.Equal(85d,meter.Percent(50));
        Assert.Equal(meter.Percent(0),meter.Percent(-1));
        Assert.True(meter.Percent(100)<new ParagraphMeter(26,30,26).Percent(0));
        Assert.True(new ParagraphMeter(29,30,29).Percent(100)<100);
        Assert.Equal("Paragraph 1 of 30 · 96%",new ParagraphMeter(0,30,29).Label(0));
    }

    [Fact]
    public void PitchStaysInTheDraftAndAppliesToOriginalSwaraOnly()
    {
        var legacy=DraftOptions.Load("");
        Assert.Equal(0,legacy.Pitch);
        var changed=legacy with {Pitch=2};
        var saved=DraftOptions.Load(System.Text.Json.JsonSerializer.Serialize(changed));
        Assert.Equal(2,saved.PitchFor("swara",null));
        Assert.Equal(2,saved.PitchFor("swara_m",null));
        Assert.Equal(0,saved.PitchFor("swara","reference"));
        Assert.Equal(0,saved.PitchFor("bilingual",null));
        Assert.Equal(0,saved.PitchFor("en",null));
        Assert.Equal(-3,(saved with{Pitch=-80}).PitchFor("swara",null));
        Assert.Equal(3,(saved with{Pitch=100}).PitchFor("swara_m",null));
    }

    [Fact]
    public void ProgressMatchesExactInputsAndOnlyExistingOriginalTakes()
    {
        using var file=new FileStream(Path.GetTempFileName(),FileMode.Open,FileAccess.ReadWrite,
            FileShare.Read,1,FileOptions.DeleteOnClose);
        var first=new Item { Script="সকাল।",Voice="swara",PrivatePath=file.Name };
        string[] lines=[first.Script,first.Script,"শেষ।"];
        var draft=string.Join("\r",lines);
        var checkpoint=ParagraphProgress.Open("",draft,lines,"swara",1,180,"",_=>null);
        checkpoint.Takes[0]=checkpoint.Takes[1]=first.Id;
        checkpoint.Takes[2]=Guid.NewGuid().ToString("N");
        var saved=checkpoint.Save();
        ParagraphProgress Read(string? script=null,string voice="swara",double speed=1,int pause=180,string rules="",int pitch=0) =>
            ParagraphProgress.Open(saved,script??draft,lines,voice,speed,pause,rules,id=>id==first.Id?first:null,pitch);
        Assert.Equal(new string?[]{first.Id,null,null},Read().Takes);
        Assert.Null(Read(draft+" ").Takes[0]);
        Assert.Null(Read(voice:"swara_m").Takes[0]);
        Assert.Null(Read(speed:1.1).Takes[0]);
        Assert.Null(Read(pause:350).Takes[0]);
        Assert.Null(Read(pitch:1).Takes[0]);
        Assert.NotEqual(Read(pitch:2).Request,Read(pitch:-2).Request);
        Assert.Null(Read(rules:"a=b").Takes[0]);
        Assert.NotEqual(ParagraphProgress.Key("a"),ParagraphProgress.Key("b"));
        first.Kind="reference";
        Assert.Null(Read().Takes[0]);
        first.Kind="speech";
        first.Script="অন্য কথা।";
        Assert.Null(Read().Takes[0]);
        first.Script=lines[0];
        file.Dispose();
        Assert.Null(Read().Takes[0]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ParagraphAndProjectCommitTogetherEvenWhenAWriteFails(bool named)
    {
        var folder=Directory.CreateTempSubdirectory();
        var path=Path.Combine(folder.FullName,"batch.db");
        try
        {
            using var db=new Library(path);
            db.Database.Migrate();
            var store=new ProjectStore(db);
            var project=ScriptProject.New("Meeting","Speech","First\rLast","en");
            if(named) store.Activate(project);
            var key=store.Active;
            var retry=ParagraphProgress.Key(key);
            var progress=new ParagraphProgress("fixture",new string?[2]);
            var first=new Item { Script="First", Voice="en" };
            store.SaveParagraph(first,"Settings",key,progress,0,new string('a',64));
            var previous=db.Get(retry);
            Assert.Contains(first.Id,previous);
            var last=new Item { Script="Last", Voice="en" };
            db.Database.ExecuteSqlRaw("""
                CREATE TRIGGER fail_progress BEFORE UPDATE ON Preferences
                WHEN NEW.Key LIKE 'paragraph-retry/%'
                BEGIN SELECT RAISE(ABORT, 'Simulated checkpoint failure'); END;
                """);
            Assert.Throws<DbUpdateException>(()=>store.SaveParagraph(last,"Settings",key,progress,1,new string('b',64)));
            Assert.Null(progress.Takes[1]);
            db.Put("draft","Edited after error");
            using(var check=new Library(path))
            {
                Assert.Equal(previous,check.Get(retry));
                Assert.Null(check.Items.Find(last.Id));
                Assert.Empty(check.Get("take-"+last.Id));
                Assert.Empty(check.Get(AudioRecovery.Key(last)));
                Assert.Equal(new string('a',64),check.Get(AudioRecovery.Key(first)));
                Assert.Equal(first.Script,check.Items.Find(first.Id)!.Script);
                if(named) Assert.Equal(first.Id,new ProjectStore(check).Read(key)!.Selected);
            }
            db.Database.ExecuteSqlRaw("DROP TRIGGER fail_progress");
            store.SaveParagraph(last,"Settings",key,progress,1,new string('b',64));
            using var done=new Library(path);
            Assert.Empty(done.Get(retry));
            Assert.Equal(2,done.Items.Count());
            Assert.Equal(new string('b',64),done.Get(AudioRecovery.Key(last)));
            Assert.Equal("Settings",done.Get("take-"+last.Id));
            if(named) Assert.Equal(new[]{first.Id,last.Id},new ProjectStore(done).Read(key)!.Takes);
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            folder.Delete(true);
        }
    }

    [Fact]
    public async Task UntitledProgressFollowsItsProjectAndSkipsUnverifiedFiles()
    {
        var folder=Directory.CreateTempSubdirectory();
        var path=Path.Combine(folder.FullName,"batch.db");
        var first=new Item {Script="Morning",Voice="en"};
        var second=new Item {Script="Noon",Voice="en"};
        var items=new[]{first,second};
        var draft="Morning\rNoon\rNight";
        string[] lines=["Morning","Noon","Night"];
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(first.FileName)!);
            foreach(var item in items)
            {
                using var writer=new NAudio.Wave.WaveFileWriter(item.FileName,new NAudio.Wave.WaveFormat(Track.Rate,16,1));
                writer.WriteSamples(new short[]{1,5,7,9,11,13},0,6);
            }
            var other=ScriptProject.New("Other","Speech",draft,"en");
            string owner;
            using(var db=new Library(path))
            {
                db.Database.Migrate();
                var store=new ProjectStore(db);
                store.Save(draft,"en",DraftOptions.Load(""));
                var batch=ParagraphProgress.Open("",draft,lines,"en",1,180,"",_=>null);
                store.SaveParagraph(first,"Active","",batch,0,Media.Scan(first.FileName).PcmHash);
                store.SaveParagraph(second,"Legacy","",batch,1,"");
                store.Activate(other);
                owner=store.All().Single(p=>p.Id!=other.Id).Id;
            }
            using var check=new Library(path);
            Assert.Empty(check.Get(ParagraphProgress.Key("")));
            Assert.Empty(check.Get(ParagraphProgress.Key(other.Id)));
            string saved=check.Get(ParagraphProgress.Key(owner));
            var resumed=ParagraphProgress.Open(saved,draft,lines,"en",1,180,"",id=>check.Items.Find(id));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>resumed.Verify(check,new CancellationToken(true)));
            Assert.Equal(saved,check.Get(ParagraphProgress.Key(owner)));
            Assert.Equal(1,await resumed.Verify(check,default));
            Assert.Equal(new string?[]{first.Id,null,null},resumed.Takes);
            var turn=new Chapter("Guest",first.Script,"en",Clip:first.Id);
            Assert.False(await turn.NeedsRender(check,0,default));
            Assert.True(await (turn with {Text="Edited"}).NeedsRender(check,0,default));
            Assert.True(await (turn with {Voice="bilingual"}).NeedsRender(check,0,default));
            await Assert.ThrowsAsync<IOException>(()=>(turn with {Profile="reference"}).NeedsRender(check,0,default));
            var storeAfterRestart=new ProjectStore(check);
            storeAfterRestart.Activate(storeAfterRestart.Read(owner)!);
            var replacement=new Item {Script=lines[1],Voice="en"};
            storeAfterRestart.SaveParagraph(replacement,"Retry",owner,resumed,1,new string('a',64));
            Assert.Equal(new[]{first.Id,replacement.Id},storeAfterRestart.Read(owner)!.Takes);
            Assert.Empty(storeAfterRestart.Read(other.Id)!.Takes);
            saved=check.Get(ParagraphProgress.Key(owner));
            await File.WriteAllBytesAsync(first.FileName,"RIFF"u8.ToArray());
            Assert.True(await turn.NeedsRender(check,0,default));
            await Assert.ThrowsAsync<IOException>(()=>(turn with {Locked=true}).NeedsRender(check,0,default));
            Assert.Equal(0,await resumed.Verify(check,default));
            Assert.Equal(saved,check.Get(ParagraphProgress.Key(owner)));
        }
        finally
        {
            foreach(var item in items) File.Delete(item.FileName);
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            folder.Delete(true);
        }
    }

    [Theory]
    [InlineData("{")]
    [InlineData("null")]
    [InlineData("{}")]
    public void InvalidProgressRestartsWithoutTouchingTheLibrary(string damaged)
    {
        var state=ParagraphProgress.Open(damaged,"Text",["Text"],"en",1,0,"",_=>throw new InvalidOperationException());
        Assert.Null(Assert.Single(state.Takes));
    }
}
