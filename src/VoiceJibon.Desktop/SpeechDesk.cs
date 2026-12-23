using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using Windows.System;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    DraftOptions options = DraftOptions.Load("");
    TextBox? scriptBox;
    Button? generateButton;
    string generationFailure = "";
    bool composing;
    TextBlock? draftIndicator;
    void QueueDraft()
    {
        if (draftIndicator != null) draftIndicator.Text = "Saving…";
        save.Stop(); save.Start();
    }
    static T? ChildOf<T>(DependencyObject root) where T : DependencyObject
    {
        for (int j = 0; j < VisualTreeHelper.GetChildrenCount(root); j++)
        {
            var child = VisualTreeHelper.GetChild(root, j);
            if (child is T match) return match;
            if (ChildOf<T>(child) is { } nested) return nested;
        }
        return null;
    }
    void SaveDraft()
    {
        save.Stop();
        if (page == "Create speech" && scriptBox is { IsLoaded:true } editor && editor.Text == vm.Draft)
            options = options with { Position = new(editor.SelectionStart, editor.SelectionLength, ChildOf<ScrollViewer>(editor)?.VerticalOffset ?? 0) };
        options = options with { Speed = vm.Speed, Pause = pause, Profile = profile };
        Documents.Save(vm.Draft,vm.Voice,options);
        if (draftIndicator != null) draftIndicator.Text = "Saved locally";
    }
    async Task<bool> ReplaceDraft(string title, string text, string? voice = null)
    {
        if (vm.Draft.Length > 0 && vm.Draft != text &&
            !await Confirm("Replace the current draft?", "The current script will be replaced. Saved audio stays in Projects.", "Replace",destructive:true)) return false;
        scriptBox = null;
        vm.Draft = text;
        if (voice != null && LocalVoice.Get(voice) != null) vm.Voice = voice;
        options = options with { Title = title, Position = new(0,0,0) };
        generationFailure = "";
        SaveDraft(); Go("Create speech"); return true;
    }
    Task<bool> OpenDraft(Item item) => ReplaceDraft(item.Title, item.Script, item.Voice);
    async Task Pronunciation()
    {
        var dict = new TextBox { Header = "One rule per line", PlaceholderText = "Dr.=Doctor",
            Text = db.Get("dict"), AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, Height = 180 };
        if (await Confirm("Pronunciation", Col(Label("Local rules apply to future speech. The original script stays unchanged."), dict), "Save rules"))
            { db.Put("dict",dict.Text); refreshNarrator?.Invoke(); }
    }
    async Task CreateDialogue(string script)
    {
        if (composing || active != null) return;
        var turns = Chapter.Import("", script, true);
        var name = new TextBox { Header = "Episode name", MaxLength = 120,
            Text = string.IsNullOrWhiteSpace(options.Title) ? "Script dialogue" : options.Title };
        var preview = Col();
        foreach (var turn in turns.Take(4))
        {
            var words = Label(turn.Text, 15);
            words.MaxLines = 2;
            words.TextTrimming = TextTrimming.CharacterEllipsis;
            preview.Children.Add(Col(Accent(turn.Title), words));
        }
        var details = Col(name, Label($"{turns.Length} turns in script order", 15, true),
            new ScrollViewer { MaxHeight = 178, Content = preview, HorizontalContentAlignment = HorizontalAlignment.Stretch },
            Label("Start each line with a speaker name, a colon and a space. Select voices in Podcasts. Your current script stays in Projects. No audio or voice profile will be copied.", 14, false, true));
        if (!await Confirm("Create a dialogue copy", details, "Create episode")) return;
        if (page != "Create speech" || active != null || composing) return;
        SaveDraft();
        new ProductionStore(db, "podcast").CreateWithData(name.Text, JsonSerializer.Serialize(turns));
        Go("Podcasts");
    }
    SpeechState Readiness(string text) =>
        Personal(profile) && vm.Voice=="swara_mix" ?
            active!=null?SpeechState.Working:string.IsNullOrWhiteSpace(text)?SpeechState.Empty:!SupportsPreview(vm.Voice)?SpeechState.MissingPack:SpeechState.Ready :
        Personal(profile) && vm.Voice is "auto" or "bn"?SpeechState.ChooseVoice:
        SignatureSession.Status(Pronounced(text),vm.Voice,health != null,Noncommercial,profile != null,Has,active != null);
    async Task Generate(string text)
    {
        if (composing || Readiness(text) != SpeechState.Ready) return;
        SaveDraft();
        generationFailure = "";
        try
        {
#if VOICEJIBON_UI_TEST && VOICEJIBON_DESIGN_REVIEW
            if (rejectReviewRequest) throw new IOException("Isolated test only. The speech request was rejected.");
#endif
            await Speak(text, profile, projectId:Documents.Active, customTitle:string.IsNullOrWhiteSpace(options.Title) ? null : options.Title);
            if (page == "Create speech") refreshNarrator?.Invoke();
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            generationFailure = "Generation failed. Your draft is safe. Review the voice and try again.";
            refreshNarrator?.Invoke();
            Report(ex);
        }
    }
    void SpeechDesk()
    {
        var title = new TextBox { Text = options.Title, PlaceholderText = "Untitled script", MaxLength = 120,
            FontSize = 19, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, BorderThickness = new(0) };
        AutomationProperties.SetName(title, "Script title");

        var editor = new TextBox { Style = Design("ScriptBox"), Text = vm.Draft,
            PlaceholderText = "Write or paste a script here…", IsSpellCheckEnabled = false };
        composing = false;
        scriptBox = editor;
        title.TextChanging += (_,_) =>
        {
            if (scriptBox!=editor) return;
            options=options with {Title=title.Text};QueueDraft();
        };
        AutomationProperties.SetName(editor, "Script");
        ScrollViewer.SetVerticalScrollBarVisibility(editor, ScrollBarVisibility.Auto);
        editor.TextCompositionStarted += (_,_) => composing = true;
        editor.TextCompositionEnded += (_,_) => composing = false;
        editor.Loaded += (_,_) =>
        {
            if (editor != scriptBox) return;
            var position = options.Position.Within(editor.Text.Length);
            editor.Select(position.Start, position.Length);
            DispatcherQueue.TryEnqueue(() =>
            {
                if (editor.IsLoaded) ChildOf<ScrollViewer>(editor)?.ChangeView(null, position.Vertical, null, true);
            });
        };
        var count = Label("",14,false,true);
        draftIndicator = Label(vm.Draft.Length == 0 ? "New draft" : "Saved locally",13,false,true);
        AutomationProperties.SetLiveSetting(draftIndicator,Microsoft.UI.Xaml.Automation.Peers.AutomationLiveSetting.Polite);
        var guidance = Label("",15,true);
        var details = Label("",14,false,true);
        var generate = Btn("Generate speech", () => Safe(() => Generate(editor.Text)), "\uE8BD", true);
        generateButton = generate;
        ToolTipService.SetToolTip(generate,"Generate speech (Ctrl + Enter)");
        var selection = Btn("Render selection", () => Safe(() => Generate(editor.SelectedText)));
        var batch = Btn("Render paragraphs", () => Safe(Batch));
        var dialogue = Btn("Assign speakers", () => Safe(() => CreateDialogue(editor.Text)), "\uE716");
        ToolTipService.SetToolTip(dialogue,"Copy the script to Podcasts and assign a narrator to each turn");
        var passage = Quiet("", () => Safe(() => Generate(editor.SelectedText)), "\uE768", "Generate selected text");
        var menu = new MenuFlyout();
        void ScriptAction(string title, Action run, Func<bool> canRun)
        {
            var entry = new MenuFlyoutItem { Text = title };
            entry.Click += (_,_) => { if (!composing && canRun()) run(); };
            menu.Opening += (_,_) => entry.IsEnabled = !composing && canRun();
            menu.Items.Add(entry);
        }
        ScriptAction("Generate selected text", () => Safe(() => Generate(editor.SelectedText)), () => selection.IsEnabled);
        ScriptAction("Render paragraphs", () => Safe(Batch), () => batch.IsEnabled);
        ScriptAction("Assign speakers in Podcasts", () => Safe(() => CreateDialogue(editor.Text)), () => dialogue.IsEnabled);
        ScriptAction("Pronunciation", () => Safe(Pronunciation), () => true);
        var more = Quiet("", () => { }, "\uE712", "Script actions");
        more.Flyout = menu;
        var speed = new Slider { Minimum = .6, Maximum = 1.6, StepFrequency = .05, Value = vm.Speed };
        var gap = new Slider { Header = "Sentence pause (ms)", Minimum = 0, Maximum = 2000, StepFrequency = 50, Value = pause };
        AutomationProperties.SetName(speed, "Speaking speed");
        var factor = Accent($"{vm.Speed:0.00}x");
        var reset = Quiet("", () => speed.Value = 1, "\uE777", "Reset speed to 1.00x");
        var rate = Col(Columns(Label("Speaking speed",14,true),Row(factor,reset),GridLength.Auto),speed);
        rate.Spacing = 0;
        speed.ValueChanged += (_,e) => { vm.Speed = e.NewValue; factor.Text = $"{vm.Speed:0.00}x"; QueueDraft(); };
        gap.ValueChanged += (_,e) => { pause = (int)e.NewValue; QueueDraft(); };
        var refs = db.Items.AsNoTracking().Where(x => x.Kind == "reference").OrderByDescending(x => x.Created).ToArray();
        SavedVoice[] protectedVoices=[];
        try {protectedVoices=sets.Store.Profiles();}
        catch {Say("Check your Windows account to use protected profiles.",true);}
        var keys=refs.Select(x=>x.Id).Concat(protectedVoices.Select(x=>ProfilePrefix+x.Card.Id)).ToList();
        var names=refs.Select(x=>x.Title).Concat(protectedVoices.Select(x=>x.Card.Name+" · OpenVoice")).ToList();
        if(Personal(profile) && !keys.Contains(profile!)) {keys.Add(profile!);names.Add("Unavailable profile");}
        var reference = Choice("Voice profile", ["Original voice", ..names], keys.IndexOf(profile??"")+1);
        var languages = new[] { "English (US)", "Bengali", "Mixed" };
        var language = Choice("Language", languages, Array.IndexOf(languages,LocalVoice.Get(vm.Voice)?.Language ?? options.Language));
        var model = Choice("Voice and model", [], -1);
        LocalVoice[] candidates = [];
        bool binding = false;
        void Bind()
        {
            binding = true;
            candidates = LocalVoice.Catalog.Where(v => v.Language == language.SelectedItem as string).ToArray();
            if(Personal(profile) && language.SelectedIndex==2)
                candidates=[new("swara_mix","English + Bengali","Mixed","Tiny Swara + Piper","swara")];
            model.ItemsSource = candidates.Select(v => v.Title+" · "+v.Model).ToArray();
            model.SelectedIndex = Array.FindIndex(candidates,v => v.Id == vm.Voice);
            model.PlaceholderText = "Choose a voice";
            binding = false;
        }
        Bind();
        var bengaliPack = Btn("Review Tiny Swara",()=>Safe(async () =>
        {
            SaveDraft();
            if (health?.Models.FirstOrDefault(m=>m.Id=="swara") is { Installed:false } pack)
                await ManagePack(pack);
            else BrowseModels("swara");
        }));
        var mixedVoice=Btn("Switch to Mixed",()=>{
            if(Personal(profile))
            {
                if(!SupportsPreview("swara_mix") || active!=null) return;
                language.SelectedIndex=2;model.SelectedIndex=0;
                return;
            }
            if(!SignatureSession.CanSwitchToMixed(SignatureSession.Detect(editor.Text),vm.Voice,active!=null,Noncommercial,Has)) return;
            language.SelectedIndex=2;
            model.SelectedIndex=Array.FindIndex(candidates,x=>x.Id=="auto");
        });
        var guidanceActions = Row(mixedVoice,bengaliPack,Quiet("Find compatible voices", () => { filterForScript = true; Go("Voice library"); }, "\uE721"),
            Quiet("Review voice packs", () => Go("AI models"), "\uE950"));
        var setup = Col(guidance,guidanceActions);
        var savedSamples = db.Items.AsNoTracking().Where(i => i.Kind == "speech").Select(i => i.Voice).Distinct().ToHashSet();
        var preview = Quiet("Preview", () => Safe(() => Audition(vm.Voice)), "\uE768");
        ToolTipService.SetToolTip(preview, "Play the latest saved take for this voice");
        var privateNotice=Label("Private takes are temporary. Export before leaving. An external copy requires redistribution permission.",13,false,true);
        var inspector = Col(SectionTitle("Voice settings"),
            Row(Quiet("Voice library", () => Go("Voice library"), "\uE720"), preview),
            language, model, details, privateNotice, rate,
            Row(Quiet("Pronunciation", () => Safe(Pronunciation), "\uE736"),
                Quiet("Regions", () => Go("Regional voices"), "\uE774", "Explore Bangladesh regional voices")),
            Inspector("Advanced settings", Col(gap,reference,Row(selection,batch),dialogue,
                Label("The local models do not support emotion controls.",13,false,true))),
            Rule(), Row(Quiet("History", () => Go("Generation history"), "\uE81C"), Quiet("Compare takes", () => Safe(Compare), "\uE8FD")));

        var drawer = new Expander { Header = "Voice settings and history", HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch };
        var right = Col();
        var undoText = Quiet("", () => { if (!composing && editor.CanUndo) editor.Undo(); }, "\uE7A7", "Undo (Ctrl + Z)");
        var redoText = Quiet("", () => { if (!composing && editor.CanRedo) editor.Redo(); }, "\uE7A6", "Redo (Ctrl + Y)");
        var tools = Row(undoText, redoText, passage, more);
        ScriptAction("Save draft (Ctrl + S)", () => Safe(() => { SaveDraft(); Say("Draft saved locally."); return Task.CompletedTask; }), () => true);
        var divider=Rule();
        var scriptHeader=Columns(title,tools,GridLength.Auto);
        var contents=Col(scriptHeader,divider,editor,setup);
        var panel=Card(contents);
        var footer = Columns(Row(count,draftIndicator),generate,GridLength.Auto,8);
        footer.MaxWidth = Token("WritingWidth");
        EditorDock.Children.Add(new Border {Style=Design("Dock"),Child=footer});
        var area = Columns(panel,right,new(314),24);
        async Task ImportScript()
        {
            var file = await Pick(".txt",".docx",".epub");
            if (file != null) await ReplaceDraft(Path.GetFileNameWithoutExtension(file),await Task.Run(() => DocumentReader.Read(file)));
        }
        ActionPanel FileActions() => Row(Quiet("Import text",()=>Safe(ImportScript),"\uE8E5"),
            Btn("New script",()=>Safe(()=>NewProject()),"\uE710"));
        var top = Pair(Heading("Text to speech"),FileActions());
        var smallActions = FileActions();
        inspector.Children.Insert(0,smallActions);
        Add(top,drawer,area);
        bool bengali = false;
        void Adapt()
        {
            bool low = Root.ActualHeight < 520;
            top.Visibility = DisplayIf(!low);
            smallActions.Visibility = DisplayIf(low);
            // At the shortest viewport the dock otherwise cuts through the first line.
            bool tiny=low && Scroll.ViewportHeight is >0 and <210;
            if(tiny && scriptHeader.Parent==contents)
            {
                contents.Children.Remove(scriptHeader);
                inspector.Children.Insert(0,scriptHeader);
            }
            else if(!tiny && scriptHeader.Parent==inspector)
            {
                inspector.Children.Remove(scriptHeader);
                contents.Children.Insert(0,scriptHeader);
            }
            drawer.Header = tiny ? "Title, script tools and voice settings" :
                low ? "Script, voice settings and history" : "Voice settings and history";
            divider.Visibility=DisplayIf(!low);
            contents.Spacing=low ? 0 : Token("FieldGap");
            panel.Padding = low ? new(12,4,12,8) : new(16);
            var inline = SignatureSession.InspectorFits(Scroll.ViewportWidth - Body.Margin.Left - Body.Margin.Right, Root.ActualHeight);
            if (inline && right.Children.Count == 0) { drawer.Content = null; right.Children.Add(inspector); }
            if (!inline && drawer.Content == null) { right.Children.Clear(); drawer.Content = inspector; }
            drawer.Visibility = DisplayIf(!inline);
            area.ColumnDefinitions[1].Width = new(inline ? 314 : 0);
            area.ColumnSpacing = inline ? 24 : 0;
            editor.Padding=tiny ? new(12,0,12,0) : new(12,14,12,14);
            editor.Height = tiny ? Math.Max(66,Scroll.ViewportHeight-82) : Math.Clamp(Scroll.ViewportHeight - (inline ? 278 : 335) - (setup.Visibility == Visibility.Visible ? 98 : 0), 116,860);

        }
        updateEditorLayout = Adapt;
        area.SizeChanged += (_,_) => { if (scriptBox == editor) Adapt(); };
        void UpdateSelection()
        {
            selection.IsEnabled = passage.IsEnabled = !composing && Readiness(editor.SelectedText) == SpeechState.Ready;
            passage.Visibility = DisplayIf(editor.SelectionLength > 0);
        }
        void Update()
        {
            var state = Readiness(editor.Text);
            var detected = SignatureSession.Detect(editor.Text);
            bool useBengali = detected is ScriptLanguage.Bengali or ScriptLanguage.Mixed;
            if (bengali != useBengali)
            {
                bengali = useBengali;
                editor.FontFamily = new FontFamily(bengali ? "Nirmala UI, Segoe UI Variable" : "Segoe UI Variable, Nirmala UI");
                editor.FontSize = bengali ? 23 : 21;
            }
            var voice = LocalVoice.Get(vm.Voice);
            bool missing = state is not (SpeechState.Empty or SpeechState.Ready or SpeechState.Working);
            generate.IsEnabled = !composing && state == SpeechState.Ready;
            UpdateSelection();
            dialogue.IsEnabled = !composing && active == null && !string.IsNullOrWhiteSpace(editor.Text);
            batch.IsEnabled = generate.IsEnabled && !Personal(profile);
            preview.IsEnabled = !Personal(profile) && active == null && voice != null && (savedSamples.Contains(voice.Id) || current is { Kind: "speech" } take && take.Voice == voice.Id);
            rate.Visibility = DisplayIf(vm.Voice is "en" or "swara" or "swara_m");
            count.Text = $"{editor.Text.Length:N0} characters" + (generationFailure.Length>0 ? "   ·   Retry" : state == SpeechState.Ready ? "   ·   Ready" : state == SpeechState.Working ? "   ·   Working" : "");
            privateNotice.Visibility=DisplayIf(Personal(profile));
            details.Text = Personal(profile)?(reference.SelectedItem+" · Private take"):
                voice == null ? "Select a narrator." : voice.Installed(Has) ? "Voice pack installed" : health == null ? vm.Status : "Voice pack required";
            var switchable=Personal(profile)?detected==ScriptLanguage.Mixed && vm.Voice!="swara_mix" && active==null && SupportsPreview("swara_mix"):
                SignatureSession.CanSwitchToMixed(detected,vm.Voice,active!=null,Noncommercial,Has);
            mixedVoice.Visibility=DisplayIf(switchable);
            guidance.Text = state switch
            {
                SpeechState.Offline => vm.Status,
                SpeechState.WrongLanguage when detected == ScriptLanguage.Mixed => switchable ?
                    "Bengali and English detected. Switch voices to read both languages." :
                    Personal(profile)?"Mixed private speech needs Tiny Swara, Piper and OpenVoice V2.":
                    "Mixed speech needs Piper, MMS and accepted MMS terms. You can also render a matching selection.",
                SpeechState.WrongLanguage when detected == ScriptLanguage.Other => "This script needs a supported language. Your text is preserved.",
                SpeechState.WrongLanguage => $"{detected} detected   ·   Selected voice is {voice?.Language}. Choose a matching voice.",
                SpeechState.ChooseVoice when Personal(profile)=>"Choose Tiny Swara or Piper for this profile.",
                SpeechState.ChooseVoice => "Choose a compatible voice to continue.",
                SpeechState.MissingPack => profile != null && !Has("tone") ? "Your reference requires OpenVoice." : "The selected voice needs a local pack.",
                SpeechState.Terms => "Review the noncommercial terms for MMS before generating.",
                _ => generationFailure
            };
            setup.Visibility = DisplayIf(missing || generationFailure.Length != 0);
            guidanceActions.Visibility = DisplayIf(missing);
            bengaliPack.Visibility=DisplayIf(detected==ScriptLanguage.Bengali && health!=null && !Has("swara") && state!=SpeechState.Ready);
            Adapt();
        }
        // TextChanged follows layout. Capture edits synchronously so immediate Save or
        // navigation persists the last committed text, including Bengali composition.
        editor.TextChanging += (_,_) =>
        {
            if (scriptBox!=editor) return;
            vm.Draft = editor.Text;
            generationFailure = "";
            QueueDraft();
        };
        editor.TextChanged += (_,_) => { if (scriptBox==editor) Update(); };
        editor.SelectionChanged += (_,_) => UpdateSelection();
        editor.TextCompositionStarted += (_,_) => Update();
        editor.TextCompositionEnded += (_,_) => Update();
        editor.PreviewKeyDown += (_,e) =>
        {
            if (composing || e.Key is not (VirtualKey.Enter or VirtualKey.S)) return;
            if (!Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Control)
                .HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down)) return;
            e.Handled = true;
            if (e.KeyStatus.WasKeyDown) return;
            if (e.Key == VirtualKey.S) { SaveDraft(); Say("Draft saved locally."); }
            else if (generate.IsEnabled) Safe(() => Generate(editor.Text));
        };
        language.SelectionChanged += (_,_) => { if (language.SelectedIndex < 0) return; options = options with { Language = (string)language.SelectedItem }; vm.Voice = ""; QueueDraft(); Bind(); Update(); };
        model.SelectionChanged += (_,_) =>
        {
            if (binding || model.SelectedIndex < 0) return;
            vm.Voice = candidates[model.SelectedIndex].Id; QueueDraft(); Update();
        };
        reference.SelectionChanged += (_,_) =>
        {
            profile = reference.SelectedIndex <= 0 ? null : keys[reference.SelectedIndex - 1];
            if(Personal(profile))
            {
                var selected=protectedVoices.FirstOrDefault(x=>ProfilePrefix+x.Card.Id==profile);
                if(selected!=null)
                {
                    language.SelectedIndex=selected.Card.Voice switch {"en"=>0,"swara_mix"=>2,_=>1};
                    vm.Voice=selected.Card.Voice;
                }
            }
            else if(vm.Voice=="swara_mix") vm.Voice="auto";
            Bind();
            QueueDraft(); Update();
        };
        refreshNarrator = Update;
        Update();
    }
}
