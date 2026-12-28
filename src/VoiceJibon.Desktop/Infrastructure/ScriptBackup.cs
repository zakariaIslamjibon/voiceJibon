using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NAudio.Wave;

namespace VoiceJibon;

// One local script. The manifest uses take indexes rather than library IDs or file paths.
internal sealed partial class ScriptBackup
{
    const int MaxMetadata=4*1024*1024;
    const long MaxAudio=2L*1024*1024*1024;
    const string Signature="VJB01PCM";
    internal sealed record Clip(string Kind,string Title,string Script,string Voice,string Settings,
        DateTime Created,string Hash);
    internal sealed record Manifest(string Type,string Script,string Voice,DraftOptions Options,
        Clip[] Clips,int Selected,int A,int B,ProductionInfo? Production=null);
    readonly Manifest data;
    readonly string[] sources;
    ScriptBackup(Manifest data,string[] sources) { this.data=data;this.sources=sources; }

    internal static ScriptBackup Capture(Library db,string projectId)
    {
        var p=new ProjectStore(db).Read(projectId) ?? throw new IOException("Open a saved script first.");
        if(p.Options.Profile!=null || p.Takes.Length>200 || p.Takes.Distinct().Count()!=p.Takes.Length)
            throw new IOException("Choose an original-voice script with up to 200 recordings.");
        var rows=new List<Clip>();
        var paths=new List<string>();
        foreach(string id in p.Takes)
        {
            if(!Guid.TryParseExact(id,"N",out _) || db.Items.Find(id) is not {PrivatePath:null} item ||
                item.Kind is not ("speech" or "edit") || !File.Exists(item.FileName))
                throw new IOException("Check missing or private recordings in Project info and takes.");
            var hash=db.Get(AudioRecovery.Key(item));
            if(hash.Length!=64) throw new IOException("Review each recording in the player before backing up.");
            rows.Add(new(item.Kind,item.Title,item.Script,item.Voice,db.Get("take-"+id),item.Created,hash));
            paths.Add(item.FileName);
        }
        var pair=TakePair.Load(db,p);
        if(pair==null && db.Get(TakePair.Key(p.Id))!="") throw new IOException("Review the saved comparison first.");
        int Index(string? id)
        {
            if(id==null) return -1;
            int n=Array.IndexOf(p.Takes,id);
            return n>=0?n:throw new IOException("Choose an available take for this project.");
        }
        var manifest=new Manifest(p.Type,p.Script,p.Voice,p.Options,[..rows],Index(p.Selected),Index(pair?.A),Index(pair?.B));
        Validate(manifest);
        return new(manifest,[..paths]);
    }

    static void Validate(Manifest? m)
    {
        if(m is not {Clips.Length:<=501, Script:not null, Type.Length:>0 and <=128, Options:
            {Profile:null,Title.Length:<=512,Speed:>=.6 and <=1.6,Pause:>=0 and <=2000,ParagraphPause:null or >=0 and <=2000,Pitch:>=-3 and <=3,Position:not null}} ||
            !double.IsFinite(m.Options.Position.Vertical) || LocalVoice.Get(m.Voice)==null ||
            m.Options.ProjectRules is { Length:>8192 } ||
            m.Options.BengaliPhraseRules is { } pairs && PhraseReadings.Parse(pairs).Count==0)
            throw new IOException("Choose a supported original-voice script backup.");
        if(m.Production is { } info) { ValidateProduction(m,info);return; }
        if(m.Clips.Length>200) throw new IOException("Choose a script with up to 200 takes.");
        foreach(var c in m.Clips)
            if(c is not {Title:not null,Script:not null,Settings.Length:<=2048,Hash.Length:64} ||
                !(c.Kind=="speech" && LocalVoice.Get(c.Voice)!=null ||
                  c.Kind=="edit" && c.Voice=="Mono" && c.Settings.StartsWith("Replace passage · ",StringComparison.Ordinal)))
                throw new IOException("Backups support original speech and passage revisions only.");
        bool Valid(int n)=>n>=-1 && n<m.Clips.Length;
        if(!Valid(m.Selected) || !Valid(m.A) || !Valid(m.B) || (m.A<0)!=(m.B<0) ||
            m.A>=0 && (m.A==m.B || m.Clips[m.A].Kind!="speech" || m.Clips[m.B].Kind!="speech" ||
                m.Clips[m.A].Script.ReplaceLineEndings()!=m.Clips[m.B].Script.ReplaceLineEndings()))
            throw new IOException("Check the selected recording and the saved pair.");
    }

