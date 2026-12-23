using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using NAudio.Wave;

namespace VoiceJibon;

[DbContext(typeof(Library)), Migration("20261224000100_VoiceDatasets")]
public class VoiceDatasets : Migration
{
    protected override void Up(MigrationBuilder migration) => migration.Sql("""
        CREATE TABLE DatasetRevisions (
            Seq INTEGER PRIMARY KEY, Dataset TEXT NOT NULL, Revision TEXT NOT NULL UNIQUE,
            Reason TEXT NOT NULL, Snapshot TEXT NOT NULL);
        CREATE INDEX DatasetHistory ON DatasetRevisions(Dataset,Seq);
        CREATE TABLE DatasetMedia (
            Number INTEGER PRIMARY KEY, Media TEXT NOT NULL UNIQUE, Audio BLOB NOT NULL);
        CREATE TABLE DatasetLinks (
            Revision TEXT NOT NULL REFERENCES DatasetRevisions(Revision) ON DELETE CASCADE,
            Media TEXT NOT NULL, PRIMARY KEY(Revision,Media));
        CREATE INDEX DatasetMediaUsage ON DatasetLinks(Media);
        """);
    protected override void Down(MigrationBuilder migration) =>
        migration.Sql("DROP TABLE DatasetLinks; DROP TABLE DatasetMedia; DROP TABLE DatasetRevisions;");
}

internal sealed record DatasetDependency(string[] OtherSets,int Revisions,int Shared,long Retained,long Removable,int Profiles);
internal sealed record DatasetHistory(string Reason,VoiceSet Value);

