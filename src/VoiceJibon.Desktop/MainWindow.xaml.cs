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
    bool compact, ready;
    Action? refreshNarrator;
    string gpuInfo = "Checking graphics hardware…";
    string page = "Home";
    static readonly Dictionary<string, ToolPage> routes = Workspaces.Pages.ToDictionary(p => p.Name);
    readonly PlanningSession plans = new();
    static double Token(string key) => (double)Application.Current.Resources[key];
    void Layout(double width)
    {
        Body.Margin = (Thickness)Application.Current.Resources[width < 720 ? "CompactMargin" : "DesktopMargin"];
        Job.ColumnSpacing = Token("ColumnGap");
    }
    public MainWindow(Library library, Engine engine)
    {
        db = library; api = engine;
        InitializeComponent();
        Root.DataContext = vm; InitAudio();
        AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "voiceJibon.ico"));
        var area = Microsoft.UI.Windowing.DisplayArea.GetFromWindowId(AppWindow.Id, Microsoft.UI.Windowing.DisplayAreaFallback.Primary).WorkArea;
        AppWindow.Resize(new(Math.Min(1160, area.Width), Math.Min(800, area.Height)));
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
            await Task.Run(() => db.Database.Migrate());
            Directory.CreateDirectory(Path.Combine(App.Root, "audio"));
            Root.RequestedTheme = Enum.TryParse<ElementTheme>(db.Get("theme"), out var t) ? t : ElementTheme.Default;
            vm.Draft = db.Get("draft"); vm.Voice = db.Get("voice", "en");
            ready = true; compact = Root.ActualWidth < Token("NavBreakpoint"); Layout(Root.ActualWidth);
            Go("Home");
            await api.Configure(db.Get("compute") == "gpu");
            gpuInfo = await Hardware.Detect();
            await Check();
#if VOICEJIBON_UI_TEST && VOICEJIBON_DESIGN_REVIEW
            await ReviewScreens();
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
            vm.Status = "Local engine ready";
            ToolTipService.SetToolTip(Dot, vm.Status);
            if (page is "Home" or "AI models" or "Settings" or "My voices" or "Tools" or "Caption review" or "Integrations") Go(page);
        }
        catch (Exception ex) { health = null; vm.Status = "Engine offline"; ToolTipService.SetToolTip(Dot, vm.Status); if (page is "Home" or "AI models") Go(page); Report(ex); }
        refreshNarrator?.Invoke();
    }
    void Report(Exception ex)
    {
        Log.Error("{Kind} at {Stack}", ex.GetType().Name, ex.StackTrace);
        Say(ex is IOException ? ex.Message : ex is HttpRequestException ? "Engine disconnected. Retry from AI models." : "Could not finish. Check storage and diagnostics in Settings.", true);
    }
    void Say(string text, bool error = false)
    {
        Note.Severity = error ? InfoBarSeverity.Error : InfoBarSeverity.Informational;
        Note.Message = text; Note.IsOpen = true;
    }
    void Toggle(object s, RoutedEventArgs e) { compact = !compact; Sidebar(); }
    void Cancel(object s, RoutedEventArgs e) => active?.Cancel();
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
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
            row.Children.Add(new FontIcon { Glyph = glyph, FontSize = Token("IconSize") });
            if (title != "") row.Children.Add(new TextBlock { Text = title });
            b.Content = row;
        }
        AutomationProperties.SetName(b, title);
        b.Click += (_, _) => { try { click(); } catch (Exception ex) { Report(ex); } };
        return b;
    }
    void Sidebar()
    {
        Side.Width = Token(compact ? "RailCompact" : "RailWidth");
        Nav.Children.Clear(); SystemNav.Children.Clear();
        Brand.Visibility = State.Visibility = SearchHint.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
        string? section = null;
        foreach (var route in Workspaces.Pages.Where(r => r.InRail))
        {
            var name = route.Name;
            var panel = route.Group == "System" ? SystemNav : Nav;
            if (!compact && section != route.Group && panel == Nav)
                panel.Children.Add(new TextBlock { Text = route.Group, Style = Design("Section") });
            section = route.Group;
            var b = Btn(compact ? "" : name, () => Go(name), route.Glyph);
            AutomationProperties.SetName(b, name);
            AutomationProperties.SetItemStatus(b, name == page ? "Current page" : "");
            ToolTipService.SetToolTip(b, name);
            b.Style = Design(name == page ? "Current" : "Destination");
            if (compact) b.HorizontalContentAlignment = HorizontalAlignment.Center;
            panel.Children.Add(b);
        }
    }
    void DirectoryClick(object sender, RoutedEventArgs e) { if (ready) Go("All tools"); }
    void Go(string name)
    {
        if (page == "Create speech" && ready) db.Put("draft", vm.Draft);
        refreshNarrator = null;
        page = name; Sidebar(); Body.Children.Clear(); Scroll.ChangeView(null, 0, null, true);
        Crumb.Text = routes[name].Group + "    /    " + name;
        var heading = Label(name == "Home" ? "Your workspace" : name, Token("TitleSize"), true);
        AutomationProperties.SetHeadingLevel(heading, Microsoft.UI.Xaml.Automation.Peers.AutomationHeadingLevel.Level1);
        Body.Children.Add(heading);
        Render(name);
        if (name != "Home") Scroll.Focus(FocusState.Programmatic);
    }
    partial void Render(string name);
    async void Find(object s, RoutedEventArgs e)
    {
        if (!ready) return;
        var input = new TextBox { PlaceholderText = "Search tools and projects" };
        AutomationProperties.SetName(input, "Search tools and projects");
        var list = new ListView { MaxHeight = 300, IsItemClickEnabled = true };
        AutomationProperties.SetName(list, "Search results");
        var empty = Label("No matches. Try a tool name or a project title.", 14, false, true);
        var box = new StackPanel { Spacing = 12, Children = { input, empty, list } };
        var d = new ContentDialog { Title = "Jump to", XamlRoot = Root.XamlRoot, Content = box, CloseButtonText = "Close", RequestedTheme = Root.RequestedTheme };
        void Filter()
        {
            list.Items.Clear();
            foreach (var n in Workspaces.Match(input.Text).Select(p => p.Name)) list.Items.Add(n);
            foreach (var item in db.Items.Where(i => i.Title.Contains(input.Text)).OrderByDescending(i => i.Created).Take(12)) list.Items.Add(new ListViewItem { Content = item.Title, Tag = item });
            empty.Visibility = list.Items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        input.TextChanged += (_, _) => Filter(); Filter();
        object? chosen = null;
        list.ItemClick += (_, e) => { chosen = e.ClickedItem; d.Hide(); };
        input.KeyDown += (_, e) =>
        {
            if (list.Items.Count == 0) return;
            if (e.Key == Windows.System.VirtualKey.Enter) { e.Handled = true; chosen = list.Items[0]; d.Hide(); }
            if (e.Key == Windows.System.VirtualKey.Down) { e.Handled = true; list.SelectedIndex = 0; list.Focus(FocusState.Keyboard); }
        };
        await d.ShowAsync();
        if (chosen is string route) Go(route);
        if (chosen is ListViewItem { Tag: Item item }) Open(item);
    }
    partial void Open(Item i);
}
