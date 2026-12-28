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
    FrameworkElement ReviewDialogFrame(ContentDialog dialog)
    {
        FrameworkElement target = dialog;
        for (var element = dialog.Content as FrameworkElement; element != null;
            element = VisualTreeHelper.GetParent(element) as FrameworkElement)
        {
            if (element.ActualWidth > 0 && element.ActualWidth < Root.ActualWidth - 10)
                target = element;
            if (element.Name == "BackgroundElement") break;
        }
        return target;
    }

    async Task ReviewPilot()
    {
        bool resumeVoice=Environment.GetEnvironmentVariable("VJ_CLONE_REVIEW")=="restart" &&
            File.Exists(Path.Combine(App.Root,"review","fixture.txt"));
        bool resumeEditor=(Environment.GetEnvironmentVariable("VJ_MEDIA_CHECK") is "speech-restart" or "history-restart") &&
            File.Exists(Path.Combine(App.Root,"review","speech-ready.txt"));
        var longTest=Environment.GetEnvironmentVariable("VJ_MEDIA_CHECK");
        var resumeBook=(longTest is "book-continue" or "book-reopen") &&
            File.Exists(Path.Combine(App.Root,"review","chapter-checkpoint.txt"));
        var resumeTurn=(longTest is "turn-restart" or "turn-pauses" or "turn-pauses-restart") && File.Exists(Path.Combine(App.Root,"review","turn-selection.txt"));
        var resumeEmphasis=longTest=="emphasis-restart" && File.Exists(Path.Combine(App.Root,"review","emphasis.txt"));
        var resumeMixed=resumeEmphasis || (longTest is "mixed-render" or "mixed-restart" or "loanwords-restart" or "core-voice-restart" or "phrases-restart") &&
            File.Exists(Path.Combine(App.Root,"review","mixed-project.txt"));
        var resumeTitles=longTest=="titles-restart" &&
            File.Exists(Path.Combine(App.Root,"review","titles.txt"));
        var resumeLibrary=longTest=="library-voice-restart" &&
            File.Exists(Path.Combine(App.Root,"review","voice-choices.txt"));
        var resumeTemperature=longTest=="temperature-restart" &&
            File.Exists(Path.Combine(App.Root,"review","temperatures.txt"));
        var resumeBatch=(longTest is "batch30-restart" or "batch30-rules") &&
            File.Exists(Path.Combine(App.Root,"review","batch30.txt"));
        var resumeCommit=(longTest is "paragraph-restart" or "paragraph-damage") && File.Exists(Path.Combine(App.Root,"review","paragraph-proof.txt"));
        var resumeLong=longTest=="reading-restart" && File.Exists(Path.Combine(App.Root,"review","reading-proof.txt"));
        if (!resumeBook && !resumeTurn && !resumeMixed && !resumeTitles && !resumeLibrary && !resumeTemperature && !resumeBatch && !resumeCommit && !resumeLong && !resumeEditor && (!freshReview && !resumeVoice || db.Items.Any() || vm.Draft.Length != 0)) return;
        reviewing = true;
        Root.IsHitTestVisible = false;
        string folder = Directory.CreateDirectory(Path.Combine(App.Root,"review")).FullName;
        string log = Path.Combine(folder,resumeLong?"reading-restart.csv":resumeEditor?"speech-restart.csv":resumeVoice?"restart.csv":"measurements.csv");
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
                var target = ReviewDialogFrame(dialog);
                if(FocusManager.GetFocusedElement(Root.XamlRoot) is Button focused)
                    Mark($"{name} focus {focused.Content}, default {dialog.DefaultButton}");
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
            if(longTest is "book-begin" or "book-continue" or "book-reopen")
            {
                await VerifyLongBook(folder,Mark,Visit,longTest);
                return;
            }
            if(longTest is "turn-pauses" or "turn-pauses-restart")
            {
                await VerifyTurnPauses(folder,Mark,Visit,Capture,longTest=="turn-pauses-restart");
                return;
            }
            if(longTest is "turn" or "turn-restart")
            {
                await VerifyTurnRecovery(folder,Mark,Visit,resumeTurn);
                return;
            }
            if(longTest is "emphasis" or "emphasis-restart")
            {
                await ReviewEmphasis(folder,Mark,Capture,resumeEmphasis);
                return;
            }
            if(longTest is "core-voice" or "core-voice-restart")
            {
                await ReviewCoreVoice(folder,Mark,Capture,longTest=="core-voice-restart");
                return;
            }
            if(longTest is "phrases" or "phrases-restart")
            {
                await CheckPhraseReadings(folder,Mark,Capture,longTest=="phrases-restart");
                return;
            }
            if(longTest is "loanwords" or "loanwords-restart")
            {
                await CheckLoanwords(folder,Mark,Capture,longTest=="loanwords-restart");
                return;
            }
            if(longTest is "mixed-missing" or "mixed-render" or "mixed-restart")
            {
                await CheckMixedReading(folder,Mark,Capture,longTest);
                return;
            }
            if(longTest is "titles" or "titles-restart")
            {
                await CheckTitleReading(folder,Mark,resumeTitles);
                return;
            }
            if(longTest is "library-voice" or "library-voice-restart")
            {
                await CheckLibrarySelection(folder,Mark,Capture,resumeLibrary);
                return;
            }
            if(longTest is "temperature" or "temperature-restart")
            {
                await CheckTemperatureVoices(folder,Mark,Visit,Capture,resumeTemperature);
                return;
            }
            if(longTest is "batch30" or "batch30-restart" or "batch30-rules")
            {
                await CheckLongBatch(folder,Mark,Visit,longTest,Capture);
                return;
            }
            if(longTest is "paragraph-gap" or "paragraph-restart" or "paragraph-damage")
            {
                await CheckParagraphCommit(folder,Mark,Visit,resumeCommit);
                return;
            }
            if(longTest=="rate")
            {
                await ReviewSpeakingSpeed(folder,Mark);
                return;
            }
            if(longTest is "reading" or "reading-restart")
            {
                await ReviewLongReading(folder,Mark,Visit,Capture,resumeLong);
                return;
            }
            if(Environment.GetEnvironmentVariable("VJ_MEDIA_CHECK") is "speech-interface" or "speech-restart" or "history-restart")
            {
                await ReviewSpeechInterface(folder,Mark,Visit,Capture,Modal,resumeEditor);
                return;
            }
            if(Environment.GetEnvironmentVariable("VJ_MEDIA_CHECK")=="interface")
            {
                await ReviewInterface(folder,Mark,Visit,Capture,Modal);
                Mark("Finished interface");
                return;
            }
            if (Environment.GetEnvironmentVariable("VJ_MEDIA_CHECK") is "bengali" or "dictionary" or "insert" or "words" or "pair" or "pitch" or "pauses" or "passage" or "spoken" or "speaker" or "profiles" or "metrics" or "noise" or "book" or "paragraphs" or "dialogue" or "final" or "polish" or "layout" or "interaction" or "editors" or "support" or "voice" or "creative")
            {
                await VerifySignature(Mark, Visit, Capture, Modal);
                return;
            }
            if(Environment.GetEnvironmentVariable("VJ_MEDIA_CHECK") is "1" or "timeline" or "effects" or "developer" or "video" or "flows")
            {
                await VerifyMediaDesk(folder,Mark,Visit,Capture);
                return;
            }
            if(Environment.GetEnvironmentVariable("VJ_CLONE_REVIEW") is "start" or "restart")
            {
                await ReviewClone(folder,resumeVoice,Mark,Visit,Capture);
                return;
            }
            if(Environment.GetEnvironmentVariable("VJ_DATASET_REVIEW")=="1")
            {
                if(sets.Store.List().Length!=0) throw new IOException("Use an empty dataset profile.");
                void CheckSet(bool valid,string note)
                {
                    Mark(note+" "+valid);
                    if(!valid) throw new IOException(note);
                }
                async Task Shot(string name)
                {
                    Note.IsOpen=false;
                    await Task.Delay(280);
                    await Capture(name);
                    var left=Body.TransformToVisual(Root).TransformPoint(new Windows.Foundation.Point()).X;
                    var right=left+Body.ActualWidth;
                    File.AppendAllText(Path.Combine(folder,"layout-v8.csv"),
                        FormattableString.Invariant($"{name},{Root.ActualWidth},{left},{right},{Scroll.ScrollableWidth}\n"));
                    if(left< -1 || right>Root.ActualWidth+1 || Scroll.ScrollableWidth>1)
                        Mark("Inspect bounds "+name);
                }
                async Task DatasetSize(int x,int y)
                {
                    AppWindow.Resize(new(x,y));await Task.Delay(550);
                }
                File.WriteAllText(Path.Combine(folder,"layout-v8.csv"),"view,root,left,right,horizontalScroll\n");
                await DatasetSize(1380,860);
                Visit(DatasetPage);
                await Shot("Empty");
                ShowSet(sets.Store.Create());
                await Shot("New");
                var title=ChildOf<TextBox>(Body)!;
                title.Text="সিলেটের সকাল";await Task.Delay(850);
                CheckSet(sets.Store.Get(sets.Current!.Id).Name==title.Text,"Bengali draft persisted");
                var draft=sets.Store.Save(sets.Current with {Description="Morning passages for a private listening session.",
                    Varieties="সিলেটি, বাংলা",Locations=["Sylhet / Sylhet","Sylhet / Habiganj"],Environment="Quiet room",
                    Background="Speaker-provided language notes",Pronunciation="Review names and place words."},"Recording notes");
                ShowSet(draft);
                await Shot("Information");
                var notes=ChildOf<Expander>(Body)!;
                notes.IsExpanded=true;await Task.Delay(410);
                Scroll.ChangeView(null,256,null,true);
                await Shot("Metadata");
                AdvanceSet(1);
                var choice=ChildOf<ComboBox>(Body)!;
                CheckSet(choice.SelectedIndex<0,"No implied ownership");
                await Shot("PermissionBlank");
                var grant=new VoiceRights {Owner="Licensed dataset",Source="Synthetic test tones",Speaker="Demo A",
                    Evidence="Local test fixture",Confirmed=true,Granted=sets.Store.Today, Purposes=VoiceUse.Synthesis};
                ShowSet(sets.Store.UpdateRights(sets.Current!,grant));
                await Shot("Rights");
                AdvanceSet(-1); AdvanceSet(1);
                CheckSet(sets.Current!.Rights==grant,"Back and forward preserve grant");
                AdvanceSet(1);
                string TestWave(string name,int hz,bool quiet=false)
                {
                    var path=Path.Combine(folder,name+".wav");
                    using var wav=new NAudio.Wave.WaveFileWriter(path,new NAudio.Wave.WaveFormat(22050,1));
                    var sine=Enumerable.Range(0,22050*6).Select(j=>(short)((quiet && j<90000?0:7400)*
                        Math.Sin(2*Math.PI*j*hz/22050)*Math.Pow(Math.Sin(j/4100d),2))).ToArray();
                    wav.WriteSamples(sine,0,sine.Length);
                    return path;
                }
                var sampleA=TestWave("সকালের নদী",280);
                var sampleB=TestWave("Room check",370,true);
                await AddPrivate([sampleA,sampleB]);
                CheckSet(sets.Current!.Clips.Length==2 && !db.Items.Any(),"Two private clips outside general assets");
                var first=sets.Current!.Clips[0] with {Transcript="ভোরের আলোয় ছোট্ট নৌকা। সকাল ৮টা।"};
                var written=sets.Store.Save(sets.Current with {Clips=[first,sets.Current.Clips[1]]},"Transcript edited");
                ShowSet(written);
                await Shot("Recordings");
                await Modal("Transcript",()=>EditClip(written,first));
                await Modal("Remove",()=>RemovePrivate(written,first));
                try {await AddPrivate([sampleA]);throw new InvalidOperationException();}
                catch(IOException e)
                {
                    CheckSet(e.Message.Contains("Duplicate") && sets.Store.Get(written.Id).Clips.Length==2,"Duplicate rejected");
                    Say(e.Message,true);await Capture("Duplicate");
                }
                using(var preview=sets.Store.Open(written,first.Id))
                using(var sink=new NAudio.Wave.WaveOutEvent())
                {
                    sink.Init(preview);sink.Volume=0;sink.Play();await Task.Delay(480);sink.Pause();
                    CheckSet(preview.Position>0 && sink.PlaybackState==NAudio.Wave.PlaybackState.Paused,"Muted private device play and pause");
                }
                AdvanceSet(1);await Shot("Quality");
                CheckSet(privateWork==null && sets.Missing.Length==0,"Audio integrity rechecked");
                var qualityProfile=ChildOf<ComboBox>(Body)!;
                qualityProfile.SelectedIndex=1;await Shot("MultiTake");
                CheckSet(sets.Current!.Policy=="OpenVoice multi-take","Optional profile saved");
                ChildOf<ComboBox>(Body)!.SelectedIndex=0;await Task.Delay(500);
                CheckSet(sets.Current.Policy=="General audio","General audio restored");
                AdvanceSet(1);await Shot("Review");
                AdvanceSet(1);await Shot("Details");
                var complete=sets.Current!;
                var changed=sets.Store.Duplicate(complete);
                await Modal("Delete",()=>DeleteSet(changed));
                await Modal("Withdraw",()=>WithdrawSet(changed));
                await Modal("HistoryV8",()=>SetHistory(complete));
                CheckSet(sets.Store.Dependencies(complete).Shared==2,"Shared copies retained on dismiss");
                var withdrawn=sets.Store.UpdateRights(changed,grant,true);
                ShowSet(withdrawn,2);await Shot("Withdrawn");
                CheckSet(sets.Store.Get(complete.Id).Rights.Withdrawn!=null,"Copy withdrawal propagated");
                var fresh=sets.Store.Create("Studio passages");
                var allowed=sets.Store.UpdateRights(fresh,grant with {Speaker="Demo B",Purposes=VoiceUse.None});
                var audioSet=await sets.Add(allowed,[sampleA],null,false,false,default);
                var finalSet=sets.Store.Save(audioSet with {Step=0},"Saved");
                var mediaKey=finalSet.Clips.Single().Media;
                db.Database.ExecuteSqlInterpolated($"DELETE FROM DatasetMedia WHERE Media={mediaKey}");
                Visit(DatasetPage);await Shot("RecoveryList");
                CheckSet(sets.Unavailable.Contains(finalSet.Id),"Missing media visible in library");
                ShowSet(finalSet,3);await Shot("Recovery");
                await AddPrivate([sampleA],finalSet.Clips[0].Id,true);
                CheckSet(sets.Missing.Length==0,"Recovered exact private audio");
                await Shot("Restored");
                var activeSet=sets.Current!;
                sets.Store.Create("নতুন কথোপকথন");
                Visit(DatasetPage);await Shot("Library");
                sets.Query="সিলেট";Visit(DatasetPage);await Shot("SearchV8");sets.Query="";
                Root.RequestedTheme=ElementTheme.Dark;
                Visit(DatasetPage);await Shot("DarkLibrary");
                ShowSet(activeSet,3);await Shot("DarkAudio");
                if(AppWindow.Presenter is Microsoft.UI.Windowing.OverlappedPresenter maxSet)
                {
                    maxSet.Maximize();await Task.Delay(650);ShowSet(activeSet,0);await Shot("MaxDetails");
                    maxSet.Restore();await Task.Delay(550);
                }
                await DatasetSize(1280,720);ShowSet(activeSet,2);await Shot("LaptopRights");
                await DatasetSize(960,660);Visit(DatasetPage);await Shot("MidLibrary");
                await DatasetSize(640,460);
                foreach(var theme in new[]{ElementTheme.Dark,ElementTheme.Light})
                {
                    Root.RequestedTheme=theme;
                    Visit(DatasetPage);await Shot("Compact"+theme+"Library");
                    foreach(var n in new[]{0,1,2,3,4})
                    {
                        ShowSet(activeSet,n);
                        await Shot("Compact"+theme+n);
                    }
                }
                await DatasetSize(640,360);
                ShowSet(activeSet,2);await Shot("ShortestRights");
                Visit("Create speech");
                scriptBox!.Text="নদীর পাড়ে। সকাল ৮টা। Chapter 2";await Task.Delay(500);
                await DatasetSize(640,360);await Shot("TinyEditor");
                await DatasetSize(1380,860);await Shot("Mixed");
                CheckSet(db.Items.Count()==0 && !db.Preferences.Any(x=>x.Key.StartsWith("take-")),"No public dataset media or takes");
                await Import(false,TestWave("Layout sample",312));
                Visit("Create speech");
                scriptBox!.Text="নদীর পাড়ে শ্রাবণের বৃষ্টি।\rশহরে এখন সকাল ৮টা।";
                await DatasetSize(640,360);await Shot("TinyOpen");
                ClearPlayer();
                Mark("Finished dataset review");
                return;
            }
            if(Environment.GetEnvironmentVariable("VJ_PHASE4B_REFINEMENT")=="1")
            {
                if(Documents.All().Length>0 || !Has("swara") || !Has("en"))
                    throw new IOException("Use an empty preview with Tiny Swara and LJ Speech installed.");
                void Verify(bool ok,string label)
                {
                    Mark(label+" "+ok);
                    if(!ok) throw new IOException(label);
                }
                async Task View(string route,string name)
                {
                    Visit(route);
                    await Capture(name);
                }
                async Task Size(int width,int height)
                {
                    AppWindow.Resize(new(width,height));
                    await Task.Delay(450);
                }
                await Size(1440,900);
                await View("All tools","Tools");
                toolsView.Type="Voice discovery";await View("All tools","Discovery");toolsView.Type="";
                await View("Quickstarts","Quickstarts");
                Button? FindAction(DependencyObject d)
                {
                    if(d is Button b && Microsoft.UI.Xaml.Automation.AutomationProperties.GetName(b)=="Generate Bengali speech") return b;
                    for(int k=0;k<VisualTreeHelper.GetChildrenCount(d);k++)
                        if(FindAction(VisualTreeHelper.GetChild(d,k)) is { } hit) return hit;
                    return null;
                }
                if(FindAction(Body) is { } start)
                {
                    Mark("Quickstart keyboard focus "+start.Focus(FocusState.Keyboard));
                    await Capture("KeyFocus");
                }
                const string mixed="শ্রাবণের বৃষ্টি থেমেছে। আজ ২১ ফেব্রুয়ারি, সকাল ৮টা।\r“রূপা, তুমি কি প্রস্তুত?” — হ্যাঁ!\rChapter 2 · নদীর পাড়ে, ২০২৬।";
                Visit("Create speech");
                scriptBox!.Text=mixed;
                await Task.Delay(450);
                scriptBox.Select(mixed.IndexOf("রূপা",StringComparison.Ordinal),4);
                var draftText=scriptBox.Text;
                await View("Create speech","Bengali");
                Verify(scriptBox!.Text==draftText && draftText.Contains("Chapter 2") && draftText.Contains("ফেব্রুয়ারি"),"Mixed draft round trip");
                var story=ScriptProject.New("নদীর পাড়ে","Story","ভোরের আলোয় নদীর জল ঝিলমিল করছে। ওপারে ছোট্ট একটি নৌকা এসে থামল।","swara");
                await UseProject(story);
                await Task.Delay(450);
                Verify(Documents.All().Any(x=>x.Script==draftText),"Previous multiline draft saved");
                await Generate(vm.Draft);
                var narration=current!;
                var saved=Documents.Read(story.Id)!;
                Verify(saved.Selected==narration.Id && saved.Takes.Contains(narration.Id),"Narration linked");
                await Capture("Generated");
                var samples=Directory.CreateDirectory(Path.Combine(folder,"listening")).FullName;
                async Task Sample(string key,params Item[] clips)
                {
                    var path=Path.Combine(samples,key+".wav");
                    var input=clips[0].FileName;
                    if(clips.Length>1)
                    {
                        input=Path.Combine(folder,key+".wav");
                        await Task.Run(()=>Sequence.Assemble(clips.Select(x=>new Segment(x.FileName)),input,default));
                    }
                    await ProcessAudio(input,path,generated:"yes");
                    var scan=Media.Scan(path);
                    Verify(scan.Rms>0 && scan.PcmHash==Media.Scan(input).PcmHash,key+" PCM match");
                    File.AppendAllText(Path.Combine(samples,"transcripts.txt"),key+" "+scan.seconds.ToString("F2")+" s\n"+
                        string.Join("\n",clips.Select(x=>x.Voice+"   "+x.Script))+"\n\n");
                }
                Task<Item> Line(string title,string script,string voice="swara")=>Speak(script,null,narrator:voice,customTitle:title);
                await Sample("03-narration",narration);
                await Sample("01-names",await Line("Names and places","রূপা আর রাশেদ ঢাকায় থাকেন। শুক্রবার তাঁরা সিলেট যাবেন।"));
                await Sample("02-numbers",await Line("Dates and numbers","আজ ২১ ফেব্রুয়ারি। সকাল ৮টা ৩০ মিনিটে ১২ জন আসবেন।","swara_m"));
                await Sample("04-dialogue",await Line("At the station","তুমি কখন পৌঁছাবে?"),
                    await Line("Arrival","আমি বিকেলে আসব। তুমি কি অপেক্ষা করবে?","swara_m"));
                await Sample("05-language-switch",await Line("Departure","আমাদের যাত্রা শুরু হচ্ছে।"),
                    await Line("Announcement","Please take your seats.","en"),await Line("Welcome","সবাইকে স্বাগতম।"));
                await UseProject(saved);
                await Task.Delay(400);
                Verify(current?.Id==narration.Id && session.ExportContext?.Source==narration.FileName,"Reopen restores export source");
                var second=saved.Duplicate();
                Documents.Store(second);
                Verify(Documents.Usage(narration.Id).Length>=2,"Shared take");
                try {await DeleteLocal(narration);throw new InvalidOperationException();}
                catch(IOException){Verify(File.Exists(narration.FileName),"Blocked shared deletion");}
                Visit("Projects");
                await Modal("DeleteProject",()=>RemoveProject(second));
                Verify(Documents.Read(second.Id)!=null,"Project dismissal preserved script");
                Documents.Delete(second.Id);
                var backup=Path.Combine(AppContext.BaseDirectory,"River backup.wav");
                File.Copy(Path.Combine(samples,"03-narration.wav"),backup);
                var longPath=Path.Combine(folder,"নদীর পাড়ে — সকালের যাত্রা, ২১ ফেব্রুয়ারি — Riverside recording and production notes for the morning broadcast.wav");
                File.Copy(backup,longPath);
                Visit("Asset library");
                await Import(false,longPath);
                var clip=current!;
                Verify(clip.Kind=="import" && clip.Title==Path.GetFileNameWithoutExtension(longPath),"Long Unicode filename");
                await View("Asset library","Assets");
                await Modal("DeleteAudio",()=>DeleteLocal(clip));
                Verify(File.Exists(clip.FileName),"Dismiss retained audio");
                ClearPlayer();
                // Remove only a fresh preview import created above. Preserve both source copies.
                File.Delete(clip.FileName);
                assetsView.Order=3;
                await View("Asset library","Missing");
                if(ChildOf<Expander>(Body) is { } details){details.IsExpanded=true;await Capture("FileDetails");}
                await Modal("Restore",()=>LocateFile(clip,backup));
                Verify(!File.Exists(clip.FileName),"Dismiss retained missing state");
                var expected=db.Get(AudioRecovery.Key(clip));
                using(var verified=await AudioRecovery.Prepare(clip,backup,expected,false,default))
                    verified.Restore(expected,false);
                Verify(Media.Scan(clip.FileName).PcmHash==expected,"Verified backup restored");
                assetsView.Order=0;
                Documents.Store(saved with {Modified=DateTime.UtcNow});
                db.Put("star-project/"+saved.Id,"yes");
                await View("Projects","Projects");
                projectsView.Order=3;await View("Projects","Favorites");projectsView.Order=0;
                projectsView.Query="নদী";await View("Projects","Search");projectsView.Query="";
                await View("Regional voices","Regional");
                Root.RequestedTheme=ElementTheme.Dark;
                await View("Quickstarts","DarkQuickstarts");
                await UseAsset(clip);
                await View("Asset library","DarkAssets");
                await View("Projects","DarkProjects");
                if(AppWindow.Presenter is Microsoft.UI.Windowing.OverlappedPresenter large)
                {
                    large.Maximize(); await Task.Delay(600);
                    await View("Projects","MaxOpen");
                    ClearPlayer();await View("Quickstarts","MaxClosed");
                    large.Restore();await Task.Delay(500);
                }
                string[] screens=["Quickstarts","All tools","Create speech","Projects","Asset library","Generation history"];
                var matrix=Path.Combine(folder,"layout-probes.csv");
                File.WriteAllText(matrix,"route,player,requested,divisor,widthDIP,heightDIP,scale,extent,viewport,scrollHeight,playerHeight\n");
                foreach(bool playing in new[]{false,true})
                {
                    if(playing) await UseAsset(clip); else ClearPlayer();
                    await Size(640,460);
                    foreach(var theme in new[]{ElementTheme.Light,ElementTheme.Dark})
                    {
                        Root.RequestedTheme=theme;
                        foreach(var screen in screens)
                            await View(screen,"Small"+theme+(playing?"Open":"Closed")+screen.Replace(" ",""));
                    }
                    Root.RequestedTheme=ElementTheme.Light;
                    if(playing)
                    {
                        await Size(640,360);
                        await View("Create speech","ShortEditor");
                        if(ChildOf<Expander>(Body) is { } inspector)
                        {
                            inspector.IsExpanded=true;
                            await Capture("ShortTools");
                        }
                        await View("Projects","ShortProjects");
                        Scroll.ChangeView(null,130,null,true);await Capture("ShortScrolled");
                    }
                    await Size(960,660);
                    Visit("Quickstarts");await Task.Delay(400);
                    var reset=new List<Action>();
                    void ScaleText(DependencyObject node)
                    {
                        if(node is TextBlock block)
                        {
                            var old=block.FontSize;
                            reset.Add(()=>block.FontSize=old);
                            block.FontSize=old*1.5;
                        }
                        for(int j=0;j<VisualTreeHelper.GetChildrenCount(node);j++)
                            ScaleText(VisualTreeHelper.GetChild(node,j));
                    }
                    ScaleText(Body);
                    await Capture(playing?"LargeTextOpen":"LargeTextClosed");
                    foreach(var revert in reset) revert();
                    foreach(var (x,y) in new[]{(1280,720),(1366,768),(1600,900),(1920,1080),(2560,1440),(3840,2160)})
                    foreach(double divisor in new[]{1d,1.25,1.5,1.75,2})
                    {
                        AppWindow.Resize(new((int)Math.Round(x/divisor),(int)Math.Round(y/divisor)));
                        await Task.Delay(160);
                        foreach(var route in screens)
                        {
                            Visit(route);await Task.Delay(100);Root.UpdateLayout();
                            File.AppendAllText(matrix,FormattableString.Invariant($"{route},{current!=null},{x}x{y},{divisor},{Root.ActualWidth},{Root.ActualHeight},{Root.XamlRoot.RasterizationScale},{Scroll.ExtentWidth},{Scroll.ViewportWidth},{Scroll.ViewportHeight},{Player.ActualHeight}\n"));
                        }
                    }
                }
                await Size(1180,780);
                ClearPlayer();
                await Import(false,backup);
                var missing=current!;
                Verify(missing.Kind=="import" && missing.Id!=clip.Id,"Separate recovery fixture");
                ClearPlayer();
                File.Delete(missing.FileName);
                Mark("Finished refinement");
                return;
            }
            if(Environment.GetEnvironmentVariable("VJ_PHASE4B_REVIEW")=="1")
            {
                if(db.Items.Any()||Documents.All().Length>0||vm.Draft.Length>0)
                    throw new IOException("Use an empty review profile.");
                void CheckResult(bool ok,string test)
                {
                    Mark(test+" "+ok);
                    if(!ok) throw new IOException(test);
                }
                AppWindow.Resize(new(1440,900));await Task.Delay(500);
                Visit("First-run setup");await Capture("Setup");
                Visit("Home");Visit("Quickstarts");await Capture("Quickstarts");
                Visit("Create speech");scriptBox!.Text="প্রথম খসড়া। Draft 01";await Task.Delay(380);
                var initial=vm.Draft;
                Visit("Templates");await Capture("Templates");
                startersView.Type="Bengali";Visit("Templates");await Capture("BengaliTemplates");startersView.Type="";
                Visit("Templates");
                var template=ScriptStarter.All[0];
                await Modal("CreateProject",()=>NewProject(template));
                CheckResult(vm.Draft==initial && initial.Length>0,"Dismiss template keeps draft");
                var project=ScriptProject.New("সিলেটের সকাল","Story",template.Text,"swara");
                await UseProject(project);await Task.Delay(450);
                CheckResult(Documents.All().Any(d=>d.Script==initial) && vm.Draft==template.Text,"Template copy keeps earlier mixed draft");
                await Capture("Story");
                Visit("All tools");await Capture("Tools");
                toolsView.Type="Transcription";Visit("All tools");await Capture("Transcription");toolsView.Type="";
                toolsView.Query="voice library";Visit("All tools");await Capture("FindTool");toolsView.Query="";
                Visit("Voice library");await Capture("Voices");Visit("Create speech");
                vm.Speed=1.15;pause=250;SaveDraft();
                if(Has("swara"))
                {
                    var job=Speak(string.Join(" ",Enumerable.Repeat(vm.Draft,24)),null,customTitle:"Cancel test");
                    await Task.Delay(260);Visit("Background tasks");await Capture("Active");
                    try {if(active!=null) SignatureSession.ConfirmCancellation(active,active,true);await job;}
                    catch(OperationCanceledException){Mark("Live cancellation acknowledged");}
                    CheckResult(active==null && !db.Items.Any(),"Cancelled without a stored take");
                    Visit("Create speech");await Generate(vm.Draft);await Capture("Generated");
                    var take=current!;
                    var saved=Documents.Read(project.Id)!;
                    CheckResult(saved.Selected==take.Id && saved.Takes.Length==1,"Generated take linked");
                    Mark("Take "+take.Id+" "+session.ExportContext!.Seconds+" s");
                    var other=ScriptProject.New("Riverside tour","Voiceover","The first ferry is leaving the pier.","en");
                    await UseProject(other);
                    if(Has("en")) await Generate(vm.Draft);
                    await UseProject(saved.Duplicate());await Task.Delay(300);
                    var copy=Documents.Active;
                    await UseProject(saved);await Task.Delay(400);
                    CheckResult(vm.Draft==template.Text && vm.Voice=="swara" && vm.Speed==1.15 && pause==250 && current?.Id==take.Id,"Bengali project restored voice, speed, pause and audio");
                    Documents.Delete(copy);
                    CheckResult(Documents.Read(copy)==null && File.Exists(take.FileName),"Duplicate deleted without removing audio");
                    try {await DeleteLocal(take);throw new InvalidOperationException();}
                    catch(IOException){CheckResult(File.Exists(take.FileName),"Protected media retained");}
                    Visit("Generation history");await Capture("History");
                    historyQuery="সিলেট"; Visit("Generation history");await Capture("HistorySearch");historyQuery="";
                    Visit("Asset library");
                    var file=Path.Combine(folder,"চা-বাগান.wav");
                    await ProcessAudio(session.ExportContext!.Source,file,generated:"yes");
                    Mark("Unicode export "+Media.Scan(file).seconds+" s");
                    await Import(false,file);
                    var imported=current!;
                    CheckResult(imported.Title=="চা-বাগান","Imported Unicode filename");
                    ClearPlayer();
                    File.Delete(imported.FileName);
                    Visit("Asset library");await Capture("Missing");
                    File.Copy(file,imported.FileName);
                    await UseAsset(take);Visit("Asset library");await Capture("Assets");
                    muted=true;reader!.Volume=0;
                    try
                    {
                        await PlayItem(take);await Task.Delay(500);
                        Mark($"Muted playback position {reader.CurrentTime.TotalSeconds:F3}");
                        if(output?.PlaybackState==NAudio.Wave.PlaybackState.Playing) ToggleAudio();
                    }
                    finally {muted=false;reader.Volume=(float)volume;}
                    assetsView.Type="Imported audio";Visit("Asset library");await Capture("Imports");assetsView.Type="";
                    Visit("Asset library");
                    CheckResult(current?.Id==take.Id && session.ExportContext?.Source==take.FileName,"Asset selection matches export");
                    await Modal("Export",()=>ExportAsset(take));
                    await Modal("DeleteAudio",()=>DeleteLocal(imported));
                    assetsView.Grid=true;Visit("Asset library");await Capture("AssetsGrid");assetsView.Grid=false;
                    ClearPlayer();
                }
                db.Put("tool/Voice library","yes");db.Put("tool/Templates","yes");
                db.Put("star-project/"+project.Id,"yes");
                Visit("Projects");await Capture("Projects");
                await Modal("Details",()=>ProjectDetails(Documents.Read(project.Id)!));
                projectsView.Order=3;Visit("Projects");await Capture("Favorites");projectsView.Order=0;
                projectsView.Grid=true;Visit("Projects");await Capture("Grid");projectsView.Grid=false;
                projectsView.Query="সিলেট";Visit("Projects");await Capture("Search");projectsView.Query="";
                foreach(var (route,key) in new[]{("Home","Home"),("AI models","Models"),("Background tasks","Tasks"),
                    ("My voices","Personal"),("Voice Lab","Lab"),("Regional voices","Regional")})
                {Visit(route);await Capture(key);}
                Root.RequestedTheme=ElementTheme.Dark;
                string[] pages=["All tools","Quickstarts","Templates","Projects","Asset library"];
                foreach(var route in pages){Visit(route);await Capture("Dark"+route.Replace(" ",""));}
                Root.RequestedTheme=ElementTheme.Light;
                AppWindow.Resize(new(640,460));await Task.Delay(500);
                foreach(var route in pages.Concat(new[]{"Generation history","AI models"}))
                {Visit(route);await Capture("Small"+route.Replace(" ",""));}
                var probe=Path.Combine(folder,"layout-probes.csv");
                File.WriteAllText(probe,"route,requested,divisor,widthDIP,heightDIP,scale,extent,viewport\n");
                foreach(var (w,h) in new[]{(1280,720),(1366,768),(1600,900),(1920,1080),(2560,1440),(3840,2160)})
                foreach(double scale in new[]{1d,1.25,1.5,1.75,2})
                {
                    AppWindow.Resize(new((int)Math.Round(w/scale),(int)Math.Round(h/scale)));await Task.Delay(140);
                    foreach(var route in pages)
                    {
                        Visit(route);await Task.Delay(90);Root.UpdateLayout();
                        File.AppendAllText(probe,FormattableString.Invariant($"{route},{w}x{h},{scale},{Root.ActualWidth},{Root.ActualHeight},{Root.XamlRoot.RasterizationScale},{Scroll.ExtentWidth},{Scroll.ViewportWidth}\n"));
                    }
                }
                Mark("Finished Phase 4B");
                return;
            }
            if (Environment.GetEnvironmentVariable("VJ_PHASE4_REVIEW")=="1")
            {
                Mark("Startup route "+page);
                await Capture("Welcome");
                Visit("Home"); await Capture("Start");
                Visit("Create speech");
                var box=scriptBox!;
                box.Text="ভোরের আলোয় নদীটা শান্ত। সেতুর কাছে একটি ছোট নৌকা অপেক্ষা করছে।";
                await Capture("BanglaChoice");
                if (!Has("swara"))
                {
                    if (health?.Models.FirstOrDefault(m=>m.Id=="swara") is { } absent)
                        await Modal("ReviewBengali",()=>ManagePack(absent));
                    Mark($"Missing pack draft preserved {box.Text==vm.Draft && !Has("swara")}");
                    return;
                }
                box.Text+="\rA small boat is waiting by the bridge.";
                await Capture("Mixed");
                box.Text=string.Join("\r",Enumerable.Repeat(box.Text,70));
                await Task.Delay(400);box.Select(13,12);ChildOf<ScrollViewer>(box)?.ChangeView(null,230,null,true);
                vm.Speed=1.15;pause=250;
                await Task.Delay(500);
                var original=box.Text;
                Visit("Voice library");var position=options.Position;
                vm.Voice="swara";Visit("Create speech");await Task.Delay(520);
                Mark($"Long draft {original.Length} restored {original==scriptBox!.Text}, cursor {position.Start}/{scriptBox.SelectionStart}, selection {position.Length}/{scriptBox.SelectionLength}, scroll {position.Vertical}/{ChildOf<ScrollViewer>(scriptBox)?.VerticalOffset}, speed {vm.Speed}, pause {pause}");
                await Capture("LongDraft");
                vm.Speed=1;pause=180;
                scriptBox.Text="সিলেটের নদীর ধারে আজ সুন্দর সকাল। ছোট নৌকাটি ঘাটে এসে থামল।";
                await Task.Delay(300);
                if (vm.Draft!=scriptBox.Text || SignatureSession.Detect(vm.Draft)!=ScriptLanguage.Bengali)
                    throw new IOException("Bengali input was not committed.");
                scriptBox.Select(0,0);ChildOf<ScrollViewer>(scriptBox)?.ChangeView(null,0,null,true);
                options=options with {Title="Morning in Sylhet",Position=new(0,0,0)};
                Visit("Create speech");await Task.Delay(400);
                await Capture("Writing");
                var longJob=Speak(string.Join(" ",Enumerable.Repeat(vm.Draft,70)),null,customTitle:"Cancellation check");
                await Task.Delay(280);
                Visit("Background tasks"); await Capture("ActiveTasks");
                try
                {
                    var pending=active;
                    if (pending!=null) SignatureSession.ConfirmCancellation(pending,active,true);
                    await longJob;Mark("Request completed before cancellation.");
                }
                catch(OperationCanceledException) {Mark("Live cancellation acknowledged");}
                Mark($"After cancellation busy {active!=null}, stored takes {db.Items.Count()}");
                Visit("Create speech");
                if (Readiness(vm.Draft)!=SpeechState.Ready) throw new IOException("Voice is not ready.");
                await Generate(vm.Draft);
                var first=current ?? throw new IOException("No saved take after generation.");
                if (first.Script!=vm.Draft || first.Voice!="swara") throw new IOException("Voice or draft changed.");
                var source=session.ExportContext!;
                Mark($"Bengali take {source.Seconds:F5} s, voice {first.Voice}");
                scrub!.Value=Math.Min(1.25,source.Seconds/3);
                muted=true; reader!.Volume=0;
                try
                {
                    var startTime=reader.CurrentTime;
                    ToggleAudio();await Task.Delay(420);
                    Mark($"Muted playback {startTime.TotalSeconds:F3} to {reader.CurrentTime.TotalSeconds:F3}, selected {current?.Id==first.Id}");
                    if(output?.PlaybackState==NAudio.Wave.PlaybackState.Playing) ToggleAudio();
                }
                catch(IOException) {Mark("Audio output unavailable");}
                finally {muted=false;reader.Volume=(float)volume;}
                await Capture("Generated");
                vm.Speed=1.15;await Speak(vm.Draft,null,customTitle:"Faster reading");vm.Speed=1;
                if(Has("en")) await Speak("A small boat is waiting by the bridge.",null,narrator:"en",customTitle:"English narration");
                var chosenTake=await Speak("সিলেটের নদীর ধারে আজ সুন্দর সকাল।",null,customTitle:"Riverbank");
                var chosen=session.ExportContext!;
                if(chosen.Id!=chosenTake.Id) throw new IOException("Wrong selection");
                await Modal("Export",ExportSelected);
                Mark($"Selected {chosen.Project} {chosen.Seconds:F5} s");
                foreach(var ext in new[]{"wav","mp3","flac","ogg"})
                {
                    var outputFile=Path.Combine(folder,"selected."+ext);
                    await ProcessAudio(chosen.Source,outputFile,generated:"yes");
                    var decoded=outputFile;
                    if(ext!="wav")
                    {
                        decoded=outputFile+".wav";
                        await Media.Render(outputFile,decoded,default);
                    }
                    Mark($"{ext} {Media.Scan(decoded).seconds:F5} s, same selection {current?.Id==chosenTake.Id}");
                }
                try {await ProcessAudio(Path.Combine(folder,"absent.wav"),Path.Combine(folder,"not-created.wav"));}
                catch(IOException) {Mark("Controlled missing audio failure");}
                Visit("Background tasks");await Capture("Tasks");
                Visit("Generation history");await Capture("HistoryDesk");
                await Modal("DeleteTake",()=>DeleteLocal(chosenTake));
                Mark($"Delete dismissed, selected file intact {File.Exists(chosen.Source)}");
                historyQuery="সিলেট";historyPeriod=1;historyVoice="swara";
                Visit("Generation history");await Capture("HistoryFilter");
                historyQuery=historyVoice="";historyPeriod=0;
                Visit("Create speech");
                AppWindow.Resize(new(750,660));await Task.Delay(520);await Capture("CompactPlayer");
                AppWindow.Resize(new(640,460));await Task.Delay(520);await Capture("SmallPlayer");
                ClearPlayer();collapsedAudio=false;
                Visit("Generation history");await Capture("SmallHistory");
                Visit("Voice library");await Capture("SmallLibrary");
                Visit("First-run setup");await Capture("SmallSetup");
                Visit("AI models");await Capture("SmallModels");
                Visit("My voices");await Capture("SmallVoices");
                Visit("Background tasks");await Capture("SmallTasks");
                AppWindow.Resize(new(1440,900));await Task.Delay(500);
                foreach(var (route,key) in new[]{("Home","Home"),("AI models","Models"),("Voice library","Library"),
                    ("Regional voices","Regional"),("Voice Lab","Lab"),("My voices","Personal"),("First-run setup","Setup")})
                {Visit(route);await Capture(key);}
                Visit("AI models");
                await Modal("RemovePack",()=>ManagePack(health!.Models.First(m=>m.Id=="swara")));
                Mark($"Pack retained {Has("swara")}");
                languageFilter=1;Visit("AI models");await Capture("BengaliModels");languageFilter=0;
                voiceGrid=true;Visit("Voice library");await Capture("VoiceGrid");voiceGrid=false;
                mapMode=false;Visit("Regional voices");await Capture("RegionList");mapMode=true;
                Root.RequestedTheme=ElementTheme.Dark;
                foreach(var (route,key) in new[]{("AI models","DarkModels"),("Generation history","DarkHistory"),("Background tasks","DarkTasks"),("Create speech","DarkEditor")})
                {Visit(route);await Capture(key);}
                Root.RequestedTheme=ElementTheme.Light;
                if(AppWindow.Presenter is Microsoft.UI.Windowing.OverlappedPresenter presenter4)
                {
                    presenter4.Maximize();await Task.Delay(550);Visit("Home");await Capture("MaxHome");presenter4.Restore();
                }
                var sweep=Path.Combine(folder,"layout-probes.csv");
                File.WriteAllText(sweep,"requested,divisor,widthDIP,heightDIP,scale,extent,viewport\n");
                Visit("Generation history");
                foreach(var (width4,height4) in new[]{(1280,720),(1366,768),(1600,900),(1920,1080),(2560,1440),(3840,2160)})
                foreach(var divisor in new[]{1d,1.25,1.5,1.75,2})
                {
                    AppWindow.Resize(new((int)Math.Round(width4/divisor),(int)Math.Round(height4/divisor)));
                    await Task.Delay(280);Root.UpdateLayout();
                    File.AppendAllText(sweep,FormattableString.Invariant($"{width4}x{height4},{divisor},{Root.ActualWidth},{Root.ActualHeight},{Root.XamlRoot.RasterizationScale},{Scroll.ExtentWidth},{Scroll.ViewportWidth}\n"));
                }
                Mark("Finished Phase 4A");
                return;
            }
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
        catch (Exception ex) { Mark(ex.GetType().Name+" "+ex.Message+" "+ex.StackTrace); throw; }
        finally
        {
            reviewing=false; Root.IsHitTestVisible=true;
            AppWindow.Resize(new(1160,800)); Go("Home");
        }
    }
}
#endif
