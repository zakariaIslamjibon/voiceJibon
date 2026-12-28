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
        Menu(WorkspaceButton, ("Projects","Projects"),("Audio files","Asset library"),("History","Generation history"),
            ("Templates","Templates"),("Open mix","Timeline"),("Workspace settings",WorkspacePage));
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
        Side.Width=Token(compact?"RailCompact":"RailWidth");
        Brand.Visibility=State.Visibility=DisplayIf(!compact);
        Nav.Children.Clear();SystemNav.Children.Clear();
        var parent=WorkspaceRoutes.Parent(page);
        foreach(var target in WorkspaceRoutes.Main)
        {
            bool selected=parent==target;
            var panel=target.Route=="Settings" ? SystemNav : Nav;
            if(target.Route is "Create speech" or "Voice library" or "Music generation")
            {
                if(compact || shortRail) panel.Children.Add(Rule());
                else panel.Children.Add(new TextBlock{Style=Design("Section"),Text=target.Route switch
                {
                    "Create speech"=>"Speech", "Voice library"=>"Voices", _=>"Production"
                }});
            }
            var button=Btn(compact?"":target.Name,()=>Go(target.Route),target.Glyph);
            button.Style=Design(selected?"Current":"Destination");
            button.MinHeight=Token("ControlHeight");
            if(compact){button.HorizontalContentAlignment=HorizontalAlignment.Center;button.Padding=new(4);}
            AutomationProperties.SetName(button,target.Name);
            AutomationProperties.SetItemStatus(button,selected?"Current page":"");
            ToolTipService.SetToolTip(button,target.Name);
            if(!selected) panel.Children.Add(button);
            else
            {
                var row=new Grid();
                row.Children.Add(button);
                row.Children.Add(new Border{Style=Design("SelectionLine"),IsHitTestVisible=false});
                panel.Children.Add(row);
                if(shortRail && panel==Nav)button.Loaded+=(_,_)=>button.StartBringIntoView();
            }
        }
        if(!compact && !shortRail)
        {
            Nav.Children.Add(new TextBlock{Style=Design("Section"),Text="Library"});
            foreach(var (name,route,glyph) in new[]{
                ("Projects","Projects","\uE8B7"),("Audio files","Asset library","\uE8B9"),
                ("History","Generation history","\uE81C")})
            {
                var shortcut=Btn(name,()=>Go(route),glyph);
                shortcut.Style=Design(page==route?"Current":"Destination");
                Nav.Children.Add(shortcut);
            }
        }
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
            case "Settings": Add(Pair(Heading(name),Row(Btn("Help",()=>Go("Help")),Btn(WorkspacePage,()=>Go(WorkspacePage)),Btn(AboutPage,()=>Go(AboutPage)))));Settings();break;
            case AboutPage: AboutDesk();break;
            case "Audiobooks": case "Podcasts": NarrationDesk(name=="Podcasts");break;
            case "Studio": Add(Pair(Heading("Audio cleanup"),Row(Btn("Audio Studio",()=>Go("Timeline")),Btn("Voice changer",()=>Go(ChangePage))))); Studio();break;
            case DeveloperPage: DeveloperDesk();break;
            case "Integrations": HandoffDesk();break;
            case VideoPage: VideoDesk();break;
            case SoundPage: SoundDesk();break;
            case "Flows": FlowDesk();break;
            case "Timeline":
                var commands=Row(Quiet("Import audio",()=>Safe(()=>Import(false)),"\uE8E5"));
                commands.Children.Add(MoreActions(commands,"Audio Studio",
                    ("Audio cleanup",()=>Go("Studio")),("Noise reduction",()=>Go("Voice isolator")),
                    ("Audiobooks",()=>Go("Audiobooks")),("Podcasts",()=>Go("Podcasts"))));
                Add(Pair(Heading("Audio Studio"),commands));
                Timeline();break;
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
    async Task ResumeSpeech()
    {
        var activeProject=Documents.Read(Documents.Active);
        if(activeProject!=null)
        {
            await UseProject(activeProject);
            return;
        }
        Go("Create speech");
        if(current==null && db.Get("draft-take") is {Length:>0} id &&
            db.Items.Find(id) is {Kind:"speech",PrivatePath:null} take && take.Script==vm.Draft)
        {
            if(File.Exists(take.FileName))await Preview(take);
            else Say("The saved take is missing. Choose Locate file in Audio files.",true);
        }
    }
    void SignatureHome()
    {
        bool draft=!string.IsNullOrWhiteSpace(vm.Draft);
        bool mix=!draft && db.Get(new ProductionStore(db,"mix").Active.Key).Length>2;
        bool installed=LocalVoice.Catalog.Any(v=>v.Installed(Has));
        var start=Btn(draft?"Resume script":mix?"Open mix":"Create speech",
            ()=>{if(draft)Safe(ResumeSpeech);else Go(mix?"Timeline":"Create speech");},mix?"\uE9E9":"\uE70F",true);
        Add(Pair(Heading("Home"),Row(Quiet("Import audio",()=>Safe(()=>Import(false)),"\uE8E5"),start)));
        var title=SectionTitle(draft ? (string.IsNullOrWhiteSpace(options.Title)?"Saved script":options.Title) :
            mix ? new ProductionStore(db,"mix").Active.Name : "Write your first script");
        title.MaxLines=2;title.TextTrimming=TextTrimming.CharacterEllipsis;
        var excerpt=Label(draft?vm.Draft:mix?"Continue arranging your voice and music tracks.":
            installed?"Write in Bengali or English. Drafts are saved on this PC.":
            "Write offline now. Choose a local voice when you are ready to listen.",draft?18:15,false,true);
        excerpt.MaxLines=2;excerpt.TextTrimming=TextTrimming.CharacterEllipsis;
        var lead=Col(title,excerpt,Row(Quiet("New script",()=>Safe(()=>NewProject()),"\uE710"),
            Quiet("Templates",()=>Go("Templates"),"\uE8A5"),
            Quiet(installed?"Browse voices":"Voice setup",()=>Go(installed?"Voice library":"First-run setup"),"\uE720")));
        var shelf=Col(SectionTitle("Your workspace"));
        shelf.Spacing=2;
        foreach(var (name,route,icon) in new[]{("Projects","Projects","\uE8B7"),("Audio files","Asset library","\uE8B9"),("History","Generation history","\uE81C")})
            shelf.Children.Add(Quiet(name,()=>Go(route),icon));
        var pin=WorkspaceRoutes.Resolve(db.Get("pin"));
        if(pin is not (null or "Home" or "Projects" or "Asset library" or "Generation history"))shelf.Children.Add(Quiet(WorkspaceRoutes.Caption(pin),()=>Go(pin),"\uE735"));
        var leadPanel=Card(lead);
        leadPanel.Padding=new(22,19,22,19);
        shelf.Margin=new(8,2,0,0);
        Add(Split(leadPanel,shelf,260));
        HomeTools();
        HomeLists();
        var voices=db.Items.AsNoTracking().Where(i=>i.Kind=="speech")
            .OrderByDescending(i=>i.Created).Select(i=>i.Voice).Take(64).AsEnumerable()
            .Distinct().Select(LocalVoice.Get).OfType<LocalVoice>().Take(3).ToList();
        if(voices.Count==0) voices.AddRange(LocalVoice.Catalog.Where(v=>Demo(v.Id)!=null && v.Installed(Has)).Take(5));
        if(voices.Count==0)return;
        var choices=Row();
        foreach(var v in voices)
            choices.Children.Add(Quiet(v.Title,()=>Safe(()=>Audition(v.Id)),"\uE768","Preview "+v.Title));
        Add(Pair(SectionTitle(db.Items.Any(i=>i.Kind=="speech")?"Recently used voices":"Voice samples"),Quiet("Voice library",()=>Go("Voice library"),"\uE72A")),choices);
    }
}
