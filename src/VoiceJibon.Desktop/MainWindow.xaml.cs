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
    string gpuInfo = "Checking graphics hardware…";
    string page = "Home";
    static readonly Dictionary<string, string> routes = new()
    {
        ["Home"] = "\uE80F",
        ["Create speech"] = "\uE8BD",
        ["My voices"] = "\uE77B",
        ["Studio"] = "\uE8D6",
        ["Timeline"] = "\uE9D9",
        ["Audiobooks"] = "\uE736",
        ["Tools"] = "\uE90F",
        ["Projects"] = "\uE8B7",
        ["AI models"] = "\uE950",
        ["Settings"] = "\uE713"
    };
    public MainWindow(Library library, Engine engine)
    {
        db = library; api = engine;
        InitializeComponent();
        Root.DataContext = vm; InitAudio();
        AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "voiceJibon.ico"));
        var area = Microsoft.UI.Windowing.DisplayArea.GetFromWindowId(AppWindow.Id, Microsoft.UI.Windowing.DisplayAreaFallback.Primary).WorkArea;
        AppWindow.Resize(new(Math.Min(1160, area.Width), Math.Min(800, area.Height)));
        Root.SizeChanged += (_, e) => { if (ready && e.PreviousSize.Width >= 850 != (e.NewSize.Width >= 850)) { compact = e.NewSize.Width < 850; Sidebar(); } };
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
            ready = true; compact = Root.ActualWidth < 850;
            Go("Home");
            await api.Configure(db.Get("compute") == "gpu");
            gpuInfo = await Hardware.Detect();
            await Check();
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
            Dot.Fill = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 36, 155, 105));
            if (page is "Home" or "AI models" or "Settings") Go(page);
        }
        catch (Exception ex) { health = null; vm.Status = "Engine offline"; Report(ex); }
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
        var b = new Button { Content = title, CornerRadius = new(7), Padding = new(14, 9, 14, 9) };
        if (primary) b.Style = (Style)Application.Current.Resources["Action"];
        if (glyph != null)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
            row.Children.Add(new FontIcon { Glyph = glyph, FontSize = 17 });
            if (title != "") row.Children.Add(new TextBlock { Text = title });
            b.Content = row;
        }
        AutomationProperties.SetName(b, title);
        b.Click += (_, _) => { try { click(); } catch (Exception ex) { Report(ex); } };
        return b;
    }
    void Sidebar()
    {
        Side.Width = compact ? 78 : 218; Nav.Children.Clear(); SystemNav.Children.Clear();
        Brand.Visibility = State.Visibility = SearchHint.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
        foreach (var (name, icon) in routes)
        {
            var b = Btn(compact ? "" : name, () => Go(name), icon);
            AutomationProperties.SetName(b, name); ToolTipService.SetToolTip(b, name);
            b.Style = (Style)Application.Current.Resources["SubtleButtonStyle"];
            b.HorizontalAlignment = HorizontalAlignment.Stretch; b.HorizontalContentAlignment = HorizontalAlignment.Left;
            b.Padding = new(14, 11, 10, 11);
            if (name == page) { b.Style = Design("Current"); b.FontWeight = Microsoft.UI.Text.FontWeights.SemiBold; }
            (name is "Settings" or "AI models" ? SystemNav : Nav).Children.Add(b);
        }
    }
    void Go(string name)
    {
        if (page == "Create speech" && ready) db.Put("draft", vm.Draft);
        page = name; Sidebar(); Body.Children.Clear(); Scroll.ChangeView(null, 0, null, true);
        Crumb.Text = (name is "Settings" or "AI models" ? "System" : "Workspace") + "    /    " + name;
        Body.Children.Add(Label(name == "Home" ? "Welcome back" : name, 31, true));
        Render(name);
    }
    partial void Render(string name);
    async void Find(object s, RoutedEventArgs e)
    {
        if (!ready) return;
        var input = new TextBox { PlaceholderText = "Search tools and projects" };
        var list = new ListView { MaxHeight = 300 };
        var box = new StackPanel { Spacing = 12, Children = { input, list } };
        var d = new ContentDialog { Title = "Jump to", XamlRoot = Root.XamlRoot, Content = box, CloseButtonText = "Close", RequestedTheme = Root.RequestedTheme };
        void Filter()
        {
            list.Items.Clear();
            foreach (var n in routes.Keys.Where(n => n.Contains(input.Text, StringComparison.OrdinalIgnoreCase))) list.Items.Add(n);
            foreach (var item in db.Items.Where(i => i.Title.Contains(input.Text)).OrderByDescending(i => i.Created).Take(12)) list.Items.Add(new ListViewItem { Content = item.Title, Tag = item });
        }
        input.TextChanged += (_, _) => Filter(); Filter();
        list.SelectionChanged += (_, _) => { if (list.SelectedItem != null) d.Hide(); };
        await d.ShowAsync();
        if (list.SelectedItem is string route) Go(route);
        if (list.SelectedItem is ListViewItem { Tag: Item item }) Open(item);
    }
    partial void Open(Item i);
}
