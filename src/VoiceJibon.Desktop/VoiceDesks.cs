using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Automation;
using Microsoft.EntityFrameworkCore;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    bool filterForScript, filterBengali, voiceGrid=true;
    string division = "Sylhet", district = "Sylhet", variety = "";
    int labStep;
    CancellationTokenSource? pendingReadingLookup;
    async Task<(Item? Sample,bool Skipped)?> LookupReading(
        Func<Library,Func<Item,bool>,CancellationToken,(Item? Sample,bool Skipped)> select)
    {
        pendingReadingLookup?.Cancel();
        using var request=new CancellationTokenSource();
        var database=db.Database.GetDbConnection().DataSource;
        pendingReadingLookup=request;
        try
        {
            var result=await Task.Run(() =>
            {
                using var library=new Library(database);
                return select(library,item=>SavedReading.Intact(library,item,request.Token),request.Token);
            },request.Token);
            return request.IsCancellationRequested ? null : result;
        }
        catch(OperationCanceledException) when(request.IsCancellationRequested){return null;}
        finally {if(pendingReadingLookup==request)pendingReadingLookup=null;}
    }
    static string? Demo(string id) => LocalVoice.DemoFile(id,AppContext.BaseDirectory);
    void PlayDemo(string id)
    {
        var path=Demo(id)??throw new IOException("This sample is unavailable. Check your local installation.");
        PlayAudition(id,path);
    }
    async Task Audition(string id)
    {
        var before=current;
        var route=page;
        if(await LookupReading((library,available,token)=>SavedReading.Find(library,id,available,token)) is not { } result ||
            page!=route || current!=before || pendingPreview!=null) return;
        var (sample,skipped)=result;
        if (sample == null)
        {
            if(!skipped && Demo(id)!=null)
            {
                PlayDemo(id);
                return;
            }
            Say(skipped ? "Saved audio is unavailable. Check Audio files for recovery options or generate another take."
                : "No saved sample for this voice. Generate a take to preview it here.");
            return;
        }
        if(sample.Kind!="speech" || sample.PrivatePath!=null)return;
        StartAudition(sample);
        if(skipped) Say("Playing an earlier available preview. Your export selection is unchanged.");
    }
    Border VoiceMark(LocalVoice voice)
    {
        var art = new Canvas {Width=32,Height=32, IsHitTestVisible=false};
        int index=Array.IndexOf(LocalVoice.Catalog,voice);
        for (int j=0;j<6;j++)
        {
            double y=5+Math.Abs(Math.Sin((index+2)*(j+1)*.58))*22;
            var line=new Border { Background=new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.White), Width=3,Height=y,CornerRadius=new(2),Opacity=.65+.07*j };
            Canvas.SetLeft(line,2+j*5); Canvas.SetTop(line,(32-y)/2);
            art.Children.Add(line);
        }
        return new Border { Width=48,Height=48,CornerRadius=new(24),Background=CoverColor(Math.Max(index,0)),Child=art,VerticalAlignment=VerticalAlignment.Top };
    }
    ScriptLanguage LibraryScriptLanguage() => (options with {Profile=profile}).SpokenLanguage(vm.Draft,db.Get("dict"));
    void UseOriginalVoice(LocalVoice voice)
    {
        if(active!=null) throw new IOException("Finish or cancel the current operation first.");
        // Recheck at the point of use. A pack can change while a dialog is open.
        if(!voice.Installed(Has) || voice.Id is "bn" or "auto" && !Noncommercial)
        {
            BrowseModels(voice.PackToReview(Has));
            return;
        }
        var next=options.WithOriginalVoice(voice) with { Speed=vm.Speed,Pause=pause };
        save.Stop();
        Documents.Save(vm.Draft,voice.Id,next);
        options=next;
        profile=null;
        vm.Voice=voice.Id;
        generationFailure="";
        Go("Create speech");
    }
    async Task VoiceDetail(LocalVoice voice)
    {
        var installed=voice.Installed(Has);
        bool terms=voice.Id is "bn" or "auto" && !Noncommercial;
        var use=installed && !terms;
        var status=use ? "Installed on this device" : terms ? "Review the noncommercial terms" : "Voice pack required";
        var info=Col(Columns(Col(Label(voice.Title,21,true),Accent(voice.Language+"   /   "+voice.Model)),VoiceMark(voice),GridLength.Auto),
            Label(status,16,true),Label(voice.Accepts(LibraryScriptLanguage()) ?
            "Matches the current script language." : "The draft needs a different language. You can still select this voice and edit the text."));
        if (voice.Id is "swara" or "swara_m") info.Children.Add(Label(voice.Id=="swara" ? "Female voice" : "Male voice"));
        info.Children.Add(Label(VoiceTerms(voice),14,false,true));
        info.Children.Add(Label(Demo(voice.Id)!=null ?
            "Preview plays your latest saved reading or the included voice sample." :
            "Preview plays your latest saved local take, when available.",14,false,true));
        if (!await Confirm("Voice details",info,use ? "Use voice" : "Review packs","Close")) return;
        if (!use) { BrowseModels(voice.PackToReview(Has)); return; }
        UseOriginalVoice(voice);
    }
    string voiceQuery = "";
    int voiceSort, voiceFilter, voiceStyle;
    async Task CompareLibraryVoices()
    {
        var catalog = LocalVoice.Catalog;
        var titles = catalog.Select(x=>x.Title).ToArray();
        int start = Math.Max(0, Array.FindIndex(catalog, x=>x.Id==vm.Voice));
        int other = Array.FindIndex(catalog, x=>x.Id!=catalog[start].Id && x.Language==catalog[start].Language);
        var match = LibraryScriptLanguage();
        var samples = db.Items.AsNoTracking().Where(i=>i.Kind=="speech").Select(i=>i.Voice).Distinct().ToHashSet();
        StackPanel SideBySide(string side, int index)
        {
            var narrator = Choice(side, titles, index);
            var about = Col();
            void BindVoice()
            {
                if (narrator.SelectedIndex < 0) return;
                var voice = catalog[narrator.SelectedIndex];
                var play = Quiet("Play saved sample", () => Safe(() => Audition(voice.Id)), "\uE768");
                AutomationProperties.SetName(play,"Play saved sample for " + voice.Title);
                about.Children.Clear();
                about.Children.Add(VoiceMark(voice));
                about.Children.Add(Accent(voice.Language));
                about.Children.Add(Label(voice.Model, 15, true));
                about.Children.Add(Label(VoiceTerms(voice), 14, false, true));
                about.Children.Add(Label(voice.Installed(Has) ? "Installed" : health==null ? vm.Status : "Pack required"));
                if (match != ScriptLanguage.Empty)
                    about.Children.Add(Label(voice.Accepts(match) ? "Matches script" : "Different script language"));
                if (Demo(voice.Id)!=null)
                {
                    var demo=Quiet("Play voice sample",()=>Safe(()=>{PlayDemo(voice.Id);return Task.CompletedTask;}),"\uE768");
                    AutomationProperties.SetName(demo,"Play voice sample for "+voice.Title);
                    about.Children.Add(demo);
                }
                if (samples.Contains(voice.Id)) about.Children.Add(play);
                else if(Demo(voice.Id)==null) about.Children.Add(Label("No saved sample", 14, false, true));
            }
            narrator.SelectionChanged += (_, _) => BindVoice();
            BindVoice();
            return Col(narrator, about);
        }
        var a = SideBySide("Voice A", start);
        var b = SideBySide("Voice B", other >= 0 ? other : (start+1)%catalog.Length);
        var comparison = Columns(a,b,new GridLength(1,GridUnitType.Star));
        var content = Col(comparison, Rule(),
            Label(catalog.Any(v=>Demo(v.Id)!=null) ?
                "Voice samples use the same words within a language. Saved readings may use different scripts." :
                "Preview plays the latest saved reading for each voice. The two scripts may differ.",14,false,true));
        try
        {
            await ShowDialog(new ContentDialog { XamlRoot=Root.XamlRoot, RequestedTheme=Root.RequestedTheme,
                Title="Compare voices", Content=content, CloseButtonText="Close" });
        }
        finally { StopAudition(); }
    }
    string VoiceTerms(LocalVoice v) => LocalVoice.IsPair(v.Id) ?
        string.Join(" · ", new[]{"swara","en"}.Select(id=>health?.Models.FirstOrDefault(m=>m.Id==id)?.License ?? "Review pack terms in AI models")) :
        v.Id=="auto" ? "Piper + MMS · Noncommercial only" :
        health?.Models.FirstOrDefault(m=>m.Id==v.Pack)?.License ?? "Check model terms before use";
    async Task EditCategories(Action refresh)
    {
        var catalog=LocalVoice.Catalog;
        var selected=catalog.Select(v=>VoiceCategories.Read(db.Get(VoiceCategories.Key(v.Id))).ToHashSet()).ToArray();
        var voice=Choice("Original voice",catalog.Select(v=>v.Title).ToArray(),
            Math.Max(0,Array.FindIndex(catalog,v=>v.Id==vm.Voice)));
        var list=Col();
        list.Spacing=2;
        void Bind()
        {
            list.Children.Clear();
            if(voice.SelectedIndex<0) return;
            var choices=selected[voice.SelectedIndex];
            foreach(string name in VoiceCategories.Names)
            {
                var box=new CheckBox{Content=name,IsChecked=choices.Contains(name)};
                box.Checked+=(_,_)=>choices.Add(name);
                box.Unchecked+=(_,_)=>choices.Remove(name);
                list.Children.Add(box);
            }
        }
        voice.SelectionChanged+=(_,_)=>Bind();
        Bind();
        if(!await Confirm("Voice categories",Col(voice,
            Label("Choose one or more categories for each original voice. Find them under Filter voices.",14,false,true),
            list),"Save categories")) return;
        db.PutTogether(catalog.Select((v,i)=>(VoiceCategories.Key(v.Id),VoiceCategories.Encode(selected[i]))).ToArray());
        refresh();
    }
    void VoiceBrowser()
    {
        var back = Quiet("Return to editor", () => Go("Create speech"), "\uE72B");
        var categoriesButton=Quiet("Categories",()=>{},"\uE8B7");
        Button create=null!;
        create=Btn("Create voice",()=>Menu(create,(ClonePage,ClonePage),("Voice design","Voice design"),
            ("Voice remixing","Voice remixing"),("Recording guide","Voice Lab")),"\uE710",true);
        Add(Pair(Heading("Voice Library"), Row(create,back),stackBelow:600),
            Row(Quiet("All voices",()=>{voiceQuery="";voiceFilter=voiceStyle=0;Go("Voice library");},"\uE720"),
                Quiet("Favorites",()=>{voiceFilter=3;voiceQuery="";voiceStyle=0;Go("Voice library");},"\uE735"),
                Quiet("My voices", () => Go("My voices"), "\uE77B"),
                Quiet("Regional voices", () => Go("Regional voices"), "\uE774"),
                Quiet("Compare voices", () => Safe(CompareLibraryVoices), "\uE8FD"),
                categoriesButton));
        ProfileRows(true);
        if (filterBengali || filterForScript) { voiceQuery=""; voiceFilter=filterBengali ? 6 : 1; voiceStyle=0; }
        var query = SearchField("Search voices, languages or categories",voiceQuery);
        var order = Choice("Sort voices",["Recommended","Name A–Z","Installed first","Recently used"],voiceSort);
        order.Header=null;
        AutomationProperties.SetName(query, "Search voices");
        string[] standardFilters=["All voices","Compatible with script","Installed","Favorites","Recently used","English","Bengali","Pack required"];
        var filters = Choice("", [..standardFilters,..VoiceCategories.Names], voiceFilter);
        filters.Header = null; AutomationProperties.SetName(filters,"Filter voices");
        var styles = CompactChoice("Voice type", ["All types","Female · Swara","Male · Swara","Mixed speech"], voiceStyle);
        filterBengali = filterForScript = false;
        Button layout = null!;
        var rows = Col();
        var matches=Label("",13,false,true);
        var quickFilters=Row();
        var recent = db.Items.AsNoTracking().Where(i=>i.Kind=="speech").OrderByDescending(i=>i.Created)
            .Select(i=>i.Voice).Take(40).ToArray();
        var samples = db.Items.AsNoTracking().Where(i=>i.Kind=="speech").Select(i=>i.Voice).Distinct().ToHashSet();
        var scriptLanguage = LibraryScriptLanguage();
        void RenderList()
        {
            rows.Children.Clear();
            ((FontIcon)((StackPanel)layout.Content).Children[0]).Glyph = voiceGrid ? "\uE8FD" : "\uE80A";
            var label = voiceGrid ? "Show list" : "Show grid";
            AutomationProperties.SetName(layout,label);
            ToolTipService.SetToolTip(layout,label);
            var grid = new Grid { RowSpacing=16, ColumnSpacing=16 };
            var favorites=db.Preferences.AsNoTracking().Where(p=>p.Key.StartsWith("star-") && p.Value=="yes")
                .Select(p=>p.Key).ToHashSet();

            voiceQuery=query.Text;
            voiceSort=order.SelectedIndex;
            voiceFilter=filters.SelectedIndex;
            voiceStyle=styles.SelectedIndex;
            int shown=0;
            int Rank(LocalVoice voice) => voiceSort switch
            {
                1 => 0,
                2 => voice.Installed(Has) ? 0 : 1,
                3 => recent.Contains(voice.Id) ? Array.IndexOf(recent,voice.Id) : int.MaxValue,
                _ => voiceFilter==4 ? Array.IndexOf(recent,voice.Id) : voice.Accepts(scriptLanguage) ? 0 : 1
            };
            foreach (var v in LocalVoice.Catalog.OrderBy(Rank).ThenBy(v=>voiceSort==1?v.Title:""))
            {
                bool installed = v.Installed(Has);
                bool favorite = favorites.Contains("star-"+v.Id);
                var compatible = v.Accepts(scriptLanguage);
                if (voiceStyle switch { 1 => v.Id is not ("swara" or "bilingual"), 2 => v.Id is not ("swara_m" or "bilingual_m"), 3 => v.Language!="Mixed", _ => false }) continue;
                var categories=VoiceCategories.Read(db.Get(VoiceCategories.Key(v.Id)));
                int category=filters.SelectedIndex-standardFilters.Length;
                if(category>=0 && !categories.Contains(VoiceCategories.Names[category])) continue;
                string categoryText=string.Join(" · ",categories);
                if (!(v.Title+" "+v.Language+" "+v.Model+" "+VoiceTerms(v)+" "+categoryText).Contains(query.Text.Trim(),StringComparison.OrdinalIgnoreCase)) continue;
                if (!(filters.SelectedIndex switch
                {
                    1 => compatible, 2 => installed, 3 => favorite, 4 => recent.Contains(v.Id),
                    5 => v.Language != "Bengali", 6 => v.Language != "English (US)", 7 => health!=null && !installed, _ => true
                })) continue;
                shown++;
                var use = Btn("Use in speech", () => UseOriginalVoice(v));
                string state = !installed ? health == null ? vm.Status : "Pack required" :
                    v.Id is "bn" or "auto" && !Noncommercial ? "Review terms" :
                    compatible ? "Installed" : "Installed · Different script language";
                var name = Label(v.Title,17,true);
                var identity = Col(name,Label(v.Language+"   /   "+v.Model,14,false,true));
                if(categories.Length>0) identity.Children.Add(Label(categoryText,13,false,true));
                identity.Spacing = 3;
                if(v.Id is "auto" or "bn")identity.Children.Add(Label("Noncommercial only",13,false,true));
                var details = Columns(VoiceMark(v),identity,new GridLength(1,GridUnitType.Star),14);
                details.ColumnDefinitions[0].Width=GridLength.Auto;
                var status = v.Id==vm.Voice ? "Selected   ·   "+state : state;
                var badge = installed ? Accent(status,13) : Label(status,13,false,true);
                var more = Quiet("",()=>Safe(()=>VoiceDetail(v)),"\uE946","Details for "+v.Title);
                bool saved=samples.Contains(v.Id);
                var audition = Quiet("", () => Safe(() => Audition(v.Id)), "\uE768",
                    (saved?"Play latest saved sample for ":"Play voice sample for ")+v.Title);
                audition.IsEnabled = saved || Demo(v.Id)!=null;
                if(!audition.IsEnabled)
                {
                    ToolTipService.SetToolTip(audition,"Generate a reading to enable preview.");
                    AutomationProperties.SetHelpText(audition,"No saved reading for this voice.");
                }
                var star = Quiet("", () => { db.Put("star-"+v.Id, favorite ? "" : "yes"); RenderList(); },
                    favorite ? "\uE735" : "\uE734", (favorite ? "Remove favorite " : "Favorite ")+v.Title);
                var action = installed && state!="Review terms" ? use : Btn("Review packs", () => BrowseModels(v.PackToReview(Has)));
                AutomationProperties.SetName(action, action.Content + " for " + v.Title);
                if (!compatible && installed)
                    ToolTipService.SetToolTip(use,"Choose this voice and edit the current script to match.");
                var buttons = Row(audition,star,more,action);
                if (voiceGrid) grid.Children.Add(Card(Col(details,badge,buttons)));
                else
                {
                    identity.Children.Add(badge);
                    buttons.VerticalAlignment=VerticalAlignment.Center;
                    rows.Children.Add(Split(details,buttons,264,true));
                    var separator=Rule();separator.Margin=new(0,4,0,4);
                    rows.Children.Add(separator);
                }
            }
            matches.Text=shown==1?"1 voice":$"{shown} voices";
            foreach(Button chip in quickFilters.Children)
            {
                bool selected=chip.Tag is int id && id==voiceFilter;
                chip.Style=Design(selected?"SelectedTab":"Command");
                AutomationProperties.SetItemStatus(chip,selected?"Selected":"");
            }
            if (grid.Children.Count > 0)
            {
                int previous = 0;
                void Arrange(double width)
                {
                    int columns = Math.Clamp((int)(width/360),1,3);
                    if (columns == previous) return;
                    previous = columns;
                    grid.ColumnDefinitions.Clear();
                    grid.RowDefinitions.Clear();
                    for (int j=0;j<columns;j++) grid.ColumnDefinitions.Add(new());
                    for (int j=0;j<grid.Children.Count;j++)
                    {
                        if (j%columns == 0) grid.RowDefinitions.Add(new(){Height=GridLength.Auto});
                        Grid.SetRow((FrameworkElement)grid.Children[j],j/columns);
                        Grid.SetColumn((FrameworkElement)grid.Children[j],j%columns);
                    }
                }
                Arrange(rows.ActualWidth);
                grid.SizeChanged += (_,e) => Arrange(e.NewSize.Width);
                rows.Children.Add(grid);
            }
            if (rows.Children.Count == 0)
                rows.Children.Add(Pair(Label("No voices match these filters.",16,false,true), Btn("Clear filters",()=>{
                    filters.SelectedIndex=0; styles.SelectedIndex=0; query.Text="";
                })));
        }
        layout = Quiet("", () => { voiceGrid = !voiceGrid; RenderList(); }, "\uE80A", "Change voice layout");
        rows.Spacing=Token("SpaceSmall");
        Add(SearchBar(query,Pair(Columns(filters,styles,new(146),8),Columns(order,layout,GridLength.Auto,8),stackBelow:490),584));
        void Chips()
        {
            quickFilters.Children.Clear();
            foreach(var (label,filter,icon) in new[]{
                ("All",0,"\uE8FD"),("Bengali",6,"\uE774"),("English",5,"\uE774"),
                ("On device",2,"\uE73E"),("For this script",1,"\uE70F"),("Recent",4,"\uE81C")})
            {
                var chip=Btn(label,()=>filters.SelectedIndex=filter,icon);
                chip.Tag=filter;
                chip.Padding=new(11,4,11,4);
                quickFilters.Children.Add(chip);
            }
            foreach(var group in LocalVoice.Catalog.SelectMany(v=>VoiceCategories.Read(db.Get(VoiceCategories.Key(v.Id)))).Distinct())
            {
                int index=standardFilters.Length+Array.IndexOf(VoiceCategories.Names,group);
                var chip=Btn(group,()=>filters.SelectedIndex=index,"\uE8EC");
                chip.Tag=index;
                quickFilters.Children.Add(chip);
            }
        }
        Chips();
        Add(quickFilters,Pair(SectionTitle("Original voices"),matches));
        order.SelectionChanged += (_,_) => RenderList();
        styles.SelectionChanged += (_,_) => RenderList();
        query.TextChanged += (_,_) => RenderList();
        filters.SelectionChanged += (_,_) => RenderList();
        categoriesButton.Click+=(_,_)=>Safe(()=>EditCategories(()=>{Chips();RenderList();}));
        Add(rows, Label("Preview uses a saved reading or an included voice sample. Open voice details for license terms.",13,false,true));
        RenderList();
    }
    // Only reviewed regional releases belong here. A general language pack is not a regional release.
    static readonly RegionalVoice[] regionalCatalog = [];
    bool labAdvanced;
    StackPanel LabHardware()
    {
        var device = Label(gpuInfo,14,false,true);
        var refresh = Btn("Refresh hardware", () => Safe(async () =>
        {
            gpuInfo = await Hardware.Detect();
            device.Text = gpuInfo;
        }));
        var accelerator = Label(health?.Device ?? vm.Status,15,true);
        return Col(SectionTitle("Processing device"), accelerator, device,
            Label("This snapshot shows detected hardware. Live GPU utilization is unavailable.", 13, false, true),
            Row(refresh, Quiet("Settings",()=>Go("Settings"),"\uE713")));
    }
    void Lab()
    {
        var mode = CompactChoice("Voice Lab mode",["Guided mode","Advanced mode"],labAdvanced ? 1 : 0);
        mode.MinWidth=156;
        mode.SelectionChanged += (_,_) =>
        {
            if (mode.SelectedIndex < 0 || !mode.IsLoaded) return;
            labAdvanced=mode.SelectedIndex==1;
            Go("Voice Lab");
        };
        Add(Pair(Heading("Recording guide"), Row(Quiet(ClonePage,()=>Go(ClonePage),"\uE720"),mode)));
        var steps = new[] { "Recording", "My recordings", "Datasets", "Training", "Evaluation", "Model versions", "Regional studies" };
        var links = Row();
        for (int i=0;i<steps.Length;i++)
        {
            int k=i;
            var b = Btn(steps[i], () => { labStep = k; Go("Voice Lab"); });
            if (i==labStep) b.Style = Design("Current");
            AutomationProperties.SetItemStatus(b,i==labStep?"Selected":"");
            links.Children.Add(b);
        }
        Add(links,Rule());
#if VOICEJIBON_UI_TEST && VOICEJIBON_DESIGN_REVIEW
        if (reviewing && labExample != null) { ShowLabExample(labExample); return; }
#endif
        switch (labStep)
        {
            case 0:
                var prompt = new TextBox { Header = "Practice script", AcceptsReturn=true, TextWrapping=TextWrapping.Wrap,
                    MinHeight=252, FontSize=20, Text=practice, PlaceholderText="Write a line to read aloud." };
                prompt.TextChanged += (_,_) => practice = prompt.Text;
                var passages=CompactChoice("Practice language",["Bengali","English","Mixed"],0);
                var insert=Btn("Add passage",()=>
                {
                    var line=CloneSession.Scripts[passages.SelectedIndex switch {1=>5,2=>3,_=>0}];
                    prompt.Text=string.IsNullOrWhiteSpace(prompt.Text)?line:prompt.Text+Environment.NewLine+line;
                    prompt.Focus(FocusState.Keyboard);
                    prompt.Select(prompt.Text.Length,0);
                });
                var script=Col(SectionTitle("Script reader"), Pair(passages,insert),prompt,
                    Label("Your practice text stays in this session.",14,false,true));
                if(labAdvanced)
                    script.Children.Add(Inspector("Recording and validation",Col(
                        Label("Record separate sentences for training. Reserve a different sentence to check the resulting voice."),
                        Quiet("Review model requirements",()=>Go(TrainingPage),"\uE9D9"))));
                else
                    script.Children.Add(Label("Read aloud and check the level. Stop to review your recording before saving.",15));
                Add(Split(script,RecordingDesk(),390));
                break;
            case 1:
                Add(Label("Saved references",20,true));
                var items=ConfirmedReferences().Take(30).ToList();
                if (items.Count==0) Add(Label("No saved references yet. Record or import a voice you have permission to use.",16,false,true));
                foreach (var item in items)
                {
                    var listen=Btn("Listen",()=>Safe(()=>PlayItem(item)),"\uE768");
                    listen.IsEnabled=File.Exists(item.FileName);
                    AutomationProperties.SetName(listen,"Listen to "+item.Title);
                    Add(Pair(Col(Label(item.Title,16,true),Label(AudioDetails(item),14,false,true)),listen));
                }
                Add(Btn("Manage all references",()=>Go("My voices")));
                break;
            case 2:
                Add(Split(Col(SectionTitle("Private collections"),
                    Label("Record permission, check quality and correct the transcript for each take. A dataset grant stays with that dataset.",16),
                    Btn("Open Dataset manager",()=>Go(DatasetPage),"\uE8B7",true)),
                    Col(SectionTitle("Training references"),
                    Label("Use separately authorized personal recordings for local decoder training. Reserve one take for validation.",15,false,true),
                    Row(Btn("My voices", () => Go("My voices")), Btn("Next: Training",()=>{labStep=3; Go("Voice Lab");}))),360));
                break;
            case 3:
            case 4:
            case 5:
                var (title,detail,target,action)=labStep switch
                {
                    3=>("Personal voice adaptation","Choose authorized recordings, inspect audio quality and review permission before changing a local decoder.",TrainingPage,"Configure training"),
                    4=>("Evaluate a voice","Compare a reference reading and a fine-tuned reading of the same passage. Review the held-out recording and listen for pronunciation changes.",DashboardPage,"Compare checkpoints"),
                    _=>("Version history","Open a profile to restore its previous checkpoint or export a permitted copy of the current weights.",TrainingPage,"Manage checkpoints")
                };
                var refs=ConfirmedReferences();
                var count=refs.Count(r=>File.Exists(new CheckpointHistory(r,db).Active));
                Add(Split(Col(SectionTitle(title),Label(detail,16),
                    Row(Btn(action,()=>Go(target),"\uE72A",true),Btn(labStep==3?"Next: Evaluation":labStep==4?"Next: Model versions":"Back to recording",()=>{labStep=labStep==5?0:labStep+1; Go("Voice Lab");}))),
                    Col(SectionTitle("On this PC"),Label($"{refs.Length} training references   ·   {count} checkpoints"),
                        Label(Has("tone")?"OpenVoice V2 installed":"OpenVoice V2 is required for adaptation",14,false,true),
                        Row(Btn("My voices",()=>Go("My voices")),Btn("AI models",()=>Go("AI models")))),344));
                break;
            default: Regional(); break;
        }
        if(labAdvanced) Add(Rule(),Split(LabHardware(),Col(SectionTitle("Review and recovery"),
            Label("Inspect recent work or open a saved checkpoint. Regional training is unavailable.",14,false,true),
            Row(Btn("Tasks",()=>Go("Background tasks")),Btn("Dashboard",()=>Go(DashboardPage)))),360));
        Add(Quiet("Regional voices",()=>Go("Regional voices"),"\uE774"));
    }
    string practice = "";
}