internal sealed partial class DatasetStore : IVoiceSource
{
    readonly string database;
    readonly Func<DateOnly> today;
    internal DateOnly Today=>today();
    internal DatasetStore(string? path=null,Func<DateOnly>? clock=null)
    {
        database=new SqliteConnectionStringBuilder {
            DataSource=path??Path.Combine(App.Root,"library.db"),ForeignKeys=true,DefaultTimeout=5
        }.ToString();
        today=clock??(()=>DateOnly.FromDateTime(DateTime.Now));
    }
    T Run<T>(Func<SqliteConnection,SqliteTransaction,T> work,bool write=false)
    {
        using var c=new SqliteConnection(database);
        c.Open();
        using var tx=c.BeginTransaction(deferred:!write);
        var result=work(c,tx);
        tx.Commit();
        return result;
    }
    static SqliteCommand Command(SqliteConnection c,SqliteTransaction tx,string sql,params object[] args)
    {
        var cmd=c.CreateCommand();
        cmd.Transaction=tx; cmd.CommandText=sql;
        for(int i=0;i<args.Length;i++) cmd.Parameters.AddWithValue("$p"+i,args[i]);
        return cmd;
    }
    static void Execute(SqliteConnection c,SqliteTransaction tx,string sql,params object[] args)
    {
        using var cmd=Command(c,tx,sql,args);
        cmd.ExecuteNonQuery();
    }
    static VoiceSet Decode(string json)=>JsonSerializer.Deserialize<VoiceSet>(json)??throw new InvalidDataException();
    static VoiceSet[] Heads(SqliteConnection c,SqliteTransaction tx)
    {
        using var cmd=Command(c,tx,"SELECT Snapshot FROM DatasetRevisions WHERE Seq IN (SELECT MAX(Seq) FROM DatasetRevisions GROUP BY Dataset) ORDER BY Seq DESC");
        using var reader=cmd.ExecuteReader();
        var sets=new List<VoiceSet>();
        while(reader.Read()) sets.Add(Decode(reader.GetString(0)));
        return sets.ToArray();
    }
    internal VoiceSet[] List()=>Run(Heads);
    internal (VoiceSet[] Rows,HashSet<Guid> Unavailable) Inventory()=>Run((c,t)=>{
        var rows=Heads(c,t);
        var sizes=new Dictionary<string,long>();
        using var cmd=Command(c,t,"SELECT Media,length(Audio) FROM DatasetMedia");
        using var reader=cmd.ExecuteReader();
        while(reader.Read()) sizes[reader.GetString(0)]=reader.GetInt64(1);
        return (rows,rows.Where(x=>x.Clips.Any(a=>sizes.GetValueOrDefault(a.Media)!=a.Bytes)).Select(x=>x.Id).ToHashSet());
    });
    static VoiceSet Current(SqliteConnection c,SqliteTransaction tx,Guid id,Guid? revision=null)
    {
        using var cmd=Command(c,tx,"SELECT Snapshot FROM DatasetRevisions WHERE Dataset=$p0 ORDER BY Seq DESC LIMIT 1",id.ToString());
        if(cmd.ExecuteScalar() is not string json) throw new IOException("Dataset no longer available. Return to the library.");
        var value=Decode(json);
        if(revision!=null && revision!=value.Revision) throw new IOException("This dataset changed. Reopen it before continuing.");
        return value;
    }
    internal VoiceSet Get(Guid id)=>Run((c,t)=>Current(c,t,id));
    internal DatasetHistory[] History(Guid id)=>Run((c,t)=>{
        using var cmd=Command(c,t,"SELECT Reason,Snapshot FROM DatasetRevisions WHERE Dataset=$p0 ORDER BY Seq DESC",id.ToString());
        using var reader=cmd.ExecuteReader();
        var list=new List<DatasetHistory>();
        while(reader.Read()) list.Add(new(reader.GetString(0),Decode(reader.GetString(1))));
        return list.ToArray();
    });
    static VoiceSet Append(SqliteConnection c,SqliteTransaction tx,VoiceSet set,string reason)
    {
        var next=set with {Revision=Guid.NewGuid(),Modified=DateTime.UtcNow};
        Execute(c,tx,"INSERT INTO DatasetRevisions(Dataset,Revision,Reason,Snapshot) VALUES($p0,$p1,$p2,$p3)",
            next.Id.ToString(),next.Revision.ToString(),reason,JsonSerializer.Serialize(next));
        foreach(var clip in next.Clips.DistinctBy(x=>x.Media))
            Execute(c,tx,"INSERT INTO DatasetLinks VALUES($p0,$p1)",next.Revision.ToString(),clip.Media);
        return next;
    }
    internal VoiceSet Create(string name="")=>Run((c,t)=>Append(c,t,new VoiceSet{Name=name},"Draft created"),true);
    internal VoiceSet Duplicate(VoiceSet set)=>Run((c,t)=>{
        var live=Current(c,t,set.Id,set.Revision);
        return Append(c,t,live with {Id=Guid.NewGuid(),Name=live.Name+" · Copy",Archived=false},"Dataset duplicated");
    },true);
    internal VoiceSet Save(VoiceSet value,string reason)=>Run((c,t)=>{
        var live=Current(c,t,value.Id,value.Revision);
        if(live.GrantId!=value.GrantId || live.Rights!=value.Rights || live.Archived!=value.Archived ||
           live.Clips.Length!=value.Clips.Length || !live.Clips.Select(x=>x.Id).SequenceEqual(value.Clips.Select(x=>x.Id)))
            throw new IOException("Use the recording or permission controls to make this change.");
        if(value.Step is <0 or >5 || value.Step==0 && string.IsNullOrWhiteSpace(value.Name)) throw new IOException("Enter a dataset name.");
        if(value.Step==0 && live.Step!=0)
        {
            CheckLocal(live);
            if(live.Clips.Length==0) throw new IOException("Add at least one recording.");
            if(live.Clips.Any(x=>Row(c,t,x.Media)==0)) throw new IOException("Recover missing audio before saving.");
        }
        if(live.Clips.Zip(value.Clips,(a,b)=>a.Name!=b.Name || a.Transcript!=b.Transcript).Any(changed=>changed))
            CheckLocal(live);
        var clips=live.Clips.Zip(value.Clips,(a,b)=>a with {Name=b.Name,Transcript=b.Transcript}).ToArray();
        return Append(c,t,value with {Clips=clips},reason);
    },true);
    internal VoiceSet Archive(VoiceSet set)=>Run((c,t)=>{
        var live=Current(c,t,set.Id,set.Revision);
        return Append(c,t,live with {Archived=!live.Archived},live.Archived?"Restored":"Archived");
    },true);
    internal VoiceSet UpdateRights(VoiceSet set,VoiceRights rights,bool withdraw=false)=>Run((c,t)=>{
        var live=Current(c,t,set.Id,set.Revision);
        if(withdraw) rights=live.Rights with {Withdrawn=DateTime.UtcNow,Confirmed=false};
        else if(rights.Withdrawn!=null || live.Rights.Withdrawn!=null)
            throw new IOException("This grant was withdrawn. Create a new dataset with fresh permission.");
        if(live.Rights==rights) return live;
        // Copies retain the original grant, including subsequent withdrawals.
        string reason=withdraw?"Permission withdrawn":"Permissions revised";
        foreach(var other in Heads(c,t).Where(x=>x.Id!=live.Id && x.GrantId==live.GrantId))
            Append(c,t,other with {Rights=rights},reason);
        return Append(c,t,live with {Rights=rights},reason);
    },true);
    internal VoiceSet RemoveClip(VoiceSet set,string clipId)=>Run((c,t)=>{
        var live=Current(c,t,set.Id,set.Revision);
        if(!live.Clips.Any(x=>x.Id==clipId)) throw new IOException("Recording no longer available.");
        return Append(c,t,live with {Clips=live.Clips.Where(x=>x.Id!=clipId).ToArray()},"Recording removed");
    },true);
    static DatasetDependency Usage(SqliteConnection c,SqliteTransaction tx,VoiceSet set)
    {
        using var count=Command(c,tx,"SELECT COUNT(*) FROM DatasetRevisions WHERE Dataset=$p0",set.Id.ToString());
        int history=Convert.ToInt32(count.ExecuteScalar());
        using var cmd=Command(c,tx,"""
            SELECT DISTINCT l.Media, r.Dataset, IFNULL(length(m.Audio),0) FROM DatasetLinks l
            JOIN DatasetRevisions r ON l.Revision=r.Revision LEFT JOIN DatasetMedia m ON m.Media=l.Media
            WHERE l.Media IN (SELECT b.Media FROM DatasetLinks b JOIN DatasetRevisions a ON a.Revision=b.Revision WHERE a.Dataset=$p0)
            """,set.Id.ToString());
        var rows=new List<(string key,Guid id,long size)>();
        using(var reader=cmd.ExecuteReader())
            while(reader.Read()) rows.Add((reader.GetString(0),Guid.Parse(reader.GetString(1)),reader.GetInt64(2)));
        var shared=rows.Where(x=>x.id!=set.Id).DistinctBy(x=>x.key).ToArray();
        var others=Heads(c,tx).Where(x=>x.Id!=set.Id && (x.GrantId==set.GrantId || rows.Any(y=>y.id==x.Id))).Select(x=>x.Name).ToArray();
        long kept=shared.Sum(x=>x.size);
        using var linked=Command(c,tx,"SELECT count(*) FROM VoiceProfiles WHERE Dataset=$p0",set.Id.ToString());
        return new(others,history,shared.Length,kept,rows.DistinctBy(x=>x.key).Sum(x=>x.size)-kept,Convert.ToInt32(linked.ExecuteScalar()));
    }
    internal DatasetDependency Dependencies(VoiceSet set)=>Run((c,t)=>Usage(c,t,Current(c,t,set.Id,set.Revision)));
    internal void Delete(VoiceSet set,DatasetDependency shown)=>Run((c,t)=>{
        var info=Usage(c,t,Current(c,t,set.Id,set.Revision));
        if(info.Profiles>0) throw new IOException("Remove linked profiles in My voices before deleting this dataset.");
        if(info.Removable!=shown.Removable || info.Shared!=shown.Shared || !info.OtherSets.SequenceEqual(shown.OtherSets))
            throw new IOException("Dependencies changed. Review them before deleting.");
        // Only reclaim media owned by this history, never unrelated orphan rows.
        Execute(c,t,"""
            DELETE FROM DatasetMedia WHERE Media IN (
                SELECT l.Media FROM DatasetLinks l JOIN DatasetRevisions r ON r.Revision=l.Revision
                GROUP BY l.Media HAVING MIN(r.Dataset)=$p0 AND MAX(r.Dataset)=$p0)
            """,set.Id.ToString());
        Execute(c,t,"DELETE FROM DatasetRevisions WHERE Dataset=$p0",set.Id.ToString());
        return true;
    },true);
    void CheckLocal(VoiceSet set)
    {
        if(set.Archived || set.Rights.Status(Today)!="Current")
            throw new IOException("A current permission for private storage and review is required. Open Voice rights.");
    }
    internal void CheckAccess(VoiceSet set)=>Run((c,t)=>{CheckLocal(Current(c,t,set.Id,set.Revision));return true;});
    static bool Intact(SqliteConnection c,SqliteTransaction t,VoiceClip clip,CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        long row=Row(c,t,clip.Media);
        if(row==0) return false;
        using var blob=new SqliteBlob(c,"DatasetMedia","Audio",row,true);
        if(blob.Length!=clip.Bytes) return false;
        try
        {
            using var wave=new WaveFileReader(blob);
            return wave.WaveFormat.SampleRate==22050 && wave.WaveFormat.Channels==1 &&
                wave.WaveFormat.BitsPerSample==16 && wave.WaveFormat.Encoding==WaveFormatEncoding.Pcm &&
                PrivateAudio.Digest(wave,ct)==clip.Digest;
        }
        catch(Exception e) when(e is IOException or InvalidDataException or FormatException or ArgumentException or OverflowException)
        { return false; }
    }
    internal string[] Inspect(VoiceSet set,CancellationToken ct=default)=>Run((c,t)=>{
        var live=Current(c,t,set.Id,set.Revision);
        CheckLocal(live);
        var issues=live.Clips.Where(x=>!Intact(c,t,x,ct)).Select(x=>x.Id).ToArray();
        CheckLocal(live);
        return issues;
    });
    void Require(SqliteConnection c,SqliteTransaction t,VoiceSet set,VoiceUse use)
    {
        CheckLocal(set);
        if(!set.Rights.Allows(use,Today) || set.Step!=0 || set.Clips.Length==0 ||
           set.Clips.Any(x=>!Intact(c,t,x,default)))
            throw new IOException("This revision does not permit the requested use.");
        CheckLocal(set);
    }
    public VoicePermit Authorize(Guid id,VoiceUse use)=>Run((c,t)=>{
        var live=Current(c,t,id);
        Require(c,t,live,use);
        return new VoicePermit(id,live.Revision,use);
    });
    public void Accept(VoicePermit permit,Action<SqliteConnection,SqliteTransaction> write)=>Run((c,t)=>{
        var live=Current(c,t,permit.Id,permit.Revision);
        Require(c,t,live,permit.Use);
        write(c,t);
        Require(c,t,Current(c,t,permit.Id,permit.Revision),permit.Use);
        return true;
    },true);

