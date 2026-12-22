using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Automation;
using Microsoft.EntityFrameworkCore;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    bool filterForScript, filterBengali, voiceGrid;
    string division = "Dhaka", district = "All districts", variety = "";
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
    void VoiceBrowser()
    {
        var back = Quiet("Return to editor", () => Go("Create speech"), "\uE72B");
        Add(Pair(Heading("Voice library"), back),
            Row(Quiet("My voices", () => Go("My voices"), "\uE77B"), Quiet("Regional voices", () => Go("Regional voices"), "\uE774"),
                Quiet("Create a voice", () => Go("Voice Lab"), "\uE720")));
        var query = new TextBox { PlaceholderText = "Search voices and models" };
        AutomationProperties.SetName(query, "Search voices");
        var filters = Choice("", ["All voices","Compatible with script","Installed","Favorites","Recently used","English","Bengali"], filterBengali ? 6 : filterForScript ? 1 : 0);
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

            foreach (var v in LocalVoice.Catalog.OrderBy(v => filters.SelectedIndex == 4 ? Array.IndexOf(recent,v.Id) : 0))
            {
                bool installed = v.Installed(Has);
                bool favorite = db.Get("star-"+v.Id) == "yes";
                var compatible = v.Accepts(scriptLanguage);
                if (!(v.Title+" "+v.Language+" "+v.Model).Contains(query.Text.Trim(),StringComparison.OrdinalIgnoreCase)) continue;
                if (!(filters.SelectedIndex switch
                {
                    1 => compatible, 2 => installed, 3 => favorite, 4 => recent.Contains(v.Id),
                    5 => v.Language != "Bengali", 6 => v.Language != "English (US)", _ => true
                })) continue;
                var use = Btn("Use voice", () =>
                {
                    vm.Voice = v.Id; db.Put("voice",v.Id); Go("Create speech");
                });
                string state = !installed ? health == null ? vm.Status : "Pack required" :
                    v.Id is "bn" or "auto" && !Noncommercial ? "Review terms" :
                    compatible ? "Installed" : "Installed · Different script language";
                var details = Col(Label(v.Title,18,true), Label(v.Language+"    /    "+v.Model+"    ·    "+state,14,false,true));
                details.Spacing = 5;
                var audition = Quiet("", () => Safe(() => Audition(v.Id)), "\uE768", "Play latest saved sample for "+v.Title);
                audition.IsEnabled = samples.Contains(v.Id);
                var star = Quiet("", () => { db.Put("star-"+v.Id, favorite ? "" : "yes"); RenderList(); },
                    favorite ? "\uE735" : "\uE734", (favorite ? "Remove favorite " : "Favorite ")+v.Title);
                var action = installed && state!="Review terms" ? use : Btn("Review packs", () => Go("AI models"));
                AutomationProperties.SetName(action, action.Content + " for " + v.Title);
                var buttons = Row(audition,star,action);
                if (voiceGrid) grid.Children.Add(Card(Col(details,buttons)));
                else { rows.Children.Add(Pair(details,buttons)); rows.Children.Add(Rule()); }
            }
            if (grid.Children.Count > 0)
            {
                int previous = 0;
                void Arrange(double width)
                {
                    int columns = Math.Clamp((int)(width/340),1,3);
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
        Add(Columns(Pair(query,filters,true),layout,GridLength.Auto), Rule());
        query.TextChanged += (_,_) => RenderList();
        filters.SelectionChanged += (_,_) => RenderList();
        Add(rows, Label("Preview uses a saved take from this device. Personal references stay in My voices.",14,false,true));
        RenderList();
    }
    // Only reviewed regional releases belong here. A general language pack is not a regional release.
    static readonly RegionalVoice[] regionalCatalog = [];
    void RegionDesk()
    {
        Add(Pair(Heading("Regional voices"), Quiet("Voice Lab", () => Go("Voice Lab"), "\uE9D9")),
            Label("Bangladesh",21,true), Label("8 divisions    /    64 districts",15,false,true),Rule());
        var div = Choice("Division", Workspaces.Divisions, Array.IndexOf(Workspaces.Divisions,division));
        var place = Choice("District",[]);
        void SetDistricts()
        {
            string[] places = ["All districts", ..Workspaces.Districts[division]];
            place.ItemsSource = places;
            place.SelectedIndex = Math.Max(0, Array.IndexOf(places,district));
        }
        SetDistricts();
        var results = Col();
        void Filter()
        {
            results.Children.Clear();
            foreach (var entry in regionalCatalog.Where(v => v.Matches(division,district,variety)))
            {
                var available = entry.Available(Has);
                results.Children.Add(Label(entry.Variety,17,true));
                results.Children.Add(Label(available ? "Installed" : entry.InResearch ? "Research in progress" : "Model unavailable"));
                if (!available) continue;
                var id = entry.Narrator!;
                results.Children.Add(Row(Btn("Preview", () => Safe(() => Audition(id))), Btn("Use voice", () =>
                {
                    vm.Voice = id; db.Put("voice",id); Go("Create speech");
                })));
            }
            if (results.Children.Count == 0) results.Children.Add(Label("No validated regional voices yet.",17));
        }
        Filter();
        div.SelectionChanged += (_,_) => { division = (string)div.SelectedItem; district = "All districts"; SetDistricts(); Filter(); };
        place.SelectionChanged += (_,_) => { if (place.SelectedItem is string value) district = value; Filter(); };
        var speech = new TextBox { Header = "Language variety", Text = variety, PlaceholderText = "Search across districts" };
        speech.TextChanged += (_,_) => { variety = speech.Text; Filter(); };
        var left = Col(div,place,speech,Label("A speech variety can span more than one district.",14,false,true));
        var right = Col(Label("Available voices",19,true), results,
            Label("Local Bengali voice packs are separate from regional voices.",15,false,true),
            Quiet("Find Bengali voices", () => { filterBengali = true; Go("Voice library"); }, "\uE721"),
            Quiet("Return to editor", () => Go("Create speech"), "\uE72B"));
        Add(Split(left,right,388));
    }
    void Lab()
    {
        Add(Pair(Heading("Voice Lab"), Quiet("Regional voices", () => Go("Regional voices"), "\uE774")));
        var steps = new[] { "Recording", "Datasets", "Training", "Evaluation", "Regional studies" };
        var links = Row();
        for (int i=0;i<steps.Length;i++)
        {
            int k=i;
            var b = Btn(steps[i], () => { labStep = k; Go("Voice Lab"); });
            if (i==labStep) b.Style = Design("Current");
            links.Children.Add(b);
        }
        Add(links,Rule());
        switch (labStep)
        {
            case 0:
                var prompt = new TextBox { Header = "Practice script", AcceptsReturn=true, TextWrapping=TextWrapping.Wrap,
                    MinHeight=158, FontSize=19, Text=practice, PlaceholderText="Write a line to read aloud." };
                prompt.TextChanged += (_,_) => practice = prompt.Text;
                var guidance = Col(Label("Before you record",19,true),Label("1    Confirm recording rights",16,true),
                    Label("Use your own voice or get explicit permission. Recordings stay on this device.",15,false,true),
                    Label("2    Prepare a quiet space",16,true), Label("Speak clearly without music. Check the recording before saving.",15,false,true),
                    Label("3    Review your reference",16,true),Quiet("My voices", () => Go("My voices"), "\uE77B"));
                Add(Split(Col(Label("Personal recording",20,true),prompt,
                    Row(RecordButton(true),Btn("Import reference", () => Safe(() => Import(true)), "\uE8E5")),
                    Label("A practice script is kept only for this session.",14,false,true)),guidance,346));
                break;
            case 1:
                Add(Label("Dataset preparation",20,true),Label("Review recording rights and inspect noise before selecting references. Keep separate evaluation takes.",16),
                    Btn("Review personal recordings", () => Go("My voices")),
                    Label("Regional collection, automatic segmentation and dataset import are unavailable. Use Regional studies to plan annotations.",15,false,true));
                break;
            case 2:
            case 3:
                Add(Label(labStep==2 ? "Personal voice adaptation" : "Evaluation and versions",20,true),
                    Label("Review eligible reference takes, held-out quality checks, saved checkpoints and export in My voices. Regional training is unavailable.",16),
                    Btn("Review references", () => Go("My voices")),
                    new Expander { Header="Advanced details", Content=Label("Local adaptation is limited to the supported decoder. Listener evaluation and speaker similarity are unverified.") });
                break;
            default: Regional(); break;
        }
    }
    string practice = "";
}
