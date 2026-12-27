using System.Security.Cryptography;
using System.Text.Json;

namespace VoiceJibon;

// Paragraph count, not predicted playback time. Include recovered takes in the completed fraction.
internal readonly record struct ParagraphMeter(int Index,int Total,int Completed)
{
    internal double Percent(int workerPercent)=>(100d*Completed+Math.Clamp(workerPercent,0,99))/Total;
    internal string Label(int workerPercent)=>$"Paragraph {Index+1} of {Total} · {(int)Percent(workerPercent)}%";
}

// One partial original-voice batch per project. Only the request fingerprint and take IDs are saved.
internal sealed record ParagraphProgress(string Request, string?[] Takes)
{
    internal static string Key(string project) => "paragraph-retry/"+project;

    internal static string Fingerprint(string draft,string voice,double speed,int pause,string rules,int pitch,int? paragraph)
    {
        // Preserve earlier request identities when sentence and paragraph pauses are linked.
        var request=paragraph.HasValue ? JsonSerializer.SerializeToUtf8Bytes(new {draft,voice,speed,pause,rules,pitch,paragraph}) :
            pitch==0 ? JsonSerializer.SerializeToUtf8Bytes(new {draft,voice,speed,pause,rules}) :
            JsonSerializer.SerializeToUtf8Bytes(new {draft,voice,speed,pause,rules,pitch});
        return Convert.ToHexString(SHA256.HashData(request));
    }
    internal static ParagraphProgress Open(string saved, string draft, string[] lines, string voice,
        double speed, int pause, string rules, Func<string,Item?> find, int pitch=0,int? paragraph=null)
    {
        var hash=Fingerprint(draft,voice,speed,pause,rules,pitch,paragraph);
        var result=new ParagraphProgress(hash,new string?[lines.Length]);
        if(string.IsNullOrEmpty(saved)) return result;
        ParagraphProgress? previous;
        try { previous=JsonSerializer.Deserialize<ParagraphProgress>(saved); }
        catch(JsonException) { return result; }
        if(previous?.Request!=hash || previous.Takes?.Length!=lines.Length) return result;
        var used=new HashSet<string>();
        for(int n=0;n<lines.Length;n++)
        {
            if(previous.Takes[n] is not string id || !Guid.TryParseExact(id,"N",out _) ||
                find(id) is not { Kind:"speech" } take || take.Voice!=voice || take.Script!=lines[n] ||
                !File.Exists(take.FileName) || !used.Add(id)) continue;
            result.Takes[n]=id;
        }
        return result;
    }
    internal async Task<int> Verify(Library db,CancellationToken token)
    {
        var reused=0;
        for(int i=0;i<Takes.Length;i++)
        {
            token.ThrowIfCancellationRequested();
            if(Takes[i] is not string id) continue;
            if(db.Items.Find(id) is { } take && await AudioRecovery.Matches(take,db.Get(AudioRecovery.Key(take)),token))
                reused++;
            else Takes[i]=null;
        }
        return reused;
    }
    internal string Save() => JsonSerializer.Serialize(this);
}
