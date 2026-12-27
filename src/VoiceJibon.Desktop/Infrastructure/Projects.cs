using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace VoiceJibon;

// Project documents share immutable audio IDs. Removing a document never unlinks its media from the library.
public sealed record ScriptProject(string Id, string Type, string Script, string Voice, DraftOptions Options,
    DateTime Modified, string[] Takes, string? Selected)
{
    public string Name => string.IsNullOrWhiteSpace(Options.Title) ? "Untitled script" : Options.Title;
    public static ScriptProject New(string title, string type, string script, string voice) =>
        new(Guid.NewGuid().ToString("N"),type,script,voice,DraftOptions.Load("") with {Title=title},DateTime.UtcNow,[],null);
    public ScriptProject Duplicate() => this with {Id=Guid.NewGuid().ToString("N"),Modified=DateTime.UtcNow,
        Options=Options with {Title=Name[..Math.Min(Name.Length,Name.Length>113 && char.IsHighSurrogate(Name[112])?112:113)]+" · Copy"}};
    public ScriptProject Attach(string id) => this with {Takes=[..Takes.Append(id).Distinct()],Selected=id,Modified=DateTime.UtcNow};
    public bool Uses(string id) => Options.Profile==id || Takes.Contains(id);
}

public sealed class ProjectStore(Library db)
{
    const string Prefix="project/";
    public string Active => db.Get("active-project");
    public ScriptProject? Read(string id)
    {
        if(id.Length==0 || db.Get(Prefix+id) is not {Length:>0} raw) return null;
        return Parse(raw);
    }
    static ScriptProject Parse(string raw) => JsonSerializer.Deserialize<ScriptProject>(raw)
        ?? throw new InvalidDataException("Project data could not be read. Restore a local backup.");
    public ScriptProject[] All() => db.Preferences.AsNoTracking().Where(p=>p.Key.StartsWith(Prefix))
        .Select(p=>p.Value).AsEnumerable().Select(Parse).OrderByDescending(p=>p.Modified).ToArray();
    internal void SaveParagraph(Item take,string settings,string projectId,ParagraphProgress progress,int index,string pcm)
    {
        // One SaveChanges transaction keeps recovery in sync even if opening the player fails.
        var updated=progress with { Takes=[..progress.Takes] };
        updated.Takes[index]=take.Id;
        SaveSpeech(take,settings,projectId,(ParagraphProgress.Key(projectId),
            updated.Takes.All(id=>id!=null) ? "" : updated.Save()),pcm,progress.Takes);
        progress.Takes[index]=take.Id;
    }
    internal void SaveSpeech(Item take,string settings,string projectId,(string Key,string Value)? recovery=null,
        string? pcm=null,string?[]? previousParagraphs=null)
    {
        var writes=new List<(string Key,string Value)> { ("take-"+take.Id,settings) };
        if(pcm!=null) writes.Add((AudioRecovery.Key(take),pcm));
        if(recovery is { } entryToSave) writes.Add(entryToSave);
        if(previousParagraphs!=null) writes.Add((PendingParagraph.Key(projectId),""));
        if(Read(projectId) is { } project)
        {
            // An untitled draft may have acquired a project ID after the interruption.
            if(previousParagraphs!=null)
                project=project with {Takes=[..project.Takes.Concat(previousParagraphs.OfType<string>()).Distinct()]};
            writes.Add((Prefix+projectId,JsonSerializer.Serialize(project.Attach(take.Id))));
        }
        db.Items.Add(take);
        try { db.PutTogether(writes.ToArray()); }
        catch
        {
            // Do not let a later draft autosave retry the failed writes implicitly.
            db.Entry(take).State=EntityState.Detached;
            foreach(var (key,_) in writes)
                if(db.Preferences.Local.FindEntry(key) is { } entry) entry.State=EntityState.Detached;
            throw;
        }
    }
    public void Store(ScriptProject p) => db.Put(Prefix+p.Id,JsonSerializer.Serialize(p));
    public void Save(string script,string voice,DraftOptions settings)
    {
        var draft=new List<(string,string)> {("draft",script),("voice",voice),("signature-draft",JsonSerializer.Serialize(settings))};
        var retryKey=PassageRetry.Key(Active);
        if(db.Get(retryKey) is { Length:>0 } saved &&
            PassageRetry.Load(saved,Active,script,voice,settings.Profile)==null)
            draft.Add((retryKey,""));
        if(Read(Active) is { } p && (p.Script!=script || p.Voice!=voice || p.Options!=settings))
            draft.Add((Prefix+p.Id,JsonSerializer.Serialize(p with {Script=script,Voice=voice,Options=settings,Modified=DateTime.UtcNow})));
        db.PutTogether(draft.ToArray());
    }
    // Allocate an identity before a render so retries, takes and comparisons share one document.
    internal string EnsureForRender()
    {
        if(Active is {Length:>0} id)
        {
            if(Read(id)==null) throw new IOException("Reopen the script before generating.");
            return id;
        }
        var writes=new List<(string,string)>();
        var project=AdoptDraft(writes) ?? throw new IOException("Enter a script before generating.");
        writes.Add(("active-project",project.Id));
        db.PutTogether(writes.ToArray());
        return project.Id;
    }
    ScriptProject? AdoptDraft(List<(string,string)> writes)
    {
        if(Active=="" && db.Get("draft") is { Length:>0 } text)
        {
            var old=ScriptProject.New("","Speech",text,db.Get("voice","en")) with { Options=DraftOptions.Load(db.Get("signature-draft")) };
            var selected=db.Get("draft-take");
            if(Guid.TryParseExact(selected,"N",out _) &&
                db.Items.Find(selected) is {Kind:"speech",PrivatePath:null} take &&
                take.Script.ReplaceLineEndings()==text.ReplaceLineEndings())
                old=old.Attach(selected);
            if(selected!="") writes.Add(("draft-take",""));
            writes.Add((Prefix+old.Id,JsonSerializer.Serialize(old)));
            var batch=ParagraphProgress.Key("");
            if(db.Get(batch) is { Length:>0 } pending)
            {
                writes.Add((ParagraphProgress.Key(old.Id),pending));
                writes.Add((batch,""));
            }
            var key=PassageRetry.Key("");
            if(PassageRetry.Load(db.Get(key),"",text,old.Voice,old.Options.Profile) is { } retry)
            {
                writes.Add((PassageRetry.Key(old.Id),PassageRetry.Create(old.Id,text,old.Voice,retry.Start,retry.Length)));
                writes.Add((key,""));
            }
            return old;
        }
        return null;
    }
    public void Activate(ScriptProject next)
    {
        var writes=new List<(string,string)>();
        AdoptDraft(writes);
        writes.AddRange(((string,string)[])[("active-project",next.Id),(Prefix+next.Id,JsonSerializer.Serialize(next)),
            ("draft",next.Script),("voice",next.Voice),("signature-draft",JsonSerializer.Serialize(next.Options))]);
        db.PutTogether(writes.ToArray());
    }
    internal void Unlink(string id,string key)
    {
        if(Read(id) is not { } current || !current.Takes.Contains(key)) return;
        var updated=current with {Takes=current.Takes.Where(x=>x!=key).ToArray(),
            Selected=current.Selected==key?null:current.Selected,Modified=DateTime.UtcNow};
        var writes=new List<(string,string)> { (Prefix+id,JsonSerializer.Serialize(updated)) };
        if(db.Get(TakePair.Key(id)).Contains(key,StringComparison.Ordinal)) writes.Add((TakePair.Key(id),""));
        var batch=ParagraphProgress.Key(id);
        if(db.Get(batch) is {Length:>0} progress && progress.Contains(key,StringComparison.Ordinal) &&
            JsonSerializer.Deserialize<ParagraphProgress>(progress) is {Takes:not null} state)
        {
            var remaining=state with {Takes=state.Takes.Select(t=>t==key?null:t).ToArray()};
            writes.Add((batch,remaining.Save()));
        }
        db.PutTogether(writes.ToArray());
    }
    public void Delete(string id)
    {
        if(Active==id) throw new InvalidOperationException("Open another project before deleting this one.");
        foreach(var key in new[]{Prefix+id,"star-project/"+id,PassageRetry.Key(id),ParagraphProgress.Key(id),PendingParagraph.Key(id),TakePair.Key(id)})
            if(db.Preferences.Find(key) is { } row) db.Preferences.Remove(row);
        db.SaveChanges();
    }
    public string[] Usage(string id, ScriptProject[]? projects=null)
    {
        var names=(projects??All()).Where(p=>p.Uses(id)).Select(p=>p.Name).ToList();
        names.AddRange(ProductionStore.Uses(db,id));
        if(db.Items.Find(id)?.Kind=="reference" && db.Preferences.AsNoTracking().Any(p=>
            (p.Key.StartsWith("captions-") || p.Key.StartsWith("english-captions-")) && p.Value.Contains(id))) names.Add("Dubbing");
        if(DraftOptions.Load(db.Get("signature-draft")).Profile==id) names.Add("Current script");
        return names.ToArray();
    }
}

