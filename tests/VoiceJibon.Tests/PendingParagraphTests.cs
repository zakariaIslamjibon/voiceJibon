using Microsoft.EntityFrameworkCore;
using NAudio.Wave;
using System.Security.Cryptography;
using Xunit;

namespace VoiceJibon;

public sealed class PendingParagraphTests : IDisposable
{
    readonly string folder=Directory.CreateTempSubdirectory("vj-paragraph-").FullName;
    readonly Item output=new(){Voice="en",Script="First."};
    readonly string owner;
    readonly ParagraphProgress progress;
    readonly PendingParagraph pending;
    Library Open()=>new(Path.Combine(folder,"library.db"));
    static Item Incoming()=>new(){Voice="en",Script="First."};

    public PendingParagraphTests()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(output.FileName)!);
        using var db=Open();
        db.Database.Migrate();
        var p=ScriptProject.New("Two paragraphs","Speech","First.\rSecond.","en");
        new ProjectStore(db).Activate(p);
        owner=p.Id;
        progress=ParagraphProgress.Open("",p.Script,["First.","Second."],"en",1,180,"",_=>null);
        pending=PendingParagraph.Begin(db,owner,progress,0).Bind(db,output.Id);
        using(var writer=new WaveFileWriter(output.FileName,new WaveFormat(22050,16,1)))
            writer.WriteSamples(Enumerable.Repeat((short)467,22050).ToArray(),0,22050);
        var digest=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(output.FileName)));
        File.WriteAllText(pending.Proof,$"{pending.Token}:{output.Id}:{digest}");
    }

    public void Dispose()
    {
        File.Delete(output.FileName);
        File.Delete(pending.Proof);
        using(var connection=new Microsoft.Data.Sqlite.SqliteConnection(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder{
            DataSource=Path.Combine(folder,"library.db")}.ToString()))Microsoft.Data.Sqlite.SqliteConnection.ClearPool(connection);
        Directory.Delete(folder,true);
    }

    [Fact]
    public async Task RollbackRetainsProofAndRestartCommitsOnlyOnce()
    {
        using(var db=Open())
        {
            db.Database.ExecuteSqlRaw("""
                CREATE TRIGGER refuse BEFORE UPDATE ON Preferences
                WHEN NEW.Key LIKE 'pending-paragraph/%' AND NEW.Value=''
                BEGIN SELECT RAISE(ABORT, 'Interrupted commit'); END;
                """);
            await Assert.ThrowsAsync<DbUpdateException>(()=>pending.Commit(db,progress,Incoming(),"Rate"));
            db.Put("test","separate save");
            Assert.Null(progress.Takes[0]);
            Assert.True(File.Exists(pending.Proof));
            db.Database.ExecuteSqlRaw("DROP TRIGGER refuse");
        }
        using(var db=Open())
        {
            Assert.False(db.Items.Any());
            Assert.Equal(pending,PendingParagraph.Find(db,owner,progress,0));
            Assert.True(await pending.Commit(db,progress,Incoming(),"Rate"));
            Assert.False(await pending.Commit(db,progress,Incoming(),"Rate"));
            Assert.False(File.Exists(pending.Proof));
        }
        using var check=Open();
        Assert.Equal(output.Id,check.Items.Single().Id);
        Assert.Equal(output.Id,new ProjectStore(check).Read(owner)!.Selected);
        Assert.Equal(Media.Scan(output.FileName).PcmHash,check.Get(AudioRecovery.Key(output)));
        Assert.Empty(check.Get(PendingParagraph.Key(owner)));
        Assert.Contains(output.Id,check.Get(ParagraphProgress.Key(owner)));
    }

    [Theory]
    [InlineData("different")]
    [InlineData("missing")]
    [InlineData("proof")]
    [InlineData("token")]
    [InlineData("bound")]
    [InlineData("reference")]
    [InlineData("private")]
    [InlineData("already-saved")]
    public async Task AReplacedOrIneligibleOutputIsNeverAdopted(string change)
    {
        using var db=Open();
        var incoming=Incoming();
        var text=File.ReadAllText(pending.Proof);
        switch(change)
        {
            case "different":
                using(var stream=File.OpenWrite(output.FileName))
                {
                    stream.Position=stream.Length-1;
                    stream.WriteByte(49);
                }
                break;
            case "missing":File.Delete(output.FileName);break;
            case "proof":File.WriteAllText(pending.Proof,"partial");break;
            case "token":File.WriteAllText(pending.Proof,text.Replace(pending.Token,Guid.NewGuid().ToString("N")));break;
            case "bound":File.WriteAllText(pending.Proof,text.Replace(output.Id,Guid.NewGuid().ToString("N")));break;
            case "reference":incoming.Kind="cloned speech";break;
            case "private":incoming=new Item{PrivatePath=output.FileName};break;
            case "already-saved":db.Items.Add(output);db.SaveChanges();break;
        }
        var bytes=File.Exists(output.FileName)?File.ReadAllBytes(output.FileName):null;
        Assert.False(await pending.Commit(db,progress,incoming,"Rate"));
        Assert.Equal(change=="already-saved"?1:0,db.Items.Count());
        Assert.Null(progress.Takes[0]);
        Assert.Equal(bytes,File.Exists(output.FileName)?File.ReadAllBytes(output.FileName):null);
        Assert.True(File.Exists(pending.Proof));
    }

    [Theory]
    [InlineData("script")]
    [InlineData("rules")]
    [InlineData("settings")]
    [InlineData("paragraph")]
    [InlineData("incoming")]
    public async Task ChangedProjectDuringRecoveryCannotAttachOldAudio(string change)
    {
        using var db=Open();
        var documents=new ProjectStore(db);
        var project=documents.Read(owner)!;
        var incoming=Incoming();
        switch(change)
        {
            case "script": documents.Store(project with {Script="First.\rEdited."});break;
            case "rules": db.Put("dict","First=Changed");break;
            case "settings": documents.Store(project with {Options=project.Options with {Speed=1.2}});break;
            case "paragraph": documents.Store(project with {Options=project.Options with {ParagraphPause=0}});break;
            case "incoming": incoming.Script="Different.";break;
        }
        await Assert.ThrowsAsync<IOException>(()=>pending.Commit(db,progress,incoming,"Rate"));
        Assert.Empty(documents.Read(owner)!.Takes);
        Assert.True(File.Exists(output.FileName) && File.Exists(pending.Proof));
    }

    [Fact]
    public async Task AReceiptWithoutTheWorkerTicketCannotAdoptAnyRecording()
    {
        using var db=Open();
        var unbound=pending with {Take=null};
        db.Put(PendingParagraph.Key(owner),System.Text.Json.JsonSerializer.Serialize(unbound));
        Assert.Null(PendingParagraph.Find(db,owner,progress));
        Assert.False(await unbound.Commit(db,progress,Incoming(),"Rate"));
        Assert.False(db.Items.Any());
    }

    [Fact]
    public async Task ChangedInputOtherProjectOrCancellationCannotConsumeTheMarker()
    {
        using var db=Open();
        Assert.Null(PendingParagraph.Find(db,owner,progress with {Request="edited"},0));
        Assert.Null(PendingParagraph.Find(db,owner,progress,1));
        Assert.Null(PendingParagraph.Find(db,Guid.NewGuid().ToString("N"),progress,0));
        Assert.Throws<IOException>(()=>pending.Bind(db,Guid.NewGuid().ToString("N")));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>pending.Commit(db,progress,Incoming(),"Rate",new(true)));
        Assert.True(File.Exists(pending.Proof));
        var projects=new ProjectStore(db);
        projects.Activate(ScriptProject.New("Another","Speech","Other","en"));
        await Assert.ThrowsAsync<IOException>(()=>pending.Commit(db,progress,Incoming(),"Rate"));
        Assert.False(db.Items.Any());
        projects.Delete(owner);
        Assert.Empty(db.Get(PendingParagraph.Key(owner)));
        Assert.True(File.Exists(output.FileName));
    }
}
