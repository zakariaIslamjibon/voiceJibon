using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using System.Text.Json;
using System.Runtime.InteropServices;

namespace VoiceJibon;

[DbContext(typeof(Library)),Migration("20261225000100_ConditionedVoices")]
public class ConditionedVoices : Migration
{
    protected override void Up(MigrationBuilder m)=>m.Sql("""
        CREATE TABLE VoiceProfiles(
            Id TEXT PRIMARY KEY, Dataset TEXT NOT NULL, Revision TEXT NOT NULL
            REFERENCES DatasetRevisions(Revision) ON DELETE RESTRICT,
            Info BLOB NOT NULL, Preview BLOB NOT NULL, Version TEXT NOT NULL);
        CREATE INDEX VoiceDependencies ON VoiceProfiles(Dataset);
        """);
    protected override void Down(MigrationBuilder m)=>m.Sql("DROP TABLE VoiceProfiles;");
}

// Windows DPAPI with the current user's credentials. Never fall back to clear text.
internal static class UserVault
{
    [StructLayout(LayoutKind.Sequential)]
    struct Blob { internal int Length; internal IntPtr Data; }
    [DllImport("crypt32.dll",SetLastError=true)]
    static extern bool CryptProtectData(ref Blob data,IntPtr label,IntPtr entropy,IntPtr reserved,IntPtr prompt,int flags,out Blob result);
    [DllImport("crypt32.dll",SetLastError=true)]
    static extern bool CryptUnprotectData(ref Blob data,IntPtr label,IntPtr entropy,IntPtr reserved,IntPtr prompt,int flags,out Blob result);
    [DllImport("kernel32.dll")]
    static extern IntPtr LocalFree(IntPtr memory);
    internal static byte[] Protect(byte[] input)=>Transform(input,true);
    internal static byte[] Unprotect(byte[] input)=>Transform(input,false);
    static byte[] Transform(byte[] input,bool protect)
    {
        var pin=GCHandle.Alloc(input,GCHandleType.Pinned);
        Blob source=new(){Data=pin.AddrOfPinnedObject(),Length=input.Length},output=default;
        try
        {
            bool ok=protect?CryptProtectData(ref source,0,0,0,0,1,out output)
                           :CryptUnprotectData(ref source,0,0,0,0,1,out output);
            if(!ok) throw new IOException("Windows could not unlock this profile. Check the Windows account and try again.");
            var bytes=new byte[output.Length];
            Marshal.Copy(output.Data,bytes,0,bytes.Length);
            if(!protect) Marshal.Copy(new byte[bytes.Length],0,output.Data,bytes.Length);
            return bytes;
        }
        finally {pin.Free();if(output.Data!=0) LocalFree(output.Data);}
    }
}

internal sealed record VoiceCard(string Id,Guid Dataset,Guid Revision,string[] Samples,string Name,string Description,
    string Variety,string Tags,string Voice,DateTime Created,bool Favorite=false)
{
    internal string Language=>Voice switch {"en"=>"English","swara_mix"=>"Mixed",_=>"Bengali"};
    internal string Engine=>Voice switch {"en"=>"Piper","swara_mix"=>"Tiny Swara + Piper",_=>"Tiny Swara"};
    internal VoicePermit Permit=>new(Dataset,Revision,Conditioning.Use);
    internal string[] TagList()=>Tags.Normalize().Split([',',';','\r','\n'],
        StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries)
        .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    internal bool Matches(string query,bool favorites,string? tag)
    {
        if(favorites && !Favorite) return false;
        if(tag!=null && !TagList().Contains(tag.Normalize(),StringComparer.OrdinalIgnoreCase)) return false;
        var words=query.Normalize().Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries);
        var metadata=string.Join("\n",Name,Description,Variety,Tags,Language,Engine,"OpenVoice V2").Normalize();
        return words.All(word=>metadata.Contains(word,StringComparison.OrdinalIgnoreCase));
    }
}
internal sealed record SavedVoice(VoiceCard Card,long Bytes,string Version);
internal static class Conditioning
{
    internal const VoiceUse Use=VoiceUse.Synthesis|VoiceUse.Conversion;
    internal static bool Eligible(VoiceClip c)=>c.Seconds is >=2 and <=25 &&
        c.Check(RecordingPolicy.General).State is "Ready" or "Review manually";
    internal static void Validate(VoiceSet set,VoiceCard card)
    {
        if(card.Dataset!=set.Id || card.Revision!=set.Revision || card.Voice is not ("swara" or "swara_m" or "en" or "swara_mix") ||
           string.IsNullOrWhiteSpace(card.Name) || card.Samples.Length is <1 or >6 ||
           card.Samples.Distinct().Count()!=card.Samples.Length ||
           card.Samples.Any(id=>!set.Clips.Any(c=>c.Id==id && Eligible(c))))
            throw new IOException("Choose one to six eligible samples from the current revision and enter a name.");
    }

    internal static async Task<object> Prepare(DatasetStore store,VoiceCard card,AudioStage stage,string script,string voice,
        double speed,int pause,CancellationToken ct,int? paragraphMs=null)
    {
        var set=store.Get(card.Dataset);
        Validate(set,card);
        if(string.IsNullOrWhiteSpace(script) || voice is not ("en" or "swara" or "swara_m" or "swara_mix"))
            throw new IOException("Choose Tiny Swara, Piper or the mixed preview and enter a script.");
        if(store.Authorize(set.Id,Use)!=card.Permit) throw new IOException("Review the updated dataset.");
        foreach(var id in card.Samples)
        {
            ct.ThrowIfCancellationRequested();
            using var wave=store.Open(set,id,ct);
            // Rewrap decoded PCM. No transcript, path or source tags enter the worker.
            using var writer=new NAudio.Wave.WaveFileWriter(stage.Sample(id),wave.WaveFormat);
            await wave.CopyToAsync(writer,ct).ConfigureAwait(false);
        }
        store.CheckPermit(card.Permit);
        return new {text=script,voice,speed,pause,paragraph_pause=paragraphMs,conditioning=stage.Key,samples=card.Samples,consent=true};
    }
}

