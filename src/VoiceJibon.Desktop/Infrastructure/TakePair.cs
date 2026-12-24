using System.Text.Json;

namespace VoiceJibon;

// A project can remember one original-voice comparison without copying any script or audio.
internal sealed record TakePair(string A,string B,string FirstHash,string SecondHash)
{
    internal static string Key(string project)=>"take-pair/"+project;

    internal static bool Eligible(ScriptProject? project,Item a,Item? b)=>
        project!=null && a is {Kind:"speech",PrivatePath:null} && b is {Kind:"speech",PrivatePath:null} &&
        a.Id!=b.Id && Guid.TryParseExact(a.Id,"N",out _) && Guid.TryParseExact(b.Id,"N",out _) &&
        project.Takes.Contains(a.Id) && project.Takes.Contains(b.Id) && SignatureSession.SameScript(a,b);

    internal static TakePair? Load(Library db,ScriptProject project)
    {
        if(db.Get(Key(project.Id)) is not {Length:>0 and <=512} raw) return null;
        try
        {
            var row=JsonSerializer.Deserialize<TakePair>(raw);
            return row!=null && row.Matches(db,project) ? row : null;
        }
        catch(JsonException) { return null; }
    }

    bool Matches(Library db,ScriptProject project)=>
        FirstHash?.Length==64 && SecondHash?.Length==64 && Guid.TryParseExact(A,"N",out _) &&
        Guid.TryParseExact(B,"N",out _) && db.Items.Find(A) is { } a && db.Items.Find(B) is { } b &&
        Eligible(project,a,b) && db.Get(AudioRecovery.Key(a))==FirstHash && db.Get(AudioRecovery.Key(b))==SecondHash &&
        File.Exists(a.FileName) && File.Exists(b.FileName);

    internal static async Task<TakePair> Save(Library db,string key,Item a,Item b,Func<bool> stillOpen)
    {
        var store=new ProjectStore(db);
        if(key!=store.Active || !Eligible(store.Read(key),a,b))
            throw new IOException("Choose two original readings of the same script in this project.");
        var pair=new TakePair(a.Id,b.Id,db.Get(AudioRecovery.Key(a)),db.Get(AudioRecovery.Key(b)));
        using var first=File.Open(a.FileName,FileMode.Open,FileAccess.Read,FileShare.Read);
        using var second=File.Open(b.FileName,FileMode.Open,FileAccess.Read,FileShare.Read);
        if(!await pair.Verify(db) || store.Active!=key || store.Read(key) is not { } current || !pair.Matches(db,current))
            throw new IOException("The project or recording changed. Review both takes before saving.");
        if(!stillOpen()) throw new OperationCanceledException();
        db.Put(Key(key),JsonSerializer.Serialize(pair));
        return pair;
    }

    internal async Task<bool> Verify(Library db) =>
        db.Items.Find(A) is { } a && db.Items.Find(B) is { } b &&
        await AudioRecovery.Matches(a,FirstHash) && await AudioRecovery.Matches(b,SecondHash);
}
