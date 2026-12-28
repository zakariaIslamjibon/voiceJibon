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
    // Keep a failed passage only for its unedited draft. A caret move can clear the selection.
    (string Project, string Draft, string Text, int Start, string? Profile)? failedPassage;
    int scriptRevision;
    string? pendingPassageProject;
    void ForgetPassage()
    {
        var key=PassageRetry.Key(Documents.Active);
        if(db.Get(key).Length>0) db.Put(key,"");
        pendingPassageProject=null;
        failedPassage=null;
        generationFailure="";
    }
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
        ForgetPassage();
        scriptRevision++;
        SaveDraft(); Go("Create speech"); return true;
    }
    Task<bool> OpenDraft(Item item) => ReplaceDraft(item.Title, item.Script, item.Voice);
    async Task Pronunciation()
    {
        var project=Documents.Active;
        bool local=project!="" && options.ProjectRules!=null;
        var shared=db.Get("dict");
        var own=options.ProjectRules??"";
        var scope=Choice("Use rules from",["Shared dictionary","This project"],local?1:0);
        scope.Visibility=DisplayIf(project!="");
        var hint=Label("",13,false,true);
        var dict = new TextBox { Header = "One rule per line", PlaceholderText = "Dr.=Doctor",
            Text = local?own:shared, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, Height = 140 };
        bool canChoose=project!="" && profile==null;
        var loanwords=new CheckBox {Content="Use Bengali for common English words",IsChecked=options.BengaliLoanwords,
            Visibility=DisplayIf(canChoose)};
        var example=Label("This project only. Applies to single lowercase words like office between Bengali words.",13,false,true);
        example.Visibility=DisplayIf(canChoose);
        var forms=new CheckBox {Content="Read Bengali word endings, PIN and OTP in Bengali",
            IsChecked=options.BengaliMixedForms,Visibility=DisplayIf(canChoose)};
        var formsExample=Label("Applies to familiar words with a Bengali suffix and codes in a Bengali context. Check the reading below.",13,false,true);
        formsExample.Visibility=DisplayIf(canChoose);
        var preview=Label("",15);
        preview.MaxLines=3;
        preview.TextTrimming=TextTrimming.CharacterEllipsis;
        void UpdatePreview()
        {
            var input=scriptBox?.Text ?? vm.Draft;
            hint.Text=local?"These rules replace shared rules for this script. Leave blank to read it as written.":
                options.ProjectRules!=null?"Saving the shared dictionary clears this project's own rules.":"Shared rules apply wherever the shared dictionary is used.";
            var proposed=options with {ProjectRules=local?dict.Text:null,Profile=profile,
                BengaliLoanwords=canChoose && loanwords.IsChecked==true,
                BengaliMixedForms=canChoose && forms.IsChecked==true};
            var spoken=proposed.ReadText(input,dict.Text);
            preview.Text=local && input.Length>0 && spoken.Length==0?"Check the rules and the length of the result.":spoken;
            preview.Visibility=DisplayIf(input.Length>0);
        }
        loanwords.Checked+=(_,_)=>UpdatePreview();
        loanwords.Unchecked+=(_,_)=>UpdatePreview();
        forms.Checked+=(_,_)=>UpdatePreview();
        forms.Unchecked+=(_,_)=>UpdatePreview();
        dict.TextChanged+=(_,_)=>UpdatePreview();
        scope.SelectionChanged+=(_,_)=>{
            if(local) own=dict.Text;
            else shared=dict.Text;
            local=scope.SelectedIndex==1;
            dict.Text=local?own:shared;
            UpdatePreview();
        };
        UpdatePreview();
        var body=Col(Label("Use text=replacement. Rules run in order and leave the saved script unchanged."),
            scope,hint,dict,loanwords,example,forms,formsExample,Label("Script after replacements",13,true),preview);
        if (await Confirm("Pronunciation", new ScrollViewer {Content=body,MaxHeight=Math.Max(105,Root.ActualHeight-230)}, "Save rules"))
        {
            if(Documents.Active!=project || active!=null || renderingParagraphs)
                throw new IOException("Finish the current task and reopen Pronunciation for this project.");
            if(local && (dict.Text.Length>8192 ||
                PronunciationRules.Apply(string.IsNullOrEmpty(vm.Draft)?" ":vm.Draft,dict.Text,true).Length==0))
                throw new IOException("Use up to 128 text=replacement rules and 8,192 characters. Check the spoken result.");
            if(!local) db.Put("dict",dict.Text);
            var before=options;
            options=options with {ProjectRules=local?dict.Text:null,
                BengaliLoanwords=canChoose?loanwords.IsChecked==true:options.BengaliLoanwords,
                BengaliMixedForms=canChoose?forms.IsChecked==true:options.BengaliMixedForms};
            try { SaveDraft(); }
            catch { options=before;throw; }
            refreshNarrator?.Invoke();
        }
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
    SpeechState Readiness(string text) => SpokenStatus(ScriptReading(text));
    SpeechState SpokenStatus(string text) =>
        profile!=null && !Personal(profile) && !db.ReferenceAvailable(profile)?SpeechState.ChooseVoice:
        Personal(profile) && vm.Voice=="swara_mix" ?
            active!=null?SpeechState.Working:string.IsNullOrWhiteSpace(text)?SpeechState.Empty:!SupportsPreview(vm.Voice)?SpeechState.MissingPack:SpeechState.Ready :
        Personal(profile) && vm.Voice is "auto" or "bn"?SpeechState.ChooseVoice:
        SignatureSession.Status(text,vm.Voice,health != null,Noncommercial,profile != null,Has,active != null);
    async Task Generate(string text, bool passageOnly = false, int? retryStart = null)
    {
        if (composing || Readiness(text) != SpeechState.Ready) return;
        SaveDraft();
        var project=Personal(profile)?Documents.Active:Documents.EnsureForRender();
        var draft=vm.Draft;
        var version=scriptRevision;
        var source=profile;
        var voice=vm.Voice;
        var start=retryStart ?? scriptBox?.SelectionStart ?? -1;
        var key=PassageRetry.Key(project);
        if(passageOnly && (start<0 || start>draft.Length-text.Length ||
            !draft.AsSpan(start,text.Length).SequenceEqual(text)))
            throw new IOException("Select the passage again before generating.");
        bool saved=false;
        bool original=passageOnly && source==null;
        if(original)
        {
            var checkpoint=PassageRetry.Create(project,draft,voice,start,text.Length);
            if(checkpoint.Length==0) throw new IOException("Choose a voice and select the text again.");
            db.Put(key,checkpoint);
            pendingPassageProject=project;
        }
        else ForgetPassage();
        failedPassage=null;
        generationFailure="";
        void Failed(bool cancelled)
        {
            if(project!=Documents.Active || version!=scriptRevision || vm.Draft!=draft || profile!=source) return;
            if(passageOnly && !saved)
            {
                failedPassage=(project,draft,text,start,source);
                generationFailure=cancelled ? "Passage cancelled. Retry when ready." :
                    "The selected passage failed. Retry it with the current voice.";
            }
            else if(!cancelled)
                generationFailure=saved ? "The passage was saved. Select it from History." :
                    "Generation failed. Your draft is safe. Review the voice and try again.";
            refreshNarrator?.Invoke();
        }
        try
        {
#if VOICEJIBON_UI_TEST && VOICEJIBON_DESIGN_REVIEW
            if (rejectReviewRequest) throw new IOException("Isolated test only. The speech request was rejected.");
#endif
            await Speak(text,source,projectId:project,customTitle:string.IsNullOrWhiteSpace(options.Title) ? null : options.Title,
                passageSaved:original ? () => saved=true : null,pitch:options.PitchFor(voice,source));
            if (page == "Create speech") { refreshSpeechTools?.Invoke(); refreshNarrator?.Invoke(); }
        }
        catch (OperationCanceledException) { Failed(true); throw; }
        catch (Exception ex) { Failed(false); Report(ex); }
        finally { pendingPassageProject=null; }
    }
    void SpeechDesk()
    {
        var project=Documents.Active;
        if (failedPassage is { } previous && (previous.Project!=project || previous.Draft!=vm.Draft || previous.Profile!=profile))
        {
            failedPassage=null;
            generationFailure="";
        }
        if(failedPassage==null && active==null &&
            PassageRetry.Load(db.Get(PassageRetry.Key(project)),project,vm.Draft,vm.Voice,profile) is { } pending)
        {
            failedPassage=(project,vm.Draft,vm.Draft.Substring(pending.Start,pending.Length),pending.Start,null);
            generationFailure="Unfinished passage. Review the text and voice before retrying.";
        }
        var title = new TextBox { Text = options.Title, PlaceholderText = "Untitled script", MaxLength = 120,
            FontSize = Token("SectionSize"), FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, BorderThickness = new(0) };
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
        var count = Label("",13,false,true);
        count.VerticalAlignment=VerticalAlignment.Center;
        draftIndicator = Label(vm.Draft.Length == 0 ? "New draft" : "Saved locally",13,false,true);
        AutomationProperties.SetLiveSetting(draftIndicator,Microsoft.UI.Xaml.Automation.Peers.AutomationLiveSetting.Polite);
        var guidance = Label("",14,true);
        var details = Label("",13,false,true);
        var generate = Btn("Generate speech", () => Safe(() => Generate(editor.Text)), "\uE8BD", true);
        generateButton = generate;
        ToolTipService.SetToolTip(generate,"Generate speech (Ctrl + Enter)");
        var selection = Btn("Render selection", () => Safe(() => Generate(editor.SelectedText, passageOnly:true)));
        var batch = Btn("Render paragraphs", () => Safe(Batch));
        var dialogue = Btn("Assign speakers", () => Safe(() => CreateDialogue(editor.Text)), "\uE716");
        ToolTipService.SetToolTip(dialogue,"Copy the script to Podcasts and assign a narrator to each turn");
        var passage = Quiet("", () => Safe(() => Generate(editor.SelectedText, passageOnly:true)), "\uE768", "Generate selected text");
        var menu = new MenuFlyout();
        void ScriptAction(string title, Action run, Func<bool> canRun)
        {
            var entry = new MenuFlyoutItem { Text = title };
            entry.Click += (_,_) => { if (!composing && canRun()) run(); };
            menu.Opening += (_,_) => entry.IsEnabled = !composing && canRun();
            menu.Items.Add(entry);
        }
        ScriptAction("Generate selected text", () => Safe(() => Generate(editor.SelectedText, passageOnly:true)), () => selection.IsEnabled);
        ScriptAction("Render paragraphs", () => Safe(Batch), () => batch.IsEnabled);
        ScriptAction("Assign speakers in Podcasts", () => Safe(() => CreateDialogue(editor.Text)), () => dialogue.IsEnabled);
        ScriptAction("Pronunciation", () => Safe(Pronunciation), () => true);
        ScriptAction("Bengali phrase readings",()=>Safe(EditPhraseReadings),()=>profile==null && active==null);
        ScriptAction("Listening bookmarks",()=>Safe(ListeningBookmarks),CanBookmark);
        var more = Quiet("", () => { }, "\uE712", "Script actions");
        more.Flyout = menu;
        var speed = new Slider { Minimum = .6, Maximum = 1.6, StepFrequency = .05, Value = vm.Speed };
        Slider PauseControl(string name,int value)
        {
            var slider=new Slider { Minimum=0, Maximum=2000, StepFrequency=50, Value=value };
            AutomationProperties.SetName(slider,name+" (ms)");
            return slider;
        }
        StackPanel PauseRow(string title,Slider slider)
        {
            var value=Accent($"{slider.Value:0} ms");
            slider.ValueChanged+=(_,e)=>value.Text=$"{e.NewValue:0} ms";
            var panel=Col(Columns(Label(title,14,true),value,GridLength.Auto),slider);
            panel.Spacing=0;
            return panel;
        }
        var gap=PauseControl("Sentence pause",pause);
        var paragraph=PauseControl("Paragraph pause",options.ParagraphPause??pause);
        var linked=new CheckBox { Content="Match sentence pause", IsChecked=options.ParagraphPause==null };
        paragraph.IsEnabled=linked.IsChecked!=true;
        void LinkPauses(object sender,RoutedEventArgs e)
        {
            paragraph.IsEnabled=linked.IsChecked!=true;
            if(!paragraph.IsEnabled) paragraph.Value=pause;
            options=options with {ParagraphPause=paragraph.IsEnabled?(int)paragraph.Value:null};
            QueueDraft();
        }
        linked.Checked+=LinkPauses;
        linked.Unchecked+=LinkPauses;
        paragraph.ValueChanged+=(_,e)=>{
            if(linked.IsChecked==true) return;
            options=options with {ParagraphPause=(int)e.NewValue};
            QueueDraft();
        };
        AutomationProperties.SetName(speed, "Speaking speed");
        var factor = Accent($"{vm.Speed:0.00}x");
        var reset = Quiet("", () => speed.Value = 1, "\uE777", "Reset speed to 1.00x");
        var rate = Col(Columns(Label("Speaking speed",14,true),Row(factor,reset),GridLength.Auto),speed);
        rate.Spacing = 0;
        var pitch=new Slider{Minimum=-3,Maximum=3,StepFrequency=1,TickFrequency=1,
            Value=Math.Clamp(options.Pitch,-3,3),IsThumbToolTipEnabled=false};
        AutomationProperties.SetName(pitch,"Voice pitch");
        var pitchValue=Accent(DraftOptions.PitchLabel((int)pitch.Value));
        var natural=Quiet("",()=>pitch.Value=0,"\uE777","Reset pitch to natural");
        var pitchPanel=Col(Columns(Label("Voice pitch",14,true),Row(pitchValue,natural),GridLength.Auto),pitch);
        pitchPanel.Spacing=0;
        pitch.ValueChanged+=(_,e)=>{
            options=options with {Pitch=(int)e.NewValue};
            pitchValue.Text=DraftOptions.PitchLabel(options.Pitch);
            QueueDraft();
        };
        speed.ValueChanged += (_,e) => { vm.Speed = e.NewValue; factor.Text = $"{vm.Speed:0.00}x"; QueueDraft(); };
        gap.ValueChanged += (_,e) => { pause = (int)e.NewValue; if(linked.IsChecked==true) paragraph.Value=pause; QueueDraft(); };
        var style=Choice("Reading style",ReadingStyle.Choices.Select(s=>s.Name).ToArray(),-1);
        style.PlaceholderText="Custom";
        bool selectingStyle=false;
        void RefreshStyle()
        {
            if(selectingStyle) return;
            selectingStyle=true;
            try
            {
                bool supportsPitch=DraftOptions.HasPitch(vm.Voice,profile);
                style.SelectedIndex=ReadingStyle.Match(vm.Speed,pause,options.ParagraphPause,options.Pitch,supportsPitch);
                ToolTipService.SetToolTip(style,supportsPitch ?
                    "Adjust speed, pitch and pauses together. Fine-tune any slider below." :
                    "Adjust speed and pauses together. Fine-tune any slider below.");
            }
            finally { selectingStyle=false; }
        }
        style.SelectionChanged+=(_,_)=>{
            if(selectingStyle || style.SelectedIndex<0 || !DraftOptions.HasSpeed(vm.Voice)) return;
            var selected=ReadingStyle.Choices[style.SelectedIndex];
            selectingStyle=true;
            try
            {
                speed.Value=selected.Speed;
                if(DraftOptions.HasPitch(vm.Voice,profile)) pitch.Value=selected.Pitch;
                linked.IsChecked=selected.Paragraph==null;
                gap.Value=selected.Pause;
                paragraph.Value=selected.Paragraph??selected.Pause;
            }
            finally { selectingStyle=false; }
            RefreshStyle();
            QueueDraft();
        };
        speed.ValueChanged+=(_,_)=>RefreshStyle();
        pitch.ValueChanged+=(_,_)=>RefreshStyle();
        paragraph.ValueChanged+=(_,_)=>RefreshStyle();
        gap.ValueChanged+=(_,_)=>RefreshStyle();
        linked.Checked+=(_,_)=>RefreshStyle();
        linked.Unchecked+=(_,_)=>RefreshStyle();
        var refs = ConfirmedReferences();
        SavedVoice[] protectedVoices=[];
        try {protectedVoices=sets.Store.Profiles();}
        catch {Say("Check your Windows account to use protected profiles.",true);}
        var keys=refs.Select(x=>x.Id).Concat(protectedVoices.Select(x=>ProfilePrefix+x.Card.Id)).ToList();
        var names=refs.Select(x=>x.Title).Concat(protectedVoices.Select(x=>x.Card.Name+" · OpenVoice")).ToList();
        if(profile!=null && !keys.Contains(profile)) {keys.Add(profile!);names.Add("Unavailable profile");}
        var reference = Choice("Voice profile", ["Original voice", ..names], keys.IndexOf(profile??"")+1);
        var languages = new[] { "English (US)", "Bengali", "Mixed" };
        var language = Choice("Language", languages, Array.IndexOf(languages,LocalVoice.Get(vm.Voice)?.Language ?? options.Language));
        var model = Choice("Voice and model", [], -1);
        LocalVoice[] candidates = [];
        bool binding = false;
        void Bind()
        {
            binding = true;
            candidates = LocalVoice.Catalog.Where(v => v.Language == language.SelectedItem as string &&
                (profile == null || !LocalVoice.IsPair(v.Id))).ToArray();
            if(Personal(profile) && language.SelectedIndex==2)
                candidates=[new("swara_mix","English + Bengali","Mixed","Tiny Swara + Piper","swara")];
            model.ItemsSource = candidates.Select(v => v.Title.StartsWith(v.Model,StringComparison.Ordinal) ? v.Title : v.Title+" · "+v.Model).ToArray();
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
        string? MixedChoice(ScriptLanguage language) => SignatureSession.MixedChoice(language,
            vm.Voice, active!=null, Noncommercial, Has, profile!=null);
        var mixedVoice=Btn("Switch to Mixed",()=>{
            if(Personal(profile))
            {
                if(!SupportsPreview("swara_mix") || active!=null) return;
                language.SelectedIndex=2;model.SelectedIndex=0;
                return;
            }
            if(MixedChoice(SignatureSession.Detect(ScriptReading(editor.Text))) is not { } choice) return;
            language.SelectedIndex=2;
            model.SelectedIndex=Array.FindIndex(candidates,x=>x.Id==choice);
        });
        string matchId="";
        var matchVoice=Btn("Use Bengali voice",()=>{
            if(Personal(profile) || active!=null)return;
            var selected=LocalVoice.Catalog.FirstOrDefault(v=>v.Id==matchId && v.Installed(Has));
            if(selected==null)return;
            language.SelectedIndex=Array.IndexOf(languages,selected.Language);
            model.SelectedIndex=Array.FindIndex(candidates,v=>v.Id==selected.Id);
        });
        var guidanceActions = Row(matchVoice,mixedVoice,bengaliPack,Quiet("Find compatible voices", () => { filterForScript = true; Go("Voice library"); }, "\uE721"),
            Quiet("Review voice packs", () =>
            {
                var selected=LocalVoice.Get(vm.Voice);
                if(profile==null && selected!=null && !selected.Installed(Has))
                    BrowseModels(selected.PackToReview(Has));
                else Go("AI models");
            }, "\uE950"));
        var retry = Btn("Retry passage", () =>
        {
            if (scriptBox == editor && failedPassage is { } failed &&
                failed.Project == Documents.Active && failed.Draft == editor.Text && failed.Profile==profile)
                Safe(() => Generate(failed.Text, passageOnly:true, retryStart:failed.Start));
        });
        var excerpt = Label("",14,false,true);
        excerpt.MaxLines = 1;
        excerpt.TextTrimming = TextTrimming.CharacterEllipsis;
        excerpt.VerticalAlignment = VerticalAlignment.Center;
        var dismiss=Btn("Dismiss",()=>{ ForgetPassage(); refreshNarrator?.Invoke(); });
        AutomationProperties.SetName(dismiss,"Dismiss passage retry");
        var recovery = Columns(excerpt,Row(retry,dismiss),GridLength.Auto,8);
        var setup = Col(guidance,recovery,guidanceActions);
        var savedSamples = db.Items.AsNoTracking().Where(i => i.Kind == "speech").Select(i => i.Voice).Distinct().ToHashSet();
        var preview = Quiet("Preview", () => Safe(() => Audition(vm.Voice)), "\uE768");
        var privateNotice=Label("Private takes are temporary. Export before leaving. An external copy requires redistribution permission.",13,false,true);
        var choose=Btn("Choose voice",()=>Safe(ChooseNarrator),"\uE77B");
        var voiceActions=Row(choose,preview,Quiet("", () => Go("Voice library"), "\uE720","Voice library"));
        var voiceBlock=Col(language,model,details);
        voiceBlock.Spacing=Token("SpaceSmall");
        var phrases=Quiet("Phrase readings",()=>Safe(EditPhraseReadings),"\uE736","Bengali phrase readings");
        var settingsPanel = Col(voiceBlock,voiceActions,privateNotice,style,rate,Row(dialogue,phrases),
            Inspector("Advanced settings",Col(pitchPanel,
            Row(Quiet("Pronunciation", () => Safe(Pronunciation), "\uE736"),
                Quiet("Regions", () => Go("Regional voices"), "\uE774", "Explore Bangladesh regional voices")),
            PauseRow("Sentence pause",gap),PauseRow("Paragraph pause",paragraph),linked,
                Label("A new line uses only the paragraph pause. Zero adds no silence.",13,false,true),
                reference,Row(selection,batch))),
            Row(Quiet("Recent takes", () => Safe(History), "\uE81C"), Quiet("Compare takes", () => Safe(Compare), "\uE8FD")));
        settingsPanel.Spacing=Token("SpaceSmall");
        var (inspector,versions,refreshTakes)=SpeechTools(settingsPanel);

        var drawer = new Expander { Header = "Voice settings and history", HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch };
        var right = Col();
        var undoText = Quiet("", () => { if (!composing && editor.CanUndo) editor.Undo(); }, "\uE7A7", "Undo (Ctrl + Z)");
        var redoText = Quiet("", () => { if (!composing && editor.CanRedo) editor.Redo(); }, "\uE7A6", "Redo (Ctrl + Y)");
        var tools = Row(undoText, redoText, passage, more);
        ScriptAction("Save draft (Ctrl + S)", () => Safe(() => { SaveDraft(); Say("Draft saved locally."); return Task.CompletedTask; }), () => true);
        var divider=Rule();divider.Margin=new(0);
        var scriptHeader=Columns(title,tools,GridLength.Auto);
        var contents=Col(scriptHeader,divider,editor,setup,versions);
        var panel=Card(contents);
        var earlier=Label("Earlier take selected",13,false,true);
        var footerText=Row(count,draftIndicator,earlier);
        footerText.VerticalAlignment=VerticalAlignment.Center;
        var compactTakes=Quiet("",()=>Safe(History),"\uE81C","Recent takes");
        var footer = Columns(footerText,Row(compactTakes,generate),GridLength.Auto,8);
        footer.MaxWidth = Token("WritingWidth");
        EditorDock.Children.Add(new Border {Style=Design("Dock"),Child=footer});
        double inspectorWidth=Token("InspectorWidth");
        var inspectorSurface=Card(right);
        inspectorSurface.Padding=new(13);
        var area = Columns(panel,inspectorSurface,new(inspectorWidth),Token("SectionGap"));
        var voiceSummary=Label("",14,true);
        voiceSummary.MaxLines=1;
        voiceSummary.TextTrimming=TextTrimming.CharacterEllipsis;
        drawer.Header=voiceSummary;
        AutomationProperties.SetName(drawer,"Voice settings and history");
        async Task ImportScript()
        {
            var file = await Pick(".txt",".docx",".epub");
            if (file != null) await ReplaceDraft(Path.GetFileNameWithoutExtension(file),await Task.Run(() => DocumentReader.Read(file)));
        }
        ActionPanel FileActions() => Row(Quiet("Import text",()=>Safe(ImportScript),"\uE8E5"),
            Quiet("Templates",()=>Go("Templates"),"\uE8A5"),Btn("New script",()=>Safe(()=>NewProject()),"\uE710"));
        var top = Pair(Heading("Text to Speech"),FileActions());
        var smallActions = FileActions();
        inspector.Children.Insert(0,smallActions);
        Add(top,drawer,area);
        bool bengali = false;
        void Adapt()
        {
            bool low = Root.ActualHeight < 520;
            draftIndicator!.Visibility=DisplayIf(Scroll.ActualWidth>590 || Root.ActualHeight>=420);
            top.Visibility = DisplayIf(!low);
            smallActions.Visibility = DisplayIf(low);
            // At the shortest viewport the dock otherwise cuts through the first line.
            bool tiny=low && Scroll.ViewportHeight is >0 and <210;
            if(tiny && scriptHeader.Parent==contents)
            {
                contents.Children.Remove(scriptHeader);
                contents.Children.Remove(setup);
                inspector.Children.Insert(0,scriptHeader);
                inspector.Children.Insert(0,setup);
            }
            else if(!tiny && scriptHeader.Parent==inspector)
            {
                inspector.Children.Remove(scriptHeader);
                inspector.Children.Remove(setup);
                contents.Children.Insert(0,scriptHeader);
                contents.Children.Add(setup);
            }
            var narrator=LocalVoice.Get(vm.Voice)?.Title ?? model.SelectedItem as string ?? "Choose voice";
            voiceSummary.Text=tiny && setup.Visibility==Visibility.Visible
                ? "Review settings   ·   "+guidance.Text
                : (tiny?"Script and voice":"Voice settings")+"   ·   "+narrator;
            AutomationProperties.SetItemStatus(drawer,narrator);
            divider.Visibility=DisplayIf(!low);
            contents.Spacing=low ? 0 : Token("SpaceTiny");
            panel.Padding = low ? new(8,4,8,4) : new(12,8,12,12);
            var inline = SignatureSession.InspectorFits(Scroll.ViewportWidth - Body.Margin.Left - Body.Margin.Right, Root.ActualHeight);
            if (inline && right.Children.Count == 0) { drawer.Content = null; right.Children.Add(inspector); }
            if (!inline && drawer.Content == null) { right.Children.Clear(); drawer.Content = inspector; }
            drawer.Visibility = DisplayIf(!inline);
            inspectorSurface.Visibility=DisplayIf(inline);
            compactTakes.Visibility=DisplayIf(!inline && current is { Kind:"speech" or "cloned speech", PrivatePath:null });
            area.ColumnDefinitions[1].Width = new(inline ? inspectorWidth : 0);
            area.ColumnSpacing = inline ? Token("ColumnGap") : 0;
            editor.Padding=tiny ? new(8,0,8,0) : new(8);
            double viewport=Scroll.ActualHeight;
            double overhead = tiny ? 76 : low ? 132 : inline ? 184 : 256;
            if(!tiny && setup.Visibility == Visibility.Visible)overhead+=Math.Max(84,setup.ActualHeight);
            bool showPair=versions.Children.Count>0 && !low && viewport>=425 && profile==null;
            versions.Visibility=DisplayIf(showPair);
            if(showPair)overhead+=Math.Max(80,versions.ActualHeight+10);
            editor.Height=Math.Clamp(viewport-overhead,low?76:116,1100);

        }
        updateEditorLayout = Adapt;
        area.SizeChanged += (_,_) => { if (scriptBox == editor) Adapt(); };
        void UpdateSelection()
        {
            selection.IsEnabled = passage.IsEnabled = !composing && editor.SelectionLength>0 && Readiness(editor.SelectedText) == SpeechState.Ready;
            passage.Visibility = DisplayIf(editor.SelectionLength > 0);
        }
        void Update()
        {
            var spoken=ScriptReading(editor.Text);
            var state = SpokenStatus(spoken);
            var detected = SignatureSession.Detect(spoken);
            bool useBengali = SignatureSession.Detect(editor.Text) is ScriptLanguage.Bengali or ScriptLanguage.Mixed;
            if (bengali != useBengali || editor.FontSize!=Token(useBengali?"BengaliText":"EditorText"))
            {
                bengali = useBengali;
                editor.FontFamily = new FontFamily(bengali ? "Nirmala UI, Segoe UI Variable" : "Segoe UI Variable, Nirmala UI");
                editor.FontSize = Token(bengali ? "BengaliText" : "EditorText");
            }
            var voice = LocalVoice.Get(vm.Voice);
            bool missing = state is not (SpeechState.Empty or SpeechState.Ready or SpeechState.Working);
            generate.IsEnabled = !composing && state == SpeechState.Ready;
            UpdateSelection();
            dialogue.IsEnabled = !composing && active == null && !string.IsNullOrWhiteSpace(editor.Text);
            batch.IsEnabled = generate.IsEnabled && !Personal(profile);
            bool savedSample=voice!=null && (savedSamples.Contains(voice.Id) || current is { Kind: "speech" } take && take.Voice==voice.Id);
            choose.IsEnabled=profile==null && active==null && !composing;
            phrases.Visibility=DisplayIf(profile==null && (detected==ScriptLanguage.Mixed ||
                options.BengaliPhraseRules!=null || SignatureSession.Detect(editor.Text)==ScriptLanguage.Mixed));
            phrases.IsEnabled=choose.IsEnabled;
            preview.IsEnabled = !Personal(profile) && active==null && voice!=null && (savedSample || profile==null && Demo(voice.Id)!=null);
            ToolTipService.SetToolTip(preview,savedSample ? "Play the latest saved take for this voice" :
                preview.IsEnabled ? "Play the included voice sample" : "Select an original voice with a sample");
            pitchPanel.Visibility=DisplayIf(DraftOptions.HasPitch(vm.Voice,profile));
            rate.Visibility = DisplayIf(DraftOptions.HasSpeed(vm.Voice));
            style.Visibility=rate.Visibility;
            style.IsEnabled=active==null && cloneGeneration==null;
            RefreshStyle();
            refreshPlayerPage?.Invoke();
            earlier.Visibility=DisplayIf(Root.ActualWidth>=904 && current is {Kind:"speech"} selected &&
                (selected.Voice!=vm.Voice || profile!=null ||
                 selected.Script.ReplaceLineEndings()!=editor.Text.ReplaceLineEndings()));
            count.Text = state==SpeechState.Empty ? "Write or import a script" : $"{System.Globalization.StringInfo.ParseCombiningCharacters(editor.Text).Length:N0} characters" + (generationFailure.Length>0 ? "   ·   Retry" : state == SpeechState.Ready ? "   ·   Ready" : state == SpeechState.Working ? "   ·   Working" : "");
            privateNotice.Visibility=DisplayIf(Personal(profile));
            details.Text = Personal(profile)?(reference.SelectedItem+" · Private take"):
                voice == null ? "Select a narrator." : voice.Installed(Has) ? detected==ScriptLanguage.Mixed ? "The voice may change between languages." : "Voice pack installed" : health == null ? vm.Status : "Voice pack required";
            var choice=MixedChoice(detected);
            var switchable=Personal(profile)?detected==ScriptLanguage.Mixed && vm.Voice!="swara_mix" && active==null && SupportsPreview("swara_mix"):
                choice!=null;
            var mixedLabel=!Personal(profile) && switchable && LocalVoice.IsPair(choice) ? "Use Tiny Swara + Piper" : "Switch to Mixed";
            mixedVoice.Content=mixedLabel;
            AutomationProperties.SetName(mixedVoice,mixedLabel);
            mixedVoice.Visibility=DisplayIf(switchable);
            matchId=detected switch {ScriptLanguage.Bengali=>"swara",ScriptLanguage.English=>"en",_=>""};
            var fallback=LocalVoice.Get(matchId);
            matchVoice.Visibility=DisplayIf(!Personal(profile) && active==null &&
                (state is SpeechState.WrongLanguage or SpeechState.ChooseVoice or SpeechState.MissingPack) &&
                fallback?.Installed(Has)==true && vm.Voice!=fallback.Id);
            matchVoice.Content="Use "+fallback?.Title;
            AutomationProperties.SetName(matchVoice,(string)matchVoice.Content);
            guidance.Text = state switch
            {
                SpeechState.Offline => vm.Status,
                SpeechState.WrongLanguage when detected == ScriptLanguage.Mixed => switchable ?
                    "Bengali and English detected. Switch voices to read both languages." :
                    Personal(profile)?"Mixed private speech needs Tiny Swara, Piper and OpenVoice V2.":
                    profile!=null ? "Use the original voice with Tiny Swara and Piper, or review the MMS terms for this reference." :
                    "Install Tiny Swara and Piper for mixed speech, or review the MMS option.",
                SpeechState.WrongLanguage when detected == ScriptLanguage.Other => "This script needs a supported language. Your text is preserved.",
                SpeechState.WrongLanguage => $"{detected} detected   ·   Selected voice is {voice?.Language}. Choose a matching voice.",
                SpeechState.ChooseVoice when Personal(profile)=>"Choose Tiny Swara or Piper for this profile.",
                SpeechState.ChooseVoice when profile!=null=>"Choose Original voice or a reference with confirmed permission.",
                SpeechState.ChooseVoice => "Choose a compatible voice to continue.",
                SpeechState.MissingPack when LocalVoice.IsPair(vm.Voice) => !Has("swara") && !Has("en") ?
                    "Install Tiny Swara and Piper in AI models." : !Has("en") ? "Install Piper in AI models." : "Install Tiny Swara in AI models.",
                SpeechState.MissingPack => profile != null && !Has("tone") ? "Your reference requires OpenVoice." : "The selected voice needs a local pack.",
                SpeechState.Terms => "Review the noncommercial terms for MMS before generating.",
                _ => generationFailure
            };
            recovery.Visibility = DisplayIf(failedPassage != null);
            excerpt.Text = failedPassage?.Text ?? "";
            retry.IsEnabled = !composing && failedPassage is { } failed && Readiness(failed.Text) == SpeechState.Ready;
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
            if(vm.Draft==editor.Text) return;
            vm.Draft = editor.Text;
            scriptRevision++;
            if(failedPassage!=null || pendingPassageProject==Documents.Active) ForgetPassage();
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
            if(failedPassage!=null) ForgetPassage();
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
            else if(vm.Voice=="swara_mix") vm.Voice=profile==null && Has("swara") && Has("en") ? "bilingual" : "auto";
            else if(profile!=null && LocalVoice.IsPair(vm.Voice)) vm.Voice="";
            Bind();
            refreshTakes();
            QueueDraft(); Update();
        };
        refreshSpeechTools=()=>{refreshTakes();Adapt();};
        refreshTakes();
        refreshNarrator = Update;
        Update();
    }
}
