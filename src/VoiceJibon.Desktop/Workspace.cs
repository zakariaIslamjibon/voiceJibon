using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Media;
using Windows.Storage.Pickers;
using NAudio.Wave;
using System.Diagnostics;
using Microsoft.EntityFrameworkCore;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    string? profile;
    string names(string voice) => voice switch { "swara" => "Swara F · Bengali", "swara_m" => "Swara M · Bengali", "bn" => "Bengali", "auto" => "Auto", "en" => "English (US)", _ => voice };
    bool Has(string key) => health?.Models.Any(x => x.Id == key && x.Installed) == true;
    bool Noncommercial => db.Get("nc") == "yes";
    static StackPanel Col(params UIElement[] nodes) => Group(Orientation.Vertical, nodes);
    static StackPanel Group(Orientation o, UIElement[] nodes)
    {
        var p = new StackPanel { Orientation = o, Spacing = Token("FieldGap") };
        foreach (var n in nodes) p.Children.Add(n);
        return p;
    }
    Grid Pair(FrameworkElement a, FrameworkElement b, bool equal = false)
    {
        var g = new Grid { ColumnSpacing = Token("ColumnGap") };
        g.ColumnDefinitions.Add(new());
        g.ColumnDefinitions.Add(new() { Width = equal ? new GridLength(1, GridUnitType.Star) : GridLength.Auto });
        g.RowDefinitions.Add(new() { Height = GridLength.Auto });
        g.RowDefinitions.Add(new() { Height = GridLength.Auto });
        Grid.SetColumn(b, 1); g.Children.Add(a); g.Children.Add(b);
        g.SizeChanged += (_, e) =>
        {
            bool stack = e.NewSize.Width < (equal ? 490 : 460);
            if (stack == (Grid.GetRow(b) == 1)) return;
            Grid.SetColumnSpan(a, stack ? 2 : 1);
            Grid.SetColumnSpan(b, stack ? 2 : 1);
            Grid.SetColumn(b, stack ? 0 : 1); Grid.SetRow(b, stack ? 1 : 0);
            g.RowSpacing = stack ? Token("FieldGap") : 0;
        };
        return g;
    }
    Border Card(UIElement child) => new() { Style = (Style)Application.Current.Resources["Panel"], Child = child };
    void Add(params UIElement[] nodes) { foreach (var n in nodes) Body.Children.Add(n); }
    ComboBox Choice(string title, string[] choices, int index = 0)
    {
        var b = new ComboBox { Header = title, ItemsSource = choices, SelectedIndex = index, HorizontalAlignment = HorizontalAlignment.Stretch };
        AutomationProperties.SetName(b, title);
        return b;
    }
    async Task<bool> Confirm(string title, object content, string action, string close = "Cancel")
    {
        var dialog = new ContentDialog { Title = title, Content = content is string message ? Label(message) : content, PrimaryButtonText = action, CloseButtonText = close, XamlRoot = Root.XamlRoot, RequestedTheme = Root.RequestedTheme };
        return await ShowDialog(dialog) == ContentDialogResult.Primary;
    }
    async void Safe(Func<Task> run)
    {
        try { await run(); }
        catch (OperationCanceledException) { Say("Cancelled."); }
        catch (Exception ex) { Report(ex); }
    }
    async Task<string> Run(string caption, object payload, Action<Ticket>? finished = null, Action<Ticket>? update = null)
    {
        if (active != null) throw new IOException("Wait for the current job or cancel it first.");
        Note.IsOpen = false;
        using var token = new CancellationTokenSource();
        active = token; TaskLabel.Text = caption; refreshNarrator?.Invoke(); Job.Visibility = Visibility.Visible;
        Progress.Value = 0; Stage.Text = caption;
        try
        {
            return await api.Run(payload, j => { if (health != null && j.Acceleration != null) health = health with { Acceleration = j.Acceleration }; update?.Invoke(j); if (j.State == "done") finished?.Invoke(j); Stage.Text = $"{caption}   {j.Progress}%" + (j.Metrics?.LastOrDefault() is Metric m ? $"   ·   Epoch {m.Epoch}   ·   Loss {m.Loss:F4}   ·   Validation {m.Validation:F4}" : ""); Progress.Value = j.Progress; }, token.Token);
        }
        finally { Job.Visibility = Visibility.Collapsed; active = null; TaskLabel.Text = "Tasks"; refreshNarrator?.Invoke(); }
    }
    partial void Render(string name)
    {
        switch (name)
        {
            case "Home": Home(); break;
            case "Create speech": Editor(); break;
            case "AI models": Models(); break;
            case "Settings": Settings(); break;
            case "Projects": Projects(false); break;
            case "My voices": Voices(); break;
            case "Studio": Studio(); break;
            case "Audiobooks": Book(); break;
            case "Timeline": Timeline(); break;
            case "Tools": Tools(); break;
            case "Caption review": Transcription(); break;
            case "All tools": DirectoryPage(); break;
            case "Quickstarts": Recipes(); break;
            case "Regional voices": Regional(); break;
            case "Flows": FlowEditor(); break;
            case "Integrations": Integrations(); break;
            default: BriefEditor(Workspaces.Plans.Single(p => p.Name == name)); break;
        }
    }
    void Home()
    {
        var status = health == null ? vm.Status :
            $"{health.Models.Count(m => m.Installed)} of {health.Models.Length} packs installed";
        var setup = !Has("en") && !Has("bn") && !Has("swara");
        var model = Col(Label("Local models", 18, true), Label(status, 14, false, true),
            Label(setup ? "Choose Tiny Swara for Bengali or LJ Speech for English." : "Review installed voices, licenses and processing options."),
            Btn(setup ? "Choose models" : "Manage models", () => Go("AI models"), "\uE950"));
        var speech = Col(Label("Narration", 18, true), Label(vm.Draft.Length == 0 ? "No saved draft" : $"{vm.Draft.Length:N0} characters saved", 14, false, true),
            Label("Write a script or bring in a document to hear it read aloud."),
            Btn(vm.Draft.Length == 0 ? "Create speech" : "Continue draft", () => Go("Create speech"), "\uE768", true));
        Add(Pair(Card(speech), Card(model), true));
        var quick = Row(Btn("Audio studio", () => Go("Studio"), "\uE8D6"),
            Btn("Clone my voice", () => Go("My voices"), "\uE720"), Btn("Audio tools", () => Go("Tools"), "\uE90F"));
        if (db.Get("pin") is { Length: > 0 } pin && routes.ContainsKey(pin)) quick.Children.Add(Btn(pin, () => Go(pin), "\uE735"));
        Add(quick, Pair(Label("Recent projects", 18, true), Btn("View all", () => Go("Projects"))));
        Projects(true);
    }
    void Projects(bool recent)
    {
        var items = db.Items.AsNoTracking().Where(x => x.Kind != "reference").OrderByDescending(x => x.Created);
        var list = recent ? items.Take(4).ToArray() : items.ToArray();
        if (list.Length == 0)
        {
            Add(Card(Pair(Col(Label("No projects yet", 16, true), Label("Generated speech, imports and edits will appear here.", 14, false, true)), Btn("Import audio", () => Safe(() => Import(false)), "\uE8E5")))); return;
        }
        if (recent)
        {
            foreach (var i in list) Add(Entry(i, true));
            return;
        }
        var search = new TextBox { Header = "Search projects", PlaceholderText = "Filter by title" };
        var kinds = Choice("Type", ["All audio", .. list.Select(i => i.Kind).Distinct().Order()]);
        var results = Col();
        var shown = 0;
        Item[] matches = [];
        Button more = null!;
        void Append()
        {
            foreach (var i in matches.Skip(shown).Take(20)) { results.Children.Add(Entry(i)); shown++; }
            more.Visibility = shown < matches.Length ? Visibility.Visible : Visibility.Collapsed;
        }
        more = Btn("Show more", Append);
        void Filter()
        {
            results.Children.Clear(); shown = 0;
            matches = list.Where(i => (kinds.SelectedIndex == 0 || i.Kind == kinds.SelectedItem as string)
                && i.Title.Contains(search.Text.Trim(), StringComparison.OrdinalIgnoreCase)).ToArray();
            results.Children.Add(Label(matches.Length == 0 ? "No matching projects. Try another title or type." :
                matches.Length == 1 ? "1 result" : $"{matches.Length:N0} results  ·  Newest first", 13, false, true));
            Append();
        }
        search.TextChanged += (_, _) => Filter(); kinds.SelectionChanged += (_, _) => Filter();
        Filter();
        Add(Pair(search, kinds, true), results, more);
    }
    Border Entry(Item i, bool recent = false)
    {
        var actions = Row(Btn("Open", () => Open(i)));
        if (!recent)
        {
            actions.Children.Add(Btn("Rename", () => Safe(async () =>
            {
                var name = new TextBox { Text = i.Title, Header = "Name" };
                if (await Confirm("Rename", name, "Save") && !string.IsNullOrWhiteSpace(name.Text))
                {
                    var saved = db.Items.Find(i.Id)!; saved.Title = name.Text.Trim(); db.SaveChanges(); Go(page);
                }
            })));
            actions.Children.Add(Btn("Delete", () => Safe(async () =>
            {
                if (await Confirm("Delete local copy?", i.Title, "Delete"))
                {
                    if (current?.Id == i.Id) ClearPlayer();
                    if (profile == i.Id) profile = null;
                    if (active != null) throw new IOException("Wait for the current job before deleting.");
                    var checkpoint = new CheckpointHistory(i, db);
                    File.Delete(i.FileName); File.Delete(checkpoint.Active); File.Delete(checkpoint.Previous);
                    File.Delete(checkpoint.History);
                    foreach (var prefix in new[] { "take-", "captions-", "trained-", "loss-", "takes-", "legacy-" }) if (db.Preferences.Find(prefix + i.Id) is Preference p) db.Preferences.Remove(p);
                    db.Items.Remove(db.Items.Find(i.Id)!); db.SaveChanges(); Go(page);
                }
            })));
        }
        var label = Label(i.Title, 15, true); label.MaxLines = 1; label.TextTrimming = TextTrimming.CharacterEllipsis;
        var c = Card(Pair(Col(label, Label($"{i.Kind}   ·   {names(i.Voice)}   ·   {i.Created.ToLocalTime():MMM d, HH:mm}", 12, false, true)), actions));
        c.Padding = new(17, 13, 17, 13);
        return c;
    }
    partial void Open(Item i)
    {
        Safe(async () =>
        {
            if (i.Kind == "reference") { profile = i.Id; Go("Create speech"); }
            else if (i.Script.Length > 0) { if (!await OpenDraft(i)) return; }
            else Go("Studio");
            await Preview(i);
            if (page == "Studio") Go(page);
        });
    }
    Task<bool> ReviewPack(ModelInfo m) =>
        Confirm("Review voice pack", $"{m.Name}\n{m.License}\n{m.Mb} MB · Download to this device?", "Download");
    void Models()
    {
        Add(Row(Quiet("Return to editor", () => Go("Create speech"), "\uE72B"),
            Quiet("Open voice library", () => Go("Voice library"), "\uE720")));
        Add(Pair(Label(health?.Device ?? "Local engine unavailable", 14, false, true), Btn("Refresh", () => Safe(Check), "\uE72C")));
        if (health == null) return;
        Add(Label("Speech runs on this PC. Downloads come from Hugging Face and are checked against pinned SHA-256 hashes.", 14, false, true));
        foreach (var m in health.Models.OrderBy(m => m.Id == "en" ? 0 : 1))
        {
            var action = m.Installed ? "remove" : "install";
            var actions = Row();
            if (m.Installed) actions.Children.Add(Btn("Unload", () => Safe(async () => { await Run("Unloading", new { action = "unload", voice = m.Id }); Say("Model unloaded."); })));
            var manage = Btn(m.Installed ? "Remove" : "Download", () => Safe(async () =>
            {
                if (m.Id == "bn" && !Noncommercial && !m.Installed) throw new IOException("Confirm noncommercial use first.");
                if (!m.Installed && !await ReviewPack(m)) return;
                if (m.Installed && !await Confirm("Remove model?", m.Name, "Remove")) return;
                await Run(m.Installed ? "Removing" : "Downloading", new { action, voice = m.Id, noncommercial = Noncommercial });
                await Check();
                if (action == "install") Say("Pack installed. Choose a voice in the voice library.");
            }), null, !m.Installed);
            manage.IsEnabled = m.Id != "bn" || m.Installed || Noncommercial;
            actions.Children.Add(manage);
            Add(Card(Pair(Col(Label(m.Name, 17, true), Label(m.License, 13, false, true), Label($"{m.Mb} MB     ·     {(m.Installed ? "Verified" : "Available")}", 13)), actions)));
            if (m.Id == "bn")
            {
                var consent = new CheckBox { Content = "I will use MMS for noncommercial purposes only", IsChecked = Noncommercial };
                consent.Click += (_, _) =>
                {
                    db.Put("nc", consent.IsChecked == true ? "yes" : "no");
                    manage.IsEnabled = m.Installed || Noncommercial;
                };
                Add(consent);
            }
        }
        Add(Btn("Open offline model folder", () => Folder("models"), "\uE8B7"));
    }
    void Folder(string sub) => Process.Start(new ProcessStartInfo(Path.Combine(App.Root, sub)) { UseShellExecute = true });
    void Settings()
    {
        var theme = Choice("Appearance", ["System", "Light", "Dark"], (int)Root.RequestedTheme);
        theme.SelectionChanged += (_, _) => { Root.RequestedTheme = (ElementTheme)theme.SelectedIndex; db.Put("theme", Root.RequestedTheme.ToString()); Go(page); };
        var options = new[] { "None", "Create speech", "My voices", "AI models", "Projects" };
        var pin = Choice("Pin to Home", options, Math.Max(0, Array.IndexOf(options, db.Get("pin"))));
        pin.SelectionChanged += (_, _) => db.Put("pin", pin.SelectedIndex == 0 ? "" : (string)pin.SelectedItem);
        var device = Choice("Processing preference", ["CPU", "Prefer GPU with CPU fallback"], api.PreferGpu ? 1 : 0);
        var status = health?.Acceleration;
        var state = status == null ? "Engine status unavailable" :
            !status.Requested ? "CPU selected" :
            (status.DirectML ? "DirectML available" : "DirectML unavailable or failed  ·  using CPU") +
            (status.CudaInstalled ? "   ·   CUDA runtime installed" : "   ·   CPU training") +
            $"\nLast ONNX session: {status.Last}   ·   Last training device: {status.Training}";
        var apply = Btn("Apply and refresh", () => Safe(async () =>
        {
            if (active != null) throw new IOException("Wait for the active job to finish.");
            var useGpu = device.SelectedIndex == 1;
            await api.Configure(useGpu);
            gpuInfo = await Hardware.Detect();
            await Check();
            if (health == null && useGpu)
            {
                await api.Configure(false);
                await Check();
                db.Put("compute", "cpu");
                throw new IOException("GPU initialization failed. Returned to CPU mode.");
            }
            db.Put("compute", useGpu ? "gpu" : "cpu");
            Say(useGpu ? "GPU preference applied. Check hardware status for availability." : "CPU mode selected.");
        }));
        Add(Pair(theme, pin, true), Card(Col(Label("Hardware", 18, true), Label(health?.Device ?? "Checking…"), Label(gpuInfo, 14, false, true),
            device, Label(state, 14, true), Label("DirectML can accelerate narration and OpenVoice. CUDA weight updates require the optional runtime. Transcription stays on CPU. Changing devices unloads cached models.", 13, false, true), apply)),
            Card(Col(Label("Privacy and storage", 18, true), Label("Recordings, drafts and history stay on this device. Model downloads are optional. No telemetry.", 14, false, true), Row(Btn("Open data folder", () => Folder("")), Btn("Export diagnostics", () => Safe(Diagnostics))))),
            Label("Pronunciation dictionary", 17, true));
        var dict = new TextBox { Header = "Replacement rules", AcceptsReturn = true, Height = 90, PlaceholderText = "One replacement per line, e.g. VJ=voice Jibon", Text = db.Get("dict") };
        dict.LostFocus += (_, _) => db.Put("dict", dict.Text);
        var previews = new CheckBox { Content = "Include preview releases", IsChecked = true };
        var check = Btn("Check GitHub releases", () => Safe(async () =>
        {
            var notes = await ReleaseFeed.Check(previews.IsChecked == true);
            if (await Confirm("Published versions", new ScrollViewer { MaxHeight = 360, Content = Label(notes) }, "View releases"))
                Process.Start(new ProcessStartInfo(ReleaseFeed.Project + "/releases") { UseShellExecute = true });
        }));
        Add(dict, Card(Col(Label("Updates", 17, true), Label("Only connects to GitHub when you check. Review the release notes before updating.", 13, false, true), Row(previews, check))), Label("voiceJibon   /   0.2.1", 20, true), Label("Your Voice. Your Freedom.\nCreated by Zakaria Islam Jibon", 14, false, true));
    }
    void Editor()
    {
        var editor = new TextBox { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 206, MaxHeight = 360, Padding = new(18), FontSize = 18, Text = vm.Draft, PlaceholderText = "Write or paste your script here…" };
        AutomationProperties.SetName(editor, "Script");
        var count = Label($"{editor.Text.Length:N0} characters", 13, false, true);
        editor.TextChanged += (_, _) => { vm.Draft = editor.Text; count.Text = $"{vm.Draft.Length:N0} characters"; save.Stop(); save.Start(); };
        var types = new[] { "en", "bn", "auto", "swara", "swara_m" };
        var lang = Choice("Narrator", ["LJ Speech  ·  English", "MMS  ·  Bengali  (noncommercial)", "Auto  ·  English + Bengali", "Tiny Swara  ·  Bengali female", "Tiny Swara  ·  Bengali male"], Math.Max(0, Array.IndexOf(types, vm.Voice)));
        var refs = db.Items.Where(x => x.Kind == "reference").OrderByDescending(x => x.Created).ToArray();
        var timbre = Choice("Voice profile", new[] { "Original voice" }.Concat(refs.Select(i => i.Title)).ToArray(), Array.FindIndex(refs, i => i.Id == profile) + 1);
        timbre.SelectionChanged += (_, _) => profile = timbre.SelectedIndex == 0 ? null : refs[timbre.SelectedIndex - 1].Id;
        var speed = new Slider { Header = "Speaking speed", Minimum = .6, Maximum = 1.6, StepFrequency = .05, Value = vm.Speed };
        speed.ValueChanged += (_, e) => vm.Speed = e.NewValue;
        var gap = new Slider { Header = "Sentence pause (ms)", Minimum = 0, Maximum = 2000, StepFrequency = 50, Value = pause };
        gap.ValueChanged += (_, e) => pause = (int)e.NewValue;
        var note = Label("", 13, false, true);
        var generate = Btn("Generate speech", () => Safe(() => Speak(vm.Draft, profile)), "\uE768", true);
        var selection = Btn("Render selection", () => Safe(() => Speak(editor.SelectedText, profile)));
        var batch = Btn("Render paragraphs separately", () => Safe(Batch));
        var setup = Btn("Set up models", () => Go("AI models"));
        void Update()
        {
            var swara = vm.Voice is "swara" or "swara_m";
            var available = Workspaces.CanNarrate(vm.Voice, profile != null, Noncommercial, Has);
            speed.Visibility = vm.Voice == "en" || swara ? Visibility.Visible : Visibility.Collapsed;
            note.Text = swara ? "Tiny Swara  ·  Bengali  ·  CPU" : vm.Voice == "en" ? "English (US)  ·  Piper" :
                (vm.Voice == "auto" ? "Piper + MMS" : "Meta MMS") + "  ·  CC BY-NC 4.0  ·  Noncommercial only";
            if (!available) note.Text += health == null ? "  ·  " + vm.Status :
                profile != null && !Has("tone") ? "  ·  OpenVoice required" : "  ·  Setup required";
            setup.Visibility = available ? Visibility.Collapsed : Visibility.Visible;
            generate.IsEnabled = batch.IsEnabled = available && !string.IsNullOrWhiteSpace(editor.Text);
            selection.IsEnabled = available && !string.IsNullOrWhiteSpace(editor.SelectedText);
        }
        editor.TextChanged += (_, _) => Update();
        editor.SelectionChanged += (_, _) => Update();
        timbre.SelectionChanged += (_, _) => Update();
        lang.SelectionChanged += (_, _) => { vm.Voice = types[lang.SelectedIndex]; db.Put("voice", vm.Voice); Update(); };
        Update();
        refreshNarrator = Update;
        // A multiline TextBox consumes Enter before a sibling accelerator sees it.
        editor.PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Windows.System.VirtualKey.Enter) return;
            var control = Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(Windows.System.VirtualKey.Control);
            if (!control.HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down)) return;
            e.Handled = true;
            if (generate.IsEnabled && !e.KeyStatus.WasKeyDown && active == null)
                Safe(() => Speak(vm.Draft, profile));
        };
        generate.KeyboardAccelerators.Add(new() { Key = Windows.System.VirtualKey.Enter, Modifiers = Windows.System.VirtualKeyModifiers.Control });
        Add(Pair(lang, timbre, true), Pair(note, Row(setup, Btn("Import text", () => Safe(async () =>
        {
            var file = await Pick(".txt", ".docx", ".epub"); if (file != null) editor.Text = await Task.Run(() => DocumentReader.Read(file));
        })))), editor, Pair(count, Row(selection, generate)),
        new Expander { Header = "Speech settings", HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch, Content = Col(Pair(gap, speed, true), batch) },
        Label("Ctrl + Enter to generate   ·   Draft saved locally", 12, false, true));
    }
    int pause = 180;
    readonly DispatcherTimer save = new() { Interval = TimeSpan.FromMilliseconds(600) };
    string Pronounced(string text)
    {
        foreach (var line in db.Get("dict").Split('\n'))
        {
            var pair = line.Split('=', 2, StringSplitOptions.TrimEntries);
            if (pair.Length == 2 && pair[0].Length > 0) text = text.Replace(pair[0], pair[1], StringComparison.OrdinalIgnoreCase);
        }
        return text;
    }
    async Task<Item> Speak(string text, string? reference, Item? source = null, string? narrator = null, string? customTitle = null)
    {
        if (source == null && string.IsNullOrWhiteSpace(text)) throw new IOException("Enter or select the text you want to hear.");
        var voice = source == null ? narrator ?? vm.Voice : "en";
        if (voice is "swara" or "swara_m" && !Has("swara")) throw new IOException("Install Tiny Swara in AI models first.");
        if (voice is "bn" or "auto" && (!Noncommercial || !Has("bn"))) throw new IOException("Set up Bengali and confirm noncommercial use in AI models.");
        if (reference != null && !Has("tone")) throw new IOException("Install OpenVoice V2 in AI models.");
        var title = source == null ? text.Trim().Split('\n')[0] : "Converted · " + source.Title;
        var i = new Item { Title = customTitle ?? System.Text.RegularExpressions.Regex.Split(title, @"(?<=[.!?।])\s+")[0], Script = text, Voice = voice, Kind = source != null ? "conversion" : reference == null ? "speech" : "cloned speech" };
        text = Pronounced(text);
        var settings = $"{(voice is "en" or "swara" or "swara_m" ? vm.Speed : 1):0.00}× · {pause} ms pause" +
            (reference == null ? "" : " · Reference " + reference[..8]);
        var trained = reference != null && db.Get("trained-" + reference) == "yes";
        i.Id = await Run(source == null ? "Generating" : "Converting", new { text, voice, trained, speed = voice is "en" or "swara" or "swara_m" ? vm.Speed : 1, pause, profile = reference, source = source?.Id, consent = reference != null, noncommercial = Noncommercial });
        db.Items.Add(i); db.Put("take-" + i.Id, settings);
        await Preview(i);
        if (page is "Home" or "Projects" or "Studio") Go(page);
        return i;
    }
}
