namespace VoiceJibon;

[Flags]
internal enum VoiceUse
{
    None=0, Synthesis=1, Conversion=2, Adaptation=4, Commercial=8, Redistribution=16, Sharing=32
}

internal sealed record VoiceRights
{
    public string Owner { get; init; } = "";
    public string Source { get; init; } = "";
    public string Speaker { get; init; } = "";
    public string Evidence { get; init; } = "";
    public DateOnly? Granted { get; init; }
    public DateOnly? Expires { get; init; }
    public bool Confirmed { get; init; }
    public VoiceUse Purposes { get; init; }
    public DateTime? Withdrawn { get; init; }
    internal string Status(DateOnly today)
    {
        if(Withdrawn!=null) return "Withdrawn";
        if(Expires<today) return "Expired";
        if(!Confirmed || Owner is not ("My own voice" or "Authorized speaker" or "Licensed dataset") ||
           string.IsNullOrWhiteSpace(Speaker) || string.IsNullOrWhiteSpace(Source) ||
           Owner!="My own voice" && string.IsNullOrWhiteSpace(Evidence) ||
           Granted==null || Granted>today || Expires<Granted) return "Incomplete";
        return "Current";
    }
    internal bool Allows(VoiceUse purpose,DateOnly today) =>
        purpose!=VoiceUse.None && ((int)purpose & ~63)==0 && Status(today)=="Current" && Purposes.HasFlag(purpose);
}

internal sealed record RecordingPolicy(double MinimumSeconds=0, double? MaximumSeconds=null,
    double QuietLimit=0.5, double ClipLimit=0.01, double LowRms=0.01)
{
    internal static readonly RecordingPolicy General=new();
    internal static readonly RecordingPolicy MultiTake=new(5,120);
}

internal sealed record VoiceClip(string Id,string Media,string Name,string Transcript,string Digest,
    long Bytes,double Seconds,double Rms,long Clipped,double Quiet,float[] Peaks,string Format)
{
    internal (string State,string Advice) Check(RecordingPolicy policy,bool duplicate=false)
    {
        if(duplicate) return ("Needs attention","Matching audio in this dataset. Keep one copy.");
        if(Rms==0) return ("Replace recording","No signal. Check the microphone and record again.");
        if(Clipped/(Seconds*22050)>policy.ClipLimit)
            return ("Replace recording","Frequent near-full samples. Lower the gain and record again.");
        if(Seconds<policy.MinimumSeconds || Seconds>policy.MaximumSeconds)
            return ("Needs attention",$"This profile expects {policy.MinimumSeconds} to {policy.MaximumSeconds} seconds. Choose another take or profile.");
        if(Quiet>policy.QuietLimit) return ("Needs attention","Long quiet sections. Listen and trim the source in an editor.");
        if(Rms<policy.LowRms) return ("Needs attention","Low level. Move closer or check input gain.");
        if(Clipped>0) return ("Review manually","Near-full samples. Listen for distortion.");
        return ("Ready","Signal checks passed. Listen for room noise and other speakers.");
    }
}

internal sealed record VoiceSet
{
    public Guid Id { get; init; }=Guid.NewGuid();
    public Guid GrantId { get; init; }=Guid.NewGuid();
    public Guid Revision { get; init; }
    public DateTime Modified { get; init; }
    public string Name { get; init; }="";
    public string Description { get; init; }="";
    public string Language { get; init; }="Bengali";
    public string Varieties { get; init; }="";
    public string[] Locations { get; init; }=[];
    public string Background { get; init; }="";
    public string Pronunciation { get; init; }="";
    public string Environment { get; init; }="";
    public string Review { get; init; }="Not reviewed";
    public string Policy { get; init; }="General audio";
    public int Step { get; init; }=1;
    public bool Archived { get; init; }
    public VoiceRights Rights { get; init; }=new();
    public VoiceClip[] Clips { get; init; }=[];
    internal RecordingPolicy Requirements => Policy=="OpenVoice multi-take" ? RecordingPolicy.MultiTake : RecordingPolicy.General;
    internal double Seconds=>Clips.Sum(c=>c.Seconds);
    internal long Storage=>Clips.DistinctBy(c=>c.Media).Sum(c=>c.Bytes);
    internal string Readiness(DateOnly today)
    {
        if(Archived) return "Archived";
        var status=Rights.Status(today);
        if(status is "Withdrawn" or "Expired") return status;
        if(Step>0) return "Draft";
        if(status!="Current") return "Permission required";
        if(Clips.Length==0) return "Add recordings";
        if(Policy=="OpenVoice multi-take" && Clips.Length is <3 or >12) return "Needs attention";
        if(Clips.Any(c=>c.Check(Requirements).State!="Ready") || Clips.DistinctBy(c=>c.Digest).Count()!=Clips.Length)
            return "Needs attention";
        return "Ready";
    }
}

// Metadata-only regional inventory. Copies and overlapping location labels
// must not count the same audio twice within one selection.
internal sealed record RegionalCoverage(int Sets,int Clips,double Seconds,int WithText,int ReviewedSets,int NeedReview)
{
    internal static RegionalCoverage Measure(IEnumerable<VoiceSet> datasets,ISet<Guid> unavailable,
        DateOnly today,string division,string district,string variety)
    {
        if(!Workspaces.Districts.TryGetValue(division,out var places) ||
            district!="All districts" && !places.Contains(district))
            throw new IOException("Select a listed division and district.");
        var labels=places.Where(p=>district=="All districts" || district==p)
            .Select(p=>division+" / "+p).ToHashSet(StringComparer.Ordinal);
        var term=variety.Trim().Normalize();
        var candidates=datasets.Where(set=>!set.Archived && set.Step==0 && set.Language is "Bengali" or "Mixed" &&
            set.Rights.Allows(VoiceUse.Adaptation,today) && set.Locations.Any(labels.Contains) &&
            set.Varieties.Normalize().Contains(term,StringComparison.OrdinalIgnoreCase)).ToArray();
        var usable=candidates.Where(set=>!unavailable.Contains(set.Id) && set.Readiness(today)=="Ready").ToArray();
        var clips=usable.SelectMany(set=>set.Clips).Where(c=>c.Digest.Length>0)
            .GroupBy(c=>c.Digest,StringComparer.Ordinal).ToArray();
        return new(usable.Length,clips.Length,clips.Sum(group=>group.First().Seconds),
            clips.Count(group=>group.Any(c=>!string.IsNullOrWhiteSpace(c.Transcript))),
            usable.Count(set=>set.Review=="Reviewed by a native speaker"),candidates.Length-usable.Length);
    }
}

// A permit is scoped to an immutable revision. Future services must recheck it
// under the same write transaction that accepts a result.
internal sealed record VoicePermit(Guid Id,Guid Revision,VoiceUse Use);
internal interface IVoiceSource
{
    VoicePermit Authorize(Guid id,VoiceUse use);
    void Accept(VoicePermit permit,Action<Microsoft.Data.Sqlite.SqliteConnection,Microsoft.Data.Sqlite.SqliteTransaction> write);
}
