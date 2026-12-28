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
    string names(string voice) => voice switch { "swara" => "Swara F · Bengali", "swara_m" => "Swara M · Bengali", "bn" => "Bengali", "auto" => "Auto", "bilingual" => "Tiny Swara F + Piper", "bilingual_m" => "Tiny Swara M + Piper", "en" => "English (US)", _ => voice };
    bool Has(string key) => health?.Models.Any(x => x.Id == key && x.Installed) == true;
    bool Noncommercial => db.Get("nc") == "yes";
    static StackPanel Col(params UIElement[] nodes) => Group(Orientation.Vertical, nodes);
    static StackPanel Group(Orientation o, UIElement[] nodes)
    {
        var p = new StackPanel { Orientation = o, Spacing = Token("FieldGap") };
        foreach (var n in nodes) p.Children.Add(n);
        return p;
    }
    Grid Pair(FrameworkElement a, FrameworkElement b, bool equal = false, double? stackBelow = null)
    {
        var g = new Grid { ColumnSpacing = Token("ColumnGap") };
        g.ColumnDefinitions.Add(new());
        g.ColumnDefinitions.Add(new() { Width = equal ? new GridLength(1, GridUnitType.Star) : GridLength.Auto });
        g.RowDefinitions.Add(new() { Height = GridLength.Auto });
        g.RowDefinitions.Add(new() { Height = GridLength.Auto });
        Grid.SetColumn(b, 1); g.Children.Add(a); g.Children.Add(b);
        g.SizeChanged += (_, e) =>
        {
            bool stack = e.NewSize.Width < (stackBelow ?? (equal ? 490 : 460));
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
    async Task<bool> Confirm(string title, object content, string action, string close = "Cancel", bool destructive = false)
    {
        var dialog = new ContentDialog { Title = title, Content = content is string message ? Label(message) : content, PrimaryButtonText = action, CloseButtonText = close, XamlRoot = Root.XamlRoot, RequestedTheme = Root.RequestedTheme };
        if(destructive)
        {
            dialog.DefaultButton=ContentDialogButton.Close;
            dialog.Opened+=(_,_)=>{
                // The dialog presenter can focus an expander after Opened.
                dialog.DispatcherQueue.TryEnqueue(()=>{
                    if(dialog.Content is not FrameworkElement {IsLoaded:true} content) return;
                    DependencyObject root=content;
                    while(VisualTreeHelper.GetParent(root) is { } parent && root!=dialog) root=parent;
                    FindCloseButton(root)?.Focus(FocusState.Keyboard);
                });
            };
            // Require deliberate Space or pointer activation. Enter always cancels.
            dialog.PreviewKeyDown+=(_,e)=>{
                if(e.Key!=Windows.System.VirtualKey.Enter) return;
                e.Handled=true;
                dialog.Hide();
            };
        }
        return await ShowDialog(dialog) == ContentDialogResult.Primary;
    }
    static Button? FindCloseButton(DependencyObject parent)
    {
        if(parent is Button {Name:"CloseButton"} close) return close;
        for(int j=0;j<VisualTreeHelper.GetChildrenCount(parent);j++)
            if(FindCloseButton(VisualTreeHelper.GetChild(parent,j)) is { } button) return button;
        return null;
    }
    async void Safe(Func<Task> run)
    {
        try { await run(); }
        catch (OperationCanceledException) { Say("Cancelled."); }
        catch (Exception ex) { Report(ex); }
    }
    async Task<string> Run(string caption, object payload, Action<Ticket>? finished = null, Action<Ticket>? update = null, Func<Task>? retry = null, ParagraphMeter? batch = null)
    {
        if (active != null) throw new IOException("Wait for the current job or cancel it first.");
        Note.IsOpen = false;
        using var token = new CancellationTokenSource();
        active = token; TaskLabel.Text = caption.Split(" · ")[0]; refreshNarrator?.Invoke(); Job.Visibility = Visibility.Visible;
        Progress.Value = batch?.Percent(0) ?? 0;
        Stage.Text = batch?.Label(0) ?? TaskLabel.Text;
        if(batch!=null) AutomationProperties.SetName(Progress,"Paragraph batch progress");
        try
        {
            return await TrackWork(caption, entry => api.Run(payload, j =>
            {
                entry.Update(j.State=="queued",j.Progress);
                refreshTasks?.Invoke();
                if (health != null && j.Acceleration != null) health = health with { Acceleration = j.Acceleration };
                update?.Invoke(j);
                if (j.State == "done") finished?.Invoke(j);
                if(batch is { } meter)
                {
                    Stage.Text=meter.Label(j.Progress);
                    Progress.Value=meter.Percent(j.Progress);
                    return;
                }
                Stage.Text = $"{TaskLabel.Text}   {j.Progress}%" + (j.Metrics?.LastOrDefault() is Metric m ? $"   ·   Epoch {m.Epoch}   ·   Loss {m.Loss:F4}   ·   Validation {m.Validation:F4}" : "");
                Progress.Value = j.Progress;
            }, token.Token), retry);
        }
        finally
        {
            if(batch!=null) AutomationProperties.SetName(Progress,"Job progress");
            Job.Visibility = Visibility.Collapsed; active = null; TaskLabel.Text = "Tasks"; refreshNarrator?.Invoke();
        }
    }
    partial void Render(string name)
    {
        switch (name)
        {
            case "Home": Home(); break;
            case "Create speech": Editor(); break;
            case "Regional voices": Regional(); break;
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
        RecentAudio();
    }
    void RecentAudio()
    {
        var items = db.Items.AsNoTracking().Where(x => x.Kind != "reference").OrderByDescending(x => x.Created);
        var list = items.Take(4).ToArray();
        if (list.Length == 0)
        {
            Add(Card(Pair(Col(Label("No projects yet", 16, true), Label("Generated speech, imports and edits will appear here.", 14, false, true)), Btn("Import audio", () => Safe(() => Import(false)), "\uE8E5")))); return;
        }
        foreach (var i in list) Add(Entry(i));
    }
    Border Entry(Item i)
    {
        var actions = Row(Btn("Open", () => Open(i)));
        var label = Label(i.Title, 15, true); label.MaxLines = 1; label.TextTrimming = TextTrimming.CharacterEllipsis;
        var c = Card(Pair(Col(label, Label($"{i.Kind}   ·   {names(i.Voice)}   ·   {i.Created.ToLocalTime():MMM d, HH:mm}", 12, false, true)), actions));
        c.Padding = new(17, 13, 17, 13);
        return c;
    }
    partial void Open(Item i)
    {
        Safe(async () =>
        {
            if (i.Kind == "reference")
            {
                if(!db.ReferenceAvailable(i.Id)) throw new IOException("This reference needs confirmed permission and a local recording.");
                profile = i.Id; SaveDraft(); Go("Create speech");
            }
            else if (i.Script.Length > 0)
            {
                var existing=Documents.All().FirstOrDefault(d=>d.Takes.Contains(i.Id) && d.Script==i.Script);
                await UseProject(existing?.Attach(i.Id)??FromTake(i));return;
            }
            else Go("Studio");
            await Preview(i);
            if (page == "Studio") Go(page);
        });
    }
    Task<bool> ReviewPack(ModelInfo m) =>
        Confirm("Review voice pack", $"{m.Name}\n{m.License}\n{m.Mb} MB · Download to this device?", "Download");
    void Folder(string sub) => Process.Start(new ProcessStartInfo(Path.Combine(App.Root, sub)) { UseShellExecute = true });
    void Settings()
    {
        var theme = Choice("Appearance", ["System", "Light", "Dark"], (int)Root.RequestedTheme);
        theme.SelectionChanged += (_, _) => {
            if(theme.SelectedIndex<0)return;
            Root.RequestedTheme = (ElementTheme)theme.SelectedIndex;
            db.Put("theme", Root.RequestedTheme.ToString());
        };
        var options = new[] { "None" }.Concat(WorkspaceRoutes.Main.Skip(1).Select(d=>d.Route))
            .Concat(new[]{"My voices","AI models","Projects",SubtitlePage,DubPage,"Podcasts","Audiobooks",UsagePage}).ToArray();
        var pin = Choice("Pin to Home", options.Select(WorkspaceRoutes.Caption).ToArray(),
            Math.Max(0, Array.IndexOf(options, WorkspaceRoutes.Resolve(db.Get("pin")))));
        pin.SelectionChanged += (_, _) => {
            if(pin.SelectedIndex>=0)db.Put("pin",pin.SelectedIndex==0?"":options[pin.SelectedIndex]);
        };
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
        Add(SectionTitle("Appearance and shortcuts"),Pair(theme,pin,true),
            Row(Quiet("Display and contrast",()=>Go("Display and contrast"),"\uE7F4"),
                Quiet("Keyboard shortcuts",()=>Go("Help"),"\uE765")),
            Rule(),SectionTitle("Audio devices and local models"),
            Pair(Quiet("Microphone and recording",()=>Go("Voice Lab"),"\uE720"),
                Quiet("Voice packs",()=>Go("AI models"),"\uE950")),
            Label("Playback uses the Windows default output. Adjust volume in the player.",13,false,true));
        var hardware=FoldSet("Hardware and processing",Col( Label(health?.Device ?? "Checking…"), Label(gpuInfo, 14, false, true),
            device, Label(state, 14, true), Label("DirectML can accelerate narration and OpenVoice. CUDA weight updates require the optional runtime. Transcription stays on CPU. Changing devices unloads cached models.", 13, false, true), apply));
        var storage=FoldSet("Privacy and storage",Col( Label("Drafts and original recordings may be readable on this PC. Model terms do not grant recording rights. Model downloads are optional.", 14, false, true), Row(Btn("Open data folder", () => Folder("")), Btn("Export diagnostics", () => Safe(Diagnostics)))));
        var dict = new TextBox { Header = "Replacement rules", AcceptsReturn = true, Height = 90, PlaceholderText = "One replacement per line, e.g. VJ=voice Jibon", Text = db.Get("dict") };
        dict.LostFocus += (_, _) => db.Put("dict", dict.Text);
        var previews=new CheckBox{Content="Include preview releases",IsChecked=db.Get("preview-feed","yes")=="yes"};
        previews.Click+=(_,_)=>db.Put("preview-feed",previews.IsChecked==true?"yes":"no");
        var check=Btn("Check GitHub releases",()=>Safe(ReviewReleases));
        Add(FoldSet("Pronunciation dictionary",dict),Rule(),
            Pair(SectionTitle("System"),Quiet(UsagePage,()=>Go(UsagePage),"\uE9D2")),hardware,storage,FoldSet("Updates",Col(Label("Only connects to GitHub when you check. Review release notes before updating.",14,false,true),Row(previews,check))));

    }
    void Editor()
    {
        var editor = new TextBox { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 206, MaxHeight = 360, Padding = new(18), FontSize = 18, Text = vm.Draft, PlaceholderText = "Write or paste your script here…" };
        AutomationProperties.SetName(editor, "Script");
        var count = Label($"{editor.Text.Length:N0} characters", 13, false, true);
        editor.TextChanged += (_, _) => { vm.Draft = editor.Text; count.Text = $"{vm.Draft.Length:N0} characters"; save.Stop(); save.Start(); };
        var types = new[] { "en", "bn", "auto", "swara", "swara_m" };
        var lang = Choice("Narrator", ["LJ Speech  ·  English", "MMS  ·  Bengali  (noncommercial)", "Auto  ·  English + Bengali", "Tiny Swara  ·  Bengali female", "Tiny Swara  ·  Bengali male"], Math.Max(0, Array.IndexOf(types, vm.Voice)));
        var refs = ConfirmedReferences();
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
    string Pronounced(string text) => PronunciationRules.Apply(text, db.Get("dict"));
    string ScriptReading(string text) => (options with {Profile=profile}).ReadText(text,db.Get("dict"));
    async Task<Item> Speak(string text, string? reference, Item? source = null, string? narrator = null, string? customTitle = null, string? projectId = null, bool? useCheckpoint=null,
        (ParagraphProgress State,int Index)? paragraph=null, Action? passageSaved=null,
        Action<Item,string,string>? saveSection=null, int pitch=0, DraftOptions? reading=null, bool withoutPhraseReadings=false)
    {
        if (source == null && string.IsNullOrWhiteSpace(text)) throw new IOException("Enter or select the text you want to hear.");
        var voice = source == null ? narrator ?? vm.Voice : "en";
        if(withoutPhraseReadings && (projectId==null || projectId!=Documents.Active || reference!=null ||
            profile!=null || source!=null || !LocalVoice.IsPair(voice)))
            throw new IOException("Choose an original mixed voice before comparing readings.");
        if(pitch!=0 && (pitch is < -3 or > 3 || source!=null || !DraftOptions.HasPitch(voice,reference)))
            throw new IOException("Pitch requires an original Tiny Swara voice.");
        if (LocalVoice.IsPair(voice) && !Workspaces.CanNarrate(voice,reference!=null,Noncommercial,Has))
            throw new IOException("Choose Original voice and install Tiny Swara and Piper for mixed speech.");
        var paragraphMs=projectId!=null ? options.ParagraphPause : reading?.ParagraphPause;
        if(reference!=null && Personal(reference))
        {
            if(source!=null || narrator!=null) throw new IOException("Choose this private voice in Text to speech.");
            return await SpeakProfile(reference,text,voice,projectId!=null?ScriptReading(text):Pronounced(text),paragraphMs);
        }
        if (voice is "swara" or "swara_m" && !Has("swara")) throw new IOException("Install Tiny Swara in AI models first.");
        if (voice is "bn" or "auto" && (!Noncommercial || !Has("bn"))) throw new IOException("Set up Bengali and confirm noncommercial use in AI models.");
        if(reference!=null && !db.ReferenceAvailable(reference))
            throw new IOException("Choose an available voice with confirmed permission.");
        if (reference != null && !Has("tone")) throw new IOException("Install OpenVoice V2 in AI models.");
        var title = source == null ? text.Trim().Split('\n')[0] : "Converted · " + source.Title;
        var i = new Item { Title = customTitle ?? System.Text.RegularExpressions.Regex.Split(title, @"(?<=[.!?।])\s+")[0], Script = text, Voice = voice, Kind = source != null ? "conversion" : reference == null ? "speech" : "cloned speech" };
        text = withoutPhraseReadings ? (options with {BengaliPhraseRules=null}).ReadText(text,db.Get("dict")) :
            projectId!=null?ScriptReading(text):Pronounced(text);
        if(source==null && string.IsNullOrWhiteSpace(text)) throw new IOException("Review the pronunciation rules before generating.");
        var rate=DraftOptions.SpeedFor(voice,reading?.Speed??vm.Speed);
        var gap=reading?.Pause??pause;
        var settings = FormattableString.Invariant($"{rate:0.00}× · {gap} ms pause") +
            (paragraphMs is int ms ? $" · Paragraph {ms} ms" : "") +
            (reference == null ? "" : " · Reference " + reference[..8]);
        if(pitch!=0) settings+=$" · Pitch {pitch:+0;-0;0}";
        if(projectId!=null && reference==null && LocalVoice.IsPair(voice) && options.BengaliPhraseRules!=null)
            settings+=withoutPhraseReadings?" · Phrase rules off":" · Phrase rules on";
        var trained = reference != null && (useCheckpoint??(db.Get("trained-" + reference) == "yes"));
        if(reference!=null) settings+=trained?" · Fine-tuned":" · Reference only";
        var caption=(source==null?"Generating":"Converting")+" · "+i.Title[..Math.Min(72,i.Title.Length)];
        if(paragraph is { } part && projectId!=null && reference==null && source==null)
        {
            var previous=PendingParagraph.Find(db,projectId,part.State,part.Index);
            if(previous==null || !await previous.Commit(db,part.State,i,settings))
            {
                var pending=PendingParagraph.Begin(db,projectId,part.State,part.Index);
                var id=await Run(caption,new { text,voice,pitch,speed=rate,pause=gap,paragraph_pause=paragraphMs,
                    paragraph_receipt=pending.Token,noncommercial=Noncommercial },
                    update:ticket=>pending=pending.Bind(db,ticket.Id),
                    batch:new ParagraphMeter(part.Index,part.State.Takes.Length,part.State.Takes.Count(t=>t!=null)));
#if VOICEJIBON_UI_TEST && VOICEJIBON_DESIGN_REVIEW
                if(interruptBeforeParagraphCommit==part.Index)throw new IOException("Interrupted before paragraph commit.");
#endif
                if(pending.Take!=id || !await pending.Commit(db,part.State,i,settings))
                    throw new IOException("The completed paragraph could not be verified. Retry rendering paragraphs.");
            }
#if VOICEJIBON_UI_TEST && VOICEJIBON_DESIGN_REVIEW
            if(interruptBeforePreview || part.Index==interruptParagraphIndex)throw new IOException("Interrupted before playback.");
#endif
            await Preview(i);
            if (page is "Home" or "Projects" or "Studio" or "Generation history") Go(page);
            return i;
        }
        var render = Run(caption, new { text, voice, trained, pitch, speed = rate, pause = gap, paragraph_pause=paragraphMs, profile = reference, source = source?.Id, consent = reference != null, noncommercial = Noncommercial });
        var sectionToken=saveSection!=null ? active?.Token ?? default : default;
        i.Id = await render;
        if(reference!=null && !db.ReferenceAvailable(reference))
            throw new IOException("The reference is no longer available. Review permission before generating again.");
        if(saveSection!=null || projectId!=null)
        {
            // Commit the sample identity with progress even if the player never opens.
            using var guard=File.Open(i.FileName,FileMode.Open,FileAccess.Read,FileShare.Read);
            var scan=await Task.Run(()=>Media.Scan(i.FileName));
            if(scan.SampleRate!=Track.Rate) throw new IOException("Unexpected speech sample rate.");
            // A completed engine response can race the cancel button. Retain the
            // result as an unattached recording and leave the old turn selected.
            if(saveSection!=null && sectionToken.IsCancellationRequested)
            {
                Documents.SaveSpeech(i,settings,"",pcm:scan.PcmHash);
                throw new OperationCanceledException(sectionToken);
            }
            if(saveSection!=null) saveSection(i,settings,scan.PcmHash);
            else if(projectId!=null)
            {
                Documents.SaveSpeech(i,settings,projectId,passageSaved==null?null:(PassageRetry.Key(projectId),""),scan.PcmHash);
                passageSaved?.Invoke();
            }
        }
        else
        {
            db.Items.Add(i); db.Put("take-" + i.Id, settings);
        }
#if VOICEJIBON_UI_TEST && VOICEJIBON_DESIGN_REVIEW
        if(interruptBeforePreview || paragraph?.Index==interruptParagraphIndex) throw new IOException("Interrupted before playback.");
#endif
        await Preview(i);
        if (page is "Home" or "Projects" or "Studio" or "Generation history") Go(page);
        return i;
    }
}
