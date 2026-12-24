using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Automation;
using Microsoft.EntityFrameworkCore;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    static readonly ToolPage[] DirectoryTools=[
        new("Create speech","Speech generation","\uE8BD","Turn a script into narration with a local voice.","tts text to speech bengali"),
        new("Voice library","Voice discovery","\uE720","Find a voice for your script and review its terms."),
        new("Generation history","Speech generation","\uE81C","Listen to saved takes, compare versions or export."),
        new("Voice Lab","Voice creation","\uE9D9","Prepare a recording and check your microphone."),
        new("My voices","Voice creation","\uE77B","Organize private references and check their source."),
        new("Regional voices","Voice discovery","\uE774","Explore Bangladesh by district. No validated regional packs."),
        new("Voice changer","Voice transformation","\uE8D6","Open a source in Studio and select an authorized reference.","OpenVoice"),
        new("Speech to text","Transcription","\uE8D2","Transcribe a recording with a local recognition pack.","ASR Tools"),
        new("AI dubbing","Translation and dubbing","\uE8C1","Translate captions to English or narrate timed lines.","Whisper Tools"),
        new("Background tasks","AI models","\uE9F5","Check local tasks and cancel supported operations."),
        new("First-run setup","AI models","\uE713","Check recommended packs and offline use."),
        ..Workspaces.Pages.Where(t=>t.Name is not ("All tools" or "Home" or "Create speech" or "My voices" or "Regional voices" or SpeechText or DubPage or ChangePage))
            .Select(t=>t with {Group=t.Name switch {
                "Studio" or "Timeline" or SoundPage=>"Audio editing",SubtitlePage=>"Transcription",
                "Integrations" or DeveloperPage=>"Developer tools",
                "Settings" or AboutPage or "AI models" or "First-run setup" or "Help"=>"Settings and help",
                WorkspacePage or UsagePage or "Projects" or "Templates" or "Asset library" or "Background tasks"=>"Workspace",
                "Flows" or "AI Producer" or "Conversational AI agents"=>"Automation",
                "Voice remixing" or "Voice isolator"=>"Voice transformation",
                "Music" or "Video" or "Images" or "Producer" or "Conversation" or "Avatar and sync" or "Sound effects brief"=>"Creative briefs",
                "Display and contrast" or "Notifications"=>"Workspace","Dataset manager" or ClonePage or TrainingPage or DashboardPage=>"Voice creation","Voice design"=>"Voice creation",
                "Speech detection"=>"Research and experiments",_=>"Content creation"}})
    ];
    static string ToolRoute(string title)=>title switch
    {
        "Translation and dubbing"=>DubPage,"Tools"=>SpeechText,"Caption review"=>SubtitlePage,_=>title
    };
    string ToolStatus(string title)=>title switch
    {
        "Voice design" or "Voice remixing" or "Music generation" or "Image generation" or
            "Video generation" or "Avatar creation" or "Lip synchronization" or "AI Producer" or "Conversational AI agents"=>"Plan only",
        "Voice isolator"=>"Steady noise","Speech detection"=>"Manual review","Embedded audio"=>"Preview only",
        "Flows"=>"Local audio","Regional voices"=>"Map only",
        "Voice changer" when !Has("tone")=>"Needs OpenVoice",
        "Speech to text" when !Has("asr")&&!Has("asr_bn")=>"Needs a speech pack",
        DubPage when !Has("asr")=>"Whisper for translation",
        "Create speech" when !Has("en")&&!Has("swara")&&!Has("bn")=>"Pack required",
        _ when Workspaces.Plans.Any(t=>t.Name==title)=>"Brief only",
        _=>"Available"
    };
    void RememberTool(string route)
    {
        if(!DirectoryTools.Any(t=>ToolRoute(t.Name)==route)) return;
        var previous=db.Get("recent-tools");
        var next=string.Join("|",previous.Split('|',StringSplitOptions.RemoveEmptyEntries).Prepend(route).Distinct().Take(6));
        if(next!=previous) db.Put("recent-tools",next);
    }
    void DirectoryPage()
    {
        var search=SearchField("Search by tool or task",toolsView.Query);
        string[] groups=["All categories",..DirectoryTools.Select(t=>t.Group).Distinct().Order()];
        var group=CompactChoice("Category",groups,Math.Max(0,Array.IndexOf(groups,toolsView.Type)));
        var filter=CompactChoice("Show",["All tools","Favorites","Recently used","Planning only"],toolsView.Order);
        var rows=Col();rows.Spacing=4;
        var view=Quiet(toolsView.Grid?"List":"Grid",()=>{toolsView.Grid=!toolsView.Grid; Go("All tools");},toolsView.Grid?"\uEA37":"\uE80A");
        Add(Pair(Heading("All tools"),Row(view, Quiet("Quickstarts",()=>Go("Quickstarts"),"\uE8BC"))),
            SearchBar(search,Columns(group,filter,new GridLength(160),8),430),rows);
        ToolPage? first=null;
        void Draw()
        {
            rows.Children.Clear();first=null;
            toolsView.Query=search.Text;toolsView.Type=(string)group.SelectedItem;toolsView.Order=filter.SelectedIndex;
            var recent=db.Get("recent-tools").Split('|');
            var stars=db.Preferences.AsNoTracking().Where(p=>p.Key.StartsWith("tool/") && p.Value=="yes").Select(p=>p.Key).ToHashSet();
            var entries=DirectoryTools.OrderBy(t=>t.Group=="Research and experiments"?2:t.Group=="Automation"?1:0).Where(t=>(group.SelectedIndex==0||t.Group==toolsView.Type) &&
                $"{t.Name} {t.Purpose} {t.Group} {t.Keywords}".Contains(search.Text.Trim(),StringComparison.OrdinalIgnoreCase));
            entries=toolsView.Order switch {
                1=>entries.Where(t=>stars.Contains("tool/"+t.Name)),
                2=>entries.Where(t=>recent.Contains(ToolRoute(t.Name))).DistinctBy(t=>ToolRoute(t.Name)).OrderBy(t=>Array.IndexOf(recent,ToolRoute(t.Name))),
                3=>entries.Where(t=>ToolStatus(t.Name) is "Brief only" or "Plan only"),_=>entries};
            foreach(var area in entries.GroupBy(t=>toolsView.Order==2?"Recently used":t.Group))
            {
                rows.Children.Add(SectionTitle(area.Key));
                var cells = new List<FrameworkElement>();
                foreach(var tool in area)
                {
                    first??=tool;
                    var link=Quiet(tool.Name,()=>Go(ToolRoute(tool.Name)),tool.Glyph);
                    string status=ToolStatus(tool.Name);
                    var copy=Col(Label(tool.Name,16,true),Label(tool.Purpose,14,false,true));
                    copy.Spacing=Token("SpaceTiny");
                    if(status!="Available") copy.Children.Add(Accent(status,13));
                    var content=Columns(new FontIcon{Glyph=tool.Glyph,FontSize=Token("IconSize")},copy,new GridLength(1,GridUnitType.Star),Token("ColumnGap"));
                    content.ColumnDefinitions[0].Width=GridLength.Auto;
                    link.Style=Design("ToolLink");
                    link.Content=content;
                    AutomationProperties.SetHelpText(link,tool.Purpose+" "+status);
                    var cell=Columns(link,Star("tool/"+tool.Name,tool.Name,Draw, stars.Contains("tool/"+tool.Name)),GridLength.Auto,Token("SpaceTiny"));
                    cells.Add(cell);
                }
                for(int i=0;i<cells.Count;i++)
                {
                    var cell=cells[i];
                    if(toolsView.Grid) rows.Children.Add(Pair(cell,i+1<cells.Count?cells[++i]:new Grid(),true));
                    else rows.Children.Add(cell);
                }
                rows.Children.Add(Rule());
            }
            if(first==null) rows.Children.Add(Label("No tools found. Try all categories or clear the search.",15));
        }
        bool composingSearch=false;
        search.TextCompositionStarted+=(_,_)=>composingSearch=true;
        search.TextCompositionEnded+=(_,_)=>composingSearch=false;
        search.KeyDown+=(_,e)=>{if(!composingSearch && e.Key==Windows.System.VirtualKey.Enter && first!=null){e.Handled=true;Go(ToolRoute(first.Name));}};
        search.TextChanged+=(_,_)=>Draw();group.SelectionChanged+=(_,_)=>Draw();filter.SelectionChanged+=(_,_)=>Draw();Draw();
    }
    void QuickstartDesk()
    {
        Add(Pair(Heading("Quickstarts"),Quiet("Browse templates",()=>Go("Templates"),"\uE8A5")));
        var writing=Col(Accent("Write and narrate",16));
        var voices=Col(Accent("Record and explore",16));
        writing.Spacing=voices.Spacing=Token("SpaceSmall");
        void Pathway(StackPanel section,string name,string detail,Action run,string glyph)
        {
            var action=Btn(name,run);
            action.Style=Design("QuickstartAction");
            AutomationProperties.SetHelpText(action,detail);
            var copy=Col(Label(name,16,true),Label(detail,14,false,true));
            copy.Spacing=4;
            var inner=Columns(new FontIcon{Glyph=glyph,FontSize=19},copy,new GridLength(1,GridUnitType.Star),12);
            inner.ColumnDefinitions[0].Width=GridLength.Auto;
            action.Content=Columns(inner,new FontIcon{Glyph="\uE76C",FontSize=12},GridLength.Auto);
            section.Children.Add(action);
        }
        string Guidance(string pack,string name)=>Has(pack)?name+" is installed. Write a new script.":"Write now. Review "+name+" before generating.";
        Pathway(writing,"Generate Bengali speech",Guidance("swara","Tiny Swara"),()=>Safe(()=>NewProject(voice:"swara")),"\uE8BD");
        Pathway(writing,"Generate English speech",Guidance("en","LJ Speech"),()=>Safe(()=>NewProject(voice:"en")),"\uE8BD");
        Pathway(writing,"Create a narration","Write or import a document and choose a voice.",()=>Safe(()=>NewProject(type:"Narration")),"\uE70F");
        Pathway(writing,"Create a voiceover","Write a short script for the timeline.",()=>Safe(()=>NewProject(type:"Voiceover")),"\uE768");
        Pathway(writing,"Outline a documentary","Arrange scenes before sending narration to the editor.",()=>Go("Documentary script"),"\uE70F");
        Pathway(writing,"Start an audiobook","Prepare chapters and assign a voice to each.",()=>Go("Audiobooks"),"\uE736");
        Pathway(voices,"Record a personal voice","Check your microphone and recording rights.",()=>{labStep=0;Go("Voice Lab");},"\uE720");
        Pathway(voices,"Import a voice reference","Choose a recording you have permission to use.",()=>Safe(()=>Import(true)),"\uE8E5");
        Pathway(voices,"Transcribe audio",Has("asr")||Has("asr_bn")?"Choose a recording and source language.":"Review Whisper or Bangla Zipformer first.",()=>Go("Tools"),"\uE8D2");
        Pathway(voices,"Explore regional voices","Browse the Bangladesh map. No regional packs yet.",()=>Go("Regional voices"),"\uE774");
        Pathway(voices,"Manage AI models","Check storage, terms and available downloads.",()=>Go("AI models"),"\uE950");
        Add(Split(writing,voices,460),Rule());
        Recipes();
    }
    ScriptStarter? selectedStarter;
    void TemplateDesk()
    {
        var query=SearchField("Search templates or sample text",startersView.Query);
        string[] optionsList=["All categories","Favorites",..ScriptStarter.All.Select(x=>x.Category).Distinct()];
        var filter=CompactChoice("Category",optionsList,startersView.Order);
        var language=CompactChoice("Language",["All languages","Bengali","English"],startersView.Type switch {"Bengali"=>1,"English"=>2,_=>0});
        var rows=Col();rows.Spacing=3;
        var preview=Col();
        Add(Pair(Heading("Templates"),Quiet("Projects",()=>Go("Projects"),"\uE8B7")),
            SearchBar(query,Columns(filter,language,new GridLength(162),8)),Split(rows,preview,Token("TemplatePreviewWidth")));
        void Draw()
        {
            rows.Children.Clear();preview.Children.Clear();
            startersView.Query=query.Text;startersView.Order=filter.SelectedIndex;startersView.Type=(string)language.SelectedItem;
            var match=ScriptStarter.All.Where(t=>(t.Name+" "+t.Text).Contains(query.Text.Trim(),StringComparison.OrdinalIgnoreCase)
                && (language.SelectedIndex==0||startersView.Type==t.Language)
                && (filter.SelectedIndex==0||(filter.SelectedIndex==1?db.Get("starter/"+t.Name)=="yes":t.Category==(string)filter.SelectedItem))).ToArray();
            if(match.Length==0){rows.Children.Add(Label("No matching scripts. Try all categories."));return;}
            var activeStarter=match.FirstOrDefault(t=>t==selectedStarter)??match[0];
            foreach(var t in match)
            {
                var button=Quiet(t.Name,()=>{selectedStarter=t;Draw();if(preview.ActualWidth!=Token("TemplatePreviewWidth")) DispatcherQueue.TryEnqueue(()=>preview.StartBringIntoView());},"\uE8A5");
                button.Style=Design(t==activeStarter?"Current":"Destination");
                rows.Children.Add(Columns(button,Star("starter/"+t.Name,t.Name,Draw),GridLength.Auto));
            }
            var pack=activeStarter.Language=="Bengali"?"swara":"en";
            var sample=Label(activeStarter.Text,19);sample.IsTextSelectionEnabled=true;
            preview.Children.Add(Accent(activeStarter.Category+"   /   "+activeStarter.Language));
            preview.Children.Add(Label(activeStarter.Name,22,true));
            preview.Children.Add(sample);
            preview.Children.Add(Rule());
            preview.Children.Add(Label(activeStarter.Guidance,15));
            preview.Children.Add(Label((pack=="swara"?"Tiny Swara":"LJ Speech")+(Has(pack)?"   ·   Installed":"   ·   Review pack before rendering"),14,false,true));
            preview.Children.Add(Btn("Use template",()=>Safe(()=>NewProject(activeStarter)),"\uE710",true));
            preview.Children.Add(Label("Opens a new editable project. Your current script stays saved.",14,false,true));
        }
        filter.SelectionChanged+=(_,_)=>Draw();language.SelectionChanged+=(_,_)=>Draw();query.TextChanged+=(_,_)=>Draw();Draw();
    }
    void HomeLists()
    {
        var recent=Col(Pair(Label("Recent projects",18,true),Quiet("View all",()=>Go("Projects"),"\uE72A")));
        var docs=Documents.All();
        var linked=docs.SelectMany(p=>p.Takes).ToHashSet();
        var items=db.Items.AsNoTracking().Where(i=>i.Kind!="reference").OrderByDescending(i=>i.Created).Take(16).AsEnumerable()
            .Where(i=>!linked.Contains(i.Id)).Select(i=>new LibraryRow(i.Title,MediaType(i),i.Created,null,i));
        var list=docs.Select(p=>new LibraryRow(p.Name,p.Type,p.Modified,p,null)).Concat(items).OrderByDescending(r=>r.Date).Take(4);
        foreach(var r in list)
        {
            var tile=Quiet(r.Title,()=>{if(r.Document is { } p) Safe(()=>UseProject(p));else Open(r.Media!);},
                r.Type switch {"Story"=>"\uE736","Voiceover"=>"\uE720",_=>r.Document==null?"\uE8D6":"\uE70F"});
            var name=((StackPanel)tile.Content).Children[1] as TextBlock;
            name!.MaxWidth=250;name.MaxLines=1;name.TextTrimming=TextTrimming.CharacterEllipsis;
            recent.Children.Add(Pair(tile,Label(r.Type+"   ·   "+Modified(r.Date),13,false,true)));
        }
        if(recent.Children.Count==1) recent.Children.Add(Quiet("Start with a template",()=>Go("Templates"),"\uE8A5"));
        var favorites=Col(Columns(SectionTitle("Favorite tools"),Quiet("Manage",()=>Go("All tools"),"\uE713"),GridLength.Auto));
        var pin=db.Get("pin");
        if(routes.ContainsKey(pin)) favorites.Children.Add(Quiet(pin,()=>Go(pin),"\uE735"));
        var shortcuts=db.Preferences.AsNoTracking().Where(p=>p.Key.StartsWith("tool/")&&p.Value=="yes").Select(p=>p.Key).ToHashSet();
        foreach(var t in DirectoryTools.Where(t=>shortcuts.Contains("tool/"+t.Name) && t.Name!=pin).Take(5))
            favorites.Children.Add(Quiet(t.Name,()=>Go(ToolRoute(t.Name)),t.Glyph));
        if(favorites.Children.Count==1) favorites.Children.Add(Label("Select a star in All tools to pin a shortcut here.",14,false,true));
        recent.Spacing=favorites.Spacing=Token("SpaceTiny");
        Add(Split(recent,favorites,320));
    }
}
