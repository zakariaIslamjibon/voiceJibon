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
        project=p with {Options=p.Options with {Pitch=2,ParagraphPause=0,Pause=320,Speed=1.2,Position=new(2,3,4),
            ProjectRules="VJ=নদী",BengaliPhraseRules="coffee shop=কফি শপ"}};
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
        Assert.Equal("এই কফি শপ খুলেছে।",restored.Options.ReadText("এই coffee shop খুলেছে।",""));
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

    [Theory]
    [InlineData("coffee shop=missing")]
    [InlineData("coffee shop=কফি শপ\ncoffee shop=অন্য দোকান")]
    public void InvalidPhraseReadingsCannotEnterScriptBackup(string invalid)
    {
        new ProjectStore(db).Activate(project with {Options=project.Options with {BengaliPhraseRules=invalid}});
        Assert.Throws<IOException>(()=>ScriptBackup.Capture(db,project.Id));
        Assert.False(File.Exists(Archive));
    }

    [Fact]
    public void PartiallyRenderedBookRetainsLockPositionDraftAndActiveBook()
    {
        var store=new ProductionStore(db,"book");
        var book=store.Active;
        var rows=new Chapter[]{new("নদী",project.Script,"swara",null,project.Takes[1],true),new("Next","Unfinished")};
        store.Save(book.Key,[],rows);
        db.Put("section/"+book.Key,"1");
        ScriptBackup.CaptureProduction(db,book,"book").Write(Archive,default);
        Assert.Throws<IOException>(()=>ScriptBackup.Read(Archive,default));
        Assert.Throws<IOException>(()=>ScriptBackup.Read(Archive,default,"podcast"));
        foreach(var ending in new[]{" · Restored"," · Restored 2"})
        {
            using var pending=ScriptBackup.Read(Archive,default,"book");
            var added=pending.CommitProduction(db,default);
            Assert.Equal(book.Name+ending,added.Name);
            Assert.Equal(book,store.Active);
            Assert.Equal("1",db.Get("section/"+added.Key));
            var copy=store.Read(added.Key);
            files.Add(db.Items.Find(copy[0].Clip!)!.FileName);
            Assert.NotEqual(rows[0].Clip,copy[0].Clip);
            Assert.Equal(rows[0] with {Clip=copy[0].Clip},copy[0]);
            Assert.Equal(rows[1],copy[1]);
            Assert.Null(ProductionAudio.Find(db,added.Key,copy,false));
        }
        Assert.Equal(rows,store.Read(book.Key));
    }

    [Theory]
    [InlineData("book")]
    [InlineData("podcast")]
    public void VerifyProductionMasterOrderAndRestoredLookup(string kind)
    {
        bool episode=kind=="podcast";
        var store=new ProductionStore(db,kind);
        var p=store.Active;
        var rows=project.Takes.Take(2).Select(id=>new Chapter("Host",project.Script,"swara",null,id)).ToArray();
        store.Save(p.Key,[],rows);
        var mix=new Item{Kind=episode?"podcast":"audiobook",Title=p.Name,Voice="Mono"};
        files.Add(mix.FileName);
        using(var wav=new WaveFileWriter(mix.FileName,new WaveFormat(22050,16,1)))
            foreach(short value in new short[]{240,480})
                wav.WriteSamples(Enumerable.Repeat(value,35041).ToArray(),0,35041);
        ProductionAudio.Save(db,store,p.Key,rows,mix,Media.Scan(mix.FileName));
        ScriptBackup.CaptureProduction(db,p,kind).Write(Archive,default);
        using var pending=ScriptBackup.Read(Archive,default,kind);
        var added=pending.CommitProduction(db,default);
        var copy=store.Read(added.Key);
        var master=ProductionAudio.Find(db,added.Key,copy,episode)!;
        files.AddRange(copy.Select(c=>db.Items.Find(c.Clip!)!.FileName));
        files.Add(master.FileName);
        Assert.NotEqual(mix.Id,master.Id);
        Assert.Equal(added.Name,master.Title);
        string label=episode?" (saved episode)":" (saved book)";
        Assert.Equal(added.Name+label,Assert.Single(new ProjectStore(db).Usage(master.Id)));
        Assert.Equal(p.Name+label,Assert.Single(new ProjectStore(db).Usage(mix.Id)));
        Assert.Equal(Media.Scan(mix.FileName).PcmHash,Media.Scan(master.FileName).PcmHash);
        Assert.Null(ProductionAudio.Find(db,added.Key,copy.Reverse().ToArray(),episode));
        var reversed=rows.Reverse().ToArray();
        store.Save(p.Key,rows,reversed);
        Assert.Equal(p.Name+label,Assert.Single(new ProjectStore(db).Usage(mix.Id)));
        Assert.Throws<IOException>(()=>ScriptBackup.CaptureProduction(db,p,kind));
        db.Put(ProductionAudio.Key(p.Key),"");
        Assert.Empty(new ProjectStore(db).Usage(mix.Id));
        var stale=new ProductionAudio(mix.Id,ProductionAudio.Order(reversed),Media.Scan(mix.FileName).PcmHash);
        db.Put(ProductionAudio.Key(p.Key),System.Text.Json.JsonSerializer.Serialize(stale));
        var next=Path.Combine(folder,"mismatch.vjb");
        Assert.Throws<IOException>(()=>ScriptBackup.CaptureProduction(db,p,kind).Write(next,default));
        Assert.False(File.Exists(next));
        store.Save(p.Key,reversed,[rows[0] with {Profile="private"}]);
        Assert.Throws<IOException>(()=>ScriptBackup.CaptureProduction(db,p,kind));
    }

    [Fact]
    public void EpisodeBackupIncludesInterTurnSilenceWithoutChangingSourceRecordings()
    {
        var store=new ProductionStore(db,"podcast");
        var episode=store.Active;
        var rows=project.Takes.Take(2).Select(id=>new Chapter("Speaker",project.Script,"swara",Clip:id)).ToArray();
        var original=ProductionAudio.Order(rows);
        rows[1]=rows[1] with {PauseAfterMs=2000};
        Assert.Equal(original,ProductionAudio.Order(rows));
        rows[0]=rows[0] with {PauseAfterMs=350};
        Assert.NotEqual(original,ProductionAudio.Order(rows));
        Assert.Equal(350,rows[0].Edit("Other",project.Script,"swara_m",null).PauseAfterMs);
        store.Save(episode.Key,[],rows);
        var mix=new Item{Kind="podcast",Title=episode.Name,Voice="Mono"};
        files.Add(mix.FileName);
        Sequence.Assemble(rows.Select(c=>new Segment(db.Items.Find(c.Clip!)!.FileName,
            PauseAfterMs:c.PauseAfterMs)),mix.FileName,default);
        using(var file=new WaveFileReader(mix.FileName))
            Assert.Equal(2L*(35041*2+7717),file.Length);
        var scan=Media.Scan(mix.FileName);
        ProductionAudio.Save(db,store,episode.Key,rows,mix,scan);
        ScriptBackup.CaptureProduction(db,episode,"podcast").Write(Archive,default);
        using var pending=ScriptBackup.Read(Archive,default,"podcast");
        var added=pending.CommitProduction(db,default);
        var copy=store.Read(added.Key);
        files.AddRange(copy.Select(c=>db.Items.Find(c.Clip!)!.FileName));
        var restored=ProductionAudio.Find(db,added.Key,copy,true)!;
        files.Add(restored.FileName);
        Assert.Equal(scan.PcmHash,Media.Scan(restored.FileName).PcmHash);
        Assert.Equal(new[]{350,2000},copy.Select(c=>c.PauseAfterMs));
        // An otherwise valid receipt with a stale master must not verify.
        var edited=new[]{rows[0] with {PauseAfterMs=500},rows[1]};
        store.Save(episode.Key,rows,edited);
        var mismatched=new ProductionAudio(mix.Id,ProductionAudio.Order(edited),scan.PcmHash);
        db.Put(ProductionAudio.Key(episode.Key),System.Text.Json.JsonSerializer.Serialize(mismatched));
        var bad=Path.Combine(folder,"stale.vjb");
        Assert.Throws<IOException>(()=>ScriptBackup.CaptureProduction(db,episode,"podcast").Write(bad,default));
        Assert.False(File.Exists(bad));
    }

    [Fact]
    public void ProductionRestoreRollsBackIndexAndMissingRecordingOnDatabaseFailure()
    {
        var store=new ProductionStore(db,"podcast");
        store.Create("Episode two");
        var episode=store.Active;
        store.Save(episode.Key,[],[new("Host",project.Script,"swara",null,project.Takes[0])]);
        var before=store.All();
        ScriptBackup.CaptureProduction(db,episode,"podcast").Write(Archive,default);
        db.Database.ExecuteSqlRaw("CREATE TRIGGER block_project BEFORE UPDATE ON Preferences BEGIN SELECT RAISE(ABORT, 'isolated test'); END");
        using(var pending=ScriptBackup.Read(Archive,default,"podcast"))
            Assert.Throws<DbUpdateException>(()=>pending.CommitProduction(db,default));
        db.SaveChanges();
        Assert.Equal(before,store.All());
        Assert.Equal(episode,store.Active);
        Assert.Equal(3,db.Items.Count());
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
