using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.EntityFrameworkCore;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    IQueryable<Item> Narrations => db.Items.AsNoTracking().Where(i => i.Kind == "speech" || i.Kind == "cloned speech")
        .OrderByDescending(i => i.Created).ThenByDescending(i=>i.Id);

    async Task History()
    {
        var takes = await Narrations.Take(100).ToListAsync();
        if(current is {Kind:"speech" or "cloned speech",PrivatePath:null} selected &&
            takes.All(t=>t.Id!=selected.Id))takes.Insert(0,selected);
        if (takes.Count == 0) { Say("Generate a take to see it here."); return; }
        var preferred = db.Get("preferred-take");
        var rows = new ListView { MaxHeight=Math.Clamp(Root.ActualHeight-230,100,350) };
        ScrollViewer.SetHorizontalScrollBarVisibility(rows,ScrollBarVisibility.Disabled);
        foreach(var take in takes)
        {
            var title=Label(take.Title,15,true);
            title.MaxLines=2;
            title.TextTrimming=TextTrimming.CharacterEllipsis;
            var voice=LocalVoice.Get(take.Voice)?.Title ?? names(take.Voice);
            string duration="";
            try
            {
                using var file=new NAudio.Wave.WaveFileReader(take.FileName);
                duration=SignatureSession.PlaybackTime(file.TotalTime.TotalSeconds)+"  ·  ";
            }
            catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or InvalidDataException or FormatException or ArgumentException)
            {duration="Duration unavailable  ·  ";}
            var info=(take.Id==current?.Id?"Selected  ·  ":"")+duration+(!File.Exists(take.FileName) ? "Audio unavailable  ·  " : "")+
                (take.Id==preferred ? "Preferred  ·  " : "")+
                $"{voice}  ·  {take.Created.ToLocalTime():dd MMM yyyy  HH:mm:ss}";
            var line=Col(title,Label(info,13,false,true));
            line.Spacing=3;
            line.Margin=new(0,6,0,6);
            var row=new ListViewItem { Content=line, HorizontalContentAlignment=HorizontalAlignment.Stretch };
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(row,take.Title+" · "+info);
            ToolTipService.SetToolTip(row,take.Title);
            rows.Items.Add(row);
        }
        rows.SelectedIndex=Math.Max(0,takes.FindIndex(i=>i.Id==(current?.Id ?? preferred)));
        rows.Loaded+=(_,_)=>rows.ScrollIntoView(rows.SelectedItem);
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(rows,"Recent speech takes");
        if (await Confirm("Generation history", rows, "Select take") && rows.SelectedIndex >= 0)
            await Preview(takes[rows.SelectedIndex]);
    }
    string Describe(Item item)
    {
        var title=item.Title.ReplaceLineEndings(" ");
        var offsets=System.Globalization.StringInfo.ParseCombiningCharacters(title);
        if(offsets.Length>25)title=title[..offsets[24]].TrimEnd()+"…";
        return $"{item.Created.ToLocalTime():HH:mm:ss}  ·  {LocalVoice.Get(item.Voice)?.Title ?? names(item.Voice)}  ·  {title}";
    }
    Task Compare()=>CompareTakes(null,null);
    async Task CompareTakes(Item? original,Item? revised)
    {
        var owner=Documents.Read(Documents.Active);
        var pair=owner==null ? null : TakePair.Load(db,owner);
        var hasSaved=owner!=null && db.Get(TakePair.Key(owner.Id))!="";
        var route=page;
        if(pair!=null && !await pair.Verify(db)) pair=null;
        if(page!=route || (owner?.Id??"")!=Documents.Active) return;
        var takes = await Narrations.Take(100).ToListAsync();
        if(original!=null)
        {
            if(page!=route || owner?.Id!=Documents.Active || revised==null ||
                !TakePair.Eligible(Documents.Read(Documents.Active),original,revised))return;
            foreach(var clip in new[]{original,revised})
                if(takes.All(t=>t.Id!=clip.Id))takes.Add(clip);
        }
        if(pair!=null)
            foreach(var id in new[]{pair.A,pair.B})
                if(takes.All(t=>t.Id!=id) && db.Items.Find(id) is { } saved) takes.Add(saved);
        if (current is { Kind:"speech" or "cloned speech", PrivatePath:null } pinned && takes.All(t=>t.Id!=pinned.Id))
            takes.Insert(0,pinned);
        if (takes.Count < 2) { Say("Generate two takes to compare their voices and settings."); return; }
        var first = Choice("Take A",takes.Select(Describe).ToArray(),Math.Max(0,takes.FindIndex(i=>i.Id == (original?.Id??pair?.A??current?.Id))));
        var other = Choice("Take B",[]);
        var versions = new CheckBox { Content="Include different scripts" };
        var detail = Label("",15);
        var selected = Label("",15,true);
        selected.MaxLines=2;
        selected.TextTrimming=TextTrimming.CharacterEllipsis;
        var dialog = new ContentDialog { Title="Compare takes", CloseButtonText="Close", XamlRoot=Root.XamlRoot, RequestedTheme=Root.RequestedTheme };
        List<Item> matches = [];
        Item A() => takes[first.SelectedIndex];
        Item? B() => matches.ElementAtOrDefault(other.SelectedIndex);
        Button playA = null!, playB = null!, swap = null!;
        string after = "";
        var prefer = Btn("Prefer selected", () => { after = "prefer"; dialog.Hide(); });
        var export = Btn("Export selected", () => { after = "export"; dialog.Hide(); });
        var draft = Btn("Open as new draft", () => { after = "draft"; dialog.Hide(); });
        bool loading = false;
        bool closed=false;
        dialog.Closed+=(_,_)=>closed=true;
        var restore=Label(pair!=null?"Saved pair restored.":hasSaved?"Saved pair unavailable. Check both recordings.":"",14,false,true);
        if(original!=null)restore.Text=hasSaved?"Your previous pair is still saved. Save pair replaces it.":"Both takes are in History. Save pair to reopen this comparison.";
        Button remember=null!,forget=null!;
        remember=Btn("Save pair",()=>Safe(async ()=>{
            if(loading || owner==null || B() is not { } b) return;
            loading=true;
            Update();
            try
            {
                pair=await TakePair.Save(db,owner.Id,A(),b,()=>!closed);
                hasSaved=true;
                restore.Text="Pair saved in this project.";
            }
            catch(IOException ex) {restore.Text=ex.Message;}
            finally { loading=false;Update(); }
        }));
        forget=Btn("Forget pair",()=>{
            if(owner==null || loading || owner.Id!=Documents.Active) return;
            db.Put(TakePair.Key(owner.Id),"");
            pair=null;
            hasSaved=false;
            restore.Text="Pair cleared. Both recordings are still in the library.";
            Update();
        });
        void Update()
        {
            var b = B();
            var a=A();
            ToolTipService.SetToolTip(first,a.Title);
            ToolTipService.SetToolTip(other,b?.Title);
            bool hasA=File.Exists(a.FileName);
            bool hasB=b!=null && File.Exists(b.FileName);
            var side=current==null ? null : current.Id==a.Id ? "A" : current.Id==b?.Id ? "B" : null;
            var take=session.ExportContext;
            bool valid=side!=null && take!=null && take.Id==current?.Id;
            selected.Text = valid ? $"Selected {side}   ·   {take!.Duration}   /   {current!.Title}" : "Choose A or B to select a take.";
            remember.IsEnabled=!loading && hasA && hasB && TakePair.Eligible(owner,a,b) &&
                (pair?.A!=a.Id || pair.B!=b?.Id);
            forget.IsEnabled=!loading && hasSaved;
            restore.Visibility=DisplayIf(restore.Text!="");
            playA.IsEnabled = !loading && hasA;
            playB.IsEnabled = !loading && hasB;
            swap.IsEnabled = !loading && hasA && hasB;
            first.IsEnabled = other.IsEnabled = versions.IsEnabled = !loading;
            draft.IsEnabled = valid && !loading;
            prefer.IsEnabled = export.IsEnabled = valid && !loading && (side=="A" ? hasA : hasB);
            string Summary(Item i)
            {
                var voice = LocalVoice.Get(i.Voice);
                var settings = db.Get("take-"+i.Id,"Settings not recorded").Split(" · Reference ")[0];
                var label=voice?.Title ?? names(i.Voice);
                if(voice?.Model is {Length:>0} model && !label.Contains(model,StringComparison.OrdinalIgnoreCase))
                    label+=" · "+model;
                return label+"   /   "+settings;
            }
            string missing = (!hasA, b!=null && !hasB) switch
            {
                (true,true) => "A and B",
                (true,false) => "A",
                (false,true) => "B",
                _ => ""
            };
            detail.Text = (missing.Length>0 ? $"Audio unavailable for {missing}. Restore the file in Audio files.\n" : "")+
                (b == null ? "No other take uses this exact script. Record another take or include different scripts." :
                (SignatureSession.SameScript(A(),b) ? "Same script" : "Different scripts") +
                "\nA   "+Summary(A())+"\nB   "+Summary(b)+
                (SignatureSession.SameScript(A(),b) ? "\n"+A().Script : "\nA   "+A().Script+"\nB   "+b.Script));
        }
        async Task Listen(Item? clip,bool playNow)
        {
            if (clip == null || loading) return;
            var time = reader?.CurrentTime ?? TimeSpan.Zero;
            loading = true; Update();
            try
            {
                var expected=db.Get(AudioRecovery.Key(clip));
                using var guard=File.Open(clip.FileName,FileMode.Open,FileAccess.Read,FileShare.Read);
                await PreviewChecked(clip,data=>{
                    if(closed) throw new OperationCanceledException();
                    if(expected!="" && (data.SampleRate!=Track.Rate || data.PcmHash!=expected))
                        throw new IOException("This recording changed. Choose another take.");
                });
                if (reader != null && current == clip)
                {
                    if (time < reader.TotalTime) reader.CurrentTime = time;
                    Sync();
                    if (playNow) ToggleAudio();
                }
            }
            catch(IOException ex) { restore.Text=ex.Message; }
            finally { loading = false; Update(); }
        }
        void Match()
        {
            matches = takes.Where(i=>i.Id != A().Id && (versions.IsChecked==true || SignatureSession.SameScript(i,A()))).ToList();
            other.ItemsSource = matches.Select(Describe).ToArray();
            other.SelectedIndex = matches.Count==0 ? -1 : 0;
            Update();
        }
        playA = Btn("Play A", () => Safe(() => Listen(A(),true)));
        playB = Btn("Play B", () => Safe(() => Listen(B(),true)));
        swap = Btn("Switch takes", () => Safe(() => Listen(A().Id == current?.Id ? B() : A(),output?.PlaybackState == NAudio.Wave.PlaybackState.Playing)));
        first.SelectionChanged += (_,_) => Match();
        versions.Click += (_,_) => Match();
        other.SelectionChanged += (_,_) => Update();
        Match();
        if((revised?.Id??pair?.B) is { } match) other.SelectedIndex=matches.FindIndex(t=>t.Id==match);
        var group=Col(first,versions,other,new ScrollViewer { MaxHeight=owner==null?130:84, Content=detail },selected,
            Row(playA, playB, swap), Row(prefer,export,draft));
        if(owner!=null)
        {
            ToolTipService.SetToolTip(remember,"Choose two original readings of the same script saved in this project.");
            group.Children.Add(Row(remember,forget));
        }
        group.Children.Add(restore);
        Update();
        dialog.Content=new ScrollViewer{Content=group,HorizontalContentAlignment=HorizontalAlignment.Stretch,
            MaxHeight=Math.Max(140,Root.ActualHeight-250)};
        await ShowDialog(dialog);
        if (current is not { } item) return;
        if (after=="export") await ExportSelected();
        if (after=="draft") await UseProject(FromTake(item));
        if (after=="prefer") { db.Put("preferred-take",item.Id); Say("Preferred take saved. " + item.Title); }
    }
}
