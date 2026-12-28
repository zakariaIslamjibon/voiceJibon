using Microsoft.EntityFrameworkCore;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Serilog;
namespace VoiceJibon;

public sealed partial class MainWindow : Window
{
    readonly Library db;
    readonly Engine api;
    readonly Session vm = new();
    Health? health;
    CancellationTokenSource? active;
    bool compact, ready, shortRail;
    Action? refreshNarrator;
    string gpuInfo = "Checking graphics hardware…";
    string page = "Home";
    static readonly Dictionary<string, ToolPage> routes = Workspaces.Pages.ToDictionary(p => p.Name);
    readonly PlanningSession plans = new();
    static double Token(string key) => (double)Application.Current.Resources[key];
    void Layout(double width)
    {
        Body.Margin = (Thickness)Application.Current.Resources[width < 720 ? "CompactMargin" : "DesktopMargin"];
        Body.Spacing = Token(Root.ActualHeight < 520 ? "SpaceSmall" : "SectionGap");
        Job.ColumnSpacing = Token("ColumnGap");
        SearchHint.Visibility = DisplayIf(width >= 1060);
        WorkspaceButton.Visibility = Visibility.Visible;
        WorkspaceTitle.Visibility=DisplayIf(width>=785);
        WorkspaceTitle.MaxWidth=width<975?95:165;
        TaskLabel.Visibility = DisplayIf(width >= 820);
        NoticesButton.Visibility=DisplayIf(width>=890);
        RouteLabel.Visibility=DisplayIf(width>=1210);
        bool previousShort=shortRail;
        shortRail=Root.ActualHeight<704;
        if(ready && previousShort!=shortRail) Sidebar();
        SizeWorkspace();
        updateEditorLayout?.Invoke();
    }
    void SizeWorkspace()
    {
        // A stretched ScrollViewer can center on desired width before children fill the panel.
        Body.Width = Math.Clamp(Scroll.ActualWidth - Body.Margin.Left - Body.Margin.Right, 0, Body.MaxWidth);
    }
    public MainWindow(Library library, Engine engine)
    {
        db = library; api = engine;
        InitializeComponent();
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(DragRegion);
        void SetMinimum()
        {
            if(AppWindow.Presenter is not Microsoft.UI.Windowing.OverlappedPresenter desktop)return;
            double scale=Root.XamlRoot?.RasterizationScale??1;
            desktop.PreferredMinimumWidth=(int)Math.Round(640*scale);
            desktop.PreferredMinimumHeight=(int)Math.Round(360*scale);
        }
        Root.Loaded+=(_,_)=>{
            SetMinimum();
            AppWindow.Changed+=(_,args)=>{if(args.DidPresenterChange)SetMinimum();};
            var root=Root.XamlRoot;
            double previousScale=root.RasterizationScale;
            root.Changed+=(_,_)=>{
                if(root.RasterizationScale==previousScale)return;
                previousScale=root.RasterizationScale;
                SetMinimum();
            };
        };
        Root.KeyDown += WorkspaceKey;
        Root.ActualThemeChanged += (_, _) => RefreshChrome();
        RefreshChrome();
        Root.DataContext = vm; InitAudio();
        Add(Heading("Home"),Row(new ProgressRing { IsActive=true,Width=20,Height=20 },
            Label("Opening your local workspace…",16,false,true)));
#if VOICEJIBON_UI_TEST && VOICEJIBON_DESIGN_REVIEW
        if (Environment.GetEnvironmentVariable("VJ_PILOT_REVIEW")=="1")
        {
            void Frame(object? sender, object args)
            {
                if (!AppWindow.IsVisible) return;
                if (visibleFrame == 0) visibleFrame=Age();
                if (!ready || Body.Children.Count==0) return;
                interactiveFrame=Age();
                CompositionTarget.Rendering -= Frame;
            }
            CompositionTarget.Rendering += Frame;
        }
#endif
        Scroll.SizeChanged += (_,_) => {SizeWorkspace();updateEditorLayout?.Invoke();};
        AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "voiceJibon.ico"));
        var area = Microsoft.UI.Windowing.DisplayArea.GetFromWindowId(AppWindow.Id, Microsoft.UI.Windowing.DisplayAreaFallback.Primary).WorkArea;
        AppWindow.Resize(new(Math.Min(1440, area.Width), Math.Min(900, area.Height)));
        Root.SizeChanged += (_, e) => { Layout(e.NewSize.Width);
            var threshold = Token("NavBreakpoint");
            if (ready && e.PreviousSize.Width >= threshold != (e.NewSize.Width >= threshold))
            { compact = e.NewSize.Width < threshold; Sidebar(); } };
    }
    async void Start(object sender, RoutedEventArgs e)
    {
        if (ready) return;
        try
        {
#if VOICEJIBON_UI_TEST && VOICEJIBON_DESIGN_REVIEW
            rootLoaded=Age();
#endif
            var pendingRemovals=await Task.Run(() => {
                db.Database.Migrate();
                AudioStage.Recover();
                Directory.CreateDirectory(Path.Combine(App.Root,"audio"));
                return TakeRemoval.Recover(db);
            });
            Root.RequestedTheme = Enum.TryParse<ElementTheme>(db.Get("theme"), out var t) ? t : ElementTheme.Default;
            vm.Draft = db.Get("draft"); vm.Voice = db.Get("voice", "en");
            options = DraftOptions.Load(db.Get("signature-draft"));
            vm.Speed = options.Speed; pause = options.Pause;
            profile = options.Profile;
            RefreshWorkspaceLabel();
            ready = true; compact = Root.ActualWidth < Token("NavBreakpoint"); Layout(Root.ActualWidth);
            Go("Home");
            if(pendingRemovals>0) Say("A pending recording could not be recovered. Check Audio files before restarting.",true);
            await api.Configure(db.Get("compute") == "gpu");
            var hardware = Hardware.Detect();
#if VOICEJIBON_UI_TEST && VOICEJIBON_DESIGN_REVIEW
            healthStart=Age();
#endif
            await Check();
#if VOICEJIBON_UI_TEST && VOICEJIBON_DESIGN_REVIEW
            healthEnd=Age();
#endif
            gpuInfo = await hardware;
            if (page is "Settings" or "First-run setup") Go(page);
#if VOICEJIBON_UI_TEST && VOICEJIBON_DESIGN_REVIEW
            if (Environment.GetEnvironmentVariable("VJ_PILOT_REVIEW") == "1")
                await ReviewPilot();
            else await ReviewScreens();
#endif
        }
        catch (Exception ex) { Report(ex); }
    }
    async Task Check()
    {
        vm.Status = "Checking engine…";
        try
        {
            health = await api.Check();
            vm.Status = "Engine running";
            ToolTipService.SetToolTip(Dot, vm.Status);
            if (page is "First-run setup" or "Voice library" or "Home" or "AI models" or "Settings" or "My voices" or SpeechText or SubtitlePage or DubPage or ChangePage or "Integrations") Go(page);
        }
        catch (Exception ex) { health = null; vm.Status = "Engine offline"; ToolTipService.SetToolTip(Dot, vm.Status); if (page is "First-run setup" or "Voice library" or "Home" or "AI models") Go(page); Report(ex); }
        refreshNarrator?.Invoke();
    }
    void Report(Exception ex)
    {
        Log.Error("{Kind} at {Stack}", ex.GetType().Name, ex.StackTrace);
        Say(ex switch
        {
            FileNotFoundException or DirectoryNotFoundException => "The file is missing. Check its location or restore it in Audio files.",
            UnauthorizedAccessException => "Access denied. Choose a file or folder you can use.",
            IOException io when (io.HResult & 0xffff) is 39 or 112 => "Storage is full. Free up space and try again.",
            IOException io when (io.HResult & 0xffff) is 32 or 33 => "The file is in use. Close it in other apps and try again.",
            IOException io when io.Message.Length<=220 && !io.Message.Contains(":\\") => io.Message,
            HttpRequestException => "Engine disconnected. Retry from AI models.",
            _ => "Could not finish. Check storage and diagnostics in Settings."
        }, true);
    }
    void Say(string text, bool error = false)
    {
        Note.Severity = error ? InfoBarSeverity.Error : InfoBarSeverity.Informational;
        RememberNotice(text, error); lastMessage = text; Note.Message = text; Note.IsOpen = true;
    }
    void Toggle(object s, RoutedEventArgs e)
    {
        if(shortRail || Root.ActualWidth<Token("NavBreakpoint"))
            Menu((Button)s,WorkspaceRoutes.Main.Select(d=>(d.Name,d.Route)).ToArray());
        else {compact=!compact;Sidebar();}
    }
    void Cancel(object s, RoutedEventArgs e) => Safe(ReviewCancellation);
    async Task ReviewCancellation()
    {
        var job = active;
        if (job == null) return;
        bool confirmed = await Confirm("Cancel this task?", "Keep earlier files and your working draft.", "Cancel task", "Keep running",destructive:true);
        SignatureSession.ConfirmCancellation(job,active,confirmed);
    }
    Style Design(string key) => (Style)Application.Current.Resources[key];
    TextBlock Label(string text, double size = 14, bool bold = false, bool muted = false) => new()
    {
        Text = text,
        FontSize = size,
        TextWrapping = TextWrapping.Wrap,
        VerticalAlignment = VerticalAlignment.Center,
        FontWeight = bold ? Microsoft.UI.Text.FontWeights.SemiBold : Microsoft.UI.Text.FontWeights.Normal,
        Style = Design(muted ? "QuietText" : "NormalText")
    };
    Button Btn(string title, Action click, string? glyph = null, bool primary = false)
    {
        var b = new Button { Content = title, Style = Design(primary ? "Action" : "Command") };
        if (glyph != null)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Token("SpaceSmall") };
            row.Children.Add(new FontIcon { Glyph = glyph, FontSize = Token("IconSize") });
            if (title != "") row.Children.Add(new TextBlock { Text = title });
            b.Content = row;
        }
        AutomationProperties.SetName(b, title);
        b.Click += (_, _) => { try { click(); } catch (Exception ex) { Report(ex); } };
        return b;
    }
    void Go(string name)
    {
        if (!ready) return;
        if(WorkspaceRoutes.Resolve(name) is not { } resolved)
        {
            Say("This workspace is no longer available. Your current project has been kept.");
            return;
        }
        name=resolved;
        StopAudition();
        try {flushCaption?.Invoke();}
        catch(Exception ex){Report(ex);return;}
        flushCaption=null;
        measuring?.Cancel();
        if(privateSelection!=null) ClearPlayer();
        cloneGeneration?.Cancel();
        if(page==ClonePage) {clone.ResetPreview();readCloneRights=null;newSource=null;cloneConsent=null;captureClone=null;clone=new();}
        if (page is DatasetPage or ClonePage) LeaveDatasets();
        if (page == "Create speech") SaveDraft();
        int revision = ++viewRevision;
        if (page != name)
        {
            viewOffsets[page] = Scroll.VerticalOffset;
            if(Note.Severity!=InfoBarSeverity.Error)Note.IsOpen=false;
        }
        bool restore = page != name && name is "Projects" or "Asset library" or "All tools" or "Quickstarts" or "Help" or "Settings" or "Templates" or "AI models";

        session.Visit(name);
        page = name;
        RouteLabel.Text="  /    "+WorkspaceRoutes.Caption(name);
        refreshPlayerPage?.Invoke();
        RefreshWorkspaceLabel();
        if(name=="Create speech" && !string.IsNullOrWhiteSpace(options.Title))WorkspaceTitle.Text=options.Title;
        if(name=="Timeline")WorkspaceTitle.Text=new ProductionStore(db,"mix").Active.Name;
        AutomationProperties.SetName(WorkspaceButton,WorkspaceTitle.Text);
        ToolTipService.SetToolTip(WorkspaceButton,WorkspaceTitle.Text);
        refreshTasks=null; refreshNarrator = null; refreshSpeechTools=null; refreshTakeSelection=null; updateEditorLayout = null;
        composing = false; scriptBox = null; generateButton = null;
        recordingUpdate=null;
        EditorDock.Children.Clear(); draftIndicator = null;
        Sidebar(); Body.Children.Clear(); Scroll.ChangeView(null, 0, null, true);
        BackButton.IsEnabled = session.CanBack;
        Body.MaxWidth = name switch
        {
            "Create speech" => Token("WritingWidth"),
            "Home" or "Voice library" or "Regional voices" or "Voice Lab" or DatasetPage or ClonePage => Token("WorkspaceWidth"),
            "Studio" or "Timeline" or VideoPage or SpeechText or SubtitlePage or DubPage or "Audiobooks" or
                "Podcasts" or "Flows" or "Video generation" or "Image generation" or "Lip synchronization" => double.PositiveInfinity,
            "All tools" or "Projects" or "Asset library" or "Music generation" or "Avatar creation" or
                "AI Producer" or "Conversational AI agents" => Token("WorkspaceWidth"),
            _ => Token("ReadingWidth")
        };
        SizeWorkspace();
        if (!Pilot(name))
        {
            var heading = Heading(name);
            Add(heading);
            Render(name);
        }
        if (restore && viewOffsets.TryGetValue(name, out double offset) && offset > 0)
            DispatcherQueue.TryEnqueue(() => {
                if (viewRevision != revision) return;
                Root.UpdateLayout();
                Scroll.ChangeView(null, Math.Min(offset, Scroll.ScrollableHeight), null, true);
            });
    }
    partial void Render(string name);
    async void Find(object s, RoutedEventArgs e)
    {
        if (!ready || composing || inModal) return;
        var input = new TextBox { PlaceholderText = "Search tools and projects" };
        AutomationProperties.SetName(input, "Search tools and projects");
        var list = new ListView { MaxHeight = 300, IsItemClickEnabled = true };
        AutomationProperties.SetName(list, "Search results");
        var empty = Label("No matches. Try a tool name or a project title.", 14, false, true);
        var box = new StackPanel { Spacing = 12, Children = { input, empty, list } };
        var d = new ContentDialog { Title = "Jump to", XamlRoot = Root.XamlRoot, Content = box, CloseButtonText = "Close", RequestedTheme = Root.RequestedTheme };
        var projects=Documents.All();
        void Filter()
        {
            list.Items.Clear();
            var term=input.Text.Trim();
            foreach(var n in WorkspaceRoutes.Search(term)
                .OrderByDescending(n=>n.Equals(term,StringComparison.OrdinalIgnoreCase))
                .ThenByDescending(n=>n.StartsWith(term,StringComparison.OrdinalIgnoreCase)))list.Items.Add(n);
            foreach(var project in projects.Where(p=>p.Name.Contains(input.Text,StringComparison.OrdinalIgnoreCase)).Take(10))
                list.Items.Add(new ListViewItem{Content=project.Name+"   ·   "+project.Type,Tag=project});
            foreach (var item in db.Items.Where(i => i.Kind!="reference" && i.Title.Contains(input.Text)).OrderByDescending(i => i.Created).Take(12)) list.Items.Add(new ListViewItem { Content = item.Title+"   ·   "+MediaType(item), Tag = item });
            empty.Visibility = list.Items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        d.Opened += (_,_) => input.Focus(FocusState.Keyboard);
        bool enteringText=false;
        input.TextCompositionStarted+=(_,_)=>enteringText=true;
        input.TextCompositionEnded+=(_,_)=>{enteringText=false;Filter();};
        input.TextChanged += (_, _) => {if(!enteringText)Filter();}; Filter();
        object? chosen = null;
        list.ItemClick += (_, e) => { chosen = e.ClickedItem; d.Hide(); };
        input.KeyDown += (_, e) =>
        {
            if (enteringText || list.Items.Count == 0) return;
            if (e.Key == Windows.System.VirtualKey.Enter) { e.Handled = true; chosen = list.Items[0]; d.Hide(); }
            if (e.Key == Windows.System.VirtualKey.Down) { e.Handled = true; list.SelectedIndex = 0; list.Focus(FocusState.Keyboard); }
        };
        await ShowDialog(d);
        if (chosen is string route) Go(route);
        if (chosen is ListViewItem { Tag: ScriptProject p }) Safe(()=>UseProject(p));
        if (chosen is ListViewItem { Tag: Item item }) Open(item);
    }
    partial void Open(Item i);
}
