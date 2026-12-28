using Microsoft.EntityFrameworkCore;
using NAudio.Wave;
using System.Text.Json;
using Xunit;

namespace VoiceJibon;

public sealed class ProductionTests : IDisposable
{
    [Fact]
    public async Task AReusableBookNeedsTheRecordedPcmAndHonoursCancellation()
    {
        var path=At("master.wav");
        using(var writer=new WaveFileWriter(path,new WaveFormat(22050,1)))
            for(int i=0;i<44100;i++) writer.WriteSample((float)(Math.Sin(i*.1)*.3));
        var digest=Media.Scan(path).PcmHash;
        Assert.True(await AudioRecovery.MatchesWave(path,digest,default));
        Assert.False(await AudioRecovery.MatchesWave(path,"",default));
        Assert.False(await AudioRecovery.MatchesWave(path,new string('0',64),default));
        Assert.False(await AudioRecovery.MatchesWave(At("missing.wav"),digest,default));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>
            AudioRecovery.MatchesWave(path,digest,new CancellationToken(true)));
        using(var damaged=File.OpenWrite(path)) damaged.SetLength(80);
        Assert.False(await AudioRecovery.MatchesWave(path,digest,default));
    }

    [Fact]
    public void SectionExportRejectsReferenceAndMissingRecordings()
    {
        using var db=new Library(At("test.db"));
        db.Database.Migrate();
        var original=new Item{Kind="reference",Voice="en",Script="Test"};
        db.Items.Add(original);
        db.SaveChanges();
        db.Put(AudioRecovery.Key(original),new string('a',64));
        var row=new Chapter("Host","Test",Clip:original.Id);
        Assert.Throws<IOException>(()=>SectionFile.Resolve(db,row,0));
        Assert.Throws<IOException>(()=>SectionFile.Resolve(db,row with{Clip=null},0));
    }

    [Theory]
    [InlineData("book")]
    [InlineData("podcast")]
    public void ASectionAndItsSamplesCommitAsOneUnit(string kind)
    {
        using var db=new Library(At("history.db"));
        db.Database.Migrate();
        var store=new ProductionStore(db,kind);
        var key=store.Active.Key;
        Chapter[] rows=[new("A","First"),new("B","Second")];
        store.Save(key,[],rows);
        var take=new Item{Voice="en",Script="Second"};
        var hash=new string('a',64);
        db.Database.ExecuteSqlRaw("CREATE TRIGGER fail_section BEFORE UPDATE ON Preferences BEGIN SELECT RAISE(ABORT,'interrupted'); END;");
        Assert.Throws<DbUpdateException>(()=>store.SaveSection(key,rows,1,take,"Settings",hash));
        db.SaveChanges();
        Assert.Empty(db.Items);
        Assert.Empty(db.Get(AudioRecovery.Key(take)));
        Assert.Equal(rows,store.Read(key));
        db.Database.ExecuteSqlRaw("DROP TRIGGER fail_section");
        var saved=store.SaveSection(key,rows,1,take,"Settings",hash);
        Assert.Equal(take.Id,saved[1].Clip);
        Assert.Equal(hash,db.Get(AudioRecovery.Key(take)));
        var late=new Item{Voice="en",Script="First"};
        Assert.Throws<IOException>(()=>store.SaveSection(key,rows,0,late,"Earlier",hash));
        Assert.Equal(saved,store.Read(key));
        Assert.Equal(2,db.Items.Count());
        Assert.Equal("Earlier",db.Get("take-"+late.Id));
    }

    [Theory]
    [InlineData("book")]
    [InlineData("podcast")]
    public void SwitchingProductionsPreservesPriorTurnAndAssembly(string kind)
    {
        using var db=new Library(At("switched.db"));
        db.Database.Migrate();
        var store=new ProductionStore(db,kind);
        var key=store.Active.Key;
        var rows=new[]{"Opening","Middle","Ending"}.Select(t=>new Chapter(t,t,Clip:Guid.NewGuid().ToString("N"))).ToArray();
        store.Save(key,[],rows);
        var data=new Media.ScanResult([.5f],3,.13,0,null,0,0,.2,new string('b',64),.1,22050);
        var before=new Item{Kind=kind=="book"?"audiobook":"podcast"};
        ProductionAudio.Save(db,store,key,rows,before,data);
        var receipt=db.Get(ProductionAudio.Key(key));
        store.Create("Another project",true);
        var next=store.Active.Key;
        var late=new Item{Voice="en",Script="Middle"};
        Assert.Throws<IOException>(()=>store.SaveSection(key,rows,1,late,"Late",data.PcmHash));
        Assert.Equal("Late",db.Get("take-"+late.Id));
        Assert.Equal(data.PcmHash,db.Get(AudioRecovery.Key(late)));
        Assert.Throws<IOException>(()=>ProductionAudio.Save(db,store,key,rows,new Item{Kind=before.Kind},data));
        Assert.Equal(receipt,db.Get(ProductionAudio.Key(key)));
        Assert.Empty(db.Get(ProductionAudio.Key(next)));
        Assert.Equal(rows,store.Read(key));
        Assert.Equal(rows,store.Read(next));
        store.Open(key);
        var retry=new Item{Voice="en",Script="Middle"};
        var saved=store.SaveSection(key,rows,1,retry,"Retry",data.PcmHash);
        Assert.Equal(retry.Id,saved[1].Clip);
        Assert.Equal(rows[0],saved[0]);
        Assert.Equal(rows[2],saved[2]);
        Assert.Equal(rows,store.Read(next));
    }

    [Fact]
    public void InterTurnFrameBudgetCarriesRemaindersAndRejectsInvalidDelay()
    {
        long elapsed=0;
        Assert.Equal(0,Sequence.PauseFrames(0,ref elapsed));
        Assert.Equal(3307,Sequence.PauseFrames(150,ref elapsed));
        Assert.Equal(7718,Sequence.PauseFrames(350,ref elapsed));
        Assert.Equal(44100,Sequence.PauseFrames(2000,ref elapsed));
        Assert.Throws<IOException>(()=>Sequence.PauseFrames(-1,ref elapsed));
        Assert.Throws<IOException>(()=>Sequence.PauseFrames(2001,ref elapsed));
        Assert.Equal(2500,elapsed);
        int total=0;
        for(int i=0;i<500;i++)total+=Sequence.PauseFrames(50,ref elapsed);
        Assert.Equal(551250,total);
    }

    [Fact]
    public void SavedProductionHasSignalWarningsAndRejectsSilentOrStaleAudio()
    {
        using var db=new Library(At("audio.db"));
        db.Database.Migrate();
        var store=new ProductionStore(db,"book");
        var key=store.Active.Key;
        Chapter[] sections=[new("A","First",Clip:Guid.NewGuid().ToString("N")),
            new("B","Second",Clip:Guid.NewGuid().ToString("N"))];
        store.Save(key,[],sections);
        var mix=new Item{Kind="audiobook"};
        var normal=new Media.ScanResult([.7f],4,.1,0,null,0,0,.25,new string('a',64),.1,22050);
        var concern=normal with {LongestPause=3.5,NearFullSamples=10,Rms=.009};
        Assert.Equal("Signal checked",ProductionAudio.Report(normal));
        var report=ProductionAudio.Report(concern);
        Assert.Contains("long pause",report);
        Assert.Contains("low level",report);
        Assert.Contains("near-full",report);
        Assert.Throws<IOException>(()=>ProductionAudio.Save(db,store,key,sections,mix,normal with {Rms=0}));
        Assert.Throws<IOException>(()=>ProductionAudio.Save(db,store,key,sections.Reverse().ToArray(),mix,normal));
        Assert.Empty(db.Items);
        Assert.Empty(db.Get(ProductionAudio.Key(key)));
        Assert.Equal(ProductionAudio.Order(sections),ProductionAudio.Order([sections[0] with {Locked=true},sections[1]]));
        Assert.NotEqual(ProductionAudio.Order(sections),ProductionAudio.Order([sections[1],sections[0]]));
        Assert.Empty(ProductionAudio.Order([new Chapter("Unfinished","Later")]));
        ProductionAudio.Save(db,store,key,sections,mix,concern);
        Assert.Equal(report,db.Get("take-"+mix.Id));
        Assert.DoesNotContain("Second",db.Get(ProductionAudio.Key(key)));
        Assert.Null(ProductionAudio.Find(db,key,sections,false));
        db.Put(ProductionAudio.Key(key),"{");
        Assert.Null(ProductionAudio.Find(db,key,sections,false));
    }

    [Fact]
    public void MixedDialogueUsesBothLocalPacksWithoutChangingStoredAssignments()
    {
        const string words="আজকের project update Windows 11-এ save করেছি।";
        var turns=Chapter.Import("","সঞ্চালক: "+words+"\rঅতিথি: ধন্যবাদ।\r\nHost: Welcome home!",true);
        Assert.Equal(["bilingual","swara","en"],turns.Select(t=>t.Voice).ToArray());
        Assert.Equal("সঞ্চালক",turns[0].Title);
        Assert.Equal(words,turns[0].Text);
        Assert.Equal("bilingual",Chapter.Import("Notes",words,false).Single().Voice);
        var previous=new Chapter("Host",words,"auto",Clip:"saved");
        Assert.Equal(previous,previous.Edit("Host",words,"auto",null));
    }

    [Fact]
    public void SpeakerChangesRespectLanguagesLockedTurnsAndPriorClips()
    {
        Chapter[] turns=[
            new("Host","Welcome.","en",Clip:"a"),
            new("Host","আজকের update।","bilingual",Clip:"b"),
            new("Host","শেষ।","swara",Clip:"c",Locked:true),
            new("Guest","Thank you.","en",Clip:"d")];
        Assert.Throws<IOException>(()=>Chapter.AssignSpeaker(turns,0,""));
        Assert.Equal("b",turns[1].Clip);
        var next=Chapter.AssignSpeaker(turns,1,"");
        Assert.Equal("bilingual",next[0].Voice);
        Assert.Null(next[0].Clip);
        Assert.Equal(turns[1..],next[1..]);
        Assert.Equal("a",turns[0].Clip);
        var switched=Chapter.AssignSpeaker(turns,0,"আজকের=Today");
        Assert.Equal("en",switched[1].Voice);
        Assert.Equal("আজকের update।",switched[1].Text);
        Assert.Throws<IOException>(()=>Chapter.AssignSpeaker([turns[1] with {Profile="reference"}],0,""));
    }

    readonly string dir=Directory.CreateTempSubdirectory().FullName;
    string At(string name)=>Path.Combine(dir,name);
    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(dir,true);
    }

    [Fact]
    public void TrainingProgressReadsLiveWorkerFieldsAndHidesMissingEstimates()
    {
        var live=JsonSerializer.Deserialize<Ticket>("""
            {"id":"test","state":"running","progress":55,
            "training":{"epoch":8,"lastEpoch":14,"phase":"Checking validation audio","seconds":13}}
            """,JsonSerializerOptions.Web)!;
        Assert.Equal("Checking validation audio   ·   Epoch 8 of 14   ·   About 13 s remaining",live.Training!.Label);
        Assert.DoesNotContain("remaining",(live.Training with {Seconds=null}).Label);
        Assert.DoesNotContain("remaining",(live.Training with {Seconds=0}).Label);
        Assert.Null(JsonSerializer.Deserialize<Ticket>("""{"id":"test","state":"done","progress":100}""",
            JsonSerializerOptions.Web)!.Training);
    }

    [Theory]
    [InlineData("speech",true,true)]
    [InlineData("speech",false,false)]
    [InlineData("cloned speech",true,false)]
    [InlineData("reference",true,false)]
    public void FirstRenderAdoptsOnlyMatchingOrdinaryTakeAndMovesRetry(string kind,bool matches,bool attach)
    {
        var path=At("adopt.db");
        const string draft="ভোর।\rNext.";
        var previous=new Item{Kind=kind,Script=matches?draft.ReplaceLineEndings("\n"):"Different."};
        var generated=new Item{Script=draft,Voice="bilingual"};
        string id;
        using(var db=new Library(path))
        {
            db.Database.Migrate();
            var store=new ProjectStore(db);
            store.Save(draft,"bilingual",DraftOptions.Load("") with {Pause=0,ParagraphPause=410});
            db.Items.Add(previous);
            db.Put("draft-take",previous.Id);
            db.Put(PassageRetry.Key(""),PassageRetry.Create("",draft,"bilingual",5,5));
            db.Put(ParagraphProgress.Key(""),"saved");
            id=store.EnsureForRender();
            Assert.Equal(id,store.EnsureForRender());
            Assert.Equal(attach,store.Read(id)!.Selected==previous.Id);
            Assert.Empty(db.Get("draft-take"));
            Assert.Empty(db.Get(PassageRetry.Key("")));
            Assert.NotNull(PassageRetry.Load(db.Get(PassageRetry.Key(id)),id,draft,"bilingual",null));
            Assert.Equal("saved",db.Get(ParagraphProgress.Key(id)));
            Assert.Empty(db.Get(ParagraphProgress.Key("")));
            store.SaveSpeech(generated,"settings",id,(PassageRetry.Key(id),""),"pcm");
        }
        using var reopened=new Library(path);
        var saved=Assert.Single(new ProjectStore(reopened).All());
        Assert.Equal(generated.Id,saved.Selected);
        Assert.Equal(attach?2:1,saved.Takes.Length);
        Assert.Equal(0,saved.Options.Pause);
        Assert.Equal(410,saved.Options.ParagraphPause);
        Assert.Equal("pcm",reopened.Get(AudioRecovery.Key(generated)));
        Assert.Empty(reopened.Get(PassageRetry.Key(id)));
    }

    [Fact]
    public void TiedReadingsSkipTruncatedAndReplacedFilesAndRecheckPermission()
    {
        using var db=new Library(At("ties.db"));
        db.Database.Migrate();
        var time=DateTime.UtcNow;
        var clips=Enumerable.Range(0,4).Select(_=>new Item {Voice="en",Created=time})
            .OrderBy(i=>i.Id,StringComparer.Ordinal).ToArray();
        Directory.CreateDirectory(Path.GetDirectoryName(clips[0].FileName)!);
        try
        {
            db.Items.AddRange(clips);
            foreach(var clip in clips)
                using(var writer=new WaveFileWriter(clip.FileName,new WaveFormat(22050,1)))
                    writer.Write(new byte[1024],0,1024);
            db.Put(AudioRecovery.Key(clips[1]),new string('0',64));
            File.WriteAllBytes(clips[2].FileName,"RIFF"u8.ToArray());
            bool Intact(Item item)=>SavedReading.Intact(db,item);
            var previous=SavedReading.Adjacent(db,clips[3],true,Intact);
            Assert.True(previous.Skipped);
            Assert.Equal(clips[0].Id,previous.Sample?.Id);
            Assert.Equal(clips[3].Id,SavedReading.Adjacent(db,clips[0],false,Intact).Sample?.Id);
            var reference=clips[3];
            Assert.False(db.ReferenceAvailable(reference.Id));
            reference.Kind="reference";
            reference.Voice="Consent confirmed";
            db.SaveChanges();
            Assert.True(db.ReferenceAvailable(reference.Id));
            Assert.Equal(clips[0].Id,SavedReading.Find(db,"en",Intact).Sample?.Id);
            using(var other=new Library(At("ties.db")))
            {
                other.Items.Find(reference.Id)!.Voice="Withdrawn";
                other.SaveChanges();
            }
            Assert.False(db.ReferenceAvailable(reference.Id));
            Assert.False(db.ReferenceAvailable("bad-id"));
        }
        finally {foreach(var clip in clips) File.Delete(clip.FileName);}
    }

    [Fact]
    public void SavedReadingFindsNewestAvailableOriginalForTheRequestedVoice()
    {
        using var db=new Library(At("readings.db"));
        db.Database.Migrate();
        var time=DateTime.UtcNow;
        var first=new Item{Voice="swara",Created=time.AddMinutes(-3)};
        var middle=new Item{Voice="swara",Created=time.AddMinutes(-2)};
        var newest=new Item{Voice="swara",Created=time.AddMinutes(-1)};
        db.Items.AddRange(first,middle,newest,new Item{Voice="swara",Kind="reference"},
            new Item{Voice="swara",Kind="cloned speech"},new Item{Voice="swara_m"});
        db.SaveChanges();
        var latest=SavedReading.Find(db,"swara",_=>true);
        Assert.False(latest.Skipped);
        Assert.Equal(newest.Id,latest.Sample!.Id);
        var fallback=SavedReading.Find(db,"swara",item=>item.Id!=newest.Id);
        Assert.True(fallback.Skipped);
        Assert.Equal(middle.Id,fallback.Sample!.Id);
        var unavailable=SavedReading.Find(db,"swara",_=>false);
        Assert.Null(unavailable.Sample);
        Assert.True(unavailable.Skipped);
        var empty=SavedReading.Find(db,"en",_=>true);
        Assert.Null(empty.Sample);
        Assert.False(empty.Skipped);
    }

    [Fact]
    public void LargeLibraryScansOnlyOriginalMetadataUntilAReadingIsFound()
    {
        using var db=new Library(At("audition.db"));
        db.Database.Migrate();
        var time=DateTime.UtcNow;
        // Equal timestamps force the Id ordering to decide which available take wins.
        const int rows=12000;
        db.Database.ExecuteSqlInterpolated($"""
            WITH RECURSIVE sequence(n) AS (VALUES(1) UNION ALL SELECT n+1 FROM sequence WHERE n<{rows})
            INSERT INTO Items(Id,Kind,Title,Script,Voice,Created)
            SELECT printf('%032x',n),
              CASE n%6 WHEN 0 THEN 'cloned speech' WHEN 1 THEN 'reference' WHEN 2 THEN 'import' ELSE 'speech' END,
              'chapter',printf('%02048d',n), CASE n%6 WHEN 3 THEN 'en' ELSE 'swara' END, {time}
            FROM sequence
            """);
        Assert.Equal(rows,db.Items.Count());
        var visited=0;
        var target=5.ToString("x32");
        var result=SavedReading.Find(db,"swara",item=>{
            Assert.Equal("speech",item.Kind);
            Assert.Equal("swara",item.Voice);
            Assert.Empty(item.Script);
            Assert.Empty(item.Title);
            visited++;
            return item.Id==target;
        });
        Assert.Equal(3999,visited);
        Assert.True(result.Skipped);
        Assert.Equal(target,result.Sample!.Id);
        Assert.Equal("chapter",result.Sample.Title);
        Assert.Equal(2048,result.Sample.Script.Length);
        Assert.Empty(db.ChangeTracker.Entries());
        var adjacent=SavedReading.Adjacent(db,result.Sample,true,item=>item.Id==4.ToString("x32"));
        Assert.Equal(4.ToString("x32"),adjacent.Sample!.Id);
        Assert.Equal(2048,adjacent.Sample.Script.Length);
        using var cancelled=new CancellationTokenSource();
        var inspected=0;
        Assert.Throws<OperationCanceledException>(()=>SavedReading.Find(db,"swara",_=>{
            if(++inspected==30) cancelled.Cancel();
            return inspected==30;
        },cancelled.Token));
        Assert.Equal(30,inspected);
        Assert.Throws<OperationCanceledException>(()=>SavedReading.Adjacent(db,result.Sample,false,_=>true,cancelled.Token));
        Assert.Equal(11999.ToString("x32"),SavedReading.Find(db,"swara",_=>true).Sample!.Id);
    }

    [Fact]
    public void AdjacentReadingsSkipUnavailableFilesAndIgnoreOtherAssets()
    {
        using var db=new Library(At("neighbors.db"));
        db.Database.Migrate();
        var time=DateTime.UtcNow;
        var first=new Item{Created=time.AddMinutes(-5)};
        var missing=new Item{Created=time.AddMinutes(-4)};
        var last=new Item{Created=time.AddMinutes(-1),Kind="cloned speech"};
        db.Items.AddRange(first,missing,last,new Item{Created=time.AddMinutes(-3),Kind="reference"},
            new Item{Created=time.AddMinutes(-2),Kind="import"});
        db.SaveChanges();
        var previous=SavedReading.Adjacent(db,last,true,item=>item.Id!=missing.Id);
        var next=SavedReading.Adjacent(db,first,false,item=>item.Id!=missing.Id);
        Assert.True(previous.Skipped && next.Skipped);
        Assert.Equal(first.Id,previous.Sample!.Id);
        Assert.Equal(last.Id,next.Sample!.Id);
        Assert.Null(SavedReading.Adjacent(db,last,true,_=>false).Sample);
        Assert.Null(SavedReading.Adjacent(db,last,false,_=>true).Sample);
    }

    [Fact]
    public void NamedMixesKeepLegacyDataAndDependenciesAcrossRestart()
    {
        var id=Guid.NewGuid().ToString("N");
        var mix=JsonSerializer.Serialize(new[]{new Track(id,2,-6,true)});
        string key;
        using(var db=new Library(At("test.db")))
        {
            db.Database.Migrate();db.Put("timeline-1",mix);
            var store=new ProductionStore(db,"mix");
            store.Rename("Legacy");
            store.Create("ঢাকা",true);key=store.Active.Key;
            Assert.Equal(mix,db.Get(key));
            db.Put("timeline-1","[]");
            Assert.Contains("ঢাকা",new ProjectStore(db).Usage(id));
            Assert.Throws<IOException>(()=>store.Create("legacy"));
            Assert.Throws<IOException>(()=>store.Open("unknown"));
            Assert.Equal("book",new ProductionStore(db,"book").Active.Key);
        }
        using var fresh=new Library(At("test.db"));
        var reopened=new ProductionStore(fresh,"mix");
        Assert.Equal(key,reopened.Active.Key);
        Assert.Equal(mix,fresh.Get(key));
        reopened.Open("timeline-1");
        Assert.Equal("[]",fresh.Get(reopened.Active.Key));
    }
    [Fact]
    public void RecoveryAcrossRestartPreservesSourcesAndLeavesDamagedDataUntouched()
    {
        var id=Guid.NewGuid().ToString("N");
        var value=JsonSerializer.Serialize(new[]{new Track(id,.5,-6,Fade:.1,FadeOut:.2)});
        var key="timeline-1";
        double? Duration(string asset)=>asset==id?2:null;
        using(var db=new Library(At("restore.db")))
        {
            db.Database.Migrate();
            var mix=new MixHistory(db,key);
            mix.Commit("[]",value,Duration);
            mix.Commit(value,"[]",Duration);
            Assert.Contains("First mix (previous mix)",ProductionStore.Uses(db,id));
            Assert.Throws<IOException>(()=>mix.Commit(value,"[]",Duration));
            Assert.Throws<IOException>(()=>mix.Commit("[]","[null]",Duration));
            Assert.Throws<IOException>(()=>mix.Commit("[]",value,_=>.05));
            Assert.Equal(value,mix.Previous);
            db.Put(key,"[broken");
        }
        using var fresh=new Library(At("restore.db"));
        var restore=new MixHistory(fresh,key);
        Assert.Throws<IOException>(()=>MixHistory.Read(restore.Current,Duration));
        Assert.Throws<IOException>(()=>restore.Recover(value,"Test",_=>null));
        Assert.Throws<IOException>(()=>restore.Recover("[]","Test",Duration));
        restore.Recover(value,"ফিরে পাওয়া",Duration);
        var store=new ProductionStore(fresh,"mix");
        Assert.Equal(value,fresh.Get(store.Active.Key));
        Assert.Equal("[broken",restore.Current);
        Assert.Throws<IOException>(()=>restore.Discard("[]"));
        restore.Discard(value);
        Assert.Equal("",restore.Previous);
        Assert.Equal(["ফিরে পাওয়া"],ProductionStore.Uses(fresh,id));
    }

    [Fact]
    public void DialogueAssignmentRetentionAndStaleRender()
    {
        using var db=new Library(At("test.db"));db.Database.Migrate();
        var store=new ProductionStore(db,"podcast");
        var key=store.Active.Key;
        var rows=Chapter.Import("test","জীবন: আমি ভালো আছি।\r\n\r\nGuest: Welcome home!",true);
        Assert.Equal("জীবন",rows[0].Title);
        Assert.Equal("swara",rows[0].Voice);
        Assert.Equal("en",rows[1].Voice);
        store.Save(key,[],rows);
        var id=Guid.NewGuid().ToString("N");
        var next=store.Attach(key,rows,0,id);
        Assert.Throws<IOException>(()=>store.Attach(key,rows,1,id));
        var saved=next[0];
        Assert.Equal(id,saved.Edit("New",saved.Text,saved.Voice,null).Clip);
        Assert.Null(saved.Edit("New","edited",saved.Voice,null).Clip);
        Assert.Throws<IOException>(()=>(saved with{Locked=true}).Edit("New","edited","swara",null));
        Assert.Contains("First episode",ProductionStore.Uses(db,id));
        store.Create("Second episode");
        Assert.Empty(store.Read(store.Active.Key));
        Assert.Equal(id,store.Read(key)[0].Clip);
    }

    [Fact]
    public async Task UsageSkipsPrivateAudioAndExportsOnlyGroupedFigures()
    {
        var media=new Item{Title="Private title",Script="Secret words"};
        Directory.CreateDirectory(Path.GetDirectoryName(media.FileName)!);
        try
        {
            using(var w=new WaveFileWriter(media.FileName,new WaveFormat(22050,1)))
                w.Write(new byte[44100],0,44100);
            var all=new[]{media,new Item{Kind="reference"},new Item{PrivatePath=media.FileName},new Item()};
            var result=LocalUsage.Measure(all,default);
            Assert.Equal(1,result.Count);Assert.Equal(1,result.Missing);Assert.Equal(1,result.Duration,3);
            Assert.Throws<OperationCanceledException>(()=>LocalUsage.Measure(all,new(true)));
            await result.Export(At("usage.json"));
            var json=File.ReadAllText(At("usage.json"));
            Assert.DoesNotContain(media.Title,json);Assert.DoesNotContain(media.Script,json);
            Assert.DoesNotContain(media.Id,json);
        }
        finally {File.Delete(media.FileName);}
    }

    [Theory]
    [InlineData(.37,.12345,.72883,.21473,.052,.103)]
    [InlineData(.1379,.125,0,.638,.045,.045)]
    [InlineData(.001,0,1,.2,0,.01)]
    [InlineData(.12,.03,.96,.82,.45,.1)]
    public void SplitAndJoinRetainEveryRenderedSample(double offset,double trim,double length,double cut,double start,double end)
    {
        var input=At("source.wav");
        using(var w=new WaveFileWriter(input,new WaveFormat(22050,1)))
            for(int i=0;i<22050;i++) w.WriteSample((float)(.75*Math.Sin(i*.216)));
        var original=File.ReadAllBytes(input);
        var track=new Track("clip",offset,-3,false,true,false,trim,length,start,end);
        var (left,right)=track.Split(cut,1);
        Assert.Equal(track.Id,right.Id);
        Assert.True(left.Solo && right.Solo);
        Assert.Equal(0,right.Fade);
        Assert.Equal(start,left.Fade);
        Assert.Equal(end,right.FadeOut);
        var pair=JsonSerializer.Deserialize<Track[]>(JsonSerializer.Serialize(new[]{left,right}))!;
        var joined=pair[0].Join(pair[1],1);
        byte[] Render(string name,params Track[] clips)
        {
            Mixer.Render(clips.Select(t=>t.Source(input)).ToArray(),At(name),default);
            return File.ReadAllBytes(At(name));
        }
        var before=Render("whole.wav",track);
        Assert.True(before.SequenceEqual(Render("parts.wav",pair)));
        Assert.True(before.SequenceEqual(Render("joined.wav",joined)));
        Assert.Equal(original,File.ReadAllBytes(input));
    }

    [Fact]
    public void LockedInvalidAndDiscontinuousEditsFailWithoutTouchingTheSource()
    {
        var old=JsonSerializer.Deserialize<Track>("""{"Id":"old","Fade":0.1,"Muted":true}""")!;
        Assert.Null(old.FadeOut);
        foreach(var value in new[]{-.1,.0001,.05,.95,1,double.NaN,double.PositiveInfinity})
            Assert.Throws<IOException>(()=>old.Split(value,1));
        Assert.Throws<IOException>(()=>(old with{Locked=true}).Split(.5,1));
        var (a,b)=old.Split(.5,1);
        Assert.True(a.Muted && b.Muted);
        Assert.Equal(.1,b.FadeOut);
        Assert.Throws<IOException>(()=>(a with{FadeOut=double.NaN}).Duration(1));
        foreach(var invalid in new[]{b with{Locked=true},b with{Db=1},b with{Trim=.4},b with{Offset=.6},
            b with{Id="other"},b with{Solo=true},b with{Muted=false},b with{Fade=.1}})
            Assert.Throws<IOException>(()=>a.Join(invalid,1));
    }

    [Theory]
    [InlineData(0,true,.25)]
    [InlineData(1,true,3.574)]
    [InlineData(2,true,30)]
    [InlineData(3,false,.75)]
    [InlineData(4,false,2.35)]
    [InlineData(5,false,1)]
    public void SoundVariationsAreRepeatableAndBounded(int preset,bool loop,double seconds)
    {
        var patch=new SoundPatch(preset,seconds,97,loop);
        patch.Render(At("a.wav"),default);
        var loaded=JsonSerializer.Deserialize<SoundPatch>(JsonSerializer.Serialize(patch))!;
        loaded.Render(At("b.wav"),default);
        (loaded with{Seed=93}).Render(At("c.wav"),default);
        var a=Media.Scan(At("a.wav"));
        Assert.Equal(a.PcmHash,Media.Scan(At("b.wav")).PcmHash);
        Assert.NotEqual(a.PcmHash,Media.Scan(At("c.wav")).PcmHash);
        Assert.InRange(a.Rms,.002,.45);
        using var reader=new AudioFileReader(At("a.wav"));
        var data=new float[(int)Math.Round(seconds*22050)+1];
        int n=reader.Read(data,0,data.Length);
        Assert.Equal(data.Length-1,n);
        Assert.InRange(data.Max(x=>Math.Abs(x)),.449f,.451f);
        if(!loop){Assert.Equal(0,data[0]);Assert.Equal(0,data[n-1]);}
        else
        {
            var maxStep=Enumerable.Range(1,n-1).Max(i=>Math.Abs(data[i]-data[i-1]));
            Assert.True(Math.Abs(data[n-1]-data[0])<=maxStep);
        }
    }
    [Fact]
    public void EffectSettingsAndCancelKeepExistingAudio()
    {
        var path=At("saved.wav");
        File.WriteAllText(path,"saved");
        foreach(var bad in new[]{new SoundPatch(6),new SoundPatch(Duration:double.NaN),new SoundPatch(Duration:31),
            new SoundPatch(Seed:0),new SoundPatch(4,Loop:true),new SoundPatch(Version:5)})
            Assert.Throws<IOException>(()=>bad.Render(path,default));
        Assert.Throws<IOException>(()=>new SoundPatch().Render(path,default));
        Assert.Throws<OperationCanceledException>(()=>new SoundPatch().Render(path,new(true)));
        Assert.Equal("saved",File.ReadAllText(path));
        Assert.Empty(Directory.GetFiles(dir,"*.partial"));
    }

    [Fact]
    public void SourceAnchoredGainSurvivesTrimSplitReopenAndJoin()
    {
        var input=At("constant.wav");
        using(var w=new WaveFileWriter(input,new WaveFormat(22050,1)))
            for(int i=0;i<44100;i++) w.WriteSample(.5f);
        var dry=new Track("clip",.1,-3,Trim:.3,Length:1);
        var rising=dry.Automate(-12,3,2);
        var falling=dry.Automate(3,-12,2);
        Assert.Null(rising.Automate(0,0,2).Ramp);
        Assert.Throws<IOException>(()=>dry.Automate(double.NaN,3,2));
        Assert.Throws<IOException>(()=>dry.Automate(-58,0,2));
        Assert.Throws<IOException>(()=>(dry with{Locked=true}).Automate(-5,0,2));
        Assert.Throws<IOException>(()=>(rising with{Db=11}).Duration(2));
        Assert.Throws<IOException>(()=>(rising with{Ramp=new(10,10,0,0)}).Duration(2));
        float[] Render(string name,params Track[] tracks)
        {
            Mixer.Render(tracks.Select(t=>t.Source(input)).ToArray(),At(name),default);
            using var r=new AudioFileReader(At(name));
            var frames=new float[r.Length/r.WaveFormat.BlockAlign];
            Assert.Equal(frames.Length,r.Read(frames,0,frames.Length));
            return frames;
        }
        var up=Render("up.wav",rising);
        var down=Render("down.wav",falling);
        Assert.Equal(24255,up.Length);
        Assert.InRange(up[2205],.0887f,.0891f);
        Assert.InRange(up[2205+11025],.2106f,.2111f);
        Assert.InRange(up[^1],.4998f,.5001f);
        Assert.Equal(down[^1],up[2205]);
        Assert.Equal(down[2205],up[^1]);
        var (left,right)=rising.Split(.48291,2);
        var all=JsonSerializer.Deserialize<Track[]>(JsonSerializer.Serialize(new[]{left,right}))!;
        Assert.True(up.SequenceEqual(Render("split.wav",all)));
        Assert.True(up.SequenceEqual(Render("joined.wav",all[0].Join(all[1],2))));
        Assert.Throws<IOException>(()=>left.Join(right.Automate(-2,0,2),2));
        var trimmed=Render("trimmed.wav",rising with{Trim=.5,Length=.2});
        Assert.True(up.Skip(2205+4410).Take(4410).SequenceEqual(trimmed.Skip(2205)));
    }

    [Theory]
    [InlineData(0.2,0)]
    [InlineData(0,0.35)]
    [InlineData(0.11,0.49)]
    [InlineData(0.5,0.5)]
    public void EveryFadeSampleMatchesLinearEnvelopeIncludingTheCut(double opening,double closing)
    {
        var input=At("linear.wav");
        using(var writer=new WaveFileWriter(input,new WaveFormat(22050,1)))
            for(int i=0;i<22050;i++) writer.WriteSample(.5f);
        var track=new Track("fade",Fade:opening,FadeOut:closing);
        var (a,b)=track.Split(.5,1);
        Mixer.Render([a.Source(input),b.Source(input)],At("cut.wav"),default);
        using var r=new AudioFileReader(At("cut.wav"));
        var frames=new float[22051];
        Assert.Equal(22050,r.Read(frames,0,frames.Length));
        var rise=Math.Round(opening*22050);
        var fall=Math.Round(closing*22050);
        for(int i=0;i<22050;i++)
        {
            var expected=.5*Math.Min(rise==0?1:Math.Min(i/rise,1),fall==0?1:Math.Min((22049-i)/fall,1));
            Assert.InRange(Math.Abs(frames[i]-expected),0,.0001);
        }
        if(opening>0)Assert.Throws<IOException>(()=>track.Split(opening*.5,1));
        if(closing>0)Assert.Throws<IOException>(()=>track.Split(1-closing*.5,1));
    }

    [Fact]
    public void VideoTimebaseUsesPresentationEndWithReorderedPackets()
    {
        string[] frames=["#tb 0: 1/12800","0, -512, 0, 512, 3","0, 0, 1024, 512, 3","0, 512, 512, 512, 3"];
        Assert.Equal(2646,VideoExport.AudioFrames(frames));
        Assert.Throws<IOException>(()=>VideoExport.AudioFrames([]));
        Assert.Throws<IOException>(()=>VideoExport.AudioFrames(["#tb 0: 1/25","0, 0, 0, 0, 3"]));
        Assert.Throws<IOException>(()=>VideoExport.AudioFrames(["#tb 0: 1/25","0, 0, 4, 1, 3"]));
    }

    [Fact]
    public async Task SoundtrackGuardLeavesVideoAndExistingDestinationUntouched()
    {
        var src=At("original.mp4");
        var audio=At("পথ.wav");
        var target=At("out.mkv");
        File.WriteAllText(src,"video");
        File.WriteAllText(audio,"recording");
        await Assert.ThrowsAsync<OperationCanceledException>(()=>VideoExport.ReplaceAudio(src,audio,target,new(true),()=>{}));
        await Assert.ThrowsAsync<IOException>(()=>VideoExport.ReplaceAudio(src,audio,src,default,()=>{}));
        await Assert.ThrowsAsync<IOException>(()=>VideoExport.ReplaceAudio(src,audio,At("output.wav"),default,()=>{}));
        await Assert.ThrowsAsync<IOException>(()=>VideoExport.ReplaceAudio(src,audio,target,default,()=>throw new IOException("Changed")));
        Assert.False(File.Exists(target));
        File.WriteAllText(target,"existing");
        await Assert.ThrowsAsync<IOException>(()=>VideoExport.ReplaceAudio(src,audio,target,default,()=>{}));
        Assert.Equal("video",File.ReadAllText(src));
        Assert.Equal("recording",File.ReadAllText(audio));
        Assert.Equal("existing",File.ReadAllText(target));
    }

    [Fact]
    public void TrimOffsetGainFadeAndCancelPreserveOriginal()
    {
        var input=At("voice.wav");
        var path=At("mix.wav");
        using(var w=new WaveFileWriter(input,new WaveFormat(22050,1)))
        {
            for(int i=0;i<22050;i++)w.WriteSample(i<4410?-.25f:.5f);
        }
        var source=File.ReadAllBytes(input);
        Mixer.Render([new(input,.2,-6,.2,.4,.1)],path,default);
        using var r=new AudioFileReader(path);
        var samples=new float[22050];
        var count=r.Read(samples,0,samples.Length);
        Assert.Equal(13230,count);
        Assert.All(samples.Take(4411),s=>Assert.Equal(0,s));
        Assert.InRange(samples[8820],.248f,.253f);
        Assert.InRange(samples[13229],0,.001f);
        Assert.Throws<IOException>(()=>Mixer.Render([new(input,0,0,1,.5)],At("bad.wav"),default));
        Assert.Throws<IOException>(()=>new Track("a",Fade:.6).Duration(1));
        Assert.Throws<OperationCanceledException>(()=>Mixer.Render([new(input,0,0)],At("cancel.wav"),new(true)));
        Assert.Empty(Directory.GetFiles(dir,"*.partial"));
        Assert.Equal(source,File.ReadAllBytes(input));
    }
}