public record ScriptStarter(string Name,string Category,string Language,string Guidance,string Text)
{
    public static readonly ScriptStarter[] All=[
        new("Bengali storytelling","Stories","Bengali","Leave space after the first sentence.","সিলেটের পাহাড়ে তখন ভোর। রিমি জানালা খুলতেই দেখল, বৃষ্টিতে ভেজা চা পাতায় রোদের ছোট ছোট বিন্দু। আজ সে দাদুর সঙ্গে নদী দেখতে যাবে।"),
        new("Bengali announcement","Public service","Bengali","Read the time and place distinctly.","সবার দৃষ্টি আকর্ষণ করছি। আগামী শনিবার সকাল ১০টায় খুলনা নগর পাঠাগারে বই পড়ার আসর বসবে। আপনাদের সবাইকে আমন্ত্রণ জানাচ্ছি।"),
        new("YouTube narration","Video","English","Open with a conversational question.","What can you make from a single sheet of paper? Today we will fold a boat and test it on the water."),
        new("Documentary narration","Video","English","Try a measured pace.","Before the first ferry leaves the pier, the river is already busy. Along its banks, vendors unpack baskets of fruit."),
        new("Educational content","Learning","English","Pause between instructions.","Place a pencil in a glass of water. Look at it from the side. The bend you see is a clue to how light travels."),
        new("Advertisement voiceover","Business","English","Give the final line a clear beat.","A pocket notebook for the ideas that arrive on the bus. Open it anywhere. Start with a single line."),
        new("News reading","Public service","English","Keep place names clear.","In our community bulletin today, students in Rajshahi share their designs for a shaded school garden."),
        new("Podcast introduction","Stories","English","Welcome one listener at a time.","Welcome to The Quiet Minute. This week we follow a tailor as she turns the last scraps of fabric into something new."),
        new("Audiobook narration","Stories","English","Use a steady reading speed.","Chapter one. The letter had waited beneath the blue door for three mornings. On the fourth, Mira finally picked it up."),
        new("Short-form video narration","Video","English","Keep each beat short.","Watch the shadow. By noon it has almost vanished. By sunset it stretches all the way across the courtyard."),
        new("Professional presentation","Business","English","Emphasize the two choices.","Today we will compare two delivery routes. First we will look at travel time, then we will consider the cost of each trip.")
    ];
}
