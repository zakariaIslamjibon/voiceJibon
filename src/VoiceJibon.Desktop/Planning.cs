using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

namespace VoiceJibon;

public sealed class ActionPanel : Panel
{
    public double Gap { get; init; }
    protected override Size MeasureOverride(Size available) => LayoutRows(available.Width, false);
    protected override Size ArrangeOverride(Size final)
    {
        LayoutRows(final.Width, true);
        return final;
    }
    Size LayoutRows(double width, bool arrange)
    {
        double x = 0, y = 0, line = 0, widest = 0;
        foreach (var child in Children)
        {
            if (child.Visibility == Visibility.Collapsed) continue;
            if (!arrange) child.Measure(new Size(width, double.PositiveInfinity));
            var size = child.DesiredSize;
            if (x > 0 && x + size.Width > width)
            {
                x = 0;
                y += line + Gap;
                line = 0;
            }
            if (arrange) child.Arrange(new Rect(x, y, size.Width, size.Height));
            line = Math.Max(line, size.Height);
            widest = Math.Max(widest, x + size.Width);
            x += size.Width + Gap;
        }
        return new Size(widest, y + line);
    }
}

public sealed partial class MainWindow
{
    static ActionPanel Row(params UIElement[] nodes)
    {
        var panel = new ActionPanel { Gap = Token("FieldGap") };
        foreach (var child in nodes) panel.Children.Add(child);
        return panel;
    }

    void DirectoryPage()
    {
        var query = new TextBox { PlaceholderText = "Find a tool by name or task" };
        AutomationProperties.SetName(query, "Filter tools");
        var groups = Choice("Area", ["All areas", "Workspace", "Speech", "Production", "Planning", "System"]);
        query.Header = "Search";
        var results = Col();
        void Refresh()
        {
            results.Children.Clear();
            var matches = Workspaces.Match(query.Text).Where(p => p.Name != "All tools" &&
                (groups.SelectedIndex == 0 || p.Group == groups.SelectedItem as string));
            foreach (var group in matches.GroupBy(p => p.Group))
            {
                results.Children.Add(Label(group.Key == "Planning" ? "Planning only  ·  No generation" : group.Key, 18, true));
                foreach (var p in group)
                    results.Children.Add(Pair(Label(p.Purpose, 14, false, true), Btn(p.Name, () => Go(p.Name), p.Glyph)));
            }
            if (results.Children.Count == 0) results.Children.Add(Label("No matching tools. Clear the search or change the area."));
        }
        query.TextChanged += (_, _) => Refresh();
        groups.SelectionChanged += (_, _) => Refresh();
        Refresh();
        Add(Pair(query, groups, true), results);
    }

    TextBox Notes(string key, string title, string hint = "", bool multiline = false)
    {
        var field = new TextBox
        {
            Header = title, PlaceholderText = hint, Text = plans.Get(key, title), AcceptsReturn = multiline,
            MinHeight = multiline ? 112 : 0, MaxHeight = multiline ? 240 : double.PositiveInfinity,
            TextWrapping = multiline ? TextWrapping.Wrap : TextWrapping.NoWrap
        };
        AutomationProperties.SetName(field, title);
        field.TextChanged += (_, _) => plans.Set(key, title, field.Text);
        return field;
    }

    ComboBox PreferenceChoice(string key, string title, string[] options)
    {
        var choice = Choice(title, options, Math.Max(0, Array.IndexOf(options, plans.Get(key, title))));
        choice.SelectionChanged += (_, _) => plans.Set(key, title, (string)choice.SelectedItem);
        return choice;
    }

    const string SessionNote = "Notes stay in this window until you close the app.";
    static ContentControl Template(string key, object item) => new()
    {
        Content = item, ContentTemplate = (DataTemplate)Application.Current.Resources[key],
        HorizontalContentAlignment = HorizontalAlignment.Stretch, IsTabStop = false
    };

