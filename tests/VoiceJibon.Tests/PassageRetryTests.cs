using Microsoft.EntityFrameworkCore;
using Xunit;

namespace VoiceJibon;

public sealed class PassageRetryTests : IDisposable
{
    readonly DirectoryInfo folder=Directory.CreateTempSubdirectory();
    Library Open() => new(Path.Combine(folder.FullName,"local.db"));
    const string Line="প্রকল্পের অগ্রগতি নিয়ে কথা হবে।";
    const string Draft="প্রথম।\r"+Line+"\rশেষ।";
    static readonly int Start=Draft.IndexOf(Line,StringComparison.Ordinal);
    static readonly DraftOptions Options=DraftOptions.Load("");

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        folder.Delete(true);
    }

    [Fact]
    public void OnlyExactProjectDraftAndOriginalVoiceCanReopenSelection()
    {
        var json=PassageRetry.Create("p",Draft,"swara",Start,Line.Length);
        Assert.DoesNotContain(Line,json);
        var retry=PassageRetry.Load(json,"p",Draft,"swara",null)!;
        Assert.Equal(Line,Draft.Substring(retry.Start,retry.Length));
        Assert.Null(PassageRetry.Load(json,"other",Draft,"swara",null));
        Assert.Null(PassageRetry.Load(json,"p",Draft+"\n","swara",null));
        Assert.Null(PassageRetry.Load(json,"p",Draft,"swara_m",null));
        Assert.Null(PassageRetry.Load(json,"p",Draft,"swara","ref"));
        Assert.Null(PassageRetry.Load(json,"p",Draft,"",null));
        Assert.Null(PassageRetry.Load("{","p",Draft,"swara",null));
        Assert.Null(PassageRetry.Load(json.Replace($"\"Start\":{Start}","\"Start\":0"),"p",Draft,"swara",null));
        Assert.Empty(PassageRetry.Create("p",Draft,"swara",0,int.MaxValue));
        Assert.Empty(PassageRetry.Create("p","😀","en",0,1));
        Assert.Empty(PassageRetry.Create("p","😀","en",1,1));
        Assert.Empty(PassageRetry.Create("p",Draft,"",Start,Line.Length));
    }

    [Fact]
    public void SwitchingBetweenIdenticalDraftsKeepsOwnershipAcrossRestart()
    {
        var other=ScriptProject.New("Other","Speech",Draft,"swara");
        string owner;
        using(var db=Open())
        {
            db.Database.Migrate();
            var store=new ProjectStore(db);
            store.Save(Draft,"swara",Options);
            db.Put(PassageRetry.Key(""),PassageRetry.Create("",Draft,"swara",Start,Line.Length));
            store.Activate(other);
            owner=store.All().Single(x=>x.Id!=other.Id).Id;
            Assert.Empty(db.Get(PassageRetry.Key("")));
            Assert.Empty(db.Get(PassageRetry.Key(other.Id)));
        }
        using(var db=Open())
        {
            var store=new ProjectStore(db);
            store.Activate(store.Read(owner)!);
            var key=PassageRetry.Key(owner);
            var previous=db.Get(key);
            Assert.NotNull(PassageRetry.Load(previous,store.Active,db.Get("draft"),db.Get("voice"),null));
            store.Save(Draft,"swara",Options with {Position=new(0,0,0)});
            Assert.Equal(previous,db.Get(key));
            store.Save(Draft+" ","swara",Options);
            store.Save(Draft,"swara",Options);
            Assert.Empty(db.Get(key));
            db.Put(key,previous);
            store.Activate(other);
            store.Delete(owner);
            Assert.Empty(db.Get(key));
        }
    }

    [Fact]
    public void SuccessfulTakeClearsRetryBeforePlaybackAndLinksOnlyItsProject()
    {
        var project=ScriptProject.New("Review","Speech",Draft,"swara");
        var take=new Item{Script=Line,Voice="swara"};
        var key=PassageRetry.Key(project.Id);
        using(var db=Open())
        {
            db.Database.Migrate();
            var store=new ProjectStore(db);
            store.Activate(project);
            db.Put(key,PassageRetry.Create(project.Id,Draft,"swara",Start,Line.Length));
            store.SaveSpeech(take,"settings",project.Id,(key,""));
        }
        using var check=Open();
        Assert.Empty(check.Get(key));
        Assert.Equal(Draft,check.Get("draft"));
        Assert.Equal(Line,check.Items.Single().Script);
        Assert.Equal(take.Id,new ProjectStore(check).Read(project.Id)!.Selected);
    }
}
