using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Automation;
using Microsoft.EntityFrameworkCore;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    bool filterForScript, filterBengali, voiceGrid;
    string division = "Sylhet", district = "Sylhet", variety = "";
    int labStep;
    async Task Audition(string id)
    {
        var sample = db.Items.AsNoTracking().Where(x => x.Voice == id && x.Kind == "speech")
            .OrderByDescending(x => x.Created).FirstOrDefault();
        if (sample == null)
        {
            Say("No saved sample for this voice. Generate a take to preview it here.");
            return;
        }
        await Preview(sample);
        if (current?.Id == sample.Id) ToggleAudio();
    }
    Border VoiceMark(LocalVoice voice)
    {
        var art = new Canvas {Width=32,Height=32, IsHitTestVisible=false};
        int index=Array.IndexOf(LocalVoice.Catalog,voice);
        for (int j=0;j<6;j++)
        {
            double y=5+Math.Abs(Math.Sin((index+2)*(j+1)*.58))*22;
            var line=new Border { Style=Design("PositionMarker"), Width=3,Height=y,CornerRadius=new(2),Opacity=.45+.1*j };
            Canvas.SetLeft(line,2+j*5); Canvas.SetTop(line,(32-y)/2);
            art.Children.Add(line);
        }
        return new Border { Style=Design("Identity"), Child=art };
    }
    async Task VoiceDetail(LocalVoice voice)
    {
        var installed=voice.Installed(Has);
        bool terms=voice.Id is "bn" or "auto" && !Noncommercial;
        var use=installed && !terms;
        var status=use ? "Installed on this device" : terms ? "Review the noncommercial terms" : "Voice pack required";
        var info=Col(Columns(Col(Label(voice.Title,21,true),Accent(voice.Language+"   /   "+voice.Model)),VoiceMark(voice),GridLength.Auto),
            Label(status,16,true),Label(voice.Accepts(SignatureSession.Detect(vm.Draft)) ?
            "Matches the current script language." : "The draft needs a different language. You can still select this voice and edit the text."));
        if (voice.Id is "swara" or "swara_m") info.Children.Add(Label(voice.Id=="swara" ? "Female voice" : "Male voice"));
        info.Children.Add(Label(VoiceTerms(voice),14,false,true));
        info.Children.Add(Label("Preview plays your latest saved local take, when available.",14,false,true));
        if (!await Confirm("Voice details",info,use ? "Use voice" : "Review packs","Close")) return;
        if (!use) { Go("AI models"); return; }
        if(Personal(profile)) profile=null;
        vm.Voice=voice.Id; db.Put("voice",voice.Id); Go("Create speech");
    }
    string voiceQuery = "";
    int voiceSort, voiceFilter;
    string VoiceTerms(LocalVoice v) => v.Id=="auto" ? "Piper + MMS · Noncommercial only" :
        health?.Models.FirstOrDefault(m=>m.Id==v.Pack)?.License ?? "Check model terms before use";
    void VoiceBrowser()
    {
        var back = Quiet("Return to editor", () => Go("Create speech"), "\uE72B");
        Add(Pair(Heading("Voice library"), back),
            Row(Quiet("My voices", () => Go("My voices"), "\uE77B"), Quiet("Regional voices", () => Go("Regional voices"), "\uE774"),
                Quiet(ClonePage, () => Go(ClonePage), "\uE720")));
        ProfileRows(true);
        if (filterBengali || filterForScript) { voiceQuery=""; voiceFilter=filterBengali ? 6 : 1; }
        var query = new TextBox { PlaceholderText = "Search voices, languages and terms", Text=voiceQuery };
        var order = Choice("Sort voices",["Recommended","Name A–Z","Installed first","Recently used"],voiceSort);
        order.Header=null;
        AutomationProperties.SetName(query, "Search voices");
        var filters = Choice("", ["All voices","Compatible with script","Installed","Favorites","Recently used","English","Bengali","Pack required"], voiceFilter);
        filters.Header = null; AutomationProperties.SetName(filters,"Filter voices");
        filterBengali = filterForScript = false;
        Button layout = null!;
        var rows = Col();
        var recent = db.Items.AsNoTracking().Where(i=>i.Kind=="speech").OrderByDescending(i=>i.Created)
            .Select(i=>i.Voice).Take(40).ToArray();
        var samples = db.Items.AsNoTracking().Where(i=>i.Kind=="speech").Select(i=>i.Voice).Distinct().ToHashSet();
        var scriptLanguage = SignatureSession.Detect(vm.Draft);
        void RenderList()
        {
            rows.Children.Clear();
            ((FontIcon)((StackPanel)layout.Content).Children[0]).Glyph = voiceGrid ? "\uE8FD" : "\uE80A";
            var label = voiceGrid ? "Show list" : "Show grid";
            AutomationProperties.SetName(layout,label);
            ToolTipService.SetToolTip(layout,label);
            var grid = new Grid { RowSpacing=16, ColumnSpacing=16 };

            voiceQuery=query.Text;
            voiceSort=order.SelectedIndex;
            voiceFilter=filters.SelectedIndex;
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
                bool favorite = db.Get("star-"+v.Id) == "yes";
                var compatible = v.Accepts(scriptLanguage);
                if (!(v.Title+" "+v.Language+" "+v.Model+" "+VoiceTerms(v)).Contains(query.Text.Trim(),StringComparison.OrdinalIgnoreCase)) continue;
                if (!(filters.SelectedIndex switch
                {
                    1 => compatible, 2 => installed, 3 => favorite, 4 => recent.Contains(v.Id),
                    5 => v.Language != "Bengali", 6 => v.Language != "English (US)", 7 => health!=null && !installed, _ => true
                })) continue;
                var use = Btn("Use voice", () =>
                {
                    if(Personal(profile)) profile=null;
                    vm.Voice = v.Id; db.Put("voice",v.Id); Go("Create speech");
                });
                string state = !installed ? health == null ? vm.Status : "Pack required" :
                    v.Id is "bn" or "auto" && !Noncommercial ? "Review terms" :
                    compatible ? "Installed" : "Installed · Different script language";
                var name = Label(v.Title,17,true);
                var identity = Col(name,Label(v.Language+"   /   "+v.Model,14,false,true));
                identity.Spacing = 3;
                identity.Children.Add(Label(v.Id switch { "swara" or "swara_m" => "Apache-2.0 · Data CC BY 4.0", "en"=>"MIT repository · Public domain data", _=>"CC BY-NC 4.0 · Noncommercial only" },13,false,true));
                var details = Columns(VoiceMark(v),identity,new GridLength(1,GridUnitType.Star),14);
                details.ColumnDefinitions[0].Width=GridLength.Auto;
                var status = v.Id==vm.Voice ? "Selected   ·   "+state : state;
                var badge = installed ? Accent(status,13) : Label(status,13,false,true);
                var more = Quiet("",()=>Safe(()=>VoiceDetail(v)),"\uE946","Details for "+v.Title);
                var audition = Quiet("", () => Safe(() => Audition(v.Id)), "\uE768", "Play latest saved sample for "+v.Title);
                audition.IsEnabled = samples.Contains(v.Id);
                var star = Quiet("", () => { db.Put("star-"+v.Id, favorite ? "" : "yes"); RenderList(); },
                    favorite ? "\uE735" : "\uE734", (favorite ? "Remove favorite " : "Favorite ")+v.Title);
                var action = installed && state!="Review terms" ? use : Btn("Review packs", () => BrowseModels(v.Pack));
                AutomationProperties.SetName(action, action.Content + " for " + v.Title);
                if (!compatible && installed)
                    ToolTipService.SetToolTip(use,"Choose this voice and edit the current script to match.");
                var buttons = Row(audition,star,more,action);
                if (voiceGrid) grid.Children.Add(Card(Col(details,badge,buttons)));
                else
                {
                    identity.Children.Add(badge);
                    rows.Children.Add(Split(details,buttons,284)); rows.Children.Add(Rule());
                }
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
            if (rows.Children.Count == 0) rows.Children.Add(Label("No matching voices. Try another filter or review available packs.",16,false,true));
        }
        layout = Quiet("", () => { voiceGrid = !voiceGrid; RenderList(); }, "\uE80A", "Change voice layout");
        Add(Split(query,Columns(Columns(filters,order,new(165)),layout,GridLength.Auto),450), Rule());
        order.SelectionChanged += (_,_) => RenderList();
        query.TextChanged += (_,_) => RenderList();
        filters.SelectionChanged += (_,_) => RenderList();
        Add(rows, Label("Preview uses a saved take from this device. Personal references stay in My voices.",14,false,true));
        RenderList();
    }
    // Only reviewed regional releases belong here. A general language pack is not a regional release.
    static readonly RegionalVoice[] regionalCatalog = [];
    void Lab()
    {
        Add(Pair(Heading("Voice Lab"), Row(Quiet(ClonePage,()=>Go(ClonePage),"\uE720"),Quiet("Regional voices", () => Go("Regional voices"), "\uE774"))));
        var steps = new[] { "Recording", "My recordings", "Datasets", "Training", "Evaluation", "Model versions", "Regional studies" };
        var links = Row();
        for (int i=0;i<steps.Length;i++)
        {
            int k=i;
            var b = Btn(steps[i], () => { labStep = k; Go("Voice Lab"); });
            if (i==labStep) b.Style = Design("Current");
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
                Add(Label("Read a short passage, check the level, then stop to review and save. Keep a separate take for evaluation.",15,false,true));
                Add(Split(Col(Label("Script reader",19,true),prompt,
                    Label("Your practice text stays in this session.",14,false,true)),RecordingDesk(),390));
                break;
            case 1:
                Add(Label("Saved references",20,true));
                var items=db.Items.AsNoTracking().Where(x=>x.Kind=="reference").OrderByDescending(x=>x.Created).Take(30).ToList();
                if (items.Count==0) Add(Label("No saved references yet. Record or import a voice you have permission to use.",16,false,true));
                foreach (var item in items) Add(Pair(Label(item.Title,16,true),Btn("Listen",()=>Safe(async ()=>{
                    await Preview(item); if(current==item) ToggleAudio();
                }))));
                Add(Btn("Manage all references",()=>Go("My voices")));
                break;
            case 2:
                Add(Label("Dataset preparation",20,true),Label("Review recording rights and inspect noise before selecting references. Keep separate evaluation takes.",16),
                    Row(Btn("Dataset manager",()=>Go(DatasetPage)),Btn("Review personal recordings", () => Go("My voices")), Btn("Next: Training",()=>{labStep=3; Go("Voice Lab");})),
                    Label("Regional collection, automatic segmentation and dataset import are unavailable. Use Regional studies to plan annotations.",15,false,true));
                break;
            case 3:
            case 4:
            case 5:
                Add(Label(labStep==3 ? "Personal voice adaptation" : labStep==4 ? "Evaluation" : "Model versions",20,true),
                    Label("Review eligible reference takes, held-out quality checks, saved checkpoints and export in My voices. Regional training is unavailable.",16),
                    Row(Btn("Review references", () => Go("My voices")),Btn(labStep==3?"Next: Evaluation":labStep==4?"Next: Model versions":"Back to recording",()=>{labStep=labStep==5?0:labStep+1; Go("Voice Lab");})),
                    new Expander { Header="Advanced details", Content=Label("Local adaptation is limited to the supported decoder. Listener evaluation and speaker similarity are unverified.") });
                break;
            default: Regional(); break;
        }
    }
    string practice = "";
}
