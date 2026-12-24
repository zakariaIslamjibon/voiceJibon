using Microsoft.EntityFrameworkCore;
using NAudio.Wave;
using Xunit;

namespace VoiceJibon;

// Check for leftover WAVs in the shared test audio folder without other writers.
[CollectionDefinition("Script backup",DisableParallelization=true)]
public sealed class ScriptBackupCollection { }

[Collection("Script backup")]
public sealed class ScriptBackupTests : IDisposable
{
    readonly string folder=Directory.CreateTempSubdirectory("vj-script-").FullName;
    readonly Library db;
    readonly ScriptProject project;
    readonly List<string> files=[];
    string Archive=>Path.Combine(folder,"River.vjb");
    string Database=>Path.Combine(folder,"library.db");

    public ScriptBackupTests()
    {
        db=new(Database);
        db.Database.Migrate();
        var p=ScriptProject.New("নদী","Speech","বাংলা 🚤\rএকটি নদী।","swara");
        project=p with {Options=p.Options with {Pitch=2,Pause=320,Speed=1.2,Position=new(2,3,4)}};
        var store=new ProjectStore(db);
        store.Activate(project);
        for(int i=1;i<=3;i++)
        {
            var take=new Item{Kind=i==3?"edit":"speech",Script=i==3?"":p.Script,Voice=i==3?"Mono":"swara",Title="Reading "+i};
            Directory.CreateDirectory(Path.GetDirectoryName(take.FileName)!);
            files.Add(take.FileName);
            using(var wav=new WaveFileWriter(take.FileName,new WaveFormat(22050,16,1)))
                wav.WriteSamples(Enumerable.Repeat((short)(i*240),35041).ToArray(),0,35041);
            store.SaveSpeech(take,i==3?"Replace passage · 0.123 to 0.421 s":"1.20× · 320 ms pause",p.Id,
                pcm:Media.Scan(take.FileName).PcmHash);
        }
        project=store.Read(p.Id)!;
        db.Put("private-test","unrelated-library-entry");
    }
    public void Dispose()
    {
        db.Dispose();
        foreach(var file in files) File.Delete(file);
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(folder,true);
    }

    [Fact]
    public async Task RestoredCopyPreservesScriptSelectionAndPairAcrossDatabases()
    {
        await TakePair.Save(db,project.Id,db.Items.Find(project.Takes[1])!,db.Items.Find(project.Takes[0])!,()=>true);
        ScriptBackup.Capture(db,project.Id).Write(Archive,default);
        var raw=File.ReadAllText(Archive);
        Assert.DoesNotContain("unrelated-library-entry",raw);
        Assert.DoesNotContain(project.Id,raw);
        Assert.DoesNotContain(project.Takes[0],raw);
        Assert.DoesNotContain(App.Root,raw);
        var other=Path.Combine(folder,"new.db");
        ScriptProject copy;
        using(var target=new Library(other))
        {
            target.Database.Migrate();
            using var pending=ScriptBackup.Read(Archive,default);
            copy=pending.Commit(target,default);
            files.AddRange(target.Items.Select(i=>i.FileName).ToArray());
            Assert.Throws<IOException>(()=>pending.Commit(target,default));
            Assert.Equal("",new ProjectStore(target).Active);
        }
        using var reopened=new Library(other);
        var restored=new ProjectStore(reopened).Read(copy.Id)!;
        Assert.NotEqual(project.Id,restored.Id);
        Assert.Equal(project.Options with {Title="নদী · Restored"},restored.Options);
        Assert.Equal(project.Script,restored.Script);
        Assert.Empty(project.Takes.Intersect(restored.Takes));
        Assert.Equal(restored.Takes[2],restored.Selected);
        var pair=TakePair.Load(reopened,restored)!;
        Assert.Equal(restored.Takes[1],pair.A);
        Assert.Equal(restored.Takes[0],pair.B);
        Assert.True(await pair.Verify(reopened));
        for(int i=0;i<3;i++)
        {
            var before=db.Items.Find(project.Takes[i])!;
            var after=reopened.Items.Find(restored.Takes[i])!;
            Assert.Equal(Media.Scan(before.FileName).PcmHash,Media.Scan(after.FileName).PcmHash);
            Assert.Equal(before.Title,after.Title);
            Assert.Equal(before.Created,after.Created);
            Assert.Equal(db.Get("take-"+before.Id),reopened.Get("take-"+after.Id));
        }
    }

