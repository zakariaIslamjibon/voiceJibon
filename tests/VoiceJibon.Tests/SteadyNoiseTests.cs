using Microsoft.EntityFrameworkCore;
using NAudio.Wave;
using Xunit;

namespace VoiceJibon;

public sealed class SteadyNoiseTests : IDisposable
{
    readonly string folder=Directory.CreateTempSubdirectory().FullName;
    readonly List<string> created=[];
    readonly Item item=new(){Kind="import",Title="Test recording"};
    readonly Library db;

    public SteadyNoiseTests()
    {
        db=new Library(Path.Combine(folder,"library.db"));
        db.Database.Migrate();
        Directory.CreateDirectory(Path.GetDirectoryName(item.FileName)!);
        created.Add(item.FileName);
        db.Items.Add(item);
        db.SaveChanges();
    }

    public void Dispose()
    {
        db.Dispose();
        foreach(var path in created) File.Delete(path);
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(folder,true);
    }

    short[] Write(bool silent=false)
    {
        var samples=new short[Track.Rate*2+17];
        if(!silent)
        {
            var random=new Random(79);
            for(int i=0;i<samples.Length;i++) samples[i]=(short)random.Next(-800,801);
            samples[Track.Rate]=short.MinValue;
            samples[^1]=short.MaxValue;
        }
        using var writer=new WaveFileWriter(item.FileName,new WaveFormat(Track.Rate,16,1));
        writer.WriteSamples(samples,0,samples.Length);
        return samples;
    }

    static short[] Samples(Item item)
    {
        using var wav=new WaveFileReader(item.FileName);
        var bytes=new byte[wav.Length];
        wav.ReadExactly(bytes);
        var samples=new short[bytes.Length/2];
        Buffer.BlockCopy(bytes,0,samples,0,bytes.Length);
        return samples;
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public async Task ReducesHeldOutNoiseAndKeepsExactComplement(int level)
    {
        var input=Write();
        var original=Media.Scan(item.FileName).PcmHash;
        var parts=await SteadyNoise.Run(db,item.Id,original,0,.6,level,true,default);
        created.AddRange(parts.Select(i=>i.FileName));
        var kept=Samples(parts[0]);
        var removed=Samples(parts[1]);
        Assert.Equal(input.Length,kept.Length);
        Assert.Equal(input.Length,removed.Length);
        Assert.True(Enumerable.Range(0,input.Length).All(i=>input[i]==kept[i]+removed[i]));
        static double Energy(short[] x)=>x[14500..21000].Sum(s=>(double)s*s);
        Assert.True(Energy(kept)<Energy(input)*.6);
        Assert.Equal(original,Media.Scan(item.FileName).PcmHash);
        Assert.All(parts,p=>Assert.Equal(Media.Scan(p.FileName).PcmHash,db.Get(AudioRecovery.Key(p))));
        Assert.Equal(3,db.Items.Count());
    }

    [Fact]
    public async Task InvalidProfileOrDatabaseFailureCannotPublishHalfAPair()
    {
        Write(true);
        var staged=new List<string>();
        db.ChangeTracker.Tracked+=(_,args)=>{
            if(args.Entry.Entity is Item added && added.Id!=item.Id) staged.Add(added.FileName);
        };
        async Task Run(double start,double end)=>await SteadyNoise.Run(db,item.Id,Media.Scan(item.FileName).PcmHash,start,end,1,true,default);
        await Assert.ThrowsAsync<IOException>(()=>Run(0,.5));
        Write();
        await Assert.ThrowsAsync<IOException>(()=>Run(0,.1));
        await Assert.ThrowsAsync<IOException>(()=>Run(0,2));
        await Assert.ThrowsAsync<IOException>(()=>Run(-.5,.1));
        await Assert.ThrowsAsync<IOException>(()=>Run(.5,double.NaN));
        await Assert.ThrowsAsync<IOException>(()=>SteadyNoise.Run(db,item.Id,"stale",0,.5,1,true,default));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>SteadyNoise.Run(db,item.Id,"",0,.5,1,true,new CancellationToken(true)));
        db.Database.ExecuteSqlRaw("CREATE TRIGGER reject_noise BEFORE INSERT ON Items WHEN NEW.Title LIKE 'Removed%' BEGIN SELECT RAISE(ABORT,'simulated failure'); END;");
        await Assert.ThrowsAsync<DbUpdateException>(()=>Run(0,.5));
        db.SaveChanges();
        Assert.Single(db.Items);
        Assert.Empty(db.Preferences);
        Assert.Equal(2,staged.Count);
        Assert.All(staged,path=>Assert.False(File.Exists(path)));
        item.Kind="reference";
        db.SaveChanges();
        await Assert.ThrowsAsync<IOException>(()=>Run(0,.5));
    }
}
