using Microsoft.EntityFrameworkCore;
using NAudio.Wave;
using System.Text.Json;
using Xunit;

namespace VoiceJibon;

public sealed class ProductionTests : IDisposable
{
    readonly string dir=Directory.CreateTempSubdirectory().FullName;
    string At(string name)=>Path.Combine(dir,name);
    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(dir,true);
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