    [Fact]
    public void EmptyProjectRestoresWithoutBorrowingActiveScriptOrAudio()
    {
        var draft=ScriptProject.New("Draft","Story","অসমাপ্ত লেখা","swara");
        var store=new ProjectStore(db);
        store.Store(draft);
        ScriptBackup.Capture(db,draft.Id).Write(Archive,default);
        using var pending=ScriptBackup.Read(Archive,default);
        var restored=pending.Commit(db,default);
        Assert.NotEqual(draft.Id,restored.Id);
        Assert.Equal(draft.Script,restored.Script);
        Assert.Empty(restored.Takes);
        Assert.Null(restored.Selected);
        Assert.Equal(project.Id,store.Active);
        Assert.Equal(project.Script,db.Get("draft"));
    }

    [Fact]
    public void RejectsPrivateOrMissingTakesAndChangedSources()
    {
        var store=new ProjectStore(db);
        store.Store(project with {Options=project.Options with {Profile=Guid.NewGuid().ToString("N")}});
        Assert.Throws<IOException>(()=>ScriptBackup.Capture(db,project.Id));
        store.Store(project);
        var item=db.Items.Find(project.Takes[1])!;
        item.Kind="cloned speech";
        Assert.Throws<IOException>(()=>ScriptBackup.Capture(db,project.Id));
        item.Kind="speech";
        var ready=ScriptBackup.Capture(db,project.Id);
        File.Copy(files[0],files[1],true);
        Assert.Throws<IOException>(()=>ready.Write(Archive,default));
        Assert.False(File.Exists(Archive));
        Assert.Empty(Directory.GetFiles(folder,"*.partial"));
        File.Delete(files[1]);
        Assert.Throws<IOException>(()=>ScriptBackup.Capture(db,project.Id));
    }

    [Fact]
    public void CorruptTruncatedAndExtendedCopiesFailBeforeDatabaseChanges()
    {
        var backup=ScriptBackup.Capture(db,project.Id);
        backup.Write(Archive,default);
        var bytes=File.ReadAllBytes(Archive);
        Assert.Throws<IOException>(()=>backup.Write(Archive,default));
        Assert.Equal(bytes,File.ReadAllBytes(Archive));
        var folderAudio=Path.GetDirectoryName(files[0])!;
        var original=Directory.GetFiles(folderAudio);
        foreach(int offset in new[]{0,10,30,82,bytes.Length-1})
        {
            var bad=(byte[])bytes.Clone();
            bad[offset]^=255;
            File.WriteAllBytes(Archive,bad);
            Assert.ThrowsAny<IOException>(()=>ScriptBackup.Read(Archive,default));
        }
        File.WriteAllBytes(Archive,bytes[..^1]);
        Assert.ThrowsAny<IOException>(()=>ScriptBackup.Read(Archive,default));
        File.WriteAllBytes(Archive,[..bytes,0]);
        Assert.ThrowsAny<IOException>(()=>ScriptBackup.Read(Archive,default));
        Assert.Equal(3,db.Items.Count());
        Assert.Empty(Directory.GetFiles(folderAudio).Except(original));
    }

    [Fact]
    public void CancelAndRollbackKeepTheOriginalProjectAndUsableDatabase()
    {
        var copy=ScriptBackup.Capture(db,project.Id);
        Assert.ThrowsAny<OperationCanceledException>(()=>copy.Write(Archive,new(true)));
        Assert.False(File.Exists(Archive));
        copy.Write(Archive,default);
        Assert.ThrowsAny<OperationCanceledException>(()=>ScriptBackup.Read(Archive,new(true)));
        using(var pending=ScriptBackup.Read(Archive,default))
            Assert.ThrowsAny<OperationCanceledException>(()=>pending.Commit(db,new(true)));
        db.Database.ExecuteSqlRaw("CREATE TRIGGER block_insert BEFORE INSERT ON Items BEGIN SELECT RAISE(ABORT, 'isolated test'); END");
        using(var pending=ScriptBackup.Read(Archive,default))
            Assert.Throws<DbUpdateException>(()=>pending.Commit(db,default));
        db.Put("continued","yes");
        Assert.Equal(3,db.Items.Count());
        var store=new ProjectStore(db);
        Assert.Equal(project.Id,store.Active);
        Assert.Equal(project.Selected,Assert.Single(store.All()).Selected);
    }
}
