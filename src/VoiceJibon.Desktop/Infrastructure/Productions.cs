using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace VoiceJibon;

public sealed record Chapter(string Title,string Text,string Voice="en",string? Profile=null,string? Clip=null,bool Locked=false)
{
    public int PauseAfterMs { get; init; }

    internal async Task<bool> NeedsRender(Library db,int index,CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if(Clip==null) return true;
        if(Guid.TryParseExact(Clip,"N",out _) && db.Items.Find(Clip) is { } take &&
            take.Voice==Voice && take.Script==Text &&
            await AudioRecovery.Matches(take,db.Get(AudioRecovery.Key(take)),token,Profile!=null)) return false;
        if(Locked) throw new IOException($"Section {index+1} is locked. Restore its recording or unlock it before rendering.");
        if(Profile!=null)
            throw new IOException($"Check the voice reference for section {index+1}, then render that section individually.");
        return true;
    }
    internal Chapter Edit(string title,string text,string voice,string? profile)
    {
        if(Locked) throw new IOException("Unlock this section before making changes.");
        return this with {Title=title, Text=text, Voice=voice, Profile=profile,
            Clip=Text==text && Voice==voice && Profile==profile?Clip:null};
    }
    internal void CheckLanguage(int index,string rules)
    {
        var spoken=PronunciationRules.Apply(Text,rules);
        if (!spoken.Any(char.IsLetter)) return;
        var language=SignatureSession.Detect(spoken);
        if (LocalVoice.Get(Voice)?.Accepts(language)==true) return;
        var message=language switch
        {
            ScriptLanguage.Mixed => "Choose a mixed narrator for Bengali and English.",
            ScriptLanguage.Other => "This language is unavailable. Check the script and pronunciation rules.",
            _ => $"Choose a narrator that supports {language}."
        };
        throw new IOException($"Section {index+1}. {message}");
    }
    internal static Chapter[] AssignSpeaker(Chapter[] turns,int index,string rules)
    {
        var source=turns[index];
        if(string.IsNullOrWhiteSpace(source.Title)) throw new IOException("Enter a speaker name first.");
        if(LocalVoice.IsPair(source.Voice) && source.Profile!=null)
            throw new IOException("Choose Source model for Tiny Swara and Piper.");
        var next=turns.ToArray();
        for(int i=0;i<turns.Length;i++)
        {
            var turn=turns[i];
            if(turn.Locked || turn.Title.Trim()!=source.Title.Trim()) continue;
            next[i]=turn.Edit(turn.Title,turn.Text,source.Voice,source.Profile);
            next[i].CheckLanguage(i,rules);
        }
        return next;
    }
    internal static Chapter[] Import(string title,string text,bool dialogue)
    {
        if(string.IsNullOrWhiteSpace(text)) throw new IOException("The document has no readable text.");
        if(!dialogue)return [new(title,text,DefaultVoice(text))];
        var result=new List<Chapter>();
        foreach(var line in text.ReplaceLineEndings("\n").Split('\n',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries))
        {
            var colon=line.IndexOf(':');
            var named=colon is >0 and <=60 && colon+1<line.Length && char.IsWhiteSpace(line[colon+1]);
            var words=named?line[(colon+1)..].Trim():line;
            result.Add(new(named?line[..colon].Trim():$"Turn {result.Count+1}",words,DefaultVoice(words)));
            if(result.Count>500)throw new IOException("Import up to 500 turns at a time.");
        }
        return result.ToArray();
    }
    static string DefaultVoice(string text) => SignatureSession.Detect(text) switch
    {
        ScriptLanguage.Mixed => "bilingual",
        ScriptLanguage.Bengali => "swara",
        _ => "en"
    };
}

