using Microsoft.EntityFrameworkCore;
using Xunit;

namespace VoiceJibon;

public sealed class TakeRemovalTests : IDisposable
{
    readonly string dir=Directory.CreateTempSubdirectory("vj-delete-").FullName;
    readonly Item item=new(){Script="ভোর। Next.",Voice="bilingual"};
    readonly Item other=new();
    readonly byte[] bytes=[1,3,5,7];
    string PathToDb=>Path.Combine(dir,"test.db");
    public TakeRemovalTests()
    {
        using var db=new Library(PathToDb);
        db.Database.Migrate();
        db.Items.AddRange(item,other);
        db.PutTogether(("preferred-take",item.Id),("draft-take",item.Id),("take-"+item.Id,"speed"),
            (AudioRecovery.Key(item),"recorded"),("take-"+other.Id,"unchanged"));
        Directory.CreateDirectory(Path.GetDirectoryName(item.FileName)!);
        File.WriteAllBytes(item.FileName,bytes);
    }
    public void Dispose()
    {
        File.Delete(item.FileName);
        foreach(var path in Directory.GetFiles(Path.GetDirectoryName(item.FileName)!,item.Id+".wav.*.pending"))
            File.Delete(path);
        Microsoft.Data.Sqlite.SqliteConnection.ClearPool(new Microsoft.Data.Sqlite.SqliteConnection("Data Source="+PathToDb));
        Directory.Delete(dir,true);
    }

    [Fact]
    public void RollbackRestoresFileAndSettingsAndCannotLeakIntoAutosave()
    {
        using var db=new Library(PathToDb);
        db.Database.ExecuteSqlRaw("CREATE TRIGGER fail_take BEFORE DELETE ON Items BEGIN SELECT RAISE(ABORT, 'test failure'); END");
        Assert.Throws<DbUpdateException>(()=>TakeRemoval.Delete(db,item,()=>{}));
        db.Put("draft","আজ");
        using var check=new Library(PathToDb);
        Assert.NotNull(check.Items.Find(item.Id));
        Assert.Equal("speed",check.Get("take-"+item.Id));
        Assert.Equal(item.Id,check.Get("preferred-take"));
        Assert.Equal("recorded",check.Get(AudioRecovery.Key(item)));
        Assert.Empty(check.Get(TakeRemoval.Prefix+item.Id));
        Assert.Equal(bytes,File.ReadAllBytes(item.FileName));
    }

    [Fact]
    public void LockCannotStrandTheRowOrDeleteAReplacement()
    {
        using var db=new Library(PathToDb);
        using(var handle=File.Open(item.FileName,FileMode.Open,FileAccess.Read,FileShare.Read))
            Assert.ThrowsAny<IOException>(()=>TakeRemoval.Delete(db,item,()=>{}));
        Assert.NotNull(db.Items.Find(item.Id));
        Assert.Empty(db.Get(TakeRemoval.Prefix+item.Id));
        Assert.Equal(bytes,File.ReadAllBytes(item.FileName));
        Assert.True(TakeRemoval.Delete(db,item,()=>{}));
        Assert.False(File.Exists(item.FileName));
        Assert.Null(db.Items.Find(item.Id));
        Assert.Equal("unchanged",db.Get("take-"+other.Id));
        Assert.Empty(db.Get("take-"+item.Id));
        Assert.Empty(db.Get("preferred-take"));
        Assert.Empty(db.Get("draft-take"));
        Assert.Empty(db.Get(AudioRecovery.Key(item)));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RestartUsesCommitStateAndNeverOverwritesNewFile(bool committed)
    {
        var token=Guid.NewGuid().ToString("N");
        var staging=TakeRemoval.Staged(item,token);
        using(var db=new Library(PathToDb))
        {
            db.Put(TakeRemoval.Prefix+item.Id,token);
            File.Move(item.FileName,staging);
            if(committed)
            {
                db.Items.Remove(db.Items.Find(item.Id)!);
                db.SaveChanges();
            }
        }
        File.WriteAllBytes(item.FileName,[2,4]);
        using var reopened=new Library(PathToDb);
        Assert.Equal(committed?0:1,TakeRemoval.Recover(reopened));
        Assert.Equal(new byte[]{2,4},File.ReadAllBytes(item.FileName));
        if(!committed)
        {
            Assert.Equal(bytes,File.ReadAllBytes(staging));
            File.Delete(item.FileName);
            Assert.Equal(0,TakeRemoval.Recover(reopened));
            Assert.Equal(bytes,File.ReadAllBytes(item.FileName));
        }
        Assert.False(File.Exists(staging));
        Assert.Empty(reopened.Get(TakeRemoval.Prefix+item.Id));
        Assert.Equal(0,TakeRemoval.Recover(reopened));
    }

    [Fact]
    public void UnlinkInvalidatesOnlyAffectedPairAndParagraphButPreservesOtherProject()
    {
        using var db=new Library(PathToDb);
        var store=new ProjectStore(db);
        var p=ScriptProject.New("River","Speech",item.Script,item.Voice).Attach(other.Id).Attach(item.Id);
        var duplicate=p.Duplicate();
        store.Store(p);store.Store(duplicate);
        var progress=new ParagraphProgress("batch",[item.Id,other.Id]);
        db.PutTogether((TakePair.Key(p.Id),item.Id),(TakePair.Key(duplicate.Id),item.Id),
            (ParagraphProgress.Key(p.Id),progress.Save()));
        store.Unlink(p.Id,item.Id);
        Assert.Null(store.Read(p.Id)!.Selected);
        Assert.Equal(other.Id,Assert.Single(store.Read(p.Id)!.Takes));
        Assert.Empty(db.Get(TakePair.Key(p.Id)));
        Assert.Equal(item.Id,db.Get(TakePair.Key(duplicate.Id)));
        Assert.Equal(new ParagraphProgress("batch",[null,other.Id]).Save(),db.Get(ParagraphProgress.Key(p.Id)));
        Assert.Throws<IOException>(()=>TakeRemoval.Delete(db,item,()=>Assert.Fail("Player must stay active")));
        Assert.Equal(bytes,File.ReadAllBytes(item.FileName));
        store.Unlink(duplicate.Id,item.Id);
        File.Delete(item.FileName);
        Assert.True(TakeRemoval.Delete(db,item,()=>{}));
        Assert.Null(db.Items.Find(item.Id));
    }
}
