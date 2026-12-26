using Microsoft.EntityFrameworkCore;
using Xunit;

namespace VoiceJibon;

public sealed class ReadingMarkTests
{
    static readonly string Pcm=new('F',64);
    static Media.ScanResult Scan()=>new([],362.5,0,0,null,0,0,0,Pcm,SampleRate:Track.Rate);
    static Library Open(Item take)
    {
        var db=new Library(":memory:");
        db.Database.OpenConnection();
        db.Database.Migrate();
        db.Items.Add(take);
        db.Put(AudioRecovery.Key(take),Pcm);
        return db;
    }

    [Fact]
    public void EditingTitlesPreservesExactFrameAndUnrelatedSelection()
    {
        var take=new Item();
        using var db=Open(take);
        db.Put("preferred-take","unrelated");
        var empty=ReadingMarks.Read(db,take,Scan());
        var named=empty.SaveAt(44100,"নদী").SaveAt(3,"Beginning").SaveAt(22050,"Sylhet");
        named.Store(db,empty);
        db.ChangeTracker.Clear();
        var reloaded=ReadingMarks.Read(db,take,Scan());
        Assert.Equal([3L,22050L,44100L],reloaded.Points.Select(p=>p.Frame).ToArray());
        Assert.Equal("নদী",reloaded.Points[2].Name);
        var edited=reloaded.Edit(44100,"নদীর ধারে · Sylhet").Edit(3,null);
        edited.Store(db,reloaded);
        Assert.Throws<IOException>(()=>named.Store(db,empty));
        Assert.Equal("নদীর ধারে · Sylhet",ReadingMarks.Read(db,take,Scan()).Points[1].Name);
        Assert.Equal("unrelated",db.Get("preferred-take"));
        Assert.True(TakeRemoval.Delete(db,take,()=>{}));
        Assert.Empty(db.Get(ReadingMarks.Prefix+take.Id));
    }

    [Fact]
    public void StaleBookmarksCannotMoveToAnotherRecording()
    {
        var take=new Item();
        using var db=Open(take);
        var first=ReadingMarks.Read(db,take,Scan());
        var stored=first.SaveAt(2000,"Back");
        stored.Store(db,first);
        var other=new Item();
        db.Items.Add(other);
        db.Put(AudioRecovery.Key(other),Pcm);
        Assert.Empty(ReadingMarks.Read(db,other,Scan()).Points);
        db.Put(ReadingMarks.Prefix+other.Id,db.Get(ReadingMarks.Prefix+take.Id));
        Assert.Throws<IOException>(()=>ReadingMarks.Read(db,other,Scan()));
        Assert.Throws<IOException>(()=>ReadingMarks.Read(db,take,Scan() with {seconds=99}));
        db.Put(AudioRecovery.Key(take),new string('A',64));
        Assert.Throws<IOException>(()=>stored.Edit(2000,null).Store(db,stored));
        Assert.Throws<IOException>(()=>ReadingMarks.Read(db,take,Scan()));
        Assert.Throws<IOException>(()=>ReadingMarks.Read(db,take,Scan() with {PcmHash=new string('A',64)}));
    }

    [Fact]
    public void InvalidPositionsFormatsAndRestrictedMediaAreRejected()
    {
        var take=new Item();
        using var db=Open(take);
        Assert.False(ReadingMarks.Eligible(new Item{PrivatePath="private.wav"},Scan()));
        Assert.False(ReadingMarks.Eligible(new Item{Kind="cloned speech"},Scan()));
        Assert.False(ReadingMarks.Eligible(new Item{Kind="reference"},Scan()));
        Assert.False(ReadingMarks.Eligible(take,Scan() with {SampleRate=48000}));
        var valid=ReadingMarks.Read(db,take,Scan()).SaveAt(0,"Beginning");
        Assert.Throws<IOException>(()=>valid.SaveAt(0,"Duplicate"));
        Assert.Throws<IOException>(()=>valid.SaveAt(-1,"Negative"));
        Assert.Throws<IOException>(()=>valid.SaveAt(valid.Frames,"End"));
        foreach(var bad in new[]{"   ","two\nlines",new string('x',81)})
            Assert.Throws<IOException>(()=>valid.SaveAt(75,bad));
        for(int i=1;i<ReadingMarks.Capacity;i++) valid=valid.SaveAt(i,"Point "+i);
        Assert.Throws<IOException>(()=>valid.SaveAt(100,"Full"));
        db.Put(ReadingMarks.Prefix+take.Id,"{bad");
        Assert.Throws<IOException>(()=>ReadingMarks.Read(db,take,Scan()));
        Assert.Equal("{bad",db.Get(ReadingMarks.Prefix+take.Id));
    }
}
