using Microsoft.EntityFrameworkCore;
using Xunit;

namespace VoiceJibon;

public sealed class CheckpointRecoveryTests
{
    [Fact]
    public void InterruptedBackupBlocksChangesAndSurvivesUntilExplicitRemoval()
    {
        var dir=Directory.CreateTempSubdirectory();
        try
        {
            using var db=new Library(Path.Combine(dir.FullName,"library.db"));
            db.Database.Migrate();
            var item=new Item {Kind="reference",PrivatePath=Path.Combine(dir.FullName,"reference.wav")};
            var history=new CheckpointHistory(item,db);
            db.Put("trained-"+item.Id,"yes");
            var backup=Path.ChangeExtension(item.FileName,".backup-pending");
            var paths=new[]{history.Active,history.Previous,history.History,backup,
                Path.ChangeExtension(item.FileName,".pending"),Path.ChangeExtension(item.FileName,".history.pending")};
            foreach(var p in paths) File.WriteAllText(p,Path.GetFileName(p));
            File.WriteAllText(item.FileName,"original");
            Assert.Throws<IOException>(history.BeforeChange);
            Assert.Throws<IOException>(history.Restore);
            Assert.Equal("yes",db.Get("trained-"+item.Id));
            foreach(var p in paths) Assert.Equal(Path.GetFileName(p),File.ReadAllText(p));
            history.DeleteFiles();
            foreach(var p in paths) Assert.False(File.Exists(p));
            Assert.Equal("original",File.ReadAllText(item.FileName));
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            dir.Delete(true);
        }
    }
}