    static long Row(SqliteConnection c,SqliteTransaction tx,string media)
    {
        using var cmd=Command(c,tx,"SELECT Number FROM DatasetMedia WHERE Media=$p0",media);
        return Convert.ToInt64(cmd.ExecuteScalar());
    }
    internal string[] Missing(VoiceSet set)=>Run((c,t)=>{
        using var cmd=Command(c,t,"SELECT l.Media,IFNULL(length(m.Audio),0) FROM DatasetLinks l LEFT JOIN DatasetMedia m ON m.Media=l.Media WHERE l.Revision=$p0",set.Revision.ToString());
        using var reader=cmd.ExecuteReader();
        var found=new Dictionary<string,long>();
        while(reader.Read()) found[reader.GetString(0)]=reader.GetInt64(1);
        return set.Clips.Where(x=>found.GetValueOrDefault(x.Media)!=x.Bytes).Select(x=>x.Id).ToArray();
    });
    internal VoiceSet Import(VoiceSet set,IReadOnlyList<PrivateAudio> staged,CancellationToken ct,string? replace=null,bool restore=false)
        =>Run((c,t)=>{
        var live=Current(c,t,set.Id,set.Revision);
        CheckLocal(live);
        if(staged.Count==0 || replace!=null && staged.Count!=1) throw new IOException("Choose a recording.");
        var clips=live.Clips.ToList();
        int index=replace==null?-1:clips.FindIndex(x=>x.Id==replace);
        if(replace!=null && index<0) throw new IOException("Select the recording again.");
        foreach(var input in staged)
        {
            ct.ThrowIfCancellationRequested();
            var clip=input.Info;
            if(clips.Any(x=>x.Id!=replace && x.Digest==clip.Digest))
                throw new IOException("Duplicate audio detected. Remove the duplicate and try again. No files were added.");
            if(restore)
            {
                if(index<0 || clips[index].Digest!=clip.Digest)
                    throw new IOException("The samples differ. Choose the same original or replace this recording.");
                clip=clips[index];
                if(clip.Bytes!=input.Info.Bytes) throw new IOException("The backup format differs. Use Replace instead.");
                Execute(c,t,"DELETE FROM DatasetMedia WHERE Media=$p0",clip.Media);
            }
            Execute(c,t,"INSERT INTO DatasetMedia(Media,Audio) VALUES($p0,zeroblob($p1))",clip.Media,clip.Bytes);
            using(var blob=new SqliteBlob(c,"DatasetMedia","Audio",Row(c,t,clip.Media),false))
                input.CopyTo(blob,ct);
            if(index<0) clips.Add(clip);
            else clips[index]=clip with {Id=clips[index].Id};
        }
        var next=Append(c,t,live with {Clips=clips.ToArray()},restore?"Recording recovered":index<0?"Recordings added":"Recording replaced");
        ct.ThrowIfCancellationRequested();
        CheckLocal(live);
        return next;
    },true);

