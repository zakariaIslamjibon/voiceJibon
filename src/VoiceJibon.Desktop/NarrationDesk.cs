using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Automation;
namespace VoiceJibon;

public sealed partial class MainWindow
{
    void ProductionPicker(ProductionStore store,string kind)
    {
        var projects=store.All();
        var currentProject=store.Active;
        var pick=Choice(kind,projects.Select(p=>p.Name).ToArray(),Array.IndexOf(projects,currentProject));
        pick.SelectionChanged+=(_,_)=>{
            if(!pick.IsLoaded || pick.SelectedIndex<0 || pick.SelectedIndex>=projects.Length)return;
            Safe(()=>{
                store.Open(projects[pick.SelectedIndex].Key);
                Go(page);
                return Task.CompletedTask;
            });
        };
        async Task Change(string action)
        {
            var name=new TextBox{Header=kind+" name",MaxLength=120,Text=action switch{
                "Rename"=>currentProject.Name,"Duplicate"=>currentProject.Name+" · Copy",_=>""}};
            if(!await Confirm(action+" "+kind.ToLowerInvariant(),name,action=="New"?"Create":action))return;
            if(action=="Rename")store.Rename(name.Text);
            else store.Create(name.Text,action=="Duplicate");
            Go(page);
        }
        var actions=Row(Btn("New",()=>Safe(()=>Change("New")),"\uE710"),
            Btn("Rename",()=>Safe(()=>Change("Rename"))),Btn("Duplicate",()=>Safe(()=>Change("Duplicate"))));
        actions.VerticalAlignment=VerticalAlignment.Bottom;
        Add(Pair(pick,actions));
    }
    bool HasTake(Chapter row)=>row.Clip is { } id && db.Items.Find(id) is {Kind:not "reference"} i && File.Exists(i.FileName);
    async Task<Chapter[]> RenderSections(ProductionStore store,Production project,Chapter[] chapters,bool podcast,int? only=null)
    {
        if(chapters.Length==0) throw new IOException("Add a section first.");
        var indexes=Enumerable.Range(0,chapters.Length).Where(i=>only==i || only==null && !HasTake(chapters[i])).ToArray();
        foreach(var i in indexes)
        {
            var c=chapters[i];
            if(c.Locked) throw new IOException($"Unlock section {i+1} before regenerating it.");
            if(string.IsNullOrWhiteSpace(c.Text) || string.IsNullOrWhiteSpace(c.Title)) throw new IOException($"Enter a name and script for section {i+1}.");
            if(!Workspaces.CanNarrate(c.Voice,c.Profile!=null,Noncommercial,Has))
                throw new IOException($"Check the voice, installed packs and terms for section {i+1}.");
            if(c.Profile!=null && (db.Items.Find(c.Profile) is not {Kind:"reference"} v || !File.Exists(v.FileName)))
                throw new IOException($"Choose an available voice reference for section {i+1}.");
        }
        foreach(var i in indexes)
        {
            if(!store.Read(project.Key).SequenceEqual(chapters))throw new IOException("The project changed. Finished audio is in the library.");
            var c=chapters[i];
            var result=await Speak(c.Text,c.Profile,null,c.Voice,c.Title);
            chapters=store.Attach(project.Key,chapters,i,result.Id);
        }
        if(only==null)
        {
            var files=chapters.Select(c=>new Segment(db.Items.Find(c.Clip!)!.FileName)).ToArray();
            await Combine(files,project.Name,podcast?"podcast":"audiobook");
        }
        return chapters;
    }
    void NarrationDesk(bool podcast)
    {
        var kind=podcast?"Episode":"Book";
        var unit=podcast?"Turn":"Chapter";
        var route=page;
        var store=new ProductionStore(db,podcast?"podcast":"book");
        var project=store.Active;
        var key=project.Key;
        var chapters=store.Read(key);
        var position="section/"+key;
        int.TryParse(db.Get(position),out var at);
        at=Math.Clamp(at,0,Math.Max(0,chapters.Length-1));
        bool editing=false;
        var inputs=new ContentControl{HorizontalContentAlignment=HorizontalAlignment.Stretch};
        void Open(int index){db.Put(position,index.ToString());Go(route);}
        void Change(Chapter[] next,int index)
        {
            store.Save(key,chapters,next);
            chapters=next;Open(index);
        }
        async Task RenderNow(int? index)
        {
            if(editing || active!=null) throw new IOException("Wait for the current task or cancel it first.");
            editing=true;
            inputs.IsEnabled=false;
            try { chapters=await RenderSections(store,project,chapters,podcast,index); }
            finally
            {
                inputs.IsEnabled=true;
                if(page==route && store.Active.Key==key) Go(page);
            }
        }
        var render=Btn(podcast?"Render episode":"Render book",()=>Safe(()=>RenderNow(null)),"\uE768",true);
        render.IsEnabled=chapters.Length>0;
        Add(Pair(Heading(route),render));
        ProductionPicker(store,kind);
        var ready=chapters.Count(HasTake);
        var status=Label($"{ready} of {chapters.Length} rendered   ·   Saved on this PC",14,false,true);
        var add=Btn("Add "+unit.ToLowerInvariant(),()=>Safe(()=>{
            Change([..chapters,new Chapter($"{unit} {chapters.Length+1}","")],chapters.Length);
            return Task.CompletedTask;
        }),"\uE710",chapters.Length==0);
        var import=Btn("Import document",()=>Safe(async ()=>{
            var path=await Pick(".txt",".docx",".epub");
            if(path==null)return;
            var list=await Task.Run(()=>Chapter.Import(Path.GetFileNameWithoutExtension(path),DocumentReader.Read(path),podcast));
            if(page!=route || store.Active.Key!=key)return;
            if(podcast && !await Confirm("Append dialogue?", $"Add {list.Length} turns from the document? Check speaker names and assign each voice before rendering.","Append"))return;
            Change([..chapters,..list],chapters.Length);
        }),"\uE8E5");
        Add(Pair(Row(add,import),status),Rule());
        if(chapters.Length==0)
        {
            Add(SectionHint(podcast?"Start a conversation":"Start your first chapter",
                podcast?"Write one turn per line in TXT, DOCX or EPUB. Use a speaker name followed by a colon and a space to identify each turn.":"Import a TXT, DOCX or EPUB file as a chapter, or enter a passage here."));
            return;
        }
        var refs=db.Items.Where(i=>i.Kind=="reference").ToArray();
        var entry=chapters[at];
        var title=new TextBox{Header=podcast?"Speaker name":"Chapter name",Text=entry.Title};
        var text=new TextBox{Header="Script",Text=entry.Text,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,FontSize=18,MinHeight=210,MaxHeight=450};
        var select=Choice(unit,chapters.Select((c,i)=>$"{i+1}   {c.Title}"+(c.Locked?"   ·   Locked":"")).ToArray(),at);
        var lang=Choice("Narrator",["Piper · English","Tiny Swara F · Bengali","Tiny Swara M · Bengali","MMS · Bengali, noncommercial","Auto · Noncommercial"],Array.IndexOf(dubModels,entry.Voice));
        var voice=Choice("Voice reference",["Source model",..refs.Select(x=>x.Title)],entry.Profile==null?0:Array.FindIndex(refs,i=>i.Id==entry.Profile)+1);
        if(entry.Profile!=null && voice.SelectedIndex==0){voice.SelectedIndex=-1;voice.PlaceholderText="Choose a replacement";}
        var playTake=Btn("Play",()=>Safe(()=>PlayItem(db.Items.Find(chapters[at].Clip!)!)),"\uE768");
        playTake.IsEnabled=HasTake(entry);
        var renderOne=Btn("Render "+unit.ToLowerInvariant(),()=>Safe(()=>RenderNow(at)));
        var locked=new CheckBox{Content="Lock this "+unit.ToLowerInvariant(),IsChecked=entry.Locked};
        void Enable()
        {
            var unlocked=locked.IsChecked!=true;
            title.IsReadOnly=text.IsReadOnly=!unlocked;voice.IsEnabled=lang.IsEnabled=renderOne.IsEnabled=unlocked;
        }
        Enable();
        void Save()
        {
            if(editing || !text.IsLoaded || chapters[at].Locked || page!=route || store.Active.Key!=key || lang.SelectedIndex<0)return;
            var c=chapters[at];
            var changed=c.Edit(title.Text,text.Text,dubModels[lang.SelectedIndex],voice.SelectedIndex<0?c.Profile:voice.SelectedIndex==0?null:refs[voice.SelectedIndex-1].Id);
            if(c==changed)return;
            var next=chapters.ToArray();next[at]=changed;
            store.Save(key,chapters,next);chapters=next;
            playTake.IsEnabled=HasTake(changed);
            status.Text=$"{chapters.Count(HasTake)} of {chapters.Length} rendered   ·   Saved on this PC";
        }
        void Update()=>Safe(()=>{Save();return Task.CompletedTask;});
        title.TextChanged+=(_,_)=>Update();text.TextChanged+=(_,_)=>Update();
        lang.SelectionChanged+=(_,_)=>Update();voice.SelectionChanged+=(_,_)=>Update();
        select.SelectionChanged+=(_,_)=>{if(select.IsLoaded && select.SelectedIndex>=0)Open(select.SelectedIndex);};
        locked.Click+=(_,_)=>Safe(()=>{
            var row=chapters[at];
            if(!HasTake(row) && locked.IsChecked==true)
            {
                locked.IsChecked=false;
                throw new IOException("Render this section before locking it.");
            }
            var next=chapters.ToArray();next[at]=row with{Locked=locked.IsChecked==true};Change(next,at);return Task.CompletedTask;
        });
        Button Move(int delta,string name)
        {
            var move=Btn(name,()=>Safe(()=>{
                var next=chapters.ToArray();
                (next[at],next[at+delta])=(next[at+delta],next[at]);Change(next,at+delta);return Task.CompletedTask;
            }));
            move.IsEnabled=at+delta>=0 && at+delta<chapters.Length;return move;
        }
        var remove=Btn("Remove",()=>Safe(async ()=>{
            if(await Confirm($"Remove {unit.ToLowerInvariant()}?",chapters[at].Title+"\n\nThe saved take stays in the library.","Remove",destructive:true))
                Change([..chapters[..at],..chapters[(at+1)..]],Math.Max(0,at-1));
        }));
        remove.IsEnabled=!entry.Locked;
        var right=Col(lang,voice,locked,Row(renderOne,playTake));
        if(podcast)
        {
            right.Children.Add(Btn("Apply to this speaker",()=>Safe(async ()=>{
                Save();
                var c=chapters[at];
                if(string.IsNullOrWhiteSpace(c.Title))throw new IOException("Enter a speaker name first.");
                var next=chapters.Select(row=>row.Locked || row.Title.Trim()!=c.Title.Trim()?row:row.Edit(row.Title,row.Text,c.Voice,c.Profile)).ToArray();
                var count=next.Where((row,n)=>row!=chapters[n]).Count();
                if(count==0){Say("All unlocked turns for this speaker already match.");return;}
                if(await Confirm("Apply narrator?", $"Update {count} unlocked turns for this speaker? Previous audio stays in the library.","Apply"))Change(next,at);
            })));
        }
        right.Children.Add(Label("Rendering the full project reuses completed sections. Each new take is saved in the asset library.",14,false,true));
        var group=Col();group.Spacing=Body.Spacing;
        while(Body.Children.Count>0)
        {
            var child=Body.Children[0];Body.Children.RemoveAt(0);group.Children.Add(child);
        }
        group.Children.Add(Pair(select,Row(Move(-1,"Move up"),Move(1,"Move down"),remove)));
        group.Children.Add(Split(Col(title,text),right,326));
        inputs.Content=group;Add(inputs);
    }
}
