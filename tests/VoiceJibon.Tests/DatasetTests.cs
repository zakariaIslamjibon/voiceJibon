using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Data.Sqlite;
using NAudio.Wave;
using Xunit;

namespace VoiceJibon;

public sealed class DatasetTests : IDisposable
{
    readonly string folder=Directory.CreateTempSubdirectory("vj-sets-").FullName;
    string Db=>Path.Combine(folder,"library.db");
    DateOnly today=new(2026,12,24);
    readonly DatasetStore store;
    readonly VoiceRights grant=new(){Owner="Authorized speaker",Speaker="Speaker A",Source="Studio",
        Evidence="Local record 1",Confirmed=true,Granted=new(2026,12,20),Expires=new(2026,12,24),Purposes=VoiceUse.Synthesis};
    public DatasetTests()
    {
        using(var old=new Library(Db))
        {
            old.GetService<IMigrator>().Migrate("20261220000100_Library");
            old.Put("draft","ফেরার পথে");
            old.Items.Add(new(){Title="Existing take"});old.SaveChanges();
        }
        using var db=new Library(Db);
        db.Database.Migrate();
        store=new(Db,()=>today);
    }
    public void Dispose()
    {
        using var c=new SqliteConnection(new SqliteConnectionStringBuilder{DataSource=Db}.ToString());
        SqliteConnection.ClearPool(c);
        using var direct=new SqliteConnection(new SqliteConnectionStringBuilder{DataSource=Db,ForeignKeys=true,DefaultTimeout=5}.ToString());
        SqliteConnection.ClearPool(direct);
        Directory.Delete(folder,true);
    }
    string Wave(int hz=250)
    {
        var path=Path.Combine(folder,$"স্বর-{hz}.wav");
        using var writer=new WaveFileWriter(path,new WaveFormat(22050,1));
        var data=Enumerable.Range(0,22050).Select(i=>(short)(7000*Math.Sin(2*Math.PI*i*hz/22050))).ToArray();
        writer.WriteSamples(data,0,data.Length);
        return path;
    }
    VoiceSet Draft()=>store.UpdateRights(store.Create("সিলেটের সকাল"),grant);
    VoiceSet Complete(PrivateAudio file)
    {
        var set=store.Import(Draft(),[file],default);
        return store.Save(set with {Step=0},"Saved");
    }
    [Fact]
    public async Task MigrationDraftUnicodeRevisionAndPlayback()
    {
        var draft=Draft();
        var v=store.Save(draft with {Step=3,Varieties="সিলেটি, বাংলা",Locations=["Sylhet / Sylhet","Dhaka / Dhaka"]},"Draft saved");
        var restarted=new DatasetStore(Db,()=>today);
        Assert.Equal(3,restarted.Get(v.Id).Step);
        Assert.Equal("সিলেটের সকাল",restarted.Get(v.Id).Name);
        Assert.Throws<IOException>(()=>store.Save(draft,"Stale"));
        var path=Wave();
        var original=File.ReadAllBytes(path);
        using var wav=await PrivateAudio.Prepare(path,default);
        var added=restarted.Import(v,[wav],default);
        var doc=store.Save(added with {Step=0,Clips=[added.Clips[0] with {Transcript="আজ ২১ ফেব্রুয়ারি।"}]},"Transcript");
        var reopened=restarted.Get(doc.Id);
        Assert.Equal("আজ ২১ ফেব্রুয়ারি।",reopened.Clips.Single().Transcript);
        Assert.Equal("",store.History(doc.Id)[1].Value.Clips[0].Transcript);
        Assert.Equal(5,store.History(doc.Id).Select(x=>x.Value.Revision).Distinct().Count());
        using var reader=store.Open(reopened,reopened.Clips[0].Id);
        Assert.Equal(wav.Info.Digest,PrivateAudio.Digest(reader,default));
        Assert.Equal(original,File.ReadAllBytes(path));
        using var old=new Library(Db);
        Assert.Equal("ফেরার পথে",old.Get("draft"));
        Assert.Equal("Existing take",old.Items.Single().Title);
        Assert.Empty(old.Database.GetPendingMigrations());
    }
    [Fact]
    public async Task NoImplicitAuthorizationAndNoLatePublication()
    {
        using var file=await PrivateAudio.Prepare(Wave(),default);
        var none=store.Create();
        Assert.Throws<IOException>(()=>store.Import(none,[file],default));
        var set=Complete(file);
        foreach(var purpose in Enum.GetValues<VoiceUse>().Where(x=>x!=VoiceUse.Synthesis))
            Assert.Throws<IOException>(()=>store.Authorize(set.Id,purpose));
        Assert.Throws<IOException>(()=>store.Authorize(set.Id,VoiceUse.Commercial|VoiceUse.Synthesis));
        var permit=store.Authorize(set.Id,VoiceUse.Synthesis);
        var accepted=false;
        store.Accept(permit,(_,_)=>accepted=true);
        Assert.True(accepted);
        today=today.AddDays(1);
        Assert.Throws<IOException>(()=>store.Accept(permit,(_,_)=>Assert.Fail()));
        Assert.Throws<IOException>(()=>store.Import(set,[file],default));
        Assert.Throws<IOException>(()=>store.Open(set,set.Clips[0].Id));
        Assert.Equal("Expired",set.Rights.Status(today));
    }
    [Fact]
    public async Task WithdrawalInvalidatesAllCopiesAndOldRevisions()
    {
        using var file=await PrivateAudio.Prepare(Wave(),default);
        var set=Complete(file);
        var duplicate=store.Duplicate(set);
        var old=store.Authorize(duplicate.Id,VoiceUse.Synthesis);
        var revoked=store.UpdateRights(set,grant,true);
        Assert.Throws<IOException>(()=>store.Accept(old,(_,_)=>Assert.Fail()));
        Assert.Throws<IOException>(()=>store.Authorize(duplicate.Id,VoiceUse.Synthesis));
        Assert.Throws<IOException>(()=>store.UpdateRights(revoked,grant));
        Assert.Throws<IOException>(()=>store.Import(set,[file],default));
        Assert.Equal("Withdrawn",store.Get(duplicate.Id).Rights.Status(today));
        Assert.Equal("Current",store.History(duplicate.Id)[1].Value.Rights.Status(today));
    }
    [Fact]
    public async Task SharedHistoryRemovalReplaceArchiveAndFinalPurge()
    {
        using var first=await PrivateAudio.Prepare(Wave(),default);
        using var second=await PrivateAudio.Prepare(Wave(400),default);
        var set=Complete(first);
        var preview=store.Dependencies(set);
        var copy=store.Duplicate(set);
        Assert.Throws<IOException>(()=>store.Delete(set,preview));
        var changed=store.Import(set,[second],default,first.Info.Id);
        var empty=store.RemoveClip(changed,first.Info.Id);
        var info=store.Dependencies(empty);
        Assert.Equal(1,info.Shared);
        Assert.True(info.Removable>0);
        store.Delete(empty,info);
        using(var wave=store.Open(copy,first.Info.Id)) Assert.True(wave.Length>0);
        var archived=store.Archive(copy);
        Assert.Throws<IOException>(()=>store.Authorize(archived.Id,VoiceUse.Synthesis));
        var restored=store.Archive(archived);
        store.Delete(restored,store.Dependencies(restored));
        Assert.Empty(store.List());
        using var db=new Library(Db);
        Assert.Equal(0,db.Database.SqlQueryRaw<int>("SELECT count(*) AS Value FROM DatasetMedia").Single());
    }
    [Fact]
    public async Task MissingBlobAndCorruptionRequireAnExactMatch()
    {
        using var file=await PrivateAudio.Prepare(Wave(),default);
        using var wrong=await PrivateAudio.Prepare(Wave(301),default);
        var set=Complete(file);
        using var db=new Library(Db);
        db.Database.ExecuteSqlRaw("UPDATE DatasetMedia SET Audio=zeroblob(length(Audio))");
        Assert.ThrowsAny<Exception>(()=>store.Open(set,file.Info.Id));
        Assert.Equal(file.Info.Id,Assert.Single(store.Inspect(set)));
        Assert.Throws<IOException>(()=>store.Authorize(set.Id,VoiceUse.Synthesis));
        db.Database.ExecuteSqlRaw("DELETE FROM DatasetMedia");
        Assert.Single(store.Missing(set));
        Assert.Throws<IOException>(()=>store.Authorize(set.Id,VoiceUse.Synthesis));
        Assert.Throws<IOException>(()=>store.Import(set,[wrong],default,file.Info.Id,true));
        var recovered=store.Import(set,[file],default,file.Info.Id,true);
        Assert.Empty(store.Missing(recovered));
        using var reader=store.Open(recovered,file.Info.Id);
        Assert.Equal(file.Info.Digest,PrivateAudio.Digest(reader,default));
    }
    [Fact]
    public async Task FailedBatchAndInterruptedResultRollBack()
    {
        var set=Draft();
        var path=Wave();
        using var file=await PrivateAudio.Prepare(path,default);
        using var other=await PrivateAudio.Prepare(path,default);
        Assert.Throws<IOException>(()=>store.Import(set,[file,other],default));
        Assert.Empty(store.Get(set.Id).Clips);
        Assert.ThrowsAny<OperationCanceledException>(()=>store.Import(set,[file],new(true)));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>PrivateAudio.Prepare(path,new(true)));
        File.WriteAllText(path,"broken recording");
        await Assert.ThrowsAsync<IOException>(()=>PrivateAudio.Prepare(path,default));
        var doc=Complete(file);
        var permit=store.Authorize(doc.Id,VoiceUse.Synthesis);
        Assert.Throws<IOException>(()=>store.Accept(permit,(c,t)=>{
            using var cmd=c.CreateCommand();cmd.Transaction=t;cmd.CommandText="DELETE FROM DatasetMedia";cmd.ExecuteNonQuery();
            throw new IOException("Simulated interruption");
        }));
        Assert.Empty(new DatasetStore(Db).Missing(doc));
    }
    [Fact]
    public async Task MeasuredChecksAreIndependentOfTheOptionalProfile()
    {
        using var file=await PrivateAudio.Prepare(Wave(),default);
        Assert.Equal("Ready",file.Info.Check(RecordingPolicy.General).State);
        Assert.Equal("Needs attention",file.Info.Check(RecordingPolicy.MultiTake).State);
        using var quiet=await PrivateAudio.Prepare(Wave(0),default);
        Assert.Equal(1,quiet.Info.Quiet);
        Assert.Equal("Replace recording",quiet.Info.Check(RecordingPolicy.General).State);
        Assert.False((grant with {Evidence=""}).Allows(VoiceUse.Synthesis,today));
        Assert.False((grant with {Granted=today.AddDays(1)}).Allows(VoiceUse.Synthesis,today));
    }
    [Fact]
    public void InterruptedStageCleanupPreservesActiveLeasesAndUnrelatedFiles()
    {
        var abandoned=Directory.CreateDirectory(Path.Combine(folder,Guid.NewGuid().ToString("N"))).FullName;
        var audio=Path.Combine(abandoned,"normalized.wav");
        var marker=Path.Combine(abandoned,"active");
        File.WriteAllText(audio,"incomplete");
        using(var held=File.Create(marker))
        {
            AudioStage.Recover(folder);
            Assert.True(File.Exists(audio));
        }
        AudioStage.Recover(folder);
        Assert.False(Directory.Exists(abandoned));
        Assert.True(File.Exists(Db));
    }
    [Fact]
    public void MixedShortcutRequiresBothPacksAndTerms()
    {
        var mixed=SignatureSession.Detect("নদী River");
        Assert.True(SignatureSession.CanSwitchToMixed(mixed,"en",false,true,_=>true));
        Assert.False(SignatureSession.CanSwitchToMixed(mixed,"en",false,false,_=>true));
        Assert.False(SignatureSession.CanSwitchToMixed(mixed,"en",false,true,key=>key=="en"));
        Assert.False(SignatureSession.CanSwitchToMixed(mixed,"auto",false,true,_=>true));
        Assert.False(SignatureSession.CanSwitchToMixed(mixed,"bn",true,true,_=>true));
    }
    [Fact]
    public async Task LibrarySearchFiltersSortingAndStorage()
    {
        using var file=await PrivateAudio.Prepare(Wave(),default);
        var complete=Complete(file);
        var archived=store.Archive(store.Create("Archived"));
        var draft=store.Create("New collection");
        var list=new DatasetSession(store);
        (list.Library,list.Unavailable)=list.Load();
        Assert.Empty(list.Unavailable);
        Assert.Equal(2,list.Results().Count());
        list.Query="সিলেট";
        Assert.Equal(complete.Id,Assert.Single(list.Results()).Id);
        list.Query="speaker a";
        Assert.Equal(complete.Id,Assert.Single(list.Results()).Id);
        list.Query="";
        list.Filter=1;
        Assert.Equal(draft.Id,Assert.Single(list.Results()).Id);
        list.Filter=2;
        Assert.Equal(archived.Id,Assert.Single(list.Results()).Id);
        list.Filter=4;
        list.Sort=2;
        Assert.Equal(file.Info.Bytes,list.Results().First().Storage);
        using var db=new Library(Db);
        db.Database.ExecuteSqlRaw("DELETE FROM DatasetMedia");
        Assert.Contains(complete.Id,list.Load().Unavailable);
    }
    [Fact]
    public void AuthorizationRequiresEvidenceAndPreservesSeparateScopes()
    {
        Assert.False((grant with {Evidence=""}).Allows(VoiceUse.Synthesis,today));
        Assert.False((grant with {Granted=today.AddDays(1)}).Allows(VoiceUse.Synthesis,today));
        Assert.False((grant with {Confirmed=false}).Allows(VoiceUse.Synthesis,today));
        var own=grant with {Owner="My own voice",Evidence="",Purposes=VoiceUse.Commercial|VoiceUse.Conversion};
        Assert.True(own.Allows(VoiceUse.Commercial|VoiceUse.Conversion,today));
        Assert.False(own.Allows(VoiceUse.Adaptation,today));
        Assert.False(own.Allows(VoiceUse.None,today));
    }
}