internal record Production(string Key,string Name);
internal sealed class ProductionStore
{
    readonly Library db;
    readonly string original, prefix, title;
    internal ProductionStore(Library db,string kind)
    {
        this.db=db;
        (original,title)=kind switch {
            "mix"=>("timeline-1","First mix"),"book"=>("book","First book"),
            "podcast"=>("podcast","First episode"),_=>throw new ArgumentException("Unknown production.")
        };
        prefix="production/"+kind+"/";
    }
    string IndexKey=>prefix+"index";
    internal Production[] All()=>JsonSerializer.Deserialize<Production[]>(db.Get(IndexKey,"[]")) is {Length:>0} known
        ?known:[new(original,title)];
    internal Production Active
    {
        get
        {
            var all=All();
            return all.FirstOrDefault(x=>x.Key==db.Get(prefix+"active"))??all[0];
        }
    }
    internal void Open(string key)
    {
        if(All().All(x=>x.Key!=key)) throw new IOException("Choose an existing project.");
        db.Put(prefix+"active",key);
    }
    string Name(string name,string? except=null)
    {
        name=name.Trim();
        if(name.Length is 0 or >120 || name.Any(char.IsControl)) throw new IOException("Use a name of 1 to 120 characters on one line.");
        if(All().Any(x=>x.Key!=except && name.Equals(x.Name,StringComparison.OrdinalIgnoreCase)))
            throw new IOException("Choose a different project name.");
        return name;
    }
    internal void Create(string name,bool copy=false)=>CreateWithData(name,copy?db.Get(Active.Key,"[]"):"[]");
    internal void CreateWithData(string name,string value)
    {
        var added=new Production(prefix+Guid.NewGuid().ToString("N"),Name(name));
        db.PutTogether((IndexKey,JsonSerializer.Serialize(All().Append(added))),(added.Key,value),(prefix+"active",added.Key));
    }
    internal void Rename(string name)
    {
        var current=Active;var next=Name(name,current.Key);
        db.Put(IndexKey,JsonSerializer.Serialize(All().Select(x=>x==current?x with{Name=next}:x)));
    }
    internal Chapter[] Read(string key)=>JsonSerializer.Deserialize<Chapter[]>(db.Get(key,"[]"))??[];
    internal void Save(string key,Chapter[] expected,Chapter[] next)
    {
        if(!Read(key).SequenceEqual(expected)) throw new IOException("This project changed. Reopen it before continuing.");
        db.Put(key,JsonSerializer.Serialize(next));
    }
    internal Chapter[] Attach(string key,Chapter[] snapshot,int index,string id)
    {
        if(!Guid.TryParseExact(id,"N",out _))throw new IOException("Invalid recording ID.");
        var next=snapshot.ToArray();
        next[index]=snapshot[index] with{Clip=id};
        Save(key,snapshot,next);
        return next;
    }
    internal Chapter[] SaveSection(string key,Chapter[] snapshot,int index,Item take,string settings,string pcm)
    {
        if(!Guid.TryParseExact(take.Id,"N",out _) || index<0 || index>=snapshot.Length ||
            snapshot[index].Locked || snapshot[index].Text!=take.Script || snapshot[index].Voice!=take.Voice)
            throw new IOException("Check the selected section and voice.");
        var store=new ProjectStore(db);
        // A late render belongs in the library, never over the selected take in
        // an episode or book the user left while synthesis was running.
        if(Active.Key!=key || !Read(key).SequenceEqual(snapshot))
        {
            store.SaveSpeech(take,settings,"",pcm:pcm);
            throw new IOException("The project changed. The unattached take is in Asset library.");
        }
        var next=snapshot.ToArray();
        next[index]=next[index] with {Clip=take.Id};
        store.SaveSpeech(take,settings,"",(key,JsonSerializer.Serialize(next)),pcm);
        return next;
    }
    internal static string[] Uses(Library db,string id)
    {
        var links=db.Preferences.AsNoTracking().Where(p=>
            (p.Key=="book" || p.Key=="podcast" || p.Key=="timeline-1" || p.Key.StartsWith("production/") ||
                p.Key.StartsWith("mix-recovery/") || p.Key.StartsWith("assembled/")) &&
            !p.Key.EndsWith("/index") && !p.Key.EndsWith("/active") && p.Value.Contains(id)).Select(x=>x.Key).ToHashSet();
        if(links.Count==0) return [];
        var names=new List<string>();
        foreach(var kind in new[]{"mix","book","podcast"})
            foreach(var project in new ProductionStore(db,kind).All())
            {
                if(links.Contains(project.Key))
                    names.Add(project.Key switch {"book"=>"Audiobooks","timeline-1"=>"Timeline",_=>project.Name});
                // Keep the saved master linked even when the WAV is missing or sections are temporarily reordered.
                if(kind!="mix" && links.Contains(ProductionAudio.Key(project.Key)))
                    names.Add(project.Name+" (saved "+(kind=="book"?"book":"episode")+")");
            }
        foreach(var mix in new ProductionStore(db,"mix").All().Where(p=>links.Contains(MixHistory.BackupKey(p.Key))))
            names.Add(mix.Name+" (previous mix)");
        return names.ToArray();
    }
}

internal sealed class MixHistory(Library db,string key)
{
    internal static string BackupKey(string id)=>"mix-recovery/"+id;
    internal string Current=>db.Get(key,"[]");
    internal string Previous=>db.Get(BackupKey(key));
    internal static Track[] Read(string text,Func<string,double?> length)
    {
        Track[] rows;
        try {rows=JsonSerializer.Deserialize<Track[]>(text)??throw new JsonException();}
        catch(JsonException e){throw new IOException("The saved track list is unreadable.",e);}
        foreach(var t in rows)
        {
            if(t==null || string.IsNullOrWhiteSpace(t.Id) || length(t.Id) is not double seconds)
                throw new IOException("A track needs its source recording. Restore it in Asset library.");
            t.Duration(seconds);
        }
        return rows;
    }
    internal void Commit(string expected,string next,Func<string,double?> length)
    {
        if(Current!=expected)throw new IOException("This mix changed. Reopen it before saving.");
        if(expected==next)return;
        Read(expected,length);
        Read(next,length);
        db.PutTogether((key,next),(BackupKey(key),expected));
    }
    internal void Recover(string snapshot,string name,Func<string,double?> length)
    {
        if(snapshot=="" || Previous!=snapshot)throw new IOException("Reopen the mix to see the latest recovery copy.");
        Read(snapshot,length);
        new ProductionStore(db,"mix").CreateWithData(name,snapshot);
    }
    internal void Discard(string snapshot)
    {
        if(snapshot=="" || Previous!=snapshot)throw new IOException("The recovery copy changed. Reopen the mix.");
        db.Put(BackupKey(key),"");
    }
}
