using Microsoft.EntityFrameworkCore;
using NAudio.Wave;
using Xunit;

namespace VoiceJibon;

public sealed class TakePairTests : IDisposable
{
    readonly string folder=Directory.CreateTempSubdirectory().FullName;
    readonly Item a=new(){Script="একটি নদী।",Voice="swara"};
    readonly Item b=new(){Script="একটি নদী।",Voice="swara_m"};
    string PathToDb=>Path.Combine(folder,"pairs.db");

    void Write(Item item,short value)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(item.FileName)!);
        using var output=new WaveFileWriter(item.FileName,new WaveFormat(22050,16,1));
        output.WriteSamples(Enumerable.Repeat(value,4410).ToArray(),0,4410);
    }

    public void Dispose()
    {
        File.Delete(a.FileName);
        File.Delete(b.FileName);
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(folder,true);
    }

    ScriptProject Setup(Library db)
    {
        db.Database.Migrate();
        var project=ScriptProject.New("Readings","Speech",a.Script,a.Voice).Attach(a.Id).Attach(b.Id);
        new ProjectStore(db).Activate(project);
        Write(a,2100);
        Write(b,4100);
        db.Items.AddRange(a,b);
        db.SaveChanges();
        db.Put(AudioRecovery.Key(a),Media.Scan(a.FileName).PcmHash);
        db.Put(AudioRecovery.Key(b),Media.Scan(b.FileName).PcmHash);
        return project;
    }

    [Fact]
    public async Task PairReopensOnlyInTheRightProjectAndChecksBothWaves()
    {
        string id;
        using(var db=new Library(PathToDb))
        {
            var project=Setup(db);
            id=project.Id;
            await TakePair.Save(db,id,b,a,()=>true);
            Assert.DoesNotContain(a.Script,db.Get(TakePair.Key(id)));
        }
        using var reopened=new Library(PathToDb);
        var store=new ProjectStore(reopened);
        var owner=store.Read(store.Active)!;
        var saved=Assert.IsType<TakePair>(TakePair.Load(reopened,owner));
        Assert.Equal((b.Id,a.Id),(saved.A,saved.B));
        Assert.True(await saved.Verify(reopened));
        Assert.Null(TakePair.Load(reopened,owner with {Takes=[a.Id]}));
        Assert.Null(TakePair.Load(reopened,owner.Duplicate()));
        File.Copy(a.FileName,b.FileName,true);
        Assert.False(await saved.Verify(reopened));
        await Assert.ThrowsAsync<IOException>(()=>TakePair.Save(reopened,id,a,b,()=>true));
        Assert.Equal(saved,TakePair.Load(reopened,owner));
        File.Delete(b.FileName);
        Assert.Null(TakePair.Load(reopened,owner));
        store.Activate(owner.Duplicate());
        store.Delete(id);
        Assert.Empty(reopened.Get(TakePair.Key(id)));
        Assert.True(File.Exists(a.FileName));
    }

    [Fact]
    public async Task FailedOrUnrelatedSelectionCannotReplaceASavedPair()
    {
        using var db=new Library(PathToDb);
        var owner=Setup(db);
        var initial=await TakePair.Save(db,owner.Id,a,b,()=>true);
        await Assert.ThrowsAsync<OperationCanceledException>(()=>TakePair.Save(db,owner.Id,b,a,()=>false));
        Assert.Equal(initial,TakePair.Load(db,owner));
        Assert.False(TakePair.Eligible(owner,a,a));
        b.Kind="reference";
        Assert.False(TakePair.Eligible(owner,a,b));
        b.Kind="speech";
        b.Script="অন্য কথা।";
        Assert.False(TakePair.Eligible(owner,a,b));
        b.Script=a.Script;
        db.Put(TakePair.Key(owner.Id),"{");
        Assert.Null(TakePair.Load(db,owner));
        db.Put(TakePair.Key(owner.Id),"{}");
        Assert.Null(TakePair.Load(db,owner));
    }
}
