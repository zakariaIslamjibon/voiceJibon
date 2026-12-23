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
