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
        button.Style = Design("QuietCommand");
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
            if(route==page)
            {
                item.Icon=new FontIcon{Glyph="\uE73E"};
                AutomationProperties.SetItemStatus(item,"Current page");
            }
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
        dialog.CornerRadius = (CornerRadius)Application.Current.Resources["DialogCorners"];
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
            bool selected = page == route || more.Any(r => r.Item2 == page) ||
                (route=="All tools" && page is "Speech detection" or "Embedded audio" or "Documentary script" or
                    "Music" or "Images" or "Video" or "Avatar and sync" or "Conversation" or "Producer" or "Sound effects brief") ||
                (route=="Settings" && page is "Display and contrast" or WorkspacePage or AboutPage or UsagePage or "First-run setup");
            var b = Btn(compact ? "" : name, () => Go(route), glyph);
            b.Style = Design(selected ? "Current" : "Destination");
            b.MinHeight = Token("ControlHeight");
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
            FrameworkElement entry=b;
            if (selected)
            {
                var currentRow=new Grid();
                currentRow.Children.Add(b);
                currentRow.Children.Add(new Border {Style=Design("SelectionLine")});
                entry=currentRow;
            }
            if (more.Length == 0 || compact) panel.Children.Add(entry);
            else
            {
                Button arrow = null!;
                arrow = Quiet("", () => Menu(arrow, more), "\uE76C", name + " tools");
                arrow.Padding = new(3); arrow.Width = 32;
                var g = Columns(entry, arrow, GridLength.Auto, 0);
                panel.Children.Add(g);
            }
        }
        Link("Home", "Home", "\uE80F");
        if (shortRail)
        {
            Link("Create", "Create speech", "\uE710");
            Link("Voices", "Voice library", "\uE720");
            if(!minimalRail)Link("Regional voices", "Regional voices", "\uE774");
            Link("Studio", "Studio", "\uE9E9", false, ("Audio Studio","Studio"),("Timeline","Timeline"),(VideoPage,VideoPage),(SubtitlePage,SubtitlePage));
            if(!minimalRail)Link("Projects","Projects","\uE8B7");
            if(!minimalRail)Link("Voice Lab", "Voice Lab", "\uE9D9");
            Button extra=null!;
            extra=Quiet(compact ? "" : "More",()=>Menu(extra,
                ("My voices","My voices"),(ClonePage,ClonePage),("Dataset manager","Dataset manager"),("Generation history","Generation history"),("Set up this PC","First-run setup"),
                ("All tools","All tools"),("Quickstarts","Quickstarts"),("Regional voices","Regional voices"),("Voice Lab","Voice Lab"),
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
        bool draft=!string.IsNullOrWhiteSpace(vm.Draft);
        bool installed=LocalVoice.Catalog.Any(v=>v.Installed(Has));
        var start=Btn(draft?"New script":"Create speech",()=>{
            if(draft) Safe(()=>NewProject());
            else Go("Create speech");
        },"\uE710",true);
        Add(Pair(Heading("Home"),Row(Quiet("Import audio",()=>Safe(()=>Import(false)),"\uE8E5"),start)));
        var title=SectionTitle(draft ? (string.IsNullOrWhiteSpace(options.Title)?"Saved script":options.Title)
            : health==null ? vm.Status : installed ? "Write your first script" : "Choose your first voice");
        title.MaxLines=2;
        title.TextTrimming=TextTrimming.CharacterEllipsis;
        var excerpt=Label(draft ? vm.Draft[..Math.Min(400,vm.Draft.Length)] :
            installed ? "Open Create speech, enter your text and choose a voice. Your script saves on this PC." :
            "Start writing now or install a local voice to turn your script into audio.",draft?16:14,false,true);
        excerpt.MaxLines=2;
        excerpt.TextTrimming=TextTrimming.CharacterEllipsis;
        var lead=Col(Accent(draft?"Continue working":"Get started",13),title,excerpt);
        lead.Spacing=Token("SpaceSmall");
        var resume=Row();
        if(draft)resume.Children.Add(Btn("Resume script",()=>Go("Create speech"),"\uE70F"));
        else resume.Children.Add(Quiet("Set up this PC",()=>Go("First-run setup"),"\uE713"));
        resume.Children.Add(Quiet(installed?"Browse voices":"Review voice packs",
            ()=>Go(installed?"Voice library":"AI models"),"\uE720"));
        if(health==null && vm.Status.Contains("Checking"))
            resume.Children.Add(new ProgressRing{IsActive=true,Width=20,Height=20});
        lead.Children.Add(resume);
        var frequent=Col(SectionTitle("Quick actions"));
        frequent.Spacing=Token("SpaceTiny");
        foreach(var (label,route,glyph) in new[]{
            ("Create a voice","Voice Lab","\uE720"),("Open Audio Studio","Studio","\uE9D9"),
            ("Explore regional voices","Regional voices","\uE774"),("Quickstarts","Quickstarts","\uE8BC")})
        {
            var action=Quiet(label,()=>Go(route),glyph);
            action.Style=Design("Destination");
            frequent.Children.Add(action);
        }
        Add(Split(lead,frequent,320),Rule());
        HomeLists();
        var voices=db.Items.AsNoTracking().Where(i=>i.Kind=="speech")
            .OrderByDescending(i=>i.Created).Select(i=>i.Voice).Take(64).AsEnumerable()
            .Distinct().Select(LocalVoice.Get).OfType<LocalVoice>().Take(3).ToList();
        if(voices.Count==0)return;
        var choices=Row();
        foreach(var v in voices)
            choices.Children.Add(Quiet(v.Title,()=>Safe(()=>Audition(v.Id)),"\uE768","Play latest reading by "+v.Title));
        Add(Pair(SectionTitle("Recently used voices"),Quiet("Voice library",()=>Go("Voice library"),"\uE72A")),choices);
    }
}