    static byte[] ReadHeader(BinaryReader input)
    {
        if(!input.ReadBytes(8).AsSpan().SequenceEqual(Encoding.ASCII.GetBytes(Signature)))
            throw new IOException("Select a voiceJibon script backup.");
        int size=input.ReadInt32();
        if(size is <=0 or >MaxMetadata) throw new IOException("Invalid backup header.");
        var expected=input.ReadBytes(32);
        var bytes=input.ReadBytes(size);
        if(bytes.Length!=size || !expected.AsSpan().SequenceEqual(SHA256.HashData(bytes)))
            throw new IOException("The project data is incomplete or has changed.");
        return bytes;
    }

    static void CopyPcm(Stream input,long count,Stream? output,string expected,CancellationToken token,
        IncrementalHash? ordered=null)
    {
        using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer=new byte[65536];
        while(count>0)
        {
            token.ThrowIfCancellationRequested();
            int n=(int)Math.Min(count,buffer.Length);
            input.ReadExactly(buffer,0,n);
            hash.AppendData(buffer,0,n);
            ordered?.AppendData(buffer,0,n);
            output?.Write(buffer,0,n);
            count-=n;
        }
        if(Convert.ToHexString(hash.GetHashAndReset())!=expected)
            throw new IOException("Audio does not match this project. Check the original recording or backup.");
    }

    public void Write(string path,CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var bytes=JsonSerializer.SerializeToUtf8Bytes(data);
        if(bytes.Length>MaxMetadata) throw new IOException("Script and take details exceed the 4 MiB backup limit.");
        var temp=Path.Combine(Path.GetDirectoryName(path)!,Guid.NewGuid().ToString("N")+".partial");
        var created=File.Open(temp,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None);
        try
        {
            using(created)
            {
                using var writer=new BinaryWriter(created,Encoding.UTF8,true);
                writer.Write(Encoding.ASCII.GetBytes(Signature));
                writer.Write(bytes.Length);
                writer.Write(SHA256.HashData(bytes));
                writer.Write(bytes);
                long budget=MaxAudio;
                for(int i=0;i<sources.Length;i++)
                {
                    token.ThrowIfCancellationRequested();
                    using var file=new WaveFileReader(sources[i]);
                    if(!AudioCrop.Compatible(file) || file.Length<=0 || file.Length>budget)
                        throw new IOException("Use up to 2 GiB of 22,050 Hz mono speech.");
                    budget-=file.Length;
                    writer.Write(file.Length);
                    CopyPcm(file,file.Length,created,data.Clips[i].Hash,token);
                }
                writer.Flush();
                created.Flush(true);
                created.Position=0;
                using var reader=new BinaryReader(created,Encoding.UTF8,true);
                if(!ReadHeader(reader).AsSpan().SequenceEqual(bytes)) throw new IOException("Cannot verify the backup.");
                ReadAudio(reader,data,null,token);
            }
            token.ThrowIfCancellationRequested();
            File.Move(temp,path,false);
        }
        finally { File.Delete(temp); }
    }

    static void ReadAudio(BinaryReader reader,Manifest manifest,Pending? pending,CancellationToken token)
    {
        long budget=MaxAudio;
        using var ordered=manifest.Production is {Master:true}?IncrementalHash.CreateHash(HashAlgorithmName.SHA256):null;
        long elapsedMs=0;
        byte[]? silence=null;
        for(int i=0;i<manifest.Clips.Length;i++)
        {
            var clip=manifest.Clips[i];
            bool master=ordered!=null && i==manifest.Clips.Length-1;
            if(master && Convert.ToHexString(ordered!.GetHashAndReset())!=clip.Hash)
                throw new IOException("The master recording does not match the section order. Render it again.");
            token.ThrowIfCancellationRequested();
            var size=reader.ReadInt64();
            if(size<=0 || size%2!=0 || size>budget || size>reader.BaseStream.Length-reader.BaseStream.Position)
                throw new IOException("Invalid recording length in the backup.");
            budget-=size;
            if(pending==null) CopyPcm(reader.BaseStream,size,null,clip.Hash,token,master?null:ordered);
            else pending.Stage(reader.BaseStream,size,clip,token,master?null:ordered);
            if(ordered!=null && i<manifest.Clips.Length-2)
            {
                int frames=Sequence.PauseFrames(manifest.Production!.Sections[i].PauseAfterMs,ref elapsedMs);
                if(frames>0) ordered.AppendData(silence??=new byte[88200],0,frames*2);
            }
        }
        if(reader.BaseStream.Position!=reader.BaseStream.Length) throw new IOException("Unexpected data in the backup.");
    }

