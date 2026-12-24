using Microsoft.EntityFrameworkCore;
using Xunit;

namespace VoiceJibon;

public sealed class DubLineTests
{
    readonly Caption line=new(.25,1.9,"আজ সভা।");
    readonly string key=DubLine.Key(CaptionTrack.Key("source",false),0);

    [Fact]
    public void IdentityTracksEachSpokenRequestButAllowsRetiming()
    {
        string Request(Caption c,string? scope=null,string? spoken=null,string model="swara",double speed=1,int gap=180)
            =>DubLine.RequestFor(scope??key,c,spoken??c.Text,model,speed,gap);
        var request=Request(line);
        Assert.Equal(request,Request(line with { Start=3,End=4.25,Speaker="Host" }));
        Assert.NotEqual(request,Request(line with {Text="এখন সভা।"}));
        Assert.NotEqual(request,Request(line,spoken:"আজ মিটিং।"));
        Assert.NotEqual(request,Request(line,model:"bilingual"));
        Assert.NotEqual(request,Request(line,speed:1.15));
        Assert.NotEqual(request,Request(line,gap:250));
        Assert.NotEqual(request,Request(line,DubLine.Key(CaptionTrack.Key("source",true),0)));
        Assert.NotEqual(request,Request(line,DubLine.Key(CaptionTrack.Key("other",false),0)));
        Assert.NotEqual(request,Request(line,DubLine.Key(CaptionTrack.Key("source",false),1)));
        Assert.Empty(Request(line with {Reference="personal"}));
        Assert.Empty(Request(line,model:"unknown"));
        var pcm=new string('a',64);
        Assert.Empty(DubLine.Save(request,new Item{Kind="cloned speech"},pcm));
        Assert.Empty(DubLine.Save(request,new Item{PrivatePath="private"},pcm));
        Assert.Empty(DubLine.Save(request,new Item(),""));
        Assert.DoesNotContain(line.Text,DubLine.Save(request,new Item{Script=line.Text},pcm));
    }

    [Fact]
    public async Task InvalidOrUnavailableLinesAreNotReused()
    {
        var folder=Directory.CreateTempSubdirectory();
        try
        {
            using var db=new Library(Path.Combine(folder.FullName,"library.db"));
            db.Database.Migrate();
            var request=DubLine.RequestFor(key,line,line.Text,"swara",1,180);
            var id=new Item{Script=line.Text,Voice="swara"};
            foreach(var state in new[]{"","{","null",new string('x',800),DubLine.Save(request,id,new string('a',64))})
            {
                db.Put(key,state);
                Assert.Null(await DubLine.Find(db,key,request,line,"swara"));
            }
            var track=new CaptionTrack(db,id.Id);
            track.Save([line]);
            var stale=new CaptionTrack(db,id.Id);
            track.Save([line with {Text="Changed"}]);
            Assert.False(stale.Current(stale.Version));
            Assert.True(track.Current(track.Version));
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            folder.Delete(true);
        }
    }
}
