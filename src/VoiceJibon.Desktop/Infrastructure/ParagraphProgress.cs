using System.Security.Cryptography;
using System.Text.Json;

namespace VoiceJibon;

// One partial original-voice batch per project. Only the request fingerprint and take IDs are saved.
internal sealed record ParagraphProgress(string Request, string?[] Takes)
{
    internal static string Key(string project) => "paragraph-retry/"+project;

    internal static ParagraphProgress Open(string saved, string draft, string[] lines, string voice,
        double speed, int pause, string rules, Func<string,Item?> find)
    {
        var hash=Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(
            new {draft,voice,speed,pause,rules})));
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
    internal string Save() => JsonSerializer.Serialize(this);
}