    void BriefEditor(Brief plan)
    {
        ComboBox Option(string name, params string[] choices) => PreferenceChoice(plan.Name, name, choices);
        TextBox Field(string name, string hint) => Notes(plan.Name, name, hint);
        var direction = Option(plan.Option, plan.Choices);
        var subject = Notes(plan.Name, plan.Field, plan.Hint, true);
        var details = Notes(plan.Name, plan.Detail, multiline: true);
        Add(Template("PlanningNotice", plan));
        switch (plan.Name)
        {
            case "Images":
                Add(subject, Pair(direction, Option("Technique", "New image", "Reference study", "Retouch", "Extend edges", "Remove background", "Upscale"), true),
                    Pair(Field("Target dimensions", "Width × height"), Field("Variations", "Number and differences"), true), details);
                break;
            case "Video":
                Add(Pair(direction, Option("Frame", "16:9", "9:16", "1:1", "2.39:1"), true), subject,
                    Pair(Field("Opening frame", "First composition"), Field("Closing frame", "Final composition"), true), details);
                break;
            case "Music":
                Add(Pair(direction, Field("Duration", "Minutes and seconds"), true), subject,
                    Pair(Field("Instruments", "Lead and supporting parts"), Field("Mood", "Tone and energy"), true), details);
                break;
            case "Sound effects":
                Add(subject, Pair(direction, Field("Environment", "Interior, exterior or abstract"), true),
                    Pair(Field("Attack", "Opening sound"), Field("Decay", "Tail or transition to loop"), true), details);
                break;
            case "Avatar and sync":
                Add(direction, subject, Pair(Field("Picture cue", "Scene and time"), Field("Audio cue", "Phrase and time"), true), details);
                break;
            case "Producer":
                Add(Pair(direction, Field("Audience", "Who will hear or see this?"), true), subject, details,
                    Btn("Plan a workflow", () => Go("Flows"), "\uE8AB"));
                break;
            case "Conversation":
                Add(direction, subject, Pair(Field("Allowed topics", "Scope"), Field("Handoff", "When to stop"), true), details);
                break;
            case "Voice design":
                Add(subject, Pair(direction, Field("Pacing", "Pauses and emphasis"), true), details);
                break;
            default:
                Add(Pair(subject, direction, true), details);
                break;
        }
        Add(Pair(Label(SessionNote, 13, false, true), Btn("Browse quickstarts", () => Go("Quickstarts"))));
    }

    void Recipes()
    {
        (string title, string destination, string prompt)[] recipes =
        [
            ("Shelf portrait", "Images", "Describe one product, a backdrop and a key light."),
            ("Catalog series", "Images", "List each product angle and the framing shared across the set."),
            ("In everyday use", "Images", "Place the object in a specific daily routine."),
            ("Lookbook", "Images", "Plan an outfit, pose and studio lighting with a fictional model."),
            ("Color study", "Images", "Describe a mood board with a palette, textures and references."),
            ("Consistent edits", "Images", "List the adjustments to apply across an image set."),
            ("Brand proof", "Images", "Describe how an original mark sits on a package."),
            ("Storefront", "Images", "Plan a hero image and matching detail views for a listing."),
            ("Thirty seconds", "Producer", "Introduce a problem, a product demonstration and a call to action."),
            ("Opening theme", "Music", "Plan a podcast introduction with space for the host."),
            ("Narrator brief", "Producer", "Map each voiceover line to its delivery and scene."),
            ("Caption pass", "Producer", "Identify the audience, language, line limits and timing review."),
            ("Score a scene", "Music", "List scene changes and matching musical cues."),
            ("Second language", "Avatar and sync", "Outline target speech and sync checkpoints."),
            ("New cast", "Voice design", "Describe a new fictional voice for a character."),
            ("Orbit shot", "Video", "Describe a camera arc around the subject and its end frame."),
            ("Beyond the frame", "Images", "Specify the edges to extend and the surrounding environment.")
        ];
        Add(Label("Start a session brief. These recipes do not generate media. Existing notes are kept.", 14, false, true));
        var pick = Choice("Recipe", recipes.Select(r => r.title).ToArray());
        var preview = Col();
        void Show()
        {
            var recipe = recipes[pick.SelectedIndex];
            var plan = Workspaces.Plans.Single(p => p.Name == recipe.destination);
            preview.Children.Clear();
            preview.Children.Add(Label(plan.Name, 18, true));
            preview.Children.Add(Label(recipe.prompt));
            preview.Children.Add(Btn("Add to brief", () =>
            {
                var existing = plans.Get(plan.Name, plan.Field);
                plans.Set(plan.Name, plan.Field, existing.Length == 0 ? recipe.prompt : existing + "\n" + recipe.prompt);
                Go(plan.Name);
            }, "\uE710", true));
        }
        pick.SelectionChanged += (_, _) => Show();
        Show();
        Add(pick, Card(preview), Label("Local tools", 18, true),
            Row(Btn("Create narration", () => Go("Create speech")), Btn("Edit captions", () => Go("Caption review")), Btn("Mix audio", () => Go("Timeline"))));
    }

