using System.Security.Cryptography;
using System.Text.Json;

namespace VoiceJibon;

// The draft is already saved. Persist only a range and a binding to the original request.
internal sealed record PassageRetry(int Start,int Length,string Fingerprint)
{
    internal static string Key(string project) => "passage-retry/"+project;

    static string Bind(string project,string draft,string voice,int start,int length) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new {project,draft,voice,start,length})));

    internal static string Create(string project,string draft,string voice,int start,int length)
    {
        if(LocalVoice.Get(voice)==null || !ValidRange(draft,start,length)) return "";
        return JsonSerializer.Serialize(new PassageRetry(start,length,Bind(project,draft,voice,start,length)));
    }

    static bool ValidRange(string draft,int start,int length) =>
        start>=0 && length>0 && start<=draft.Length-length &&
        !char.IsLowSurrogate(draft[start]) && !char.IsHighSurrogate(draft[start+length-1]) &&
        !draft.AsSpan(start,length).IsWhiteSpace();

    internal static PassageRetry? Load(string json,string project,string draft,string voice,string? profile)
    {
        if(profile!=null || LocalVoice.Get(voice)==null || string.IsNullOrEmpty(json) || json.Length>512) return null;
        try
        {
            var retry=JsonSerializer.Deserialize<PassageRetry>(json);
            return retry!=null && ValidRange(draft,retry.Start,retry.Length) &&
                retry.Fingerprint==Bind(project,draft,voice,retry.Start,retry.Length) ? retry : null;
        }
        catch(JsonException) { return null; }
    }
}
