#if VOICEJIBON_UI_TEST && VOICEJIBON_DESIGN_REVIEW
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    ContentDialog? reviewDialog;
    bool reviewing, rejectReviewRequest;
    double rootLoaded, visibleFrame, interactiveFrame, healthStart, healthEnd;
    static double Age()
    {
        using var p=Process.GetCurrentProcess();
        return (DateTime.Now-p.StartTime).TotalMilliseconds;
    }
    // Read-only examples only in an explicit, empty-profile design review.
    string? labExample;
    void ShowLabExample(string example)
    {
        Add(Accent("Design preview   /   Sample data only   /   No recording or training",14));
        StackPanel Section(string title,string body) =>
            Col(Label(title,19,true),Label(body,15,false,true));
        if (labStep==0)
        {
            var review=example switch
            {
                "NoDevice" => ("Microphone unavailable","Connect a microphone, then reopen Recording. You can also import a local reference with permission.","No input device","Recording is unavailable until a device is connected."),
                "Permission" => ("Microphone access required","Allow microphone access in Windows privacy settings, then reopen Recording.","Permission required","Permission to record does not grant permission to use another person's voice."),
                "Noise" => ("Background noise","Move away from fans and other voices. Record a new take in a quieter space.","Review the room tone","Listen for steady noise in the pauses before saving a reference."),
                "Clipping" => ("Input clipping","Lower the input level or move farther from the microphone. Record another take.","Peak at the input limit","Distorted words can make this reference unsuitable."),
                _ => ("Insufficient audio","Record at least two seconds of clear speech. Leave a short pause at each end.","1.2 s of speech","This attempt is too short to save as a reference.")
            };
            Add(Split(Col(Section("Script reader","Practice script"),
                Card(Label("The river is quiet at dawn. A small boat is waiting by the bridge.",21))),
                Col(Section("Personal recording",review.Item3),Card(Col(Accent(review.Item1,17),Label(review.Item2,15))),
                    Section("Before saving",review.Item4)),390));
            return;
        }
        if (labStep==3)
        {
            bool stopped=example=="Interrupted";
            Add(Section("Personal voice adaptation","Example session   /   Local reference set"),
                Card(Col(Columns(Label(stopped?"Training interrupted":"Training in progress",18,true),Accent("40%",16),GridLength.Auto),
                    new ProgressBar {Minimum=0,Maximum=100,Value=40},
                    Label("Step 40 of 100     /     Last checkpoint at step 30",15,false,true))),
                Section(stopped?"Review the last checkpoint":"While training",
                    stopped?"Check available storage and review the saved checkpoint before deciding whether to retry. Keep the earlier model until evaluation is complete.":
                    "Keep the device connected to power. Evaluate the candidate on separate recordings before replacing a saved version."));
            return;
        }
        Add(Section("Evaluation results","Example comparison   /   Held-out sentences"),
            Card(Col(Columns(Label("Readability",16,true),Accent("3 of 4 reviewed",15),GridLength.Auto),
                Rule(),Label("One sentence needs another listen. Check the final word for truncation.",15))),
            Section("Speaker similarity","Pending independent listener review. Keep the previous version available."),
            Section("Version decision","Hold this example candidate until all four sentences have been reviewed."));
    }
    async Task ReviewPilot()
    {
        if (!freshReview || db.Items.Any() || vm.Draft.Length != 0) return;
        reviewing = true;
        Root.IsHitTestVisible = false;
        string folder = Directory.CreateDirectory(Path.Combine(App.Root,"review")).FullName;
        string log = Path.Combine(folder,"measurements.csv");
        var watch = Stopwatch.StartNew();
        File.WriteAllText(log,"view,widthDIP,heightDIP,scale,extent,viewport,workingMB,layoutMs\n");
        void Mark(string value) => File.AppendAllText(Path.Combine(folder,"checks.txt"),value + "\n");
        using var process = Process.GetCurrentProcess();
        Mark($"Process start to healthy review entry {(DateTime.Now-process.StartTime).TotalMilliseconds:F0} ms");
        Mark($"Windows contrast enabled {new Windows.UI.ViewManagement.AccessibilitySettings().HighContrast}");
        Mark($"Process to App {App.StartupMs:F0} ms, root loaded {rootLoaded:F0} ms, visible render callback {visibleFrame:F0} ms, interactive render callback {interactiveFrame:F0} ms");
        Mark($"Health start {healthStart:F0} ms, end {healthEnd:F0} ms, initialization {healthEnd-healthStart:F0} ms");
        await Task.Delay(1200);
        process.Refresh();
        Mark($"Idle sample after health {process.WorkingSet64/1048576d:F1} MiB");
        double layout = 0;
        void Visit(string route)
        {
            watch.Restart();
            Go(route);
            Root.UpdateLayout();
            layout = watch.Elapsed.TotalMilliseconds;
        }
        async Task Capture(string name, FrameworkElement? target = null)
        {
            await Task.Delay(330);
            var view = target ?? Root;
            var bitmap = new RenderTargetBitmap();
            await bitmap.RenderAsync(view);
            process.Refresh();
            File.AppendAllText(log, FormattableString.Invariant($"{name},{view.ActualWidth},{view.ActualHeight},{Root.XamlRoot.RasterizationScale},{Scroll.ExtentWidth},{Scroll.ViewportWidth},{process.WorkingSet64 / 1048576.0:F1},{layout:F1}\n"));
            layout = 0;
            using var stream = new InMemoryRandomAccessStream();
            var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId,stream);
            encoder.SetPixelData(BitmapPixelFormat.Bgra8,BitmapAlphaMode.Premultiplied,
                (uint)bitmap.PixelWidth,(uint)bitmap.PixelHeight,96,96,(await bitmap.GetPixelsAsync()).ToArray());
            await encoder.FlushAsync(); stream.Seek(0);
            await using var file = File.Create(Path.Combine(folder,name+".png"));
            await stream.AsStreamForRead().CopyToAsync(file);
        }
        async Task Modal(string name, Func<Task> show)
        {
            var route = page;
            var selection = current?.Id;
            reviewDialog = null;
            var from = FocusManager.GetFocusedElement(Root.XamlRoot);
            var task = show();
            for (int j=0;j<30 && reviewDialog==null && !task.IsCompleted;j++) await Task.Delay(100);
            await Task.Delay(450);
            if (reviewDialog is not { } dialog) { await task; throw new IOException("Missing dialog."); }
            try
            {
                FrameworkElement target = dialog;
                for (var element = dialog.Content as FrameworkElement; element != null;
                    element = VisualTreeHelper.GetParent(element) as FrameworkElement)
                {
                    if (element.ActualWidth > 0 && element.ActualWidth < Root.ActualWidth - 10)
                        target = element;
                    if (element.Name == "BackgroundElement") break;
                }
                await Capture(name, target);
            }
            catch (Exception error) { Mark("Capture failed "+name+" "+error.GetType().Name); }
            finally { dialog.Hide(); }
            await task;
            Mark($"{name} route preserved {page == route}, take preserved {current?.Id == selection}, focus restored {from != null && from == FocusManager.GetFocusedElement(Root.XamlRoot)}");
        }
        try
        {
            Root.RequestedTheme = ElementTheme.Light;
            Visit("Home"); await Capture("FirstVisit");
            if (Environment.GetEnvironmentVariable("VJ_LAB_EXAMPLES")=="1" && health != null && !health.Models.Any(m=>m.Installed))
            {
                Mark("Design examples only. No input, dataset or training job.");
                try
                {
                    foreach (var name in new[]{"NoDevice","Permission","Noise","Clipping","TooShort","Progress","Interrupted","Evaluation"})
                    {
                        labExample=name;
                        labStep=name switch { "Progress" or "Interrupted"=>3, "Evaluation"=>4, _=>0 };
                        Visit("Voice Lab");
                        await Capture("Lab"+name);
                    }
                }
                finally { labExample=null; labStep=0; }
            }
            if (health != null && !health.Models.Any(m => m.Installed)) { Mark("No packs installed"); return; }
            Visit("Create speech"); await Capture("Empty");
            var edit = scriptBox!;
            edit.Text = "ভোরের আলোয় নদীটা শান্ত। সেতুর কাছে একটি ছোট নৌকা অপেক্ষা করছে।";
            await Capture("Bengali");
            edit.Text = "ভোরের আলোয় নদীটা শান্ত।\rA small boat is waiting by the bridge.";
            await Task.Delay(400); await Capture("Mixed");
            edit.Text = string.Join("\r", Enumerable.Repeat(edit.Text,30));
            await Task.Delay(230);
            edit.Select(9,8);
            ChildOf<ScrollViewer>(edit)?.ChangeView(null,210,null,true);
            await Task.Delay(300);
            var text = edit.Text;
            vm.Speed = 1.15; pause = 250;
            Visit("Voice library");
            var pos = options.Position;
            Visit("Create speech");
            await Task.Delay(500);
            Mark($"Draft equal {scriptBox!.Text==text}, cursor {pos.Start}/{scriptBox.SelectionStart}, selection {pos.Length}/{scriptBox.SelectionLength}, scroll {pos.Vertical}/{ChildOf<ScrollViewer>(scriptBox)?.VerticalOffset}");
            using (var reopened = new Library())
            {
                var saved = DraftOptions.Load(reopened.Get("signature-draft"));
                Mark($"Reopened database draft {reopened.Get("draft") == text}, settings {saved.Speed == 1.15 && saved.Pause == 250 && saved.Position == pos}, voice {reopened.Get("voice") == "en"}");
            }
            vm.Speed = 1; pause = 180;
            vm.Voice = "swara"; vm.Draft = "ভোরের আলোয় নদীটা শান্ত।";
            Visit("Create speech"); await Capture("MissingPack");
            if (health?.Models.FirstOrDefault(m => m.Id=="swara" && !m.Installed) is { } pack)
            {
                Visit("AI models");
                await Modal("PackReview", () => ReviewPack(pack));
            }
            vm.Voice = "en"; vm.Draft = "The river is quiet at dawn. A small boat is waiting by the bridge.";
            options = options with { Title="River at dawn",Position=new(0,0,0) };
            Visit("Create speech"); await Capture("English");
            if (Has("en"))
            {
                rejectReviewRequest=true;
                await Generate(vm.Draft);
                rejectReviewRequest=false;
                await Capture("GenerationError");
                Note.IsOpen=false; generationFailure=""; refreshNarrator?.Invoke();
                var render=Stopwatch.StartNew();
                var full = Speak(vm.Draft,null,customTitle:"River at dawn");
                if (active != null)
                {
                    await Capture("Generating");
                    if (active != null) await Modal("KeepRunning",ReviewCancellation);
                }
                var a = await full;
                Mark($"Request to first preview including modal {render.ElapsedMilliseconds} ms");
                var before = current?.Id;
                scrub!.Value=1.25;
                Mark($"Seek requested 1.25, observed {reader!.CurrentTime.TotalSeconds:F3} s");
                muted=true; reader.Volume=0;
                try
                {
                    var time=reader.CurrentTime;
                    ToggleAudio();
                    await Task.Delay(420);
                    Mark($"Muted playback advanced {reader.CurrentTime > time}, take stable {current?.Id==before}");
                    if(output?.PlaybackState==NAudio.Wave.PlaybackState.Playing) ToggleAudio();
                }
                catch(IOException) {Mark("Audio output unavailable");}
                finally {muted=false; reader.Volume=(float)volume;}
                refreshNarrator?.Invoke();
                Mark("Full take " + session.ExportContext?.Duration);
                await Capture("Generated");
                vm.Speed=1.15;
                await Speak(vm.Draft,null,customTitle:"Faster narration");
                vm.Speed=1;
                await Modal("History",History);
                await Modal("Compare",Compare);
                var shortTake = await Speak("The river is quiet at dawn.",null,customTitle:"Short take");
                Mark("Short take " + session.ExportContext?.Duration);
                await Modal("Export",ExportSelected);
                if (session.ExportContext?.Id != shortTake.Id) throw new IOException("Selection changed.");
                var copy = Path.Combine(folder,"export-check.wav");
                await ProcessAudio(session.ExportContext.Source,copy,generated:"yes");
                Mark($"Selected export duration {Media.Scan(copy).seconds:F4} s");
                AppWindow.Resize(new(750,660)); await Task.Delay(500);
                await Capture("CompactPlayer");
                await Modal("CompactCompare",Compare);
                AppWindow.Resize(new(640,460)); await Task.Delay(500);
                await Capture("SmallPlayer");
                await Modal("SmallExport",ExportSelected);
                Mark($"Small generation button {generateButton?.ActualWidth} x {generateButton?.ActualHeight}, visible {generateButton?.Visibility}");
                collapsedAudio=false;
                AppWindow.Resize(new(1440,900)); await Task.Delay(500);
                await Preview(a);
                ClearPlayer();
            }
            Visit("Home"); await Capture("Home");
            Visit("Voice library"); await Capture("Library");
            await Modal("VoiceDetails",()=>VoiceDetail(LocalVoice.Get("en")!));
            voiceGrid = true;
            Visit("Voice library"); await Capture("VoiceGrid");
            voiceGrid = false;
            Visit("Regional voices"); await Capture("Regional");
            division="Rangpur"; district="All districts"; Visit("Regional voices"); await Capture("Rangpur");
            division="Sylhet"; district="Sylhet";
            mapMode=false; Visit("Regional voices"); await Capture("RegionList");
            mapMode=true;
            Visit("Voice Lab"); await Capture("Lab");
            await Modal("Rights",()=>Consent());
            labStep=1; Visit("Voice Lab"); await Capture("Recordings");
            labStep=2; Visit("Voice Lab"); await Capture("Dataset");
            labStep=0;
            Visit("Create speech");
            try { await Preview(new Item { Title = "Absent media" }); }
            catch (IOException) { ClearPlayer(); Say("The source file is missing. Open Projects to select another take.",true); }
            await Capture("MissingFile");
            Note.IsOpen = false;
            Root.RequestedTheme = ElementTheme.Dark;
            Visit("Create speech"); await Capture("DarkSpeech");
            Visit("Home"); await Capture("DarkHome");
            Visit("Regional voices"); await Capture("DarkRegion");
            Visit("Voice library"); await Capture("DarkLibrary");
            Visit("Voice Lab"); await Capture("DarkLab");
            if (AppWindow.Presenter is Microsoft.UI.Windowing.OverlappedPresenter size)
            {
                size.PreferredMaximumWidth = 4096;
                size.PreferredMaximumHeight = 2400;
            }
            Root.RequestedTheme = ElementTheme.Default;
            foreach (var (width,height) in new[] { (1280,720),(1366,768),(1600,900),(1920,1080),(2560,1440),(3840,2160),(750,660),(640,460) })
            {
                AppWindow.Resize(new(width,height));
                await Task.Delay(400);
                Visit("Create speech"); await Capture($"Client{width}");
            }
            var probes = Path.Combine(folder,"layout-probes.csv");
            File.WriteAllText(probes,"requestedPixels,scaleTarget,actualWidthDIP,actualHeightDIP,actualScale,extent,viewport,editorWidth,editorHeight\n");
            foreach (var (w,h) in new[] { (1280,720),(1366,768),(1600,900),(1920,1080),(2560,1440),(3840,2160) })
            foreach (var factor in new[] { 1d, 1.25, 1.5, 1.75, 2 })
            {
                AppWindow.Resize(new((int)Math.Round(w/factor), (int)Math.Round(h/factor)));
                await Task.Delay(260);
                Root.UpdateLayout();
                File.AppendAllText(probes,FormattableString.Invariant($"{w}x{h},{factor},{Root.ActualWidth},{Root.ActualHeight},{Root.XamlRoot.RasterizationScale},{Scroll.ExtentWidth},{Scroll.ViewportWidth},{scriptBox!.ActualWidth},{scriptBox.ActualHeight}\n"));
            }
            AppWindow.Resize(new(920,720)); await Task.Delay(400);
            foreach (var name in new[] { "Home","Voice library","Regional voices","Voice Lab" })
            {
                Visit(name); await Capture("Compact"+name.Replace(" ",""));
            }
            AppWindow.Resize(new(1280,720));
            if (AppWindow.Presenter is Microsoft.UI.Windowing.OverlappedPresenter presenter)
            {
                presenter.Maximize(); await Task.Delay(600);
                Visit("Home"); await Capture("Maximized");
                presenter.Restore();
            }
            Mark("Finished");
        }
        catch (Exception ex) { Mark(ex.GetType().Name+" "+ex.StackTrace); throw; }
        finally
        {
            reviewing=false; Root.IsHitTestVisible=true;
            AppWindow.Resize(new(1160,800)); Go("Home");
        }
    }
}
#endif
