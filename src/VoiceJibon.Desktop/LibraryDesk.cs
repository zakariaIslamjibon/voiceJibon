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
        public string Query="", Type="", Collection="";
        public bool Grid;
        public int Order;
    }
    readonly BrowseState projectsView=new(), assetsView=new(), startersView=new(), toolsView=new();
    static string Modified(DateTime utc)=>DateTime.SpecifyKind(utc,DateTimeKind.Utc).ToLocalTime().ToString("dd MMM yyyy, HH:mm");
    static string ClipType(Item item)=>item.Kind switch
    {
        "speech" or "cloned speech"=>"Generated speech","import"=>"Imported audio","mix"=>"Mix",
        "effect"=>SoundPage,"edit"=>"Studio edit","conversion"=>"Voice conversion","audiobook"=>"Audiobook",_=>item.Kind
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
        var partial=p.Options.Profile==null && (db.Get(PendingParagraph.Key(p.Id))!="" ||
            db.Get(ParagraphProgress.Key(p.Id))!="");
        if(p.Selected is string id)
        {
            if(db.Items.Find(id) is { } clip && File.Exists(clip.FileName))
            {
                try {if(current?.Id!=id) await Preview(clip);}
                catch(IOException) when(partial && clip.Kind=="speech" && Documents.Active==p.Id)
                {
                    Say("The selected recording cannot be opened. Choose Render paragraphs to check saved audio and retry missing parts.",true);
                    return;
                }
            }
            else
            {
                Say(partial ? "Audio is missing. Choose Render paragraphs to check saved audio and retry missing parts." :
                    "Audio is missing. Restore the original WAV in the audio folder or generate another take.",true);
                return;
            }
        }
        if(partial && Documents.Active==p.Id)
            Say("An unfinished batch is saved. Choose Script actions, then Render paragraphs to check and resume it.");
    }
    async Task NewProject(ScriptStarter? starter=null,string type="Speech",string? voice=null)
    {
        var name=new TextBox{Header="Project name",Text=starter?.Name??type,MaxLength=120};
        var kinds=Choice("Project type",["Speech","Narration","Voiceover","Story","Announcement"],
            type switch {"Narration"=>1,"Voiceover"=>2,_=>starter?.Category switch {"Stories"=>3,"Public service"=>4,null=>0,_=>1}});
        var templates=Choice("Start from",["Blank script",..SpeechTemplates.Select(x=>x.Name)],
            starter==null?0:Array.IndexOf(SpeechTemplates,starter)+1);
        templates.SelectionChanged+=(_,_)=>{
            var selected=templates.SelectedIndex>0?SpeechTemplates[templates.SelectedIndex-1]:null;
            if(name.Text==(starter?.Name??type))name.Text=selected?.Name??type;
            starter=selected;
            kinds.SelectedIndex=selected?.Category switch
            {
                "Stories"=>3,"Public service"=>4,null=>type switch {"Narration"=>1,"Voiceover"=>2,_=>0},_=>1
            };
        };
        if(!await Confirm("New script",Col(name,templates,kinds,Label("Your current script stays in Projects. The new script will be saved on this PC.",14,false,true)),"Create")) return;
        if(string.IsNullOrWhiteSpace(name.Text)) throw new IOException("Enter a project name.");
        await UseProject(ScriptProject.New(name.Text.Trim(),(string)kinds.SelectedItem,starter?.Text??"",
            starter is null ? voice??vm.Voice : starter.Language=="Bengali"?"swara":"en"));
    }
    ScriptProject FromTake(Item item)
    {
        var copy=ScriptProject.New(item.Title,"Narration",item.Script,item.Voice).Attach(item.Id);
        var parts=db.Get("take-"+item.Id).Split(" · ");
        if(parts.Length>1 && DraftOptions.TryTakeSpeed(parts[0],out var rate) && int.TryParse(parts[1].Split(' ')[0],out int ms))
            copy=copy with {Options=copy.Options with {Speed=DraftOptions.SpeedFor(item.Voice,rate),Pause=Math.Clamp(ms,0,2000)}};
        var paragraph=parts.FirstOrDefault(p=>p.StartsWith("Paragraph ",StringComparison.Ordinal));
        if(paragraph!=null && int.TryParse(paragraph.Split(' ')[1],out int interval) && interval is >=0 and <=2000)
            copy=copy with {Options=copy.Options with {ParagraphPause=interval}};
        var pitch=parts.FirstOrDefault(p=>p.StartsWith("Pitch ",StringComparison.Ordinal));
        if(pitch!=null && DraftOptions.HasPitch(item.Voice,null) && int.TryParse(pitch[6..],out int level) && level is >=-3 and <=3)
            copy=copy with {Options=copy.Options with {Pitch=level}};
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
        if(await Confirm("Delete project?",p.Name+"\n\nThis removes the saved script and settings. Audio stays in the asset library.","Delete",destructive:true))
        { Documents.Delete(p.Id); Go("Projects"); }
    }
    void ToggleStar(string key,Action redraw)
    {
        db.Put(key,db.Get(key)=="yes"?"":"yes");redraw();
    }
    Button Star(string key,string name,Action redraw,bool? selected=null)
    {
        bool on=selected ?? (db.Get(key)=="yes");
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
    async Task LocateFile(Item item,string? candidate=null)
    {
        if(active!=null) throw new IOException("Finish the current task before restoring a file.");
        var expected=db.Get(AudioRecovery.Key(item));
        bool linked=Documents.Usage(item.Id).Length>0;
        if(!AudioRecovery.Eligible(item,expected,linked))
            throw new IOException("Restore this older recording from its original backup. See File details.");
        candidate??=await Pick(".wav");
        if(candidate==null) return;
        if(active!=null) throw new IOException("Another task started. Try again after it finishes.");
        using var ct=new CancellationTokenSource();
        active=ct;Stage.Text="Checking local audio";Job.Visibility=Visibility.Visible;Progress.IsIndeterminate=true;
        AudioRecovery verified;
        try
        {
            verified=await TrackWork("Check audio backup",entry=>Task.Run(()=>AudioRecovery.Prepare(item,candidate,expected,linked,ct.Token)));
        }
        finally {Job.Visibility=Visibility.Collapsed;Progress.IsIndeterminate=false;active=null;}
        using(verified)
        {
            ct.Token.ThrowIfCancellationRequested();
            var message=expected.Length>0?"The samples match the saved recording. All project links will stay intact.":
                "This older import has no saved fingerprint. Confirm that you chose the original backup.";
            var details=Col(Label(item.Title,17,true),Label(message),Label("The selected WAV will be copied to this PC. Its source stays unchanged.",14,false,true),
                new Expander{Header="File details",Content=Label(Path.GetFileName(candidate)+"   ·   "+SignatureSession.PlaybackTime(verified.Scan.seconds))});
            if(!await Confirm("Restore missing audio?",details,"Restore copy",destructive:true)) return;
            if(db.Items.Find(item.Id) is not { } saved || saved.Kind!=item.Kind || active!=null)
                throw new IOException("The local library changed. Please try again.");
            verified.Restore(db.Get(AudioRecovery.Key(item)),Documents.Usage(item.Id).Length>0);
            db.Put(AudioRecovery.Key(item),verified.Scan.PcmHash);
            if(assetsView.Order==3) assetsView.Order=0;
            Go(page);Say("Recording restored. The original links are intact.");
        }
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
        var values=new[]{ClipType(item),"Music",SoundPage,"Recorded audio","Project media"}.Distinct().ToArray();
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
        string? pendingUnlink=null;
        var info=Col(Label($"{p.Type}   ·   {Modified(p.Modified)}"),Label($"{names(p.Voice)}   ·   {p.Options.Speed:0.00}×   ·   {p.Options.Pause} ms sentence   ·   {p.Options.ParagraphGap} ms paragraph"),
            Label("Local storage   ·   library.db and audio folder",14,false,true));
        foreach(var id in p.Takes.Reverse())
        {
            var file=db.Items.Find(id);
            var text=file!=null&&File.Exists(file.FileName)?file.Title:"Missing audio · Open Audio files to recover it";
            info.Children.Add(Pair(Label((id==p.Selected?"Selected · ":"")+text),Row(
                Btn("Choose",()=>{Documents.Store(p with {Selected=id,Modified=DateTime.UtcNow});CloseDetails();}),
                Btn("Unlink",()=>{pendingUnlink=id;details?.Hide();}))));
        }
        void CloseDetails(){details?.Hide();Go("Projects");}
        details=new(){Title=p.Name,Content=new ScrollViewer{Content=info,MaxHeight=370},CloseButtonText="Close",XamlRoot=Root.XamlRoot,RequestedTheme=Root.RequestedTheme};
        await ShowDialog(details);
        if(pendingUnlink is { } key && await Confirm("Unlink recording?",
            "This removes the link from "+p.Name+". The recording stays in the asset library and in other projects.",
            "Unlink",destructive:true))
        {
            Documents.Unlink(p.Id,key);
            Go("Projects");
        }
    }
    static string CollectionKey(LibraryRow row)=>row.Document!=null?"collection/project/"+row.Document.Id:"collection/audio/"+row.Media!.Id;
    async Task SetCollection(LibraryRow row)
    {
        var name=new TextBox{Header="Collection name",Text=db.Get(CollectionKey(row)),MaxLength=64,PlaceholderText="For example, River stories"};
        if (!await Confirm("Organize in a collection",Col(Label(row.Title,16,true),name,
            Label("Use the same name to group scripts and audio. Leave it empty to remove the label. The files stay where they are.",muted:true)), "Save"))return;
        db.Put(CollectionKey(row),name.Text.Trim());
        Go(page);
    }
    sealed record LibraryRow(string Title,string Type,DateTime Date,ScriptProject? Document,Item? Media);
    void LibraryDesk(bool assets)
    {
        var state=assets?assetsView:projectsView;
        var docs=Documents.All();
        var clips=db.Items.AsNoTracking().Where(i=>i.Kind!="reference").OrderByDescending(i=>i.Created).AsEnumerable().Where(i=>i.PrivatePath==null).ToArray();
        var all=new List<LibraryRow>();
        var labels=db.Preferences.AsNoTracking().Where(k=>k.Key.StartsWith("media-type/")).ToDictionary(k=>k.Key,k=>k.Value);
        if(!assets) all.AddRange(docs.Select(p=>new LibraryRow(p.Name,p.Type,p.Modified,p,null)));
        var linked=docs.SelectMany(p=>p.Takes).ToHashSet();
        all.AddRange(clips.Where(i=>assets||!linked.Contains(i.Id)).Select(i=>new LibraryRow(i.Title,labels.GetValueOrDefault("media-type/"+i.Id,ClipType(i)),i.Created,null,i)));
        string key=assets?"Asset library":"Projects";
        var search=SearchField(assets?"Search local audio":"Search projects and scripts",state.Query);
        string[] types=[assets?"All media":"All types",..all.Select(r=>r.Type).Distinct().Order()];
        var kind=CompactChoice("Type",types,Math.Max(0,Array.IndexOf(types,state.Type)));
        var order=CompactChoice("Sort",assets?["Most recent","Name A–Z","Oldest first","Missing files","Favorites"]:["Last modified","Name A–Z","Oldest first","Favorites"],state.Order);
        var rows=Col();rows.Spacing=Token("SpaceSmall");
        var tags=db.Preferences.AsNoTracking().Where(k=>k.Key.StartsWith("collection/")).ToDictionary(k=>k.Key,k=>k.Value);
        string Tag(LibraryRow row)=>tags.GetValueOrDefault(CollectionKey(row),"");
        var collections=all.Select(Tag).Where(s=>s.Length>0).Distinct(StringComparer.OrdinalIgnoreCase).Order().ToArray();
        int chosen=Array.FindIndex(collections,v=>v.Equals(state.Collection,StringComparison.OrdinalIgnoreCase));
        var collection=CompactChoice("Collection",["All collections",..collections],chosen+1);
        collection.MaxWidth=268;
        collection.HorizontalAlignment=HorizontalAlignment.Left;
        collection.Visibility=DisplayIf(collections.Length>0);
        int limit=18;
        DuplicateAudio.Result? duplicates=null;
        var report=Label("",13,false,true);
        report.Visibility=Visibility.Collapsed;
        var controls=Col();
        controls.Visibility=Visibility.Collapsed;
        var view=Quiet(state.Grid?"List":"Grid",()=>{state.Grid=!state.Grid;Go(key);},state.Grid?"\uEA37":"\uE80A");
        Add(Pair(Heading(WorkspaceRoutes.Caption(key)),Row(view,assets?Btn("Import audio",()=>Safe(()=>Import(false)),"\uE8E5",true):Btn("New project",()=>Safe(()=>NewProject()),"\uE710",true))),
            SearchBar(search,Columns(kind,order,new GridLength(1,GridUnitType.Star),10)),
            collection,
            Pair(Label(assets?"Local audio   ·   Private references stay in My voices":"Editable scripts and standalone recordings",14,false,true),
                assets?Row(Quiet("Find duplicates",()=>Safe(FindDuplicates),"\uE8C8"),Quiet("My voices",()=>Go("My voices"),"\uE77B")):
                    Row(Quiet("Restore script",()=>Safe(()=>RestoreScript()),"\uE8E5"),
                        Quiet("Audio files",()=>Go("Asset library"),"\uE8B9"))),controls,rows);
        string Favorite(LibraryRow x)=>x.Document!=null?"star-project/"+x.Document.Id:"star-audio/"+x.Media!.Id;
        HashSet<string> favorites=[];
        controls.Children.Add(Pair(report,Quiet("Show all audio",()=>{
            duplicates=null;controls.Visibility=Visibility.Collapsed;Draw();
        },"\uE711")));
        async Task FindDuplicates()
        {
            if(active!=null) throw new IOException("Wait for the current task or cancel it first.");
            int revision=viewRevision;
            var known=db.Preferences.AsNoTracking().Where(x=>x.Key.StartsWith("audio-pcm/")).ToDictionary(x=>x.Key,x=>x.Value);
            var candidates=DuplicateAudio.Collect(clips,known);
            using var ct=new CancellationTokenSource();
            active=ct;
            Stage.Text="Checking local audio";
            Progress.IsIndeterminate=true;
            Job.Visibility=Visibility.Visible;
            try
            {
                var progress=new Progress<int>(n=>{
                    if(active==ct) Stage.Text=$"Checking audio · {n} of {candidates.Length}";
                });
                var result=await TrackWork("Find duplicates",entry=>Task.Run(()=>
                    DuplicateAudio.Scan(candidates,ct.Token,progress),ct.Token));
                ct.Token.ThrowIfCancellationRequested();
                if(page!=key || revision!=viewRevision) return;
                duplicates=result;
                report.Text=$"Identical audio · {result.Groups} groups · {result.Matches.Count} recordings\n"+
                    $"{result.Checked} checked · {result.Skipped} unavailable or changed · Files kept";
                report.Visibility=Visibility.Visible;
                controls.Visibility=Visibility.Visible;
                search.Text="";
                kind.SelectedIndex=order.SelectedIndex=collection.SelectedIndex=0;
                limit=18;
                Draw();
            }
            finally { Job.Visibility=Visibility.Collapsed;Progress.IsIndeterminate=false;active=null; }
        }
        FrameworkElement Build(LibraryRow row)
        {
            var title=Label(row.Title,Token("ComponentSize"),true); title.MaxLines=2;title.TextTrimming=TextTrimming.CharacterEllipsis;
            ToolTipService.SetToolTip(title,row.Title);
            var info=Col(title); info.Spacing=4;
            if(Tag(row).Length>0)info.Children.Add(Accent(Tag(row),13));
            var commands=Row();commands.VerticalAlignment=VerticalAlignment.Center;
            var host=state.Grid?Card(Col(info,commands)):new Border{Child=Split(info,commands,assets?330:266,listRow:true),Padding=new(0,8,0,8)};
            if(row.Document is { } p)
            {
                var status=p.Id==Documents.Active?"Current   ·   ":"";
                info.Children.Add(Accent(status+"Script   ·   "+p.Type+"   ·   "+names(p.Voice)));
                info.Children.Add(Label($"{Modified(p.Modified)}   ·   {p.Script.Length:N0} characters   ·   {p.Takes.Length} linked",13,false,true));
                if(p.Takes.Any(id=>!File.Exists(new Item{Id=id}.FileName))) info.Children.Add(Label("Missing audio · See project info",13));
                commands.Children.Add(Btn("Open script",()=>Safe(()=>UseProject(p)),"\uE8B7"));
                commands.Children.Add(Star(Favorite(row),p.Name,Draw,favorites.Contains(Favorite(row))));
                commands.Children.Add(MoreActions(host,p.Name,("Project info and takes",()=>Safe(()=>ProjectDetails(p))),("Set collection",()=>Safe(()=>SetCollection(row))),
                    ("Back up script",()=>Safe(()=>BackUpScript(p))),
                    ("Rename",()=>Safe(()=>RenameProject(p))),("Duplicate",()=>{Documents.Store(p.Duplicate());Go(key);}),
                    ("Open audio folder",()=>Folder("audio")),("Delete project",()=>Safe(()=>RemoveProject(p)))));
            }
            else if(row.Media is { } item)
            {
                if(duplicates?.Matches.TryGetValue(item.Id,out var match)==true)
                    info.Children.Add(Accent($"Group {match.Group}   ·   {match.Count} identical recordings",13));
                var used=Documents.Usage(item.Id,docs);
                var exists=File.Exists(item.FileName);
                var generated=item.Kind is "speech" or "cloned speech" or "conversion";
                var type=generated?"Generated recording":item.Kind=="import"?"Standalone   ·   "+row.Type:row.Type;
                info.Children.Add(Label((assets?row.Type:type)+"   ·   "+Modified(item.Created),14,false,true));
                var data=Label(exists?"Reading audio…":"File missing. Choose a local WAV backup to restore this recording.",14,false,true);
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
                        commands.Children.Add(generated?Btn("Play audio",()=>Safe(()=>PlayItem(item)),"\uE768"):
                            Btn("Open audio",()=>Safe(async ()=>{await UseAsset(item);if(current?.Id==item.Id) Go("Studio");}),"\uE8D6"));
                        commands.Children.Add(Star(Favorite(row),item.Title,Draw,favorites.Contains(Favorite(row))));
                    }
                }
                else
                {
                    var supported=AudioRecovery.Eligible(item,db.Get(AudioRecovery.Key(item)),used.Length>0);
                    if(supported)
                        commands.Children.Add(Btn("Locate file",()=>Safe(()=>LocateFile(item)),"\uE8B7"));
                    else data.Text="No saved match for this older recording. Restore the original file from backup using File details.";
                    var expected=Label(Path.GetFileName(item.FileName),13,false,true);expected.IsTextSelectionEnabled=true;
                    info.Children.Add(new Expander {Header="File details",Content=Col(
                        Label("Original library name",13,true),expected,
                        Label("Mono PCM WAV   ·   22,050 Hz   ·   16 bit",13,false,true),
                        Quiet("Open audio folder",()=>Folder("audio"),"\uE8B7"))});
                }
                if(assets) commands.Children.Add(Star(Favorite(row),item.Title,Draw,favorites.Contains(Favorite(row))));
                var actions=new List<(string,Action)>{("Set collection",()=>Safe(()=>SetCollection(row))),("Rename",()=>Safe(()=>RenameLocal(item))),("Change type",()=>Safe(()=>Classify(item)))};
                if(exists && !assets && item.Script.Length>0) actions.Add(("Open script",()=>Open(item)));
                if(exists) actions.Add(("Reveal in Explorer",()=>Reveal(item)));
                if(exists) actions.Add(("Link to open project",()=>LinkProject(item)));
                if(exists && item.Script.Length>0) actions.Add(("Copy to new project",()=>Safe(()=>UseProject(FromTake(item)))));
                if(used.Length==0) actions.Add(("Remove local copy",()=>Safe(()=>DeleteLocal(item))));
                commands.Children.Add(MoreActions(host,item.Title,actions.ToArray()));
            }
            return host;
        }
        void Draw()
        {
            favorites=db.Preferences.AsNoTracking().Where(x=>(x.Key.StartsWith("star-project/") ||
                x.Key.StartsWith("star-audio/")) && x.Value=="yes").Select(x=>x.Key).ToHashSet();
            rows.Children.Clear();state.Query=search.Text;state.Order=order.SelectedIndex;
            state.Type=kind.SelectedIndex>0?(string)kind.SelectedItem:"";
            IEnumerable<LibraryRow> found=all.Where(x=>(state.Type==""||x.Type==state.Type) &&
                (string.IsNullOrWhiteSpace(state.Query) || x.Title.Contains(state.Query.Trim(),StringComparison.OrdinalIgnoreCase) ||
                    (x.Document?.Script??x.Media?.Script)?.Contains(state.Query.Trim(),StringComparison.OrdinalIgnoreCase)==true));
            state.Collection=collection.SelectedIndex>0 ? collections[collection.SelectedIndex-1] : "";
            if(state.Collection.Length>0)found=found.Where(x=>Tag(x).Equals(state.Collection,StringComparison.OrdinalIgnoreCase));
            if(assets && state.Order==4)found=found.Where(x=>favorites.Contains(Favorite(x)));
            if(state.Order==3) found=found.Where(x=>assets?!File.Exists(x.Media!.FileName):favorites.Contains(Favorite(x)));
            var sorted=state.Order switch {1=>found.OrderBy(x=>x.Title),2=>found.OrderBy(x=>x.Date),_=>found.OrderByDescending(x=>x.Date)};
            var visible=(duplicates==null?sorted:sorted.Where(x=>duplicates.Matches.ContainsKey(x.Media!.Id))
                .OrderBy(x=>duplicates.Matches[x.Media!.Id].Group)).Take(limit+1).ToArray();
            if(visible.Length==0) rows.Children.Add(Label(duplicates?.Matches.Count==0?"No identical recordings found.":
                all.Count==0?(assets?"Import a recording or generate speech to see it here.":"Create your first project or choose a template."):"No matches. Try another name or filter.",16));
            if(!assets && all.Count==0) rows.Children.Add(Quiet("Browse templates",()=>Go("Templates"),"\uE8A5"));
            for(int n=0;n<Math.Min(limit,visible.Length);n++)
            {
                var left=Build(visible[n]);
                if(state.Grid) rows.Children.Add(Pair(left,n+1<Math.Min(limit,visible.Length)?Build(visible[++n]):new Grid(),true));
                else {rows.Children.Add(left);rows.Children.Add(Rule());}
            }
            if(visible.Length>limit) rows.Children.Add(Btn("Show more",()=>{limit+=18;Draw();}));
        }
        collection.SelectionChanged+=(_,_)=>Draw();
        search.TextChanged+=(_,_)=>Draw();kind.SelectionChanged+=(_,_)=>Draw();order.SelectionChanged+=(_,_)=>Draw();Draw();
    }
}