internal sealed partial class DatasetStore
{
    internal void CheckPermit(VoicePermit permit,string? profile=null)=>Run((c,t)=>{
        var live=Current(c,t,permit.Id,permit.Revision);
        CheckLocal(live);
        if(permit.Use!=Conditioning.Use || !live.Rights.Allows(permit.Use,Today) || live.Step!=0)
            throw new IOException("Review synthesis and conversion permissions in Dataset manager.");
        if(profile!=null) RequireProfile(c,t,profile,permit);
        return true;
    });
    static void RequireProfile(SqliteConnection c,SqliteTransaction t,string profile,VoicePermit permit)
    {
        using var cmd=Command(c,t,"SELECT 1 FROM VoiceProfiles WHERE Id=$p0 AND Dataset=$p1 AND Revision=$p2",
            profile,permit.Id.ToString(),permit.Revision.ToString());
        if(cmd.ExecuteScalar()==null) throw new IOException("Profile unavailable. Select a saved voice again.");
    }
    internal void AcceptVoice(VoiceCard card,string? profile=null)=>Accept(card.Permit,(c,t)=>{
        if(profile!=null) RequireProfile(c,t,profile,card.Permit);
        Conditioning.Validate(Current(c,t,card.Dataset,card.Revision),card);
    });
    internal void SaveVoice(VoiceCard card,byte[] preview)
    {
        if(preview.Length is <100 or >16_000_000) throw new IOException("Use a shorter preview.");
        using(var wave=new NAudio.Wave.WaveFileReader(new MemoryStream(preview)))
            if(wave.Length==0 || wave.WaveFormat.SampleRate!=22050 || wave.WaveFormat.Channels!=1) throw new IOException("Invalid preview.");
        var info=UserVault.Protect(JsonSerializer.SerializeToUtf8Bytes(card));
        var audio=UserVault.Protect(preview);
        Accept(card.Permit,(c,t)=>{
            Conditioning.Validate(Current(c,t,card.Dataset,card.Revision),card);
            Execute(c,t,"INSERT INTO VoiceProfiles VALUES($p0,$p1,$p2,$p3,$p4,$p5)",card.Id,card.Dataset.ToString(),
                card.Revision.ToString(),info,audio,Guid.NewGuid().ToString("N"));
        });
    }
    internal SavedVoice[] Profiles()=>Run((c,t)=>{
        using var cmd=Command(c,t,"SELECT Id,Dataset,Revision,Info,length(Info)+length(Preview),Version FROM VoiceProfiles ORDER BY rowid DESC");
        using var r=cmd.ExecuteReader();
        var list=new List<SavedVoice>();
        while(r.Read())
        {
            var a=JsonSerializer.Deserialize<VoiceCard>(UserVault.Unprotect((byte[])r[3]));
            if(a==null || a.Id!=r.GetString(0) || a.Dataset.ToString()!=r.GetString(1) || a.Revision.ToString()!=r.GetString(2))
                throw new IOException("Profile information is damaged. Check the local backup.");
            list.Add(new(a,r.GetInt64(4),r.GetString(5)));
        }
        return list.ToArray();
    });
    internal byte[] LoadPreview(VoiceCard card)
    {
        byte[]? preview=null;
        Accept(card.Permit,(c,t)=>{
            RequireProfile(c,t,card.Id,card.Permit);
            using var cmd=Command(c,t,"SELECT Preview FROM VoiceProfiles WHERE Id=$p0",card.Id);
            preview=UserVault.Unprotect((byte[])cmd.ExecuteScalar()!);
        });
        return preview!;
    }
    internal void EditVoice(SavedVoice entry,string name,string description,bool favorite,
        string? variety=null,string? tags=null)=>Run((c,t)=>{
        if(string.IsNullOrWhiteSpace(name)) throw new IOException("Enter a voice name.");
        if(name.Length>300 || description.Length>30000 || variety?.Length>300 || tags?.Length>300)
            throw new IOException("Shorten the profile fields and try again.");
        var changed=entry.Card with {Name=name.Trim(),Description=description,Favorite=favorite,
            Variety=variety?.Trim()??entry.Card.Variety,Tags=tags?.Trim()??entry.Card.Tags};
        using var cmd=Command(c,t,"UPDATE VoiceProfiles SET Info=$p0,Version=$p1 WHERE Id=$p2 AND Version=$p3",
            UserVault.Protect(JsonSerializer.SerializeToUtf8Bytes(changed)),Guid.NewGuid().ToString("N"),entry.Card.Id,entry.Version);
        if(cmd.ExecuteNonQuery()!=1) throw new IOException("The profile changed. Reopen My voices.");
        return true;
    },true);
    internal void DeleteVoice(SavedVoice entry)=>Run((c,t)=>{
        using var cmd=Command(c,t,"DELETE FROM VoiceProfiles WHERE Id=$p0 AND Version=$p1",entry.Card.Id,entry.Version);
        if(cmd.ExecuteNonQuery()!=1) throw new IOException("The profile changed. Reopen My voices.");
        return true;
    },true);
}