    sealed class PrivateWave : WaveFileReader
    {
        readonly Stream source;
        internal PrivateWave(Stream stream) : base(stream) {source=stream;}
        protected override void Dispose(bool disposing)
        {
            try {base.Dispose(disposing);}
            finally {if(disposing) source.Dispose();}
        }
    }

    // Copy to a seekable, delete-on-close file. No long read lock during playback.
    internal WaveFileReader Open(VoiceSet set,string id,CancellationToken ct=default)
    {
        var stream=PrivateAudio.Scratch();
        try
        {
            var clip=Run((c,t)=>{
                var live=Current(c,t,set.Id,set.Revision);
                CheckLocal(live);
                var source=live.Clips.Single(x=>x.Id==id);
                long row=Row(c,t,source.Media);
                if(row==0) throw new IOException("Recording missing. Locate the original to recover it.");
                using var blob=new SqliteBlob(c,"DatasetMedia","Audio",row,true);
                PrivateAudio.Transfer(blob,stream,ct);
                return source;
            });
            stream.Position=0;
            var wave=new PrivateWave(stream);
            if(stream.Length!=clip.Bytes || wave.WaveFormat.SampleRate!=22050 || wave.WaveFormat.Channels!=1 ||
               wave.WaveFormat.BitsPerSample!=16 || wave.WaveFormat.Encoding!=WaveFormatEncoding.Pcm ||
               PrivateAudio.Digest(wave,ct)!=clip.Digest) throw new IOException("Damaged recording. Locate its original.");
            wave.Position=0;
            CheckAccess(set);
            return wave;
        }
        catch {stream.Dispose();throw;}
    }
}
