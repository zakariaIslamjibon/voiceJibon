using Microsoft.EntityFrameworkCore;
using Xunit;

namespace VoiceJibon;

public class ParagraphTests
{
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
        ParagraphProgress Read(string? script=null,string voice="swara",double speed=1,int pause=180,string rules="") =>
            ParagraphProgress.Open(saved,script??draft,lines,voice,speed,pause,rules,id=>id==first.Id?first:null);
        Assert.Equal(new string?[]{first.Id,null,null},Read().Takes);
        Assert.Null(Read(draft+" ").Takes[0]);
        Assert.Null(Read(voice:"swara_m").Takes[0]);
        Assert.Null(Read(speed:1.1).Takes[0]);
        Assert.Null(Read(pause:350).Takes[0]);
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
            store.SaveParagraph(first,"Settings",key,progress,0);
            var previous=db.Get(retry);
            Assert.Contains(first.Id,previous);
            var last=new Item { Script="Last", Voice="en" };
            db.Database.ExecuteSqlRaw("""
                CREATE TRIGGER fail_progress BEFORE UPDATE ON Preferences
                WHEN NEW.Key LIKE 'paragraph-retry/%'
                BEGIN SELECT RAISE(ABORT, 'Simulated checkpoint failure'); END;
                """);
            Assert.Throws<DbUpdateException>(()=>store.SaveParagraph(last,"Settings",key,progress,1));
            Assert.Null(progress.Takes[1]);
            db.Put("draft","Edited after error");
            using(var check=new Library(path))
            {
                Assert.Equal(previous,check.Get(retry));
                Assert.Null(check.Items.Find(last.Id));
                Assert.Empty(check.Get("take-"+last.Id));
                Assert.Equal(first.Script,check.Items.Find(first.Id)!.Script);
                if(named) Assert.Equal(first.Id,new ProjectStore(check).Read(key)!.Selected);
            }
            db.Database.ExecuteSqlRaw("DROP TRIGGER fail_progress");
            store.SaveParagraph(last,"Settings",key,progress,1);
            using var done=new Library(path);
            Assert.Empty(done.Get(retry));
            Assert.Equal(2,done.Items.Count());
            Assert.Equal("Settings",done.Get("take-"+last.Id));
            if(named) Assert.Equal(new[]{first.Id,last.Id},new ProjectStore(done).Read(key)!.Takes);
        }
        finally
        {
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