    internal static Pending Read(string path,CancellationToken token,string? production=null)
    {
        token.ThrowIfCancellationRequested();
        using var file=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.Read);
        using var reader=new BinaryReader(file);
        var data=JsonSerializer.Deserialize<Manifest>(ReadHeader(reader)) ?? throw new IOException("Invalid project.");
        Validate(data);
        if(data.Production?.Kind!=production)
            throw new IOException("Choose a backup for this workspace. Open books in Audiobooks, episodes in Podcasts and scripts in Projects.");
        var pending=new Pending(data);
        try { ReadAudio(reader,data,pending,token);return pending; }
        catch { pending.Dispose();throw; }
    }

    internal sealed partial class Pending(Manifest data) : IDisposable
    {
        readonly List<Item> items=[];
        bool closed;
        internal string Name=>string.IsNullOrWhiteSpace(data.Options.Title)?"Untitled script":data.Options.Title;
        readonly List<FileStream> guards=[];
        void ReleaseFiles()
        {
            foreach(var file in guards) file.Dispose();
            guards.Clear();
        }
        internal void Stage(Stream input,long size,Clip clip,CancellationToken token,IncrementalHash? ordered)
        {
            var item=new Item{Title=clip.Title,Script=clip.Script,Voice=clip.Voice,Created=clip.Created,Kind=clip.Kind};
            Directory.CreateDirectory(Path.GetDirectoryName(item.FileName)!);
            using(var file=File.Open(item.FileName,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {
                items.Add(item);
                using var wave=new WaveFileWriter(file,new WaveFormat(Track.Rate,16,1));
                CopyPcm(input,size,wave,clip.Hash,token,ordered);
            }
            guards.Add(File.Open(item.FileName,FileMode.Open,FileAccess.Read,FileShare.Read));
            if(Media.Scan(item.FileName,token).PcmHash!=clip.Hash) throw new IOException("Cannot verify the restored WAV.");
        }

        internal ScriptProject Commit(Library db,CancellationToken token)
        {
            if(data.Production!=null || closed || items.Count!=data.Clips.Length) throw new IOException("Read the script backup again.");
            token.ThrowIfCancellationRequested();
            var title=Name.Length<=109?Name:Name[..(char.IsHighSurrogate(Name[108])?108:109)];
            var p=ScriptProject.New(title,data.Type,data.Script,data.Voice) with
            {
                Options=data.Options with {Title=title+" · Restored",Position=data.Options.Position.Within(data.Script.Length)},
                Selected=data.Selected<0?null:items[data.Selected].Id,Takes=items.Select(t=>t.Id).ToArray()
            };
            var prefs=new List<Preference>{new("project/"+p.Id,JsonSerializer.Serialize(p))};
            if(data.A>=0)
            {
                var pair=new TakePair(p.Takes[data.A],p.Takes[data.B],data.Clips[data.A].Hash,data.Clips[data.B].Hash);
                prefs.Add(new(TakePair.Key(p.Id),JsonSerializer.Serialize(pair)));
            }
            Persist(db,prefs,token);
            return p;
        }

        void Persist(Library db,List<Preference> prefs,CancellationToken token,Preference? index=null)
        {
            for(int i=0;i<items.Count;i++)
            {
                prefs.Add(new(AudioRecovery.Key(items[i]),data.Clips[i].Hash));
                prefs.Add(new("take-"+items[i].Id,data.Clips[i].Settings));
            }
            try
            {
                db.Items.AddRange(items);
                db.Preferences.AddRange(prefs);
                token.ThrowIfCancellationRequested();
                if(index==null) db.SaveChanges();
                else db.Put(index.Key,index.Value);
                closed=true;
            }
            catch
            {
                foreach(var row in items) db.Entry(row).State=EntityState.Detached;
                foreach(var row in prefs) db.Entry(row).State=EntityState.Detached;
                if(index!=null && db.Preferences.Local.FindEntry(index.Key) is { } entry) entry.State=EntityState.Detached;
                throw;
            }
            finally { ReleaseFiles(); }
        }

        public void Dispose()
        {
            if(closed) return;
            closed=true;
            ReleaseFiles();
            foreach(var row in items) File.Delete(row.FileName);
        }
    }
}
