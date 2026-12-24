using System.Security.Cryptography;
using System.Text.Json;

namespace VoiceJibon;

// Reuse only original-model speech. A recording is fitted to the latest cue times at assembly.
internal sealed record DubLine(string Request,string Take,string Pcm)
{
    internal static string Key(string track,int index)=>$"dub-line/{track}/{index}";

    internal static string RequestFor(string key,Caption cue,string spoken,string voice,double speed,int pause)
    {
        if(cue.Reference!=null || LocalVoice.Get(voice)==null) return "";
        return Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(
            new {key,cue.Text,spoken,voice,speed,pause})));
    }

    internal static string Save(string request,Item item,string pcm) =>
        request.Length==64 && item is {Kind:"speech", PrivatePath:null} && pcm.Length==64 ?
            JsonSerializer.Serialize(new DubLine(request,item.Id,pcm)) : "";

    internal static async Task<Item?> Find(Library db,string key,string request,Caption cue,string model)
    {
        if(request.Length!=64 || cue.Reference!=null || db.Get(key) is not {Length:>0 and <=512} value) return null;
        try
        {
            var line=JsonSerializer.Deserialize<DubLine>(value);
            if(line?.Request!=request || !Guid.TryParseExact(line.Take,"N",out _) || line.Pcm?.Length!=64 ||
                db.Items.Find(line.Take) is not { Kind:"speech", PrivatePath:null } take ||
                take.Script!=cue.Text || take.Voice!=model || db.Get(AudioRecovery.Key(take))!=line.Pcm ||
                !File.Exists(take.FileName)) return null;
            var data=await Task.Run(()=>Media.Scan(take.FileName));
            return data.SampleRate==Track.Rate && data.PcmHash==line.Pcm ? take : null;
        }
        catch(Exception ex) when(ex is JsonException or IOException or InvalidDataException or FormatException or
            ArgumentException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}

// The last complete mix belongs to one local source, transcript version and narrator.
internal sealed record DubComparison(string Id,string Request,string Pcm)
{
    internal static string Key(string track)=>"dub-compare/"+track;

    internal static string RequestFor(CaptionTrack track,string model) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new {track.TrackKey,track.Version,model})));

    internal static void Save(Library db,CaptionTrack track,string request,Item mix)
    {
        var pcm=db.Get(AudioRecovery.Key(mix));
        if(mix.Kind=="dub" && pcm.Length==64)
            db.Put(Key(track.TrackKey),JsonSerializer.Serialize(new DubComparison(mix.Id,request,pcm)));
    }

    internal static Item? Find(Library db,CaptionTrack track,string model)
    {
        if(db.Get(Key(track.TrackKey)) is not {Length:>0 and <=512} json) return null;
        try
        {
            var entry=JsonSerializer.Deserialize<DubComparison>(json);
            if(entry?.Pcm?.Length!=64 || !Guid.TryParseExact(entry.Id,"N",out _) ||
                entry.Request!=RequestFor(track,model) || !track.Current(track.Version) ||
                db.Items.Find(entry.Id) is not {Kind:"dub",PrivatePath:null} item ||
                db.Get(AudioRecovery.Key(item))!=entry.Pcm || !File.Exists(item.FileName)) return null;
            return item;
        }
        catch(JsonException) { return null; }
    }
}
