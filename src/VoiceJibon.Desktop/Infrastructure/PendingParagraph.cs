using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace VoiceJibon;

// Only an original paragraph can use this handshake. No backup script or voice data.
internal sealed record PendingParagraph(string Project,string Request,int Index,string Token,string? Take=null)
{
    internal static string Key(string project)=>"pending-paragraph/"+project;
    [System.Text.Json.Serialization.JsonIgnore]
    internal string Proof=>Path.Combine(App.Root,"audio",Token+".paragraph");
    static bool Id(string? value)=>Guid.TryParseExact(value,"N",out var id) && id.ToString("N")==value;

    internal static PendingParagraph? Find(Library db,string project,ParagraphProgress progress,int? index=null)
    {
        var raw=db.Get(Key(project));
        if(raw.Length is 0 or >512 || !Id(project))return null;
        try
        {
            var saved=JsonSerializer.Deserialize<PendingParagraph>(raw);
            return saved!=null && saved.Project==project && saved.Request==progress.Request &&
                (index==null || saved.Index==index) && saved.Index>=0 && saved.Index<progress.Takes.Length &&
                progress.Takes[saved.Index]==null && Id(saved.Token) && Id(saved.Take) ? saved : null;
        }
        catch(JsonException){return null;}
    }

    void Store(Library db)
    {
        var key=Key(Project);
        try {db.Put(key,JsonSerializer.Serialize(this));}
        catch
        {
            if(db.Preferences.Local.FindEntry(key) is { } entry)entry.State=EntityState.Detached;
            throw;
        }
    }

    internal static PendingParagraph Begin(Library db,string project,ParagraphProgress progress,int index)
    {
        if(!Id(project) || index<0 || index>=progress.Takes.Length || progress.Takes[index]!=null)
            throw new IOException("Reopen the script before rendering paragraphs.");
        var saved=new PendingParagraph(project,progress.Request,index,Guid.NewGuid().ToString("N"));
        saved.Store(db);
        return saved;
    }

    internal PendingParagraph Bind(Library db,string id)
    {
        if(!Id(id) || Take!=null && Take!=id)
            throw new IOException("The paragraph job changed. Reopen the script.");
        if(Take==id)return this;
        if(db.Get(Key(Project))!=JsonSerializer.Serialize(this))
            throw new IOException("The paragraph request changed. Reopen the script.");
        var bound=this with {Take=id};
        bound.Store(db);
        return bound;
    }

    // Verify the worker's complete file before allowing a resume. Hold the same file through commit.
    internal async Task<bool> Commit(Library db,ParagraphProgress progress,Item item,string settings,
        CancellationToken cancel=default)
    {
        if(!Id(Project) || !Id(Take) || !Id(Token) || Request!=progress.Request || Index<0 || Index>=progress.Takes.Length ||
            progress.Takes[Index]!=null || item.Kind!="speech" || item.PrivatePath!=null ||
            db.Get(Key(Project))!=JsonSerializer.Serialize(this))return false;
        string id;
        string pcm;
        FileStream? guard=null;
        try
        {
            try
            {
                cancel.ThrowIfCancellationRequested();
                var proof=new FileInfo(Proof);
                if(!proof.Exists || proof.Length!=130 || proof.Attributes.HasFlag(FileAttributes.ReparsePoint))return false;
                var parts=File.ReadAllText(Proof).Split(':');
                if(parts.Length!=3 || parts[0]!=Token || parts[1]!=Take || parts[2].Length!=64)return false;
                id=parts[1];
                if(db.Items.Find(id)!=null || progress.Takes.Contains(id))return false;
                var path=new Item{Id=id}.FileName;
                if(File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint))return false;
                guard=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.Read);
                var digest=await SHA256.HashDataAsync(guard,cancel);
                if(Convert.ToHexString(digest)!=parts[2])return false;
                var scan=await Task.Run(()=>Media.Scan(path,cancel),cancel);
                if(scan.SampleRate!=Track.Rate || scan.seconds<=0)return false;
                pcm=scan.PcmHash;
            }
            catch(Exception e) when(e is IOException or InvalidDataException or UnauthorizedAccessException or
                FormatException or ArgumentException or OverflowException or NotSupportedException){return false;}
            cancel.ThrowIfCancellationRequested();
            var documents=new ProjectStore(db);
            if(documents.Active!=Project || documents.Read(Project) is not { } project || project.Voice!=item.Voice ||
                project.Options.Profile!=null || db.Get(Key(Project))!=JsonSerializer.Serialize(this) ||
                db.Items.Find(id)!=null)
                throw new IOException("The script changed. Reopen it before resuming.");
            var options=project.Options;
            var script=project.Script.Split(['\r','\n'],StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries);
            if(script.Length!=progress.Takes.Length || item.Script!=script[Index] ||
                Request!=ParagraphProgress.Fingerprint(project.Script,project.Voice,
                    DraftOptions.SpeedFor(project.Voice,options.Speed),options.Pause,options.ParagraphRulesKey(project.Script,db.Get("dict")),
                    options.PitchFor(project.Voice,null),options.ParagraphPause))
                throw new IOException("The paragraph text or settings changed. Retry the current script.");
            item.Id=id;
            documents.SaveParagraph(item,settings,Project,progress,Index,pcm);
        }
        finally {guard?.Dispose();}
        // The library is authoritative after commit. A leftover proof alone cannot restore a take.
        try {File.Delete(Proof);}
        catch(Exception e) when(e is IOException or UnauthorizedAccessException) { }
        return true;
    }
}
