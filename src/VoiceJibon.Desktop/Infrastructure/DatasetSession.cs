using CommunityToolkit.Mvvm.ComponentModel;

namespace VoiceJibon;

internal sealed class DatasetSession(DatasetStore? store=null) : ObservableObject
{
    internal DatasetStore Store { get; } = store??new();
    VoiceSet? current;
    internal VoiceSet? Current { get=>current; set=>SetProperty(ref current,value); }
    internal VoiceSet[] Library {get;set;}=[];
    internal string Query {get;set;}="";
    internal int Filter {get;set;}
    internal int Sort {get;set;}
    internal string[] Missing {get;set;}=[];
    internal bool Busy {get;set;}
    readonly HashSet<string> damaged=new();
    internal HashSet<Guid> Unavailable {get;set;}=[];
    internal string[] MissingClips(VoiceSet d)=>Store.Missing(d)
        .Concat(d.Clips.Where(x=>damaged.Contains(x.Media)).Select(x=>x.Id)).Distinct().ToArray();
    internal (VoiceSet[] Rows,HashSet<Guid> Unavailable) Load()
    {
        var (rows,missing)=Store.Inventory();
        lock(damaged)
            foreach(var set in rows.Where(d=>d.Clips.Any(x=>damaged.Contains(x.Media)))) missing.Add(set.Id);
        return (rows,missing);
    }
    internal void MarkDamage(VoiceSet d,string[] missing)
    {
        lock(damaged)
        foreach(var clip in d.Clips)
            if(missing.Contains(clip.Id)) damaged.Add(clip.Media);
            else damaged.Remove(clip.Media);
    }
    internal IEnumerable<VoiceSet> Results()
    {
        var query=Library.Where(d=>(d.Name+" "+d.Description+" "+d.Rights.Speaker+" "+d.Language+" "+d.Varieties+" "+string.Join(" ",d.Locations)+" "+string.Join(" ",d.Clips.Select(x=>x.Name+" "+x.Transcript)))
            .Contains(Query.Trim(),StringComparison.OrdinalIgnoreCase) && (Filter switch {
                0=>!d.Archived,1=>d.Step>0 && !d.Archived,2=>d.Archived,3=>d.Rights.Status(Store.Today)!="Current",5=>d.Readiness(Store.Today)=="Ready" && !Unavailable.Contains(d.Id),
                6=>d.Readiness(Store.Today)=="Needs attention" || Unavailable.Contains(d.Id),
                7=>d.Rights.Status(Store.Today)=="Expired",8=>d.Rights.Withdrawn!=null,_=>true}));
        return Sort switch {1=>query.OrderBy(x=>x.Name),2=>query.OrderByDescending(x=>x.Seconds),
            3=>query.OrderByDescending(x=>x.Clips.Length),4=>query.OrderByDescending(x=>x.Storage),_=>query};
    }
    internal async Task<VoiceSet> Add(VoiceSet set,string[] paths,string? replacement,bool recover,bool microphone,CancellationToken ct)
    {
        Store.CheckAccess(set);
        var batch=new List<PrivateAudio>();
        try
        {
            foreach(var path in paths)
            {
                ct.ThrowIfCancellationRequested();
                batch.Add(await PrivateAudio.Prepare(path,ct,microphone).ConfigureAwait(false));
            }
            return Store.Import(set,batch,ct,replacement,recover);
        }
        finally {foreach(var item in batch) item.Dispose();}
    }
}
