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
    public void MixedShortcutChecksTheChosenPacksAndKeepsMmsTerms()
    {
        var mixed = SignatureSession.Detect("নদী River");
        static bool Pair(string key) => key is "swara" or "en";
        static bool Mms(string key) => key is "bn" or "en";
        Assert.Equal("bilingual", SignatureSession.MixedChoice(mixed,"en",false,false,Pair));
        Assert.Equal("bilingual", SignatureSession.MixedChoice(mixed,"auto",false,false,_=>true));
        Assert.Equal("auto", SignatureSession.MixedChoice(mixed,"en",false,true,Mms));
        Assert.Null(SignatureSession.MixedChoice(mixed,"en",false,false,Mms));
        Assert.Null(SignatureSession.MixedChoice(mixed,"en",false,true,key=>key=="en"));
        Assert.Null(SignatureSession.MixedChoice(mixed,"auto",false,true,_=>true));
        Assert.Null(SignatureSession.MixedChoice(mixed,"bn",true,true,_=>true));
        Assert.Null(SignatureSession.MixedChoice(mixed,"en",false,true,Pair,true));
        Assert.Null(SignatureSession.MixedChoice(mixed,"bilingual",false,false,Pair));
        Assert.Null(SignatureSession.MixedChoice(ScriptLanguage.Other,"en",false,true,Pair));
    }
    [Fact]
    public void LocalMixedNarrationNeedsBothPacksAndAnOriginalVoice()
    {
        const string text="আজকের project update Windows 11-এ save করেছি।";
        SpeechState State(Func<string,bool> has, bool reference=false) =>
            SignatureSession.Status(text,"bilingual",true,false,reference,has,false);
        Assert.Equal(SpeechState.Ready, State(k=>k is "swara" or "en"));
        Assert.Equal(SpeechState.MissingPack, State(k=>k=="en"));
        Assert.Equal(SpeechState.MissingPack, State(k=>k=="swara"));
        Assert.Equal(SpeechState.ChooseVoice, State(_=>true,true));
        Assert.Equal(SpeechState.Terms, SignatureSession.Status(text,"auto",true,false,false,_=>true,false));
        var voice=LocalVoice.Get("bilingual")!;
        Assert.Equal("en",voice.PackToReview(k=>k=="swara"));
        Assert.Equal("swara",voice.PackToReview(k=>k=="en"));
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
    async Task<(VoiceSet Set,VoiceCard Card,byte[] Audio)> Conditioned()
    {
        var path=Path.Combine(folder,"voice.wav");
        using(var writer=new WaveFileWriter(path,new WaveFormat(22050,1)))
        {
            var data=Enumerable.Range(0,66150).Select(i=>(short)(6200*Math.Sin(2*Math.PI*i*251/22050))).ToArray();
            writer.WriteSamples(data,0,data.Length);
        }
        using var source=await PrivateAudio.Prepare(path,default);
        var set=store.UpdateRights(Complete(source),grant with {Purposes=Conditioning.Use});
        return (set,new VoiceCard(Guid.NewGuid().ToString("N"),set.Id,set.Revision,[set.Clips.Single().Id],
            "সকালের গান","Private test","Sylheti","review","swara",DateTime.UtcNow),File.ReadAllBytes(path));
    }
    [Fact]
    public async Task RegionInventoryCountsDistinctReadyClipsAndCurrentGrantsOnly()
    {
        var (raw,_,_)=await Conditioned();
        var source=raw with {Language="Bengali",Varieties="সিলেটি, Sylheti",
            Rights=grant with {Purposes=VoiceUse.Adaptation},Locations=["Sylhet / Sylhet","Sylhet / Sunamganj"]};
        var copy=source with {Id=Guid.NewGuid(),Language="Mixed",Review="Reviewed by a native speaker",
            Clips=[source.Clips.Single() with {Transcript="সকালের পাঠ"}]};
        var lost=source with {Id=Guid.NewGuid()};
        VoiceSet[] rows=[source,copy,lost,source with {Archived=true},source with {Language="English"},
            source with {Step=2},source with {Rights=grant},source with {Rights=source.Rights with {Withdrawn=DateTime.UtcNow}},
            source with {Locations=["Sylhet / Unknown"]},source with {Locations=["Dhaka / Dhaka"]}];
        RegionalCoverage Count(string district,string term)=>RegionalCoverage.Measure(rows,
            new HashSet<Guid>{lost.Id},today,"Sylhet",district,term);
        var expected=new RegionalCoverage(2,1,3,1,1,1);
        Assert.Equal(expected,Count("All districts","সিলেটি"));
        Assert.Equal(expected,Count("Sylhet","SYLHETI"));
        Assert.Equal(expected,Count("Sunamganj",""));
        Assert.Equal(0,Count("Sylhet","অন্য").Clips);
        Assert.Throws<IOException>(()=>Count("Dhaka",""));
        today=today.AddDays(1);
        Assert.Equal(0,Count("All districts","").Sets);
    }

    [Fact]
    public async Task PrivateSearchMetadataAndFavoritesSurviveReloadWithoutChangingRights()
    {
        var (set,card,audio)=await Conditioned();
        store.SaveVoice(card,audio);
        var before=Assert.Single(store.Profiles());
        store.EditVoice(before,"সকালের পাঠ","River narration",true,"সিলেটি","Story, নদী, STORY;River bank");
        Assert.Throws<IOException>(()=>store.EditVoice(before,"Stale","",false));
        var cold=new DatasetStore(Db,()=>today);
        var saved=Assert.Single(cold.Profiles());
        Assert.Equal(new[]{"Story","নদী","River bank"},saved.Card.TagList());
        Assert.True(saved.Card.Matches("পাঠ RIVER সিলেটি",true,"story"));
        Assert.True(saved.Card.Matches("Bengali Tiny Swara",false,"নদী"));
        Assert.False(saved.Card.Matches("পাঠ",false,"River"));
        Assert.False(saved.Card.Matches("অন্য",true,null));
        Assert.Equal(card.Permit,saved.Card.Permit);
        Assert.Equal(audio,cold.LoadPreview(saved.Card));
        Assert.Throws<IOException>(()=>cold.EditVoice(saved," ","",true));
        Assert.Throws<IOException>(()=>cold.EditVoice(saved,"River","",true,tags:new string('a',301)));
        cold.EditVoice(saved,saved.Card.Name,saved.Card.Description,false);
        saved=Assert.Single(cold.Profiles());
        Assert.False(saved.Card.Matches("",true,null));
        Assert.True(saved.Card.Matches("সিলেটি",false,"নদী"));
        cold.UpdateRights(set,set.Rights,true);
        Assert.Throws<IOException>(()=>cold.LoadPreview(saved.Card));
    }

    [Fact]
    public async Task ProtectedProfilePersistsAndSharesWithdrawal()
    {
        var (set,card,audio)=await Conditioned();
        store.SaveVoice(card,audio);
        var cold=new DatasetStore(Db,()=>today);
        var entry=Assert.Single(cold.Profiles());
        Assert.Equal(card.Name,entry.Card.Name);
        Assert.Equal(card.Tags,entry.Card.Tags);
        Assert.Equal(card.Variety,entry.Card.Variety);
        Assert.Equal(card.Engine,entry.Card.Engine);
        Assert.Equal(card.Samples,entry.Card.Samples);
        Assert.Equal(audio,cold.LoadPreview(entry.Card));
        using var db=new Library(Db);
        Assert.Equal(0,db.Database.SqlQueryRaw<int>("SELECT count(*) AS Value FROM VoiceProfiles WHERE substr(Preview,1,4)=x'52494646'").Single());
        cold.EditVoice(entry,"New name","Edited",true);
        Assert.Throws<IOException>(()=>cold.DeleteVoice(entry));
        entry=Assert.Single(cold.Profiles());
        Assert.True(entry.Card.Favorite);
        Assert.Equal("New name",entry.Card.Name);
        Assert.Equal("Edited",entry.Card.Description);
        var dependency=cold.Dependencies(set);
        Assert.Equal(1,dependency.Profiles);
        Assert.Throws<IOException>(()=>cold.Delete(set,dependency));
        var copy=cold.Duplicate(set);
        cold.UpdateRights(copy,copy.Rights,true);
        Assert.Throws<IOException>(()=>cold.LoadPreview(card));
        Assert.Throws<IOException>(()=>cold.CheckPermit(card.Permit,card.Id));
        Assert.Throws<IOException>(()=>cold.AcceptVoice(card));
        cold.DeleteVoice(entry);
        Assert.Empty(cold.Profiles());
    }
    [Fact]
    public async Task PrivateStagingPinsRevisionAndDoesNotPublishAudio()
    {
        var (set,card,audio)=await Conditioned();
        string path;
        using(var stage=new AudioStage())
        {
            await Conditioning.Prepare(store,card,stage,"বাংলা","swara",1,100,default);
            path=stage.Sample(set.Clips[0].Id);
            Assert.True(File.Exists(path));
            Assert.Throws<IOException>(()=>Conditioning.Validate(set,card with {Samples=[card.Samples[0],card.Samples[0]]}));
            store.Save(set with {Description="Updated"},"Edit");
            Assert.Throws<IOException>(()=>store.AcceptVoice(card));
            Assert.Throws<IOException>(()=>store.SaveVoice(card,audio));
        }
        Assert.False(File.Exists(path));
        Assert.Empty(store.Profiles());
    }
    [Fact]
    public async Task ExpirationAndDeletionStopLoadedProfiles()
    {
        var (set,card,audio)=await Conditioned();
        store.SaveVoice(card,audio);
        var entry=Assert.Single(store.Profiles());
        today=today.AddDays(1);
        Assert.Throws<IOException>(()=>store.LoadPreview(card));
        Assert.Throws<IOException>(()=>store.AcceptVoice(card,card.Id));
        today=today.AddDays(-1);
        store.DeleteVoice(entry);
        Assert.Throws<IOException>(()=>store.AcceptVoice(card,card.Id));
        store.UpdateRights(set,grant);
        Assert.Throws<IOException>(()=>store.Authorize(card.Dataset,Conditioning.Use));
    }
    [Fact]
    public async Task ProfileRequiresExactPurposeSetAndCompatibleSource()
    {
        var (set,card,audio)=await Conditioned();
        var session=new CloneSession {Source=set,Approved=card.Permit,Name="Fixture",Tags="Reading",Selected=[card.Samples[0]]};
        Assert.Equal(card.Samples,session.Card().Samples);
        Assert.True(CloneSession.Compatible("swara_mix",key=>key is "tone" or "swara" or "en"));
        Assert.False(CloneSession.Compatible("swara_mix",key=>key is "swara" or "tone"));
        Assert.False(CloneSession.Compatible("bn",_=>true));
        Assert.False(CloneSession.Compatible("swara",key=>key=="swara"));
        Assert.False(Conditioning.Eligible(set.Clips[0] with {Seconds=1.99}));
        Assert.False(Conditioning.Eligible(set.Clips[0] with {Seconds=25.01}));
        Assert.Throws<IOException>(()=>store.Authorize(set.Id,Conditioning.Use|VoiceUse.Redistribution));
        var changed=store.UpdateRights(set,grant with {Purposes=VoiceUse.Conversion});
        Assert.Throws<IOException>(()=>store.SaveVoice(card,audio));
        Assert.Throws<IOException>(()=>store.Authorize(changed.Id,Conditioning.Use));
        Assert.Empty(store.Profiles());
    }
}
