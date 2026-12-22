using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Automation;
using Microsoft.EntityFrameworkCore;
using NAudio.Wave;
using System.Diagnostics;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    ProjectStore Documents => new(db);
    sealed class BrowseState
    {
        public string Query="", Type="";
        public bool Grid;
        public int Order;
    }
    readonly BrowseState projectsView=new(), assetsView=new(), startersView=new(), toolsView=new();
    static string Modified(DateTime utc)=>DateTime.SpecifyKind(utc,DateTimeKind.Utc).ToLocalTime().ToString("dd MMM yyyy, HH:mm");
    static string ClipType(Item item)=>item.Kind switch
    {
        "speech" or "cloned speech"=>"Generated speech","import"=>"Imported audio","mix"=>"Mix",
        "edit"=>"Studio edit","conversion"=>"Voice conversion","audiobook"=>"Audiobook",_=>item.Kind
    };
    string MediaType(Item item)=>db.Get("media-type/"+item.Id,ClipType(item));
    async Task UseProject(ScriptProject p)
    {
        if(active!=null) throw new IOException("Finish or cancel the current operation first.");
        save.Stop(); SaveDraft();
        if(p.Id==Documents.Active && Documents.Read(p.Id) is { } latest)
            p=latest with {Selected=p.Selected};
        Documents.Activate(p);
        scriptBox=null;
        vm.Draft=p.Script;vm.Voice=p.Voice;options=p.Options;
        vm.Speed=options.Speed;pause=options.Pause;profile=options.Profile;
        generationFailure="";
        Go("Create speech");
        if(current?.Id!=p.Selected) ClearPlayer();
        if(p.Selected is string id)
        {
            if(db.Items.Find(id) is { } clip && File.Exists(clip.FileName))
            {
                if(current?.Id!=id) await Preview(clip);
            }
            else Say("Audio is missing. Restore the original WAV in the audio folder or generate another take.",true);
        }
    }
    async Task NewProject(ScriptStarter? starter=null,string type="Speech",string? voice=null)
    {
        var name=new TextBox{Header="Project name",Text=starter?.Name??type,MaxLength=120};
        var kinds=Choice("Project type",["Speech","Narration","Voiceover","Story","Announcement"],
            type switch {"Narration"=>1,"Voiceover"=>2,_=>starter?.Category switch {"Stories"=>3,"Public service"=>4,null=>0,_=>1}});
        if(!await Confirm("New project",Col(name,kinds,Label("Your current script stays in Projects. The new script will be saved on this PC.",14,false,true)),"Create")) return;
        if(string.IsNullOrWhiteSpace(name.Text)) throw new IOException("Enter a project name.");
        await UseProject(ScriptProject.New(name.Text.Trim(),(string)kinds.SelectedItem,starter?.Text??"",
            starter is null ? voice??vm.Voice : starter.Language=="Bengali"?"swara":"en"));
    }
    ScriptProject FromTake(Item item)
    {
        var copy=ScriptProject.New(item.Title,"Narration",item.Script,item.Voice).Attach(item.Id);
        var parts=db.Get("take-"+item.Id).Split(" · ");
        if(parts.Length>1 && double.TryParse(parts[0].TrimEnd('×'),out var rate) && int.TryParse(parts[1].Split(' ')[0],out int ms))
            copy=copy with {Options=copy.Options with {Speed=Math.Clamp(rate,.6,1.6),Pause=Math.Clamp(ms,0,2000)}};
        return copy;
    }
    async Task RenameProject(ScriptProject p)
    {
        var box=new TextBox{Header="Project name",Text=p.Name,MaxLength=120};
        if(!await Confirm("Rename project",box,"Save") || string.IsNullOrWhiteSpace(box.Text)) return;
        var updated=p.Options with {Title=box.Text.Trim()};
        if(Documents.Active==p.Id) {options=updated; SaveDraft();}
        else Documents.Store(p with {Options=updated,Modified=DateTime.UtcNow});
        Go(page);
    }
    async Task RemoveProject(ScriptProject p)
    {
        if(active!=null) throw new IOException("Finish the current operation before deleting a project.");
        if(Documents.Active==p.Id) throw new IOException("Open another project before deleting the current script.");
        if(await Confirm("Delete project?",p.Name+"\n\nThis removes the saved script and settings. Audio stays in the asset library.","Delete"))
        { Documents.Delete(p.Id); Go("Projects"); }
    }
    void ToggleStar(string key,Action redraw)
    {
        db.Put(key,db.Get(key)=="yes"?"":"yes");redraw();
    }
    Button Star(string key,string name,Action redraw)
    {
        bool on=db.Get(key)=="yes";
        return Quiet("",()=>ToggleStar(key,redraw),on?"\uE735":"\uE734",(on?"Remove favorite ":"Favorite ")+name);
    }
    Button MoreActions(FrameworkElement host,string name,params (string Title,Action Action)[] choices)
    {
        var menu=new MenuFlyout();
        foreach(var (title,run) in choices)
        {
            var command=new MenuFlyoutItem{Text=title};
            command.Click+=(_,_)=>{try{run();}catch(Exception ex){Report(ex);}};
            menu.Items.Add(command);
        }
        host.ContextFlyout=menu;
        var more=Quiet("",()=>{},"\uE712","More actions for "+name);
        more.Flyout=menu;
        return more;
    }
    Grid SearchBar(TextBox search,FrameworkElement extra,double width=400)
    {
        search.VerticalAlignment=VerticalAlignment.Top;
        var panel=Col(extra);
        var fold=Quiet("Filters",()=>panel.Visibility=DisplayIf(panel.Visibility!=Visibility.Visible),"\uE71C");
        var bar=Columns(search,fold,GridLength.Auto,8);
        var layout=Columns(bar,panel,new(width),12);
        layout.RowDefinitions.Add(new(){Height=GridLength.Auto});
        layout.RowDefinitions.Add(new(){Height=GridLength.Auto});
        bool? compactFilters=null;
        void Fit(double w)
        {
            bool small=w<width+Token("SearchMinWidth");
            if(compactFilters==small) return;
            compactFilters=small;
            Grid.SetRow(panel,small?1:0);Grid.SetColumn(panel,small?0:1);
            layout.ColumnDefinitions[1].Width=new(small?0:width);
            layout.ColumnSpacing=small?0:12;
            panel.Visibility=DisplayIf(!small);fold.Visibility=DisplayIf(small);
            panel.Margin=new(0,small?8:0,0,0);
        }
        Fit(Root.ActualWidth-Side.Width-72);layout.SizeChanged+=(_,e)=>Fit(e.NewSize.Width);
        return layout;
    }
    TextBox SearchField(string hint,string text)
    {
        var box=new TextBox{Style=Design("LibrarySearch"),PlaceholderText=hint,Text=text};
        AutomationProperties.SetName(box,hint);return box;
    }
    ComboBox CompactChoice(string name,string[] values,int index)
    {
        var choice=Choice(name,values,index);choice.Header=null;return choice;
    }
    static string AudioDetails(Item i)
    {
        try
        {
            var file=new FileInfo(i.FileName);
            if(!file.Exists) return "Missing file";
            using var wav=new WaveFileReader(file.FullName);
            return $"{SignatureSession.PlaybackTime(wav.TotalTime.TotalSeconds)}   ·   WAV   ·   {file.Length/1024d:N0} KB";
        }
        catch(Exception e) when(e is IOException or FormatException or UnauthorizedAccessException or InvalidDataException)
        {return "Unreadable WAV";}
    }
    void ReadAudioLabel(TextBlock label,Item item,string suffix="")
    {
        label.Loaded+=async (_,_)=>{
            try { var info=await Task.Run(()=>AudioDetails(item));if(label.IsLoaded) label.Text=info+suffix; }
            catch {label.Text="Audio unavailable";}
        };
    }
    void Reveal(Item item)
    {
        if(!File.Exists(item.FileName)) {Folder("audio");return;}
        Process.Start(new ProcessStartInfo("explorer.exe",$"/select,\"{item.FileName}\""){UseShellExecute=true});
    }
    async Task UseAsset(Item item)
    {
        if(!File.Exists(item.FileName)) throw new IOException("Restore the missing WAV in your local audio folder or import a new copy.");
        if(current?.Id!=item.Id || reader==null) await Preview(item);
    }
    async Task ExportAsset(Item item)
    {
        await UseAsset(item);
        if(current?.Id==item.Id) await ExportSelected();
    }
    async Task Classify(Item item)
    {
        string[] values=[ClipType(item),"Music","Sound effects","Recorded audio","Project media"];
        var choice=Choice("Media type",values,Math.Max(0,Array.IndexOf(values,MediaType(item))));
        if(await Confirm("Organize audio",choice,"Save")) {db.Put("media-type/"+item.Id,(string)choice.SelectedItem);Go(page);}
    }
    void LinkProject(Item item)
    {
        if(Documents.Read(Documents.Active) is not { } doc) throw new IOException("Open a saved script in Projects first.");
        Documents.Store(doc.Attach(item.Id)); Go(page);Say("Linked to "+doc.Name);
    }
    async Task ProjectDetails(ScriptProject p)
    {
        ContentDialog? details=null;
        var info=Col(Label($"{p.Type}   ·   {Modified(p.Modified)}"),Label($"{names(p.Voice)}   ·   {p.Options.Speed:0.00}×   ·   {p.Options.Pause} ms pause"),
            Label("Local storage   ·   library.db and audio folder",14,false,true));
        foreach(var id in p.Takes.Reverse())
        {
            var file=db.Items.Find(id);
            var text=file!=null&&File.Exists(file.FileName)?file.Title:"Missing audio · Restore "+id+".wav";
            info.Children.Add(Pair(Label((id==p.Selected?"Selected · ":"")+text),Row(
                Btn("Choose",()=>{Documents.Store(p with {Selected=id,Modified=DateTime.UtcNow});CloseDetails();}),
                Btn("Unlink",()=>{Documents.Store(p with {Takes=p.Takes.Where(x=>x!=id).ToArray(),Selected=p.Selected==id?null:p.Selected,Modified=DateTime.UtcNow});CloseDetails();}))));
        }
        void CloseDetails(){details?.Hide();Go("Projects");}
        details=new(){Title=p.Name,Content=new ScrollViewer{Content=info,MaxHeight=370},CloseButtonText="Close",XamlRoot=Root.XamlRoot,RequestedTheme=Root.RequestedTheme};
        await ShowDialog(details);
    }
    sealed record LibraryRow(string Title,string Type,DateTime Date,ScriptProject? Document,Item? Media);
    void LibraryDesk(bool assets)
    {
        var state=assets?assetsView:projectsView;
        var docs=Documents.All();
        var clips=db.Items.AsNoTracking().Where(i=>i.Kind!="reference").OrderByDescending(i=>i.Created).ToArray();
        var all=new List<LibraryRow>();
        var labels=db.Preferences.AsNoTracking().Where(k=>k.Key.StartsWith("media-type/")).ToDictionary(k=>k.Key,k=>k.Value);
        if(!assets) all.AddRange(docs.Select(p=>new LibraryRow(p.Name,p.Type,p.Modified,p,null)));
        var linked=docs.SelectMany(p=>p.Takes).ToHashSet();
        all.AddRange(clips.Where(i=>assets||!linked.Contains(i.Id)).Select(i=>new LibraryRow(i.Title,labels.GetValueOrDefault("media-type/"+i.Id,ClipType(i)),i.Created,null,i)));
        string key=assets?"Asset library":"Projects";
        var search=SearchField(assets?"Search local audio":"Search projects and scripts",state.Query);
        string[] types=[assets?"All media":"All types",..all.Select(r=>r.Type).Distinct().Order()];
        var kind=CompactChoice("Type",types,Math.Max(0,Array.IndexOf(types,state.Type)));
        var order=CompactChoice("Sort",assets?["Most recent","Name A–Z","Oldest first","Missing files"]:["Last modified","Name A–Z","Oldest first","Favorites"],state.Order);
        var rows=Col();rows.Spacing=Token("SpaceSmall");
        int limit=18;
        var view=Quiet(state.Grid?"List":"Grid",()=>{state.Grid=!state.Grid;Go(key);},state.Grid?"\uEA37":"\uE80A");
        Add(Pair(Heading(key),Row(view,assets?Btn("Import audio",()=>Safe(()=>Import(false)),"\uE8E5",true):Btn("New project",()=>Safe(()=>NewProject()),"\uE710",true))),
            SearchBar(search,Columns(kind,order,new GridLength(1,GridUnitType.Star),10)),
            Pair(Label(assets?"Local audio   ·   Private references stay in My voices":"Saved scripts and standalone audio on this PC",14,false,true),
                assets?Quiet("My voices",()=>Go("My voices"),"\uE77B"):Quiet("Asset library",()=>Go("Asset library"),"\uE8B9")),rows);
        string Favorite(LibraryRow x)=>x.Document!=null?"star-project/"+x.Document.Id:"star-audio/"+x.Media!.Id;
        FrameworkElement Build(LibraryRow row)
        {
            var title=Label(row.Title,17,true); title.MaxLines=1;title.TextTrimming=TextTrimming.CharacterEllipsis;
            var info=Col(title); info.Spacing=4;
            var commands=Row();
            var host=state.Grid?Card(Col(info,commands)):new Border{Child=Split(info,commands,266),Padding=new(0,8,0,8)};
            if(row.Document is { } p)
            {
                var status=p.Id==Documents.Active?"Current   ·   ":"";
                info.Children.Add(Accent(status+p.Type+"   ·   "+names(p.Voice)));
                info.Children.Add(Label($"{Modified(p.Modified)}   ·   {p.Script.Length:N0} characters   ·   {p.Takes.Length} linked",13,false,true));
                if(p.Takes.Any(id=>!File.Exists(new Item{Id=id}.FileName))) info.Children.Add(Label("Missing audio · See project info",13));
                commands.Children.Add(Btn("Open",()=>Safe(()=>UseProject(p)),"\uE8B7"));
                commands.Children.Add(Star(Favorite(row),p.Name,Draw));
                commands.Children.Add(MoreActions(host,p.Name,("Project info and takes",()=>Safe(()=>ProjectDetails(p))),
                    ("Rename",()=>Safe(()=>RenameProject(p))),("Duplicate",()=>{Documents.Store(p.Duplicate());Go(key);}),
                    ("Open audio folder",()=>Folder("audio")),("Delete project",()=>Safe(()=>RemoveProject(p)))));
            }
            else if(row.Media is { } item)
            {
                var used=Documents.Usage(item.Id,docs);
                var exists=File.Exists(item.FileName);
                info.Children.Add(Label(row.Type+"   ·   "+Modified(item.Created),14,false,true));
                var data=Label(exists?"Reading audio…":"Missing file · Restore "+item.Id+".wav in the audio folder",13,false,true);
                info.Children.Add(data);
                if(exists) ReadAudioLabel(data,item,used.Length==0?"":"   ·   Used by "+string.Join(", ",used));
                if(exists)
                {
                    if(assets)
                    {
                        commands.Children.Add(TakeCommand("Play or pause",item,()=>PlayItem(item),"\uE768"));
                        commands.Children.Add(Btn("Export",()=>Safe(()=>ExportAsset(item)),"\uE896"));
                    }
                    else
                    {
                        commands.Children.Add(Btn("Open",()=>Open(item),"\uE8B7"));
                        commands.Children.Add(Star(Favorite(row),item.Title,Draw));
                    }
                }
                else commands.Children.Add(Btn("Audio folder",()=>Folder("audio")));
                var actions=new List<(string,Action)>{("Rename",()=>Safe(()=>RenameLocal(item))),("Reveal in Explorer",()=>Reveal(item)),("Change type",()=>Safe(()=>Classify(item)))};
                if(exists) actions.Add(("Link to open project",()=>LinkProject(item)));
                if(item.Script.Length>0) actions.Add(("Copy to new project",()=>Safe(()=>UseProject(FromTake(item)))));
                if(used.Length==0) actions.Add(("Remove local copy",()=>Safe(()=>DeleteLocal(item))));
                commands.Children.Add(MoreActions(host,item.Title,actions.ToArray()));
            }
            return host;
        }
        void Draw()
        {
            rows.Children.Clear();state.Query=search.Text;state.Order=order.SelectedIndex;
            state.Type=kind.SelectedIndex>0?(string)kind.SelectedItem:"";
            IEnumerable<LibraryRow> found=all.Where(x=>(state.Type==""||x.Type==state.Type) &&
                (x.Title+" "+(x.Document?.Script??x.Media?.Script)).Contains(state.Query.Trim(),StringComparison.OrdinalIgnoreCase));
            if(state.Order==3) found=found.Where(x=>assets?!File.Exists(x.Media!.FileName):db.Get(Favorite(x))=="yes");
            var visible=(state.Order switch {1=>found.OrderBy(x=>x.Title),2=>found.OrderBy(x=>x.Date),_=>found.OrderByDescending(x=>x.Date)}).Take(limit+1).ToArray();
            if(visible.Length==0) rows.Children.Add(Label(all.Count==0?(assets?"Import a recording or generate speech to see it here.":"Create your first project or choose a template."):"No matches. Try another name or filter.",16));
            if(!assets && all.Count==0) rows.Children.Add(Quiet("Browse templates",()=>Go("Templates"),"\uE8A5"));
            for(int n=0;n<Math.Min(limit,visible.Length);n++)
            {
                var left=Build(visible[n]);
                if(state.Grid) rows.Children.Add(Pair(left,n+1<Math.Min(limit,visible.Length)?Build(visible[++n]):new Grid(),true));
                else {rows.Children.Add(left);rows.Children.Add(Rule());}
            }
            if(visible.Length>limit) rows.Children.Add(Btn("Show more",()=>{limit+=18;Draw();}));
        }
        search.TextChanged+=(_,_)=>Draw();kind.SelectionChanged+=(_,_)=>Draw();order.SelectionChanged+=(_,_)=>Draw();Draw();
    }
}
