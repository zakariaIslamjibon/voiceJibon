using System.Security.Cryptography;
using System.Text.Json;

namespace VoiceJibon;

// Only a digest of the ordered recordings, never a duplicate manuscript.
internal sealed record ProductionAudio(string Id,string Sequence,string Pcm)
{
    internal static string Key(string project)=>"assembled/"+project;

    internal static string Order(Chapter[] sections)
    {
        if(sections.Length==0 || sections.Any(c=>!Guid.TryParseExact(c.Clip,"N",out _))) return "";
        // Retain the identity of all old gapless masters. The final turn has
        // no following speaker, even if it was moved from earlier in the script.
        var gaps=sections.Take(sections.Length-1).Select(c=>c.PauseAfterMs).ToArray();
        var clips=sections.Select(c=>c.Clip);
        var data=gaps.Any(ms=>ms!=0)?JsonSerializer.SerializeToUtf8Bytes(new {clips,gaps}):
            JsonSerializer.SerializeToUtf8Bytes(clips);
        return Convert.ToHexString(SHA256.HashData(data));
    }

    internal static string Report(Media.ScanResult data)
    {
        if(data.SampleRate!=Track.Rate || data.PcmHash.Length!=64 || !double.IsFinite(data.Rms) ||
            data.Rms<=0 || !double.IsFinite(data.seconds) || data.seconds<=0)
            throw new IOException("The assembled recording is silent or unreadable. Review the source sections.");
        var warnings=new List<string>();
        if(data.NearFullSamples>0) warnings.Add("near-full samples");
        if(data.LongestPause>=3) warnings.Add("long pause");
        if(data.Rms<.01) warnings.Add("low level");
        return warnings.Count==0 ? "Signal checked" : "Review "+string.Join(", ",warnings);
    }

    internal static void Save(Library db,ProductionStore store,string project,Chapter[] sections,Item mix,Media.ScanResult data)
    {
        var order=Order(sections);
        if(order=="" || store.Active.Key!=project || !store.Read(project).SequenceEqual(sections))
            throw new IOException("The production changed. Reopen it before assembling.");
        if(mix.Kind is not ("audiobook" or "podcast") || mix.PrivatePath!=null)
            throw new IOException("Choose a complete book or episode.");
        var info=Report(data);
        var row=new ProductionAudio(mix.Id,order,data.PcmHash);
        new ProjectStore(db).SaveSpeech(mix,info,"",(Key(project),JsonSerializer.Serialize(row)),data.PcmHash);
    }

    internal static Item? Find(Library db,string key,Chapter[] sections,bool podcast)
    {
        if(db.Get(Key(key)) is not {Length:>0 and <=512} saved) return null;
        try
        {
            var row=JsonSerializer.Deserialize<ProductionAudio>(saved);
            if(row?.Sequence?.Length!=64 || row.Pcm?.Length!=64 || !Guid.TryParseExact(row.Id,"N",out _) ||
                row.Sequence!=Order(sections) || db.Items.Find(row.Id) is not {PrivatePath:null} item ||
                item.Kind!=(podcast?"podcast":"audiobook") || db.Get(AudioRecovery.Key(item))!=row.Pcm ||
                !File.Exists(item.FileName)) return null;
            return item;
        }
        catch(JsonException) { return null; }
    }
}
