using Microsoft.EntityFrameworkCore;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    // Delivery notes are kept separately from the narrator and rendering settings.
    Button UnavailableVoiceAction(string text, string reason)
    {
        var button = new Button { Content = text, IsEnabled = false, Style = Design("Command") };
        AutomationProperties.SetName(button, text);
        AutomationProperties.SetHelpText(button, reason);
        return button;
    }

    async Task RenderVoiceReading(string text,LocalVoice narrator,double speed,int gap,int pitch)
    {
        if(active!=null) throw new IOException("Wait for the current task or cancel it first.");
        if(!Workspaces.CanNarrate(narrator.Id,false,Noncommercial,Has))
            throw new IOException("Review the voice pack and terms in AI models.");
        var reading=new VoiceReading(narrator,text,Pronounced(text));
        var delivery=reading.CreateProject(narrator.Title+" reading",speed,gap,pitch);
        await Speak(text,null,narrator:narrator.Id,customTitle:delivery.Name,pitch:pitch,reading:delivery.Options);
        Say("Saved the reading in Generation history.");
    }

    async Task StartVoiceReading(string title, string script, LocalVoice voice, double speed, int pauseMs,int pitch=0)
    {
        if (string.IsNullOrWhiteSpace(script)) throw new IOException("Enter a reading first.");
        var reading = new VoiceReading(voice, script, Pronounced(script));
        if (!reading.Matches) throw new IOException("Choose a voice that matches the text after pronunciation rules.");
        var name = new TextBox { Header = "Project name", Text = title, MaxLength = 120 };
        var summary = Col(name, Label(voice.Title + "   /   " + voice.Model, 15, true),
            Label($"Speed {speed:0.00}×   ·   Sentence pause {pauseMs} ms"),
            Label("This saves a new script on this PC with an existing voice. Creative notes stay in this window. Your current draft stays in Projects.", 14, false, true));
        if(pitch!=0) summary.Children.Add(Label("Voice pitch   ·   "+DraftOptions.PitchLabel(pitch)));
        if (reading.Spoken != script)
            summary.Children.Add(Label("Pronunciation rules apply when speaking. The project keeps your original text.", 14, false, true));
        if (!await Confirm("Open in Text to speech", summary, "Create project")) return;
        await UseProject(reading.CreateProject(name.Text, speed, pauseMs,pitch));
    }

    void VoiceDesignDesk()
    {
        const string key = "Voice design";
        var description = Notes(key, "Voice description", "Describe an original character, texture and delivery.", true);
        var delivery = PreferenceChoice(key, "Delivery", ["Narration", "Dialogue", "Announcement"]);
        var pacing = Notes(key, "Pacing", "Pauses and emphasis");
        var reading = Notes(key, "Preview script", "Write a passage to try with a local narrator.", true);
        reading.FontSize = 19;
        reading.MinHeight = 152;
        var style = PreferenceChoice(key, "Tone", ["Neutral", "Warm", "Measured", "Bright", "Direct"]);
        var language = PreferenceChoice(key, "Intended language", ["Bengali", "English (US)", "Mixed"]);
        var title = Notes(key, "Character name", "Untitled character");
        var voice = Choice("Existing narrator", [], -1);
        var summary = Accent("");
        var designIdentity = new ContentControl { IsTabStop = false };
        var narrator = Label("", 16, true);
        var hint = Label("", 14, false, true);
        var candidates = Array.Empty<LocalVoice>();
        var open = Btn("Use script in editor", () => Safe(() => StartVoiceReading(
            string.IsNullOrWhiteSpace(title.Text) ? "Character reading" : title.Text,
            reading.Text, candidates[voice.SelectedIndex], 1, 180)), "\uE70F", true);
        var sample=Btn("Generate reading",()=>Safe(()=>RenderVoiceReading(
            reading.Text,candidates[voice.SelectedIndex],1,180,0)),"\uE768");
        void Update()
        {
            var selected = voice.SelectedIndex >= 0 && voice.SelectedIndex < candidates.Length ? candidates[voice.SelectedIndex] : null;
            var spoken = Pronounced(reading.Text);
            var valid = selected != null && new VoiceReading(selected, reading.Text, spoken).Matches;
            summary.Text = $"{style.SelectedItem}   /   {delivery.SelectedItem}   /   {language.SelectedItem}";
            open.IsEnabled = valid;
            sample.IsEnabled=valid && Workspaces.CanNarrate(selected!.Id,false,Noncommercial,Has);
            hint.Text = !valid && spoken != reading.Text ? "Check the intended language and pronunciation rules." :
                !valid ? "Match the intended language to your preview script." :
                selected?.Installed(Has) == true ? VoiceTerms(selected) : "Write now. Review the pack in the editor before generating.";
        }
        void BindNarrators()
        {
            candidates = LocalVoice.Catalog.Where(v => v.Language == language.SelectedItem as string).ToArray();
            voice.ItemsSource = candidates.Select(v => v.Title + " · " + v.Model).ToArray();
            voice.SelectedIndex = Math.Max(0, Array.FindIndex(candidates, v => v.Id == plans.Get(key, "Narrator")));
            UpdateNarrator();
            Update();
        }
        void UpdateNarrator()
        {
            if (voice.SelectedIndex < 0 || voice.SelectedIndex >= candidates.Length) return;
            var v=candidates[voice.SelectedIndex];
            designIdentity.Content=VoiceMark(v);
            narrator.Text=v.Title;
        }
        BindNarrators();
        voice.SelectionChanged += (_, _) =>
        {
            if (voice.SelectedIndex >= 0 && voice.SelectedIndex < candidates.Length)
                plans.Set(key, "Narrator", candidates[voice.SelectedIndex].Id);
            UpdateNarrator();
            Update();
        };
        reading.TextChanged += (_, _) => Update();
        language.SelectionChanged += (_, _) => BindNarrators();
        style.SelectionChanged += (_, _) => Update();
        delivery.SelectionChanged += (_, _) => Update();
        const string missing = "Creating a new voice needs a voice design model. Tone and delivery describe the character only.";
        var worksheet = Col(SectionTitle("Character direction"), title, description,
            Pair(delivery, style, true), Pair(language, pacing, true), Rule(), reading);
        var panel = Col(SectionTitle("Reading copy"), Row(designIdentity,narrator),summary,
            Label("Generate a saved take with an existing narrator. Direction notes stay separate.", 14, false, true), voice, hint, sample, open,
            Rule(), Label(missing, 14, false, true), UnavailableVoiceAction("Create synthetic voice", missing));
        Add(Pair(Heading(key), Quiet("Voice library", () => Go("Voice library"), "\uE720")),
            Split(worksheet, panel, 332), Label(SessionNote, 13, false, true));
    }

    int remixIndex, remixPause = 180, remixPitch;
    double remixSpeed = 1;

    void VoiceRemixDesk()
    {
        const string key = "Voice remixing";
        var narrators = VoiceReading.RemixVoices;
        var samples = db.Items.AsNoTracking().Where(x => x.Kind == "speech").Select(x => x.Voice).Distinct().ToHashSet();
        var source = Choice("Original narrator", narrators.Select(v => v.Title + " · " + v.Language).ToArray(), remixIndex);
        var identity = Col();
        var text = Notes(key, "Reading script", "Write one line for both readings.", true);
        text.FontSize = 19;
        var rate = new Slider { Minimum = .6, Maximum = 1.6, StepFrequency = .05, Value = remixSpeed };
        var gaps = new Slider { Minimum = 0, Maximum = 2000, StepFrequency = 10, Value = remixPause };
        AutomationProperties.SetName(rate, "Remix reading speed");
        AutomationProperties.SetName(gaps, "Remix sentence pause in milliseconds");
        var pitch=new Slider{Minimum=-3,Maximum=3,StepFrequency=1,TickFrequency=1,Value=remixPitch,IsThumbToolTipEnabled=false};
        AutomationProperties.SetName(pitch,"Remix voice pitch");
        int Shift()=>DraftOptions.HasPitch(narrators[remixIndex].Id,null)?remixPitch:0;
        var pitchValue=Accent("");
        var pitchPanel=Col(Columns(Label("Voice pitch",14,true),pitchValue,GridLength.Auto),pitch);
        var speedValue = Accent("");
        var pauseValue = Accent("");
        var hint = Label("", 14, false, true);
        var render=Btn("Generate reading",()=>Safe(()=>RenderVoiceReading(
            text.Text,narrators[remixIndex],remixSpeed,remixPause,Shift())),"\uE768",true);
        var next = Btn("Open adjusted script", () => Safe(() => StartVoiceReading(
            narrators[remixIndex].Title + " reading", text.Text, narrators[remixIndex], remixSpeed, remixPause,Shift())), "\uE70F");
        void Change()
        {
            remixSpeed = rate.Value;
            remixPause = (int)gaps.Value;
            remixPitch=(int)pitch.Value;
            pitchPanel.Visibility=DisplayIf(DraftOptions.HasPitch(narrators[remixIndex].Id,null));
            pitchValue.Text=DraftOptions.PitchLabel(remixPitch);
            speedValue.Text = $"{remixSpeed:0.00}×";
            pauseValue.Text = remixPause + " ms";
            var v = narrators[remixIndex];
            var reading = new VoiceReading(v, text.Text, Pronounced(text.Text));
            next.IsEnabled = reading.Matches;
            render.IsEnabled=reading.Matches && v.Installed(Has);
            hint.Text = !next.IsEnabled && reading.Spoken != text.Text ? "Check the narrator and pronunciation rules." :
                !next.IsEnabled ? "Use " + v.Language + " for this narrator." :
                LocalVoice.IsPair(v.Id) ? "Tiny Swara reads Bengali and Piper reads English. Both packs are needed to generate speech." :
                !render.IsEnabled ? "Install this narrator in AI models to generate a reading." :
                "Generate a saved take or open a new project with these settings.";
        }
        void SelectSource()
        {
            if (source.SelectedIndex < 0) return;
            remixIndex = source.SelectedIndex;
            var v = narrators[remixIndex];
            identity.Children.Clear();
            var preview = Quiet("Play saved sample", () => Safe(() => Audition(v.Id)), "\uE768");
            preview.IsEnabled = samples.Contains(v.Id);
            identity.Children.Add(Row(VoiceMark(v), Col(Label(v.Title, 18, true), Label(v.Model + "   ·   " + v.Language, 14, false, true))));
            identity.Children.Add(preview.IsEnabled ? preview : Label("No saved sample for this voice.", 14, false, true));
            if (!v.Installed(Has)) identity.Children.Add(Btn("Review pack", () => BrowseModels(v.PackToReview(Has))));
            Change();
        }
        source.SelectionChanged += (_, _) => SelectSource();
        rate.ValueChanged += (_, _) => Change();
        gaps.ValueChanged += (_, _) => Change();
        pitch.ValueChanged += (_, _) => Change();
        text.TextChanged += (_, _) => Change();
        SelectSource();
        var left = Col(SectionTitle("Source voice"), source, identity, Rule(), text,
            Quiet("Compare saved takes", () => Safe(Compare), "\uE8FD"));
        var right = Col(Columns(SectionTitle("Delivery"), Quiet("", () => { rate.Value = 1; gaps.Value = 180; pitch.Value=0; }, "\uE777", "Reset delivery settings"),GridLength.Auto),
            Columns(Label("Speaking speed", 14, true), speedValue, GridLength.Auto), rate,
            Columns(Label("Sentence pause", 14, true), pauseValue, GridLength.Auto), gaps, pitchPanel, hint, render, next);
        const string unavailable = "Changing vocal identity requires a remix model. Use Voice changer for conversion with an authorized reference.";
        Add(Pair(Heading(key), Quiet("Voice changer", () => Go(ChangePage), "\uE8D6")),
            Label("Adjust how a local narrator reads the script. Identity remixing is unavailable.",15,false,true),
            Split(left, right, 340), Rule(),
            Inspector("Timbre and character", Col(Notes(key, "Desired changes", "Texture and resonance notes", true),
                Label(unavailable, 14, false, true), UnavailableVoiceAction("Remix identity", unavailable))),
            Label(SessionNote, 13, false, true));
    }

    async Task CleanRecording(Item source,string expected,double start,double end,int level,bool keepNoise)
    {
        if(active!=null || current?.Id!=source.Id) throw new IOException("Select the source and wait for the current job.");
        using var cancel=new CancellationTokenSource();
        active=cancel;
        Stage.Text="Reducing steady noise";
        Job.Visibility=Visibility.Visible;
        Progress.IsIndeterminate=true;
        try
        {
            var copies=await TrackWork("Reduce steady noise · "+source.Title,async entry=>{
                entry.Update(false,null);
                refreshTasks?.Invoke();
                return await SteadyNoise.Run(db,source.Id,expected,start,end,level,keepNoise,cancel.Token);
            });
            if(page=="Voice isolator" && current?.Id==source.Id) await Preview(copies[0]);
            Say(keepNoise?"Clean speech and Removed sound saved in Audio files.":"Clean speech saved in Audio files.");
        }
        finally
        {
            active=null;
            Job.Visibility=Visibility.Collapsed;
            Progress.IsIndeterminate=false;
            if(page=="Voice isolator") Go(page);
        }
    }

    void VoiceIsolationDesk()
    {
        const string key = "Voice isolator";
        var recordings = db.Items.AsNoTracking().Where(i => i.Kind != "reference").OrderByDescending(i => i.Created).ToArray();
        var choice = Choice("Library recording", recordings.Select(item => item.Title + "   ·   " + Modified(item.Created)).ToArray(),
            Array.FindIndex(recordings, x => current?.Id == x.Id));
        choice.PlaceholderText = recordings.Length == 0 ? "Import an audio file to begin" : "Choose a recording";
        choice.IsEnabled = recordings.Length > 0;
        var result = Col();
        var label = Label("", 14, false, true);
        var controls=Col();
        void Refresh()
        {
            result.Children.Clear();
            controls.Children.Clear();
            var item = recordings.FirstOrDefault(x => x.Id == current?.Id);
            if (item == null || analysis is not { } scan)
            {
                result.Children.Add(SectionTitle("Listen to the original"));
                result.Children.Add(Label("Choose a recording to see its measured peaks and quiet passages. Private references are excluded.", 15, false, true));
                return;
            }
            result.Children.Add(Pair(SectionTitle(item.Title), Accent(SignatureSession.PlaybackTime(scan.seconds))));
            var start = Number("Start (s)", 0, 0, scan.seconds);
            var end = Number("End (s)", scan.seconds, 0, scan.seconds);
            result.Children.Add(SignalEditor(item,scan,start,end));
            foreach(var box in new[]{start,end})
                box.NumberFormatter=new Windows.Globalization.NumberFormatting.DecimalFormatter
                {
                    FractionDigits=3,
                    NumberRounder=new Windows.Globalization.NumberFormatting.IncrementNumberRounder { Increment=.001 }
                };
            AutomationProperties.SetName(start,"Noise sample start");
            AutomationProperties.SetName(end,"Noise sample end");
            var strength=Choice("Reduction",["Light","Balanced","Strong"],1);
            var keep=new CheckBox{Content="Also save removed sound"};
            AutomationProperties.SetName(keep,"Also save removed sound");
            ToolTipService.SetToolTip(keep,"The difference may include some speech. Keep it private.");
            var apply=Btn("Reduce steady noise",()=>Safe(()=>CleanRecording(item,scan.PcmHash,start.Value,end.Value,
                strength.SelectedIndex,keep.IsChecked==true)),"\uE768",true);
            var tip=Label("",14,false,true);
            void CheckSample()
            {
                var valid=SteadyNoise.Valid(start.Value,end.Value,scan.seconds);
                apply.IsEnabled=valid && active==null;
                tip.Text=valid?"Applies to the entire recording. Your original stays in the library."
                    :"Select 0.25 to 15 seconds of noise without speech. Leave some audio outside the selection.";
            }
            start.ValueChanged+=(_,_)=>CheckSample();
            end.ValueChanged+=(_,_)=>CheckSample();
            CheckSample();
            controls.Children.Add(Col(Pair(start,end,true),strength,keep,tip,apply));
            result.Children.Add(Inspector("Signal details",Label(scan.details, 14, false, true)));
            if (scan.LongestPause > 0)
                result.Children.Add(Quiet("Review longest pause", () =>
                {
                    if (current?.Id == item.Id && scrub != null) scrub.Value = scan.PauseStart;
                }, "\uE768"));
        }
        choice.SelectionChanged += (_, _) =>
        {
            if (choice.SelectedIndex < 0) return;
            var item = recordings[choice.SelectedIndex];
            if (current?.Id == item.Id) return;
            Safe(async () =>
            {
                try
                {
                    label.Text = "Reading the original…";
                    label.Visibility=Visibility.Visible;
                    if (!File.Exists(item.FileName)) throw new IOException("Audio is missing. Restore it from the asset library.");
                    await Preview(item);
                }
                finally
                {
                    if (page == key)
                    {
                        label.Text = "";
                        label.Visibility=Visibility.Collapsed;
                        choice.SelectedIndex = Array.FindIndex(recordings, x => x.Id == current?.Id);
                        Refresh();
                    }
                }
            });
        };
        void SelectionChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(SignatureSession.ExportContext)) return;
            DispatcherQueue.TryEnqueue(() =>
            {
                if (!result.IsLoaded || page != key) return;
                choice.SelectedIndex = Array.FindIndex(recordings, x => x.Id == current?.Id);
                Refresh();
            });
        }
        result.Loaded += (_, _) => { session.PropertyChanged += SelectionChanged; Refresh(); };
        result.Unloaded += (_, _) => session.PropertyChanged -= SelectionChanged;
        const string missing = "Isolating a voice from music or other speakers requires a separation model.";
        var settings = Col(SectionTitle("Steady noise"),
            Label("Sample a fan, hum or hiss on the waveform. Listen for speech in the removed sound before sharing.",14,false,true),
            controls,Rule(),Inspector("Voice separation",Col(
                PreferenceChoice(key, "Keep", ["Speech", "Background", "Both as separate files"]),
                Label(missing,14,false,true),UnavailableVoiceAction("Isolate voice",missing))),
            Btn("Open Audio Studio", () => Go("Timeline"), "\uE9D9"));
        label.Visibility=Visibility.Collapsed;
        var source = Col(choice, label, result);
        Add(Pair(Heading("Noise reduction"), Row(Quiet("Audio files", () => Go("Asset library"), "\uE8B9"),
            Btn("Import audio", () => Safe(() => Import(false)), "\uE8E5", true))), Split(source, settings, 320));
    }
}
