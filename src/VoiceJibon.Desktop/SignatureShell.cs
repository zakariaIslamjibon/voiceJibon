using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.EntityFrameworkCore;
using Windows.UI;
using Windows.Foundation;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    readonly SignatureSession session = new();
    Action? updateEditorLayout;
    string lastMessage = "";
    static Visibility DisplayIf(bool show) => show ? Visibility.Visible : Visibility.Collapsed;
    void RefreshChrome()
    {
        if (new Windows.UI.ViewManagement.AccessibilitySettings().HighContrast) return;
        var title = AppWindow.TitleBar;
        title.ButtonBackgroundColor = title.ButtonInactiveBackgroundColor = Microsoft.UI.Colors.Transparent;
        title.ButtonForegroundColor = Root.ActualTheme == ElementTheme.Dark ? Microsoft.UI.Colors.White : Microsoft.UI.Colors.Black;
    }
    TextBlock Heading(string name)
    {
        var h = Label(name, Token("TitleSize"), true);
        AutomationProperties.SetHeadingLevel(h, Microsoft.UI.Xaml.Automation.Peers.AutomationHeadingLevel.Level1);
        return h;
    }
    TextBlock Accent(string text, double size = 14)
    {
        var label = Label(text,size,true);
        label.Style = Design("AccentText");
        return label;
    }
    Button Quiet(string text, Action click, string glyph, string? tip = null)
    {
        var button = Btn(text, click, glyph);
        button.Style = Design("SubtleButtonStyle");
        AutomationProperties.SetName(button, tip ?? text);
        ToolTipService.SetToolTip(button, tip ?? text);
        return button;
    }
    void NavigateBack(object sender, RoutedEventArgs e)
    {
        if (session.CanBack) Go(session.Back());
    }
    void WorkspaceMenu(object sender, RoutedEventArgs e) =>
        Menu(WorkspaceButton, (WorkspacePage,WorkspacePage),(UsagePage,UsagePage),("Projects", "Projects"), ("Asset library","Asset library"), ("Templates","Templates"), ("Generation history","Generation history"), ("Set up this PC","First-run setup"), ("Import and edit", "Studio"), ("Workspace settings", "Settings"));
    void Menu(Button owner, params (string title, string target)[] routes)
    {
        var menu = new MenuFlyout();
        foreach (var (title, route) in routes)
        {
            var item = new MenuFlyoutItem { Text = title };
            item.Click += (_, _) => Go(route);
            menu.Items.Add(item);
        }
#if VOICEJIBON_UI_TEST && VOICEJIBON_DESIGN_REVIEW
        if(reviewing) reviewMenu=menu;
#endif
        menu.ShowAt(owner);
    }
    void ShowTasks(object sender, RoutedEventArgs e)
    {
        Go("Background tasks");
    }
    void Notifications(object sender, RoutedEventArgs e) =>
        Go("Notifications");
    async Task<ContentDialogResult> ShowDialog(ContentDialog dialog)
    {
        var from = FocusManager.GetFocusedElement(Root.XamlRoot) as Control;
        var origin = page;
        dialog.CornerRadius = new(12);
        dialog.PrimaryButtonStyle = Design(dialog.DefaultButton==ContentDialogButton.Close?"DialogClose":"DialogAction");
        dialog.CloseButtonStyle = Design("DialogClose");
        if (dialog.Content is StackPanel body) body.Spacing = 16;
#if VOICEJIBON_UI_TEST && VOICEJIBON_DESIGN_REVIEW
        if (reviewing) reviewDialog = dialog;
#endif
        inModal = true;
        try { return await dialog.ShowAsync(); }
        finally
        {
            inModal = false;
            if (origin == page && from?.IsLoaded == true)
                from.Focus(FocusState.Keyboard);
        }
    }
    void Sidebar()
    {
        Side.Width = Token(compact ? "RailCompact" : "RailWidth");
        Nav.Children.Clear(); SystemNav.Children.Clear();
        Brand.Visibility = State.Visibility = DisplayIf(!compact);
        void Link(string name, string route, string glyph, bool footer = false, params (string, string)[] more)
        {
            bool selected = page == route || more.Any(r => r.Item2 == page);
            var b = Btn(compact ? "" : name, () => Go(route), glyph);
            b.Style = Design(selected ? "Current" : "Destination");
            b.MinHeight = 38;
            if (compact) { b.HorizontalContentAlignment = HorizontalAlignment.Center; b.Padding = new(4); }
            AutomationProperties.SetName(b, name);
            AutomationProperties.SetItemStatus(b, selected ? "Current page" : "");
            ToolTipService.SetToolTip(b, name);
            var panel = footer && SystemNav.Visibility == Visibility.Visible ? SystemNav : Nav;
            if (compact && more.Length > 0)
            {
                var flyout = new MenuFlyout();
                foreach (var (title,target) in more)
                {
                    var command = new MenuFlyoutItem { Text = title };
                    command.Click += (_,_) => Go(target);
                    flyout.Items.Add(command);
                }
                b.ContextFlyout = flyout;
                ToolTipService.SetToolTip(b, name + " · Right-click for tools");
            }
            if (more.Length == 0 || compact) panel.Children.Add(b);
            else
            {
                Button arrow = null!;
                arrow = Quiet("", () => Menu(arrow, more), "\uE76C", name + " tools");
                arrow.Padding = new(3); arrow.Width = 30;
                var g = Columns(b, arrow, GridLength.Auto, 0);
                panel.Children.Add(g);
            }
        }
        Link("Home", "Home", "\uE80F");
        if (shortRail)
        {
            Link("Create", "Create speech", "\uE710");
            Link("Voices", "Voice library", "\uE720");
            Link("Regional voices", "Regional voices", "\uE774");
            Link("Voice Lab", "Voice Lab", "\uE9D9");
            Button extra=null!;
            extra=Quiet(compact ? "" : "More",()=>Menu(extra,
                ("My voices","My voices"),(ClonePage,ClonePage),("Dataset manager","Dataset manager"),("Generation history","Generation history"),("Set up this PC","First-run setup"),
                ("All tools","All tools"),("Quickstarts","Quickstarts"),("Studio","Studio"),
                ("Automation","Flows"),("Projects","Projects"),("Asset library","Asset library"),("Templates","Templates"),("AI models","AI models"),("Help","Help"),("Settings","Settings")),"\uE712","More destinations");
            extra.HorizontalAlignment=HorizontalAlignment.Stretch;
            Nav.Children.Add(extra);
            return;
        }
        Link("All tools", "All tools", "\uE80A");
        Link("Quickstarts", "Quickstarts", "\uE8BC");
        Nav.Children.Add(Rule());
        Link("Create", "Create speech", "\uE710", false, ("Text to speech","Create speech"),("Generation history","Generation history"),("Music generation","Music generation"),("Image generation","Image generation"),("Video generation","Video generation"),("Avatar creation","Avatar creation"),("Lip synchronization","Lip synchronization"));
        Link("Voices", "Voice library", "\uE720", false, ("Voice library","Voice library"),("My voices","My voices"),(ClonePage,ClonePage),("Dataset manager","Dataset manager"),(TrainingPage,TrainingPage),(DashboardPage,DashboardPage),("Voice design","Voice design"),("Voice remixing","Voice remixing"),("Voice isolator","Voice isolator"));
        Link("Regional voices", "Regional voices", "\uE774");
        Link("Studio", "Studio", "\uE9E9", false, ("Audio Studio","Studio"),("Timeline","Timeline"),(SoundPage,SoundPage),(VideoPage,VideoPage),("Audiobooks","Audiobooks"),("Podcasts","Podcasts"),(SpeechText,SpeechText),(SubtitlePage,SubtitlePage),(DubPage,DubPage),(ChangePage,ChangePage));
        Link("Automation", "Flows", "\uE8F1", false, ("Visual flows","Flows"),("AI Producer","AI Producer"),("Conversational AI agents","Conversational AI agents"),(DeveloperPage,DeveloperPage),("Integrations","Integrations"));
        Nav.Children.Add(Rule());
        Link("Library", "Projects", "\uE8B7",false,("Projects","Projects"),("Asset library","Asset library"),("Templates","Templates"));
        Link("Voice Lab", "Voice Lab", "\uE9D9");
        Link("AI models", "AI models", "\uE950", true);
        Link("Help", "Help", "\uE897", true);
        Link("Settings", "Settings", "\uE713", true);
    }
    Border Rule() => new() { Style = Design("TopLine"), BorderThickness = new(0, 1, 0, 0), Margin = new(0,8,0,8) };
    static Grid Columns(FrameworkElement left, FrameworkElement right, GridLength width, double gap = 16)
    {
        var g = new Grid { ColumnSpacing = gap };
        g.ColumnDefinitions.Add(new());
        g.ColumnDefinitions.Add(new() { Width = width });
        Grid.SetColumn(right, 1); g.Children.Add(left); g.Children.Add(right);
        return g;
    }
    Grid Split(FrameworkElement a, FrameworkElement b, double width = 320, bool listRow = false)
    {
        var g = Columns(a,b,new(width),Token("SpaceLarge"));
        g.RowDefinitions.Add(new() { Height = GridLength.Auto });
        g.RowDefinitions.Add(new() { Height = GridLength.Auto });
        g.SizeChanged += (_, e) =>
        {
            bool stack = e.NewSize.Width < width + 400;
            Grid.SetColumn(b, stack ? 0 : 1); Grid.SetRow(b, stack ? 1 : 0);
            g.ColumnDefinitions[1].Width = new(stack ? 0 : width);
            g.ColumnSpacing = stack ? 0 : Token("SpaceLarge");
            g.RowSpacing = stack ? Token(listRow ? "SpaceSmall" : "SectionGap") : 0;
        };
        return g;
    }
    bool Pilot(string name)
    {
        switch (name)
        {
            case TrainingPage: case DashboardPage: TrainingDesk(name==DashboardPage);break;
            case WorkspacePage: LocalDesk();break;
            case UsagePage: Safe(UsageDesk);break;
            case "Settings": Add(Pair(Heading(name),Row(Btn(WorkspacePage,()=>Go(WorkspacePage)),Btn(AboutPage,()=>Go(AboutPage)))));Settings();break;
            case AboutPage: AboutDesk();break;
            case "Audiobooks": case "Podcasts": NarrationDesk(name=="Podcasts");break;
            case "Studio": Add(Pair(Heading("Audio Studio"),Row(Btn("Timeline",()=>Go("Timeline")),Btn("Voice changer",()=>Go(ChangePage))))); Studio();break;
            case DeveloperPage: DeveloperDesk();break;
            case "Integrations": HandoffDesk();break;
            case VideoPage: VideoDesk();break;
            case SoundPage: SoundDesk();break;
            case "Flows": FlowDesk();break;
            case "Timeline": Add(Pair(Heading("Timeline"),Btn("Audio Studio",()=>Go("Studio"))));Timeline();break;
            case SpeechText: case SubtitlePage: case DubPage: CaptionDesk();break;
            case ChangePage: VoiceChangeDesk();break;
            case "Home": SignatureHome(); break;
            case "Projects": LibraryDesk(false); break;
            case "Asset library": LibraryDesk(true); break;
            case "Templates": TemplateDesk(); break;
            case "Quickstarts": QuickstartDesk(); break;
            case "All tools": DirectoryPage(); break;
            case "Create speech": SpeechDesk(); break;
            case "Voice library": VoiceBrowser(); break;
            case "Regional voices": RegionDesk(); break;
            case DatasetPage: DatasetDesk(); break;
            case ClonePage: CloneDesk(); break;
            case "Voice Lab": Lab(); break;
            case "AI models": Models(); break;
            case "My voices": Voices(); break;
            case "Generation history": GenerationHistory(); break;
            case "Background tasks": TaskDesk(); break;
            case "First-run setup": Welcome(); break;
            case "Help": HelpDesk(); break;
            case "Notifications": NoticeHistory(); break;
            case "Display and contrast": ContrastDesk(); break;
            case "Documentary script": DocumentaryDesk(); break;
            case "Speech detection": EvidenceDesk(false); break;
            case "Embedded audio": EvidenceDesk(true); break;
            case "Voice design": VoiceDesignDesk(); break;
            case "Voice remixing": VoiceRemixDesk(); break;
            case "Voice isolator": VoiceIsolationDesk(); break;
            case "Music generation": MusicCreationDesk(); break;
            case "Image generation": ImageCreationDesk(); break;
            case "Video generation": VideoCreationDesk(); break;
            case "Avatar creation": AvatarCreationDesk(); break;
            case "Lip synchronization": LipSyncDesk(); break;
            case "AI Producer": ProducerCreationDesk(); break;
            case "Conversational AI agents": AgentCreationDesk(); break;
            default: return false;
        }
        return true;
    }
    void SignatureHome()
    {
        Add(Pair(Heading("Home"), Btn("Create speech", () => Go("Create speech"), "\uE8BD", true)), Label("Quick actions",18,true));
        var actions = new Grid { ColumnSpacing = 8, RowSpacing = 8 };
        var tiles = new[] {
            ("Create voice","Record or import","Voice Lab","\uE720"),
            ("Open Studio","Arrange audio","Studio","\uE9D9"),
            ("Regional voices","Explore Bangladesh","Regional voices","\uE774"),
            ("Quickstarts","Choose a task","Quickstarts","\uE8BC") };
        foreach (var (title,detail,target,glyph) in tiles)
        {
            var tile = Btn(title, () => Go(target));
            tile.Style = Design("Destination");
            var icon = new Border { Style = Design("Workbench"), Padding = new(12),
                Child = new FontIcon { Glyph = glyph, FontSize = 23 } };
            var labels = Col(Label(title,16,true), Label(detail,14,false,true)); labels.Spacing = 3;
            tile.Content = Group(Orientation.Horizontal,[icon,labels]);
            actions.Children.Add(tile);
        }
        int last = 0;
        void Arrange(double w)
        {
            int cols = w >= 962 ? 4 : w >= 480 ? 2 : 1;
            if (cols == last) return;
            last = cols;
            actions.ColumnDefinitions.Clear(); actions.RowDefinitions.Clear();
            for (int j=0;j<cols;j++) actions.ColumnDefinitions.Add(new());
            for (int j=0;j<4/cols;j++) actions.RowDefinitions.Add(new(){ Height = GridLength.Auto });
            for (int j=0;j<4;j++) { Grid.SetColumn((FrameworkElement)actions.Children[j],j%cols); Grid.SetRow((FrameworkElement)actions.Children[j],j/cols); }
        }
        Arrange(Root.ActualWidth - Side.Width - 72);
        actions.SizeChanged += (_,e) => Arrange(e.NewSize.Width);
        Add(actions, Rule());
        bool draft = !string.IsNullOrWhiteSpace(vm.Draft);
        bool installed = LocalVoice.Catalog.Any(v => v.Installed(Has));
        var resumeTitle = draft ? (options.Title.Length > 0 ? options.Title : "Saved script") :
            health == null ? vm.Status : installed ? "Write your first script" : "Add a local voice";
        var description = Label(draft ? vm.Draft[..Math.Min(220,vm.Draft.Length)] :
            installed ? "Choose Create speech to write or import a script. Your draft saves on this PC." :
            "You can start writing now. Review a voice pack before generating audio.",16,false,true);
        description.MaxLines = 2; description.TextTrimming = TextTrimming.CharacterEllipsis;
        var resume = Col(Label(resumeTitle,22,true),description);
        var optionsRow = Row();
        if (draft) optionsRow.Children.Add(Quiet("Resume script", () => Go("Create speech"), "\uE70F"));
        optionsRow.Children.Add(Quiet(installed ? "Browse voices" : "Review voice packs",
            () => Go(installed ? "Voice library" : "AI models"), "\uE720"));
        if (!draft) optionsRow.Children.Add(Quiet("Set up this PC", () => Go("First-run setup"), "\uE713"));
        else optionsRow.Children.Add(Quiet("New project", () => Safe(()=>NewProject()), "\uE710"));
        resume.Children.Add(optionsRow);
        if (health == null) resume.Children.Add(new ProgressRing { IsActive = vm.Status.Contains("Checking"), Width = 24, Height = 24 });
        var lead = new Grid { ColumnSpacing = 24 };
        var art = new ContentControl { ContentTemplate = (DataTemplate)Application.Current.Resources["RiverCover"],
            Content = "Draft", IsTabStop = false, VerticalAlignment = VerticalAlignment.Center };
        lead.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        lead.ColumnDefinitions.Add(new());
        Grid.SetColumn(resume,1); lead.Children.Add(art); lead.Children.Add(resume);
        void AdaptCover()
        {
            bool show = lead.ActualWidth >= 740;
            art.Visibility = DisplayIf(show); lead.ColumnSpacing = show ? 24 : 0;
        }
        lead.SizeChanged += (_,_) => AdaptCover();
        Add(Accent(draft ? "Continue working" : "Get started",16), lead, Rule());
        HomeLists();
    }
}
