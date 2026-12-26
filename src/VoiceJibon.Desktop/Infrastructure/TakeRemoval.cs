using Microsoft.EntityFrameworkCore;

namespace VoiceJibon;

// Only a confirmed, unlinked speech take enters the journal. On restart the
// committed library row decides whether to restore or finish removing the WAV.
internal static class TakeRemoval
{
    internal const string Prefix="removing-take/";
    internal static string Staged(Item item,string token)=>
        item.FileName+"."+Guid.ParseExact(token,"N").ToString("N")+".pending";

    internal static bool Delete(Library db,Item item,Action releasePlayer)
    {
        if(item.PrivatePath!=null || item.Kind is not ("speech" or "cloned speech") ||
            !Guid.TryParseExact(item.Id,"N",out _) || db.ChangeTracker.HasChanges())
            throw new IOException("Reopen the saved take before deleting it.");
        var key=Prefix+item.Id;
        var token=Guid.NewGuid().ToString("N");
        var marker=new Preference(key,token);
        if(db.Get(key)!="") throw new IOException("Restart to recover the pending recording first.");
        if(new ProjectStore(db).Usage(item.Id).Length!=0)
            throw new IOException("Unlink this take from its projects before deleting it.");
        db.Preferences.Add(marker);
        try {db.SaveChanges();}
        catch {db.Entry(marker).State=EntityState.Detached;throw;}
        try
        {
            using var tx=db.Database.BeginTransaction();
            if(!db.Preferences.AsNoTracking().Any(p=>p.Key==key && p.Value==token) ||
                !db.Items.AsNoTracking().Any(i=>i.Id==item.Id && i.Kind==item.Kind) ||
                new ProjectStore(db).Usage(item.Id).Length!=0)
                throw new IOException("The take changed. Reopen History and check its project links.");
            releasePlayer();
            try {File.Move(item.FileName,Staged(item,token));}
            catch(FileNotFoundException) { /* Missing WAV. Only the stale index entry remains. */ }
            RemoveSettings(db,item);
            db.Items.Remove(db.Items.Find(item.Id)!);
            db.SaveChanges();
            tx.Commit();
        }
        catch
        {
            // Keep failed deletes from being retried by the next autosave.
            foreach(var entry in db.ChangeTracker.Entries().Where(e=>e.State==EntityState.Deleted).ToArray())
                entry.State=EntityState.Unchanged;
            Resolve(db,marker);
            throw;
        }
        return Resolve(db,marker);
    }

    internal static int Recover(Library db)
    {
        var pending=db.Preferences.AsNoTracking().Where(p=>p.Key.StartsWith(Prefix)).ToArray();
        return pending.Count(marker=>!Resolve(db,marker));
    }

    static bool Resolve(Library db,Preference marker)
    {
        var id=marker.Key[Prefix.Length..];
        if(!Guid.TryParseExact(id,"N",out _) || !Guid.TryParseExact(marker.Value,"N",out _)) return false;
        var item=new Item{Id=id};
        var staged=Staged(item,marker.Value);
        using var tx=db.Database.BeginTransaction();
        if(!db.Preferences.AsNoTracking().Any(p=>p.Key==marker.Key && p.Value==marker.Value)) return true;
        try
        {
            if(db.Items.AsNoTracking().Any(i=>i.Id==id))
            {
                // A conflicting WAV is never overwritten.
                try {File.Move(staged,item.FileName);}
                catch(FileNotFoundException) { }
            }
            else File.Delete(staged);
        }
        catch(Exception error) when(error is IOException or UnauthorizedAccessException) {return false;}
        if(db.Preferences.Find(marker.Key) is { } pending)
        {
            db.Preferences.Remove(pending);
            try {db.SaveChanges();}
            catch {db.Entry(pending).State=EntityState.Unchanged;throw;}
        }
        tx.Commit();
        return true;
    }

    internal static void RemoveSettings(Library db,Item item)
    {
        foreach(var prefix in new[]{ReadingMarks.Prefix,"audio-pcm/","sound-patch/","star-audio/","media-type/","take-","captions-","english-captions-","caption-language-","spoken-language-","asr-bn-hints-","dub-model-","dub-model-en-","trained-","loss-","takes-","legacy-","training-pair-","reference-source-","ref-star-"})
            if(db.Preferences.Find(prefix+item.Id) is Preference preference) db.Preferences.Remove(preference);
        foreach(var translated in new[]{false,true})
            if(db.Preferences.Find(DubComparison.Key(CaptionTrack.Key(item.Id,translated))) is { } pairing)
                db.Preferences.Remove(pairing);
        if(item.Kind is "audiobook" or "podcast")
            db.Preferences.RemoveRange(db.Preferences.Where(p=>p.Key.StartsWith("assembled/") && p.Value.Contains(item.Id)));
        if(item.Kind=="speech")
            db.Preferences.RemoveRange(db.Preferences.Where(p=>p.Key.StartsWith("take-pair/") && p.Value.Contains(item.Id)));
        var originalLines="dub-line/"+CaptionTrack.Key(item.Id,false)+"/";
        var translatedLines="dub-line/"+CaptionTrack.Key(item.Id,true)+"/";
        db.Preferences.RemoveRange(db.Preferences.Where(p=>p.Key.StartsWith(originalLines) || p.Key.StartsWith(translatedLines)));
        foreach(var key in new[]{"preferred-take","draft-take"})
            if(db.Get(key)==item.Id && db.Preferences.Find(key) is { } pointer) db.Preferences.Remove(pointer);
    }
}