    void Regional()
    {
        const string key = "Regional voices";
        Add(Label("Bangladesh  ·  Study planning", 18, true),
            Label("No regional voice packs are available. Use nonidentifying notes only. " + SessionNote, 14, false, true));
        var division = PreferenceChoice(key, "Division", Workspaces.Divisions);
        var filters = Col();
        var detail = Col();
        void Section(string title, UIElement content) =>
            detail.Children.Add(new Expander { Header = title, HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Stretch, Content = content });
        void Study(string area)
        {
            detail.Children.Clear();
            detail.Children.Add(Notes(area, "Locality or subregion"));
            detail.Children.Add(Notes(area, "Speech varieties", "One per line, including variants across district boundaries", true));
            var age = PreferenceChoice(area, "Participant group", ["Unspecified", "Under 18", "Adult"]);
            var consent = Label("", 14, true);
            void Safeguard() => consent.Text = age.SelectedIndex == 2
                ? "Document permission, purpose, retention and withdrawal before any collection."
                : "Do not collect recordings. Resolve age and require guardian authorization, participant assent and additional privacy review for minors.";
            age.SelectionChanged += (_, _) => Safeguard();
            Safeguard();
            Section("Registration and consent", Col(age, consent, Label("Registration and capture are unavailable here. Never enter speaker names or consent records.")));
            Section("Recording and dataset review", Col(Label("Plan prompts, noise checks, clipping review, training rights and duplicate detection. Dataset import is unavailable."),
                Notes(area, "Dataset version and validation plan", multiline: true)));
            Section("Language annotation", Col(Notes(area, "Example transcript and corrections", multiline: true),
                Notes(area, "Phonetic notes and pronunciation rules"), Notes(area, "Segment boundaries and language changes")));
            Section("Training and evaluation", Col(Label("Training, GPU monitoring, checkpoint comparison and model export are unavailable for regional studies."),
                Notes(area, "Split, configuration and version plan", multiline: true),
                Notes(area, "Native listener review and comparison criteria", multiline: true)));
        }
        void Show()
        {
            filters.Children.Clear();
            string region = (string)division.SelectedItem;
            var district = PreferenceChoice(key + region, "District", ["Across districts", .. Workspaces.Districts[region]]);
            void SelectDistrict() => Study($"Study {region} / {district.SelectedItem}");
            district.SelectionChanged += (_, _) => SelectDistrict();
            filters.Children.Add(district);
            SelectDistrict();
        }
        division.SelectionChanged += (_, _) => Show();
        Show();
        Add(Pair(division, filters, true), detail);
    }

    void FlowEditor()
    {
        Add(Label("Plan a sequence  ·  Execution unavailable", 17, true),
            Label("Each output determines the next input. This plan stays in memory until exit.", 14, false, true));
        var steps = plans.Steps;
        var sequence = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Token("FieldGap") };
        var surface = new ScrollViewer
        {
            Content = sequence, HorizontalScrollMode = ScrollMode.Enabled,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, ZoomMode = ZoomMode.Enabled,
            MinZoomFactor = .5f, MaxZoomFactor = 2f, MinHeight = 120
        };
        AutomationProperties.SetName(surface, "Workflow steps");
        var zoom = new Slider { Header = "Canvas zoom", Minimum = .5, Maximum = 2, StepFrequency = .1, Value = 1 };
        zoom.ValueChanged += (_, e) => surface.ChangeView(null, null, (float)e.NewValue, true);
        surface.ViewChanged += (_, e) =>
        {
            if (!e.IsIntermediate && Math.Abs(surface.ZoomFactor - zoom.Value) > .01) zoom.Value = surface.ZoomFactor;
        };
        var controls = Col();
        void Refresh()
        {
            sequence.Children.Clear(); controls.Children.Clear();
            var next = FlowStep.Next(steps);
            if (steps.Count == 0)
                sequence.Children.Add(Col(Label("No steps yet", 17, true), Label("Add a script or audio input.", 14, false, true)));
            zoom.IsEnabled = steps.Count > 0;
            for (int i = 0; i < steps.Count; i++)
            {
                var step = steps[i];
                if (i > 0) sequence.Children.Add(new FontIcon { Glyph = "\uE72A", FontSize = Token("IconSize") });
                var node = Template("FlowNode", step);
                AutomationProperties.SetName(node, $"Step {i + 1}, {step.Name}, {step.Input} to {step.Output}");
                sequence.Children.Add(node);
            }
            if (next.Length > 0)
            {
                var choice = Choice("Compatible step", next.Select(s => s.Name).ToArray());
                controls.Children.Add(Pair(choice, Btn("Add step", () => { steps.Add(next[choice.SelectedIndex]); Refresh();
                    surface.UpdateLayout(); surface.ChangeView(surface.ScrollableWidth, null, null, true); }, "\uE710", true)));
            }
            else controls.Children.Add(Label("The plan ends with a file. No file has been written."));
            if (steps.Count != 0) controls.Children.Add(Btn("Undo last step", () => { steps.RemoveAt(steps.Count - 1); Refresh(); }));
        }
        Refresh();
        Add(controls, new Border { Style = Design("Workbench"), Child = surface }, zoom);
    }

    void Integrations()
    {
        Add(Card(Col(Label("Local engine", 18, true), Label(vm.Status),
                Label("The desktop client uses an authenticated loopback session. Access ends with this session. No credentials are shown."))),
            Label("Developer tools", 18, true),
            Label("The source repository includes a Python client and command line examples for speech jobs. See docs/Python.md for setup."),
            Label("Unavailable", 18, true),
            Label("Persistent API keys, plug-ins, MCP, shared workspaces and hosted integrations are unavailable."),
            Btn("Review local settings", () => Go("Settings")));
    }
}
