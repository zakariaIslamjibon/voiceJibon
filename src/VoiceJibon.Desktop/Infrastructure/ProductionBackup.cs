using System.Text.Json;

namespace VoiceJibon;

internal sealed partial class ScriptBackup
{
    internal sealed record Section(string Title,string Text,string Voice,bool Locked,bool Rendered,int PauseAfterMs=0);
    internal sealed record ProductionInfo(string Kind,Section[] Sections,int Position,bool Master);

    internal static ScriptBackup CaptureProduction(Library db,Production project,string kind)
    {
        if(kind is not ("book" or "podcast")) throw new IOException("Choose a book or episode.");
        var store=new ProductionStore(db,kind);
        if(!store.All().Contains(project)) throw new IOException("Reopen the project before backing up.");
        var rows=store.Read(project.Key);
        if(rows.Length>500) throw new IOException("Back up up to 500 chapters or turns.");
        List<Clip> clips=[];
        List<string> paths=[];
        void Include(Item item)
        {
            if(item.PrivatePath!=null || !File.Exists(item.FileName))
                throw new IOException("Check missing or private recordings first.");
            clips.Add(new(item.Kind,item.Title,item.Script,item.Voice,db.Get("take-"+item.Id),
                item.Created,db.Get(AudioRecovery.Key(item))));
            paths.Add(item.FileName);
        }
        foreach(var row in rows)
        {
            if(row.Profile!=null) throw new IOException("Only original voices can be backed up.");
            if(row.Clip==null) continue;
            if(!Guid.TryParseExact(row.Clip,"N",out _) || db.Items.Find(row.Clip) is not {Kind:"speech"} item)
                throw new IOException("Repair or render the affected section first.");
            Include(item);
        }
        var master=ProductionAudio.Find(db,project.Key,rows,kind=="podcast");
        if(master!=null) Include(master);
        else if(ProductionAudio.Order(rows)!="" && db.Get(ProductionAudio.Key(project.Key))!="")
            throw new IOException("The saved master is unavailable or out of date. Render it again before backing up.");
        int.TryParse(db.Get("section/"+project.Key),out int position);
        var info=new ProductionInfo(kind,rows.Select(r=>new Section(r.Title,r.Text,r.Voice,r.Locked,r.Clip!=null,r.PauseAfterMs)).ToArray(),
            Math.Clamp(position,0,Math.Max(0,rows.Length-1)),master!=null);
        var manifest=new Manifest(kind,"","en",DraftOptions.Load("") with {Title=project.Name},[..clips],-1,-1,-1,info);
        Validate(manifest);
        return new(manifest,[..paths]);
    }

    static void ValidateProduction(Manifest m,ProductionInfo info)
    {
        if(info.Kind is not ("book" or "podcast") || m.Type!=info.Kind || m.Selected!=-1 || m.A!=-1 || m.B!=-1 ||
            string.IsNullOrWhiteSpace(m.Options.Title) || m.Options.Title.Length>120 || m.Options.Title.Any(char.IsControl) ||
            info.Sections is not {Length:<=500} || info.Position<0 || info.Position>=Math.Max(info.Sections.Length,1) ||
            m.Clips.Any(c=>c is not {Title:not null,Script:not null,Settings.Length:<=2048,Hash.Length:64}))
            throw new IOException("Invalid production backup.");
        int index=0;
        foreach(var section in info.Sections)
        {
            if(section is not {Title:not null,Text:not null} || LocalVoice.Get(section.Voice)==null ||
                section.PauseAfterMs is <0 or >2000 || info.Kind!="podcast" && section.PauseAfterMs!=0 ||
                !section.Rendered && (section.Locked || info.Master))
                throw new IOException("Check the voice and recording of each section.");
            if(!section.Rendered) continue;
            if(index>=m.Clips.Length || m.Clips[index] is not {Kind:"speech"} clip ||
                clip.Script!=section.Text || clip.Voice!=section.Voice)
                throw new IOException("The section text or narrator no longer matches its recording.");
            index++;
        }
        if(m.Clips.Length!=index+(info.Master?1:0) || info.Master &&
            (index==0 || m.Clips[index].Kind!=(info.Kind=="book"?"audiobook":"podcast") || m.Clips[index].Voice!="Mono"))
            throw new IOException("Check the final recording and section order.");
    }

    internal sealed partial class Pending
    {
        internal Production CommitProduction(Library db,CancellationToken token)
        {
            if(closed || items.Count!=data.Clips.Length || data.Production is not { } info)
                throw new IOException("Read the book or episode backup again.");
            token.ThrowIfCancellationRequested();
            var all=new ProductionStore(db,info.Kind).All();
            var names=all.Select(p=>p.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var title=Name.Length<=94?Name:Name[..(char.IsHighSurrogate(Name[93])?93:94)];
            var label=title+" · Restored";
            for(int n=2;n<=all.Length+1 && names.Contains(label);n++) label=title+" · Restored "+n;
            var prefix="production/"+info.Kind+"/";
            var p=new Production(prefix+Guid.NewGuid().ToString("N"),label);
            int index=0;
            var rows=info.Sections.Select(s=>new Chapter(s.Title,s.Text,s.Voice,null,
                s.Rendered?items[index++].Id:null,s.Locked){PauseAfterMs=s.PauseAfterMs}).ToArray();
            var prefs=new List<Preference>
            {
                new(p.Key,JsonSerializer.Serialize(rows)),
                new("section/"+p.Key,info.Position.ToString())
            };
            if(info.Master)
            {
                var mix=items[^1];
                mix.Title=p.Name;
                var audio=new ProductionAudio(mix.Id,ProductionAudio.Order(rows),data.Clips[^1].Hash);
                prefs.Add(new(ProductionAudio.Key(p.Key),JsonSerializer.Serialize(audio)));
            }
            Persist(db,prefs,token,new(prefix+"index",JsonSerializer.Serialize(all.Append(p))));
            return p;
        }
    }
}
