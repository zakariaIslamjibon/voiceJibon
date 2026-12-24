#if VOICEJIBON_UI_TEST && VOICEJIBON_DESIGN_REVIEW
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    async Task VerifyVoiceDesk(Action<string> mark, Func<string,FrameworkElement?,Task> capture,
        Func<string,Func<Task>,Task> modal)
    {
        if (!reviewing || !freshReview) throw new IOException("Use an isolated voice review profile.");
        void Verify(bool valid, string what)
        {
            mark("Voice review " + what + " " + valid);
            if (!valid) throw new IOException("Voice review failed at " + what);
        }
        async Task Visit(string route)
        {
            Go(route);
            Root.UpdateLayout();
            await Task.Delay(160);
            Verify(page == route, "opened " + route);
        }
        async Task Shot(string name)
        {
            await capture("Voice-" + name, null);
            Verify(Scroll.ScrollableWidth <= 1, name + " fits viewport");
        }
        T Control<T>(string label) where T : FrameworkElement =>
            DescendantsOf<T>(Body).FirstOrDefault(x => AutomationProperties.GetName(x) == label)
            ?? throw new IOException("Missing voice review control " + label);
        async Task Click(string name)
        {
            var b = Control<Button>(name);
            Verify(b.IsEnabled, name + " enabled");
            ((IInvokeProvider)new ButtonAutomationPeer(b).GetPattern(PatternInterface.Invoke)).Invoke();
            await Task.Delay(320);
        }

        var originalTheme = Root.RequestedTheme;
        var oldSize = AppWindow.Size;
        var oldDraft = vm.Draft;
        var selected = current?.Id;
        var originalLab = (labAdvanced, labStep, practice);
        var region = (mapMode, division, district, variety);
        var browser = (voiceGrid, voiceStyle, voiceFilter, voiceSort, voiceQuery);
        try
        {
            AppWindow.Resize(new(1330,930));
            Root.RequestedTheme = ElementTheme.Light;
            await Task.Delay(460);
            await Visit("Voice design");
            const string words = "নদীর ধারে সকাল।";
            Control<TextBox>("Character name").Text = "River guide";
            Control<TextBox>("Voice description").Text = "A calm narrator for a short documentary about a morning ferry.";
            Control<TextBox>("Pacing").Text = "Pause after place names";
            Control<TextBox>("Preview script").Text = words;
            Control<ComboBox>("Tone").SelectedIndex = 1;
            await Shot("Direction");
            var use = Control<Button>("Use script in editor");
            Verify(use.IsEnabled, "matched Bengali reading");
            use.Focus(FocusState.Keyboard);
            await modal("Voice-Reading",()=>StartVoiceReading("River guide", words, LocalVoice.Get("swara")!,1,180));
            Verify(page == "Voice design" && vm.Draft == oldDraft, "reading dismissal preserved draft");

            await Visit("Voice remixing");
            Control<ComboBox>("Original narrator").SelectedIndex = 1;
            Control<TextBox>("Reading script").Text = words;
            Control<Slider>("Remix reading speed").Value = 1.15;
            Control<Slider>("Remix sentence pause in milliseconds").Value = 240;
            await Shot("Adjusted");
            Verify(Control<Button>("Open adjusted script").IsEnabled && Math.Abs(remixSpeed-1.15)<.001 && remixPause==240,
                "delivery changes");
            await Visit("Voice design");
            Verify(Control<TextBox>("Preview script").Text == words && (string)Control<ComboBox>("Tone").SelectedItem=="Warm",
                "direction restored");
            await Visit("Voice isolator");
            var separation=Control<Expander>("Voice separation");
            separation.IsExpanded=true;
            await Task.Delay(250);
            Verify(!Control<Button>("Isolate voice").IsEnabled, "unavailable separation blocked");
            separation.IsExpanded=false;
            await Shot("Original");

            voiceGrid = false;
            voiceStyle = voiceFilter = 0;
            voiceQuery = "";
            await Visit("Voice library");
            await Click("Show grid");
            Control<ComboBox>("Voice type").SelectedIndex = 1;
            Verify(voiceGrid && voiceStyle == 1, "filtered voice grid");
            await Shot("Filtered");
            Control<Button>("Compare voices").Focus(FocusState.Keyboard);
            await modal("Voice-Compare",CompareLibraryVoices);
            Verify(current?.Id==selected,"comparison kept selected audio");

            mapMode = true;
            await Visit("Regional voices");
            await Click("List");
            await Click("Chattogram");
            var districts = Control<ComboBox>("District");
            districts.SelectedItem = "Cox's Bazar";
            Verify(!mapMode && district=="Cox's Bazar" && division=="Chattogram" &&
                Workspaces.Districts.Values.Sum(list=>list.Length)==64,"district list selection");
            await Shot("District");
            await Click("Map");
            Verify(mapMode && district=="Cox's Bazar","district retained on map");
            await Shot("Division");

            practice = "";
            labAdvanced = false;
            labStep = 0;
            await Visit("Voice Lab");
            await Click("Add passage");
            Verify(practice==CloneSession.Scripts[0] && mic==null,"practice text without recording");
            await Shot("Guided");
            Control<ComboBox>("Voice Lab mode").SelectedIndex = 1;
            await Task.Delay(270);
            Verify(labAdvanced && practice==CloneSession.Scripts[0], "mode retains practice text");
            await Click("Evaluation");
            Verify(labStep==4 && mic==null,"evaluation without training");
            await Shot("Advanced");
            await Click("Model versions");
            await Shot("Versions");

            Root.RequestedTheme=ElementTheme.Dark;
            await Visit("Create speech");
            var episodes = new ProductionStore(db,"podcast").All();
            scriptBox!.Focus(FocusState.Keyboard);
            await modal("Voice-Dialogue",()=>CreateDialogue("Narrator: The ferry is here.\nGuide: নৌকাটি ঘাটে এসে থামল।"));
            Verify(episodes.SequenceEqual(new ProductionStore(db,"podcast").All()) && vm.Draft==oldDraft &&
                current?.Id==selected, "dialogue dismissal preserved draft, episodes and selection");
            mark("Finished voice review");
        }
        finally
        {
            (labAdvanced, labStep, practice) = originalLab;
            (mapMode, division, district, variety) = region;
            (voiceGrid, voiceStyle, voiceFilter, voiceSort, voiceQuery) = browser;
            Root.RequestedTheme = originalTheme;
            AppWindow.Resize(oldSize);
        }
    }
}
#endif
