using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Media;
using Windows.Storage.Pickers;
using NAudio.Wave;
using System.Diagnostics;
using Microsoft.UI.Xaml.Shapes;
namespace VoiceJibon;

public sealed partial class MainWindow
{
    Item? current => session.Selected;
    double volume = .8;
    WaveOutEvent? output;
    AudioFileReader? reader;
    Media.ScanResult? analysis;
    readonly DispatcherTimer clock = new() { Interval = TimeSpan.FromMilliseconds(150) };
    bool seeking, muted, collapsedAudio;
    Action? updateWave,refreshPlayerPage;
    // Windows picture monitors and the NAudio transport share one listening session.
    readonly HashSet<Windows.Media.Playback.MediaPlayer> picturePlayers = [];
    void PausePictures(Windows.Media.Playback.MediaPlayer? except = null)
    {
        foreach (var player in picturePlayers)
            if (player != except && player.PlaybackSession.PlaybackState == Windows.Media.Playback.MediaPlaybackState.Playing)
                player.Pause();
    }
    void FollowPicture(Windows.Media.Playback.MediaPlayer player)
    {
        picturePlayers.Add(player);
        player.PlaybackSession.PlaybackStateChanged += (_,_) => DispatcherQueue.TryEnqueue(() =>
        {
            if(!picturePlayers.Contains(player) ||
                player.PlaybackSession.PlaybackState!=Windows.Media.Playback.MediaPlaybackState.Playing)return;
            PausePictures(player);
            StopPrivate();
            if(output?.PlaybackState==PlaybackState.Playing)
            {
                output.Pause();
                Sync();
            }
        });
    }
    void PlayIcon(bool running)
    {
        if (play == null) return;
        var label = running ? "Pause" : "Play";
        ((FontIcon)play.Content).Glyph = running ? "\uE769" : "\uE768";
        AutomationProperties.SetName(play,label);
        ToolTipService.SetToolTip(play,label);
    }
    Slider? scrub;
    Button? play;
    TextBlock? timer;
    CancellationTokenSource? pendingPreview;
    AudioFileReader? auditionReader;
    Button? auditionStop;
    void StopAudition()
    {
        pendingReadingLookup?.Cancel();
        if(auditionReader==null)return;
        var device=output;output=null;
        device?.Stop();device?.Dispose();
        auditionReader.Dispose();auditionReader=null;
        if(auditionStop!=null)Player.Children.Remove(auditionStop);
        auditionStop=null;
    }
    // Borrow the single transport without selecting a take or changing the saved project.
    void StartAudition(Item sample)
    {
        if(sample.Kind!="speech" || sample.PrivatePath!=null)
            throw new IOException("Use an original reading for the voice preview.");
        PlayAudition(sample.Voice,sample.FileName);
    }
    void PlayAudition(string voice,string file)
    {
        if(current?.PrivatePath!=null)
            throw new IOException("Close the private take before playing a voice sample.");
        StopAudition();StopPrivate();PausePictures();ReleaseCue();
        output?.Stop();output?.Dispose();output=null;Sync();
        try
        {
            auditionReader=new AudioFileReader(file){Volume=muted?0:(float)volume};
            var device=output=new WaveOutEvent();
            device.Init(auditionReader);
            device.PlaybackStopped+=(_,_)=>DispatcherQueue.TryEnqueue(()=>{
                if(output==device && auditionReader!=null)StopAudition();
            });
            auditionStop=Quiet("Stop preview   ·   "+(LocalVoice.Get(voice)?.Title??"Voice sample"),StopAudition,"\uE71A");
            Player.Children.Insert(0,auditionStop);
            device.Play();
        }
        catch {StopAudition();throw;}
    }
    void ClearPlayer()
    {
        StopAudition();
        pendingPreview?.Cancel();
        pendingPreview=null;
        cuePlayback=null;
        session.Select(null); analysis = null; clock.Stop();
        output?.Stop(); output?.Dispose(); reader?.Dispose();
        output = null; reader = null; scrub = null; play = null; updateWave = null;
        guardVoice.Stop();
        privateSelection?.Stage.Dispose();privateSelection=null;
        refreshPlayerPage=null;
        Player.Children.Clear();
        refreshTakeSelection?.Invoke();
    }
    static string Time(double sec) => $"{(int)sec / 60:00}:{(int)sec % 60:00}";
    void Sync()
    {
        if (reader == null || scrub == null) return;
        seeking = true;
        scrub.Value = reader.CurrentTime.TotalSeconds;
        timer!.Text = SignatureSession.PlaybackTime(scrub.Value) + " / " + SignatureSession.PlaybackTime(reader.TotalTime.TotalSeconds);
        if (output?.PlaybackState != PlaybackState.Playing) { PlayIcon(false); clock.Stop(); }
        updateWave?.Invoke();
        seeking = false;
    }
    Task Preview(Item i)=>PreviewChecked(i,null);
    async Task PreviewChecked(Item i,Action<Media.ScanResult>? validate)
    {
        pendingReadingLookup?.Cancel();
        // Keep the current player usable until the proposed replacement opens successfully.
        pendingPreview?.Cancel();
        using var scan=new CancellationTokenSource();
        pendingPreview=scan;
        Media.ScanResult data;
        AudioFileReader candidateReader;
        try
        {
            if(!File.Exists(i.FileName))
                throw new FileNotFoundException();
            data=await Task.Run(()=>Media.Scan(i.FileName,scan.Token),scan.Token);
            if(scan.IsCancellationRequested) return;
            candidateReader=new AudioFileReader(i.FileName);
        }
        catch(OperationCanceledException) when(scan.IsCancellationRequested) { return; }
        catch(Exception ex) when(ex is IOException or FormatException or ArgumentException or InvalidDataException)
        {
            if(scan.IsCancellationRequested) return;
            throw new IOException("Cannot read this recording. Check the file in Audio files or choose another take.",ex);
        }
        finally
        {
            if(pendingPreview==scan) pendingPreview=null;
        }
        try
        {
            if(i.Kind=="reference" && !db.ReferenceAvailable(i.Id))
                throw new IOException("Review permission before playing this voice reference.");
            validate?.Invoke(data);
            var known=db.Get(AudioRecovery.Key(i));
            if(i.PrivatePath==null && i.Kind is "speech" or "cloned speech" or "edit" && known.Length>0 && known!=data.PcmHash)
                throw new IOException("This recording has changed. Restore the original WAV before selecting it.");
            if(i.Kind!="reference" && known=="" && db.Items.Find(i.Id)!=null)
                db.Put(AudioRecovery.Key(i),data.PcmHash);
            if(Documents.Read(Documents.Active) is { } open && open.Takes.Contains(i.Id) && open.Selected!=i.Id)
                Documents.Store(open with {Selected=i.Id});
            if(Documents.Active=="" && i.Kind=="speech" && i.PrivatePath==null && i.Script==vm.Draft)
                db.Put("draft-take",i.Id);
            var settings=db.Get("take-" + i.Id, "Settings not recorded");
            ClearPlayer();
            var request=session.Select(i);
            if(!session.CompleteSelection(request,data.seconds,settings)) { candidateReader.Dispose(); return; }
            analysis=data;
            reader=candidateReader;
        }
        catch { candidateReader.Dispose(); throw; }
        reader.Volume = muted ? 0 : (float)volume;
        play = Btn("Play", ToggleAudio, null, true);
        play.Content = new FontIcon {FontSize=17};
        play.Padding = new(10);
        play.CornerRadius = new(24);
        PlayIcon(false);
        var level = new Slider { Minimum = 0, Maximum = 1, StepFrequency = .01, Value = volume, Width = 78 };
        AutomationProperties.SetName(level,"Playback volume");
        ToolTipService.SetToolTip(level,"Playback volume");
        Button mute = null!;
        void Gain()
        {
            if (reader == null || current != i) return;
            reader.Volume = muted ? 0 : (float)volume;
            if(auditionReader!=null)auditionReader.Volume=reader.Volume;
            mute.Content = new FontIcon { Glyph = muted || volume == 0 ? "\uE74F" : "\uE995", FontSize=17 };
            AutomationProperties.SetName(mute,muted ? "Unmute" : "Mute");
            ToolTipService.SetToolTip(mute,muted ? "Unmute" : "Mute");
        }
        mute = Quiet("", () => { muted = !muted; Gain(); }, "\uE995","Mute");
        level.ValueChanged += (_,e) => { volume = e.NewValue; muted = false; Gain(); };
        Gain();
        timer = Label("", 13, false, true);
        var strip = new Microsoft.UI.Xaml.Shapes.Path { Style = Design("Wave"), StrokeThickness = 2, Opacity = .58 };
        PathGeometry Peaks()
        {
            var geo = new PathGeometry();
            for (int j = 0; j < data.peaks.Length; j++)
            {
                var h = Math.Max(1, Math.Sqrt(data.peaks[j]) * 17);
                var fig = new PathFigure { StartPoint = new(j * 4, 18 - h) };
                fig.Segments.Add(new LineSegment { Point = new(j * 4, 18 + h) });
                geo.Figures.Add(fig);
            }
            return geo;
        }
        strip.Data = Peaks();
        scrub = new Slider { Minimum = 0, Maximum = data.seconds, StepFrequency = .01, Margin = new(0, -10, 0, -6) };
        AutomationProperties.SetName(scrub, "Playback position in seconds");
        scrub.ValueChanged += (_, e) => { if (!seeking && reader != null && current==i) { StopAudition(); ReleaseCue(); reader.CurrentTime = TimeSpan.FromSeconds(e.NewValue); Sync(); } };
        var played = new Microsoft.UI.Xaml.Shapes.Path { Style=Design("Wave"), StrokeThickness=2, Data=Peaks() };
        var clip = new RectangleGeometry();
        var overlay = new Viewbox { Stretch=Stretch.Fill, Child=played, Clip=clip };
        var wave = new Grid { Height=32, Children={ new Viewbox { Stretch=Stretch.Fill, Child=strip }, overlay } };
        var marker = new Border {Width=2,HorizontalAlignment=HorizontalAlignment.Left,Style=Design("PositionMarker")};
        wave.Children.Add(marker);
        void Track()
        {
            var left = Math.Max(0,wave.ActualWidth - 2) * scrub!.Value / Math.Max(.01,data.seconds);
            clip.Rect = new(0,0,left,32);
            marker.Margin = new(left,0,0,0);
        }
        updateWave = Track;
        wave.SizeChanged += (_,_) => { if (current == i && scrub != null) Track(); };
        wave.Tapped += (_,e) =>
        {
            if (scrub != null && current==i && wave.ActualWidth>0)
                scrub.Value = Math.Clamp(e.GetPosition(wave).X/wave.ActualWidth,0,1)*data.seconds;
        };
        if(ReadingMarks.Eligible(i,data))
        {
            var bookmarks=new MenuFlyoutItem {Text="Listening bookmarks"};
            bookmarks.Click+=(_,_)=>{if(current==i && CanBookmark()) Safe(ListeningBookmarks);};
            var optionsMenu=new MenuFlyout();
            optionsMenu.Items.Add(bookmarks);
            optionsMenu.Opening+=(_,_)=>bookmarks.IsEnabled=current==i && CanBookmark();
            scrub.ContextFlyout=optionsMenu;
            wave.ContextFlyout=optionsMenu;
            ToolTipService.SetToolTip(wave,"Right-click for listening bookmarks");
        }
        var chart = Col(wave,scrub);
        chart.Spacing = 0;
        var title = Label(i.Title,14,true);
        AutomationProperties.SetName(title,"Selected audio · "+i.Title);
        title.MaxLines = 1; title.TextTrimming = TextTrimming.CharacterEllipsis;
        ToolTipService.SetToolTip(title,i.Title);
        var speaker = Label(i.PrivatePath!=null?"OpenVoice V2":i.Kind=="speech"?LocalVoice.Get(i.Voice)?.Title ?? names(i.Voice):MediaType(i),13,false,true);
        var previous = Quiet("",()=>Safe(()=>Adjacent(-1)),"\uE892","Previous take");
        var next = Quiet("",()=>Safe(()=>Adjacent(1)),"\uE893","Next take");
        var speech = i.Kind is "speech" or "cloned speech";
        previous.IsEnabled = speech && Narrations.Any(x=>x.Created<i.Created || x.Created==i.Created && string.Compare(x.Id,i.Id)<0);
        next.IsEnabled = speech && Narrations.Any(x=>x.Created>i.Created || x.Created==i.Created && string.Compare(x.Id,i.Id)>0);
        async Task Adjacent(int direction)
        {
            if(await LookupReading((library,available,token)=>SavedReading.Adjacent(library,i,direction<0,available,token))
                is not { } result || current!=i || pendingPreview!=null) return;
            var (take,skipped)=result;
            if(take==null)
            {
                Say("No available recording in this direction. Check missing files in Audio files.");
                return;
            }
            await Preview(take);
            if(skipped && current==take) Say("Skipped unavailable recordings. Check Audio files for recovery options.");
        }
        var stop = Quiet("", () => { StopAudition(); output?.Stop(); if(reader != null) reader.Position = 0; Sync(); }, "\uE71A", "Stop");
        var transport = Group(Orientation.Horizontal,[previous,play,stop,next]);
        transport.Spacing = 4;
        var export = Quiet("Export", () => Safe(ExportSelected), "\uE896");
        if(i.Kind=="reference" || i.PrivatePath!=null && string.IsNullOrEmpty(i.Script)) export.Visibility=Visibility.Collapsed;
        Button fold = null!;
        bool shortWindow=false, autoFold=false;
        void Fold()
        {
            var folded=collapsedAudio || autoFold;
            wave.Visibility=DisplayIf(!folded && page!="Timeline");
            scrub.Margin=folded?new(0,-8,0,-8):new(0,-10,0,-6);
            var label = folded ? "Show waveform" : "Hide waveform";
            fold.Content = new FontIcon {Glyph=folded ? "\uE70E" : "\uE70D",FontSize=15};
            AutomationProperties.SetName(fold,label); ToolTipService.SetToolTip(fold,label);
        }
        fold = Quiet("",()=> { collapsedAudio=!(collapsedAudio || autoFold); autoFold=false; Fold(); },"\uE70D","Hide waveform");
        fold.Visibility=DisplayIf(page!="Timeline");
        refreshPlayerPage=()=>{
            fold.Visibility=DisplayIf(page!="Timeline");
            Fold();
            var prior=page=="Create speech" && speech && i.Script.ReplaceLineEndings()!=vm.Draft.ReplaceLineEndings();
            title.Text=(prior?"Earlier take · ":"")+i.Title;
            AutomationProperties.SetName(title,"Selected audio · "+title.Text);
        };
        refreshPlayerPage();
        Fold();
        var tools = Group(Orientation.Horizontal,[mute,level,export,fold,Quiet("",ClearPlayer,"\uE711","Close player")]);
        tools.Spacing = 4;
        speaker.MaxLines=1;
        speaker.MaxWidth=144;
        speaker.TextTrimming=TextTrimming.CharacterEllipsis;
        var heading = Columns(title,Row(speaker,timer),GridLength.Auto,8);
        var center = Col(heading,chart); center.Spacing=0;
        var rack = new Grid { ColumnSpacing=12, RowSpacing=0, MaxWidth=Token("WritingWidth") };
        rack.ColumnDefinitions.Add(new(){Width=GridLength.Auto});
        rack.ColumnDefinitions.Add(new());
        rack.ColumnDefinitions.Add(new(){Width=GridLength.Auto});
        rack.RowDefinitions.Add(new(){Height=GridLength.Auto});
        rack.RowDefinitions.Add(new(){Height=GridLength.Auto});
        rack.Children.Add(transport); rack.Children.Add(center); rack.Children.Add(tools);
        Grid.SetColumn(tools,2); Grid.SetColumn(center,1);
        transport.VerticalAlignment=tools.VerticalAlignment=VerticalAlignment.Center;
        var dock=new Border {Style=Design("Dock"), Child=rack};
        void FitHeight(object sender,SizeChangedEventArgs args)
        {
            bool compactHeight=Root.ActualHeight<540;
            dock.Padding=(Thickness)Application.Current.Resources[compactHeight?"ShortDockPadding":"DockPadding"];
            if(compactHeight==shortWindow) return;
            shortWindow=autoFold=compactHeight;
            Fold();
        }
        rack.Loaded+=(_,_)=>Root.SizeChanged+=FitHeight;
        rack.Unloaded+=(_,_)=>Root.SizeChanged-=FitHeight;
        rack.SizeChanged += (_,e) =>
        {
            bool small = e.NewSize.Width<920;
            Grid.SetColumn(center,small?0:1); Grid.SetColumnSpan(center,small?3:1);
            Grid.SetRow(tools,small?1:0); Grid.SetRow(transport,small?1:0);
            level.Visibility = DisplayIf(e.NewSize.Width>=500);
            level.Width=e.NewSize.Width<580?58:78;
            previous.Visibility = next.Visibility = DisplayIf(e.NewSize.Width>=415);
            if(e.NewSize.Width<500) { export.Content=new FontIcon { Glyph="\uE896", FontSize=17 }; }
            else export.Content="Export";
            speaker.Visibility = DisplayIf(small ? e.NewSize.Width>=520 : e.NewSize.Width>=1020);
            FitHeight(rack,e);
        };
        Player.Children.Add(dock);
        Sync();
        refreshSpeechTools?.Invoke();
    }
    void ToggleAudio()
    {
        if(auditionReader!=null){StopAudition();return;}
        if (reader == null || play == null) return;
        if(current is {Kind:"reference"} reference && !db.ReferenceAvailable(reference.Id))
        {
            ClearPlayer();
            Say("Playback stopped. This voice reference is unavailable.",true);
            return;
        }
        if(output?.PlaybackState==PlaybackState.Stopped) ReleaseCue();
        if(current?.PrivatePath!=null && privateSelection==null) return;
        CheckPrivate();StopPrivate();
        if (output == null)
        {
            try { output = new(); output.Init(reader); }
            catch { output?.Dispose(); output = null; throw new IOException("Select an available audio output device."); }
        }
        if (output.PlaybackState == PlaybackState.Playing) { output.Pause(); Sync(); }
        else
        {
            if (reader.CurrentTime.TotalSeconds >= reader.TotalTime.TotalSeconds - .01) reader.Position = 0;
            PausePictures(); output.Play(); PlayIcon(true); clock.Start();
        }
    }
    async Task<string?> Pick(params string[] types)
    {
        var picker = new FileOpenPicker();
        WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(this));
        foreach (var t in types) picker.FileTypeFilter.Add(t);
        return (await picker.PickSingleFileAsync())?.Path;
    }
    async Task<string?> SaveAs(string name, params string[] ext)
    {
        var picker = new FileSavePicker { SuggestedFileName = name };
        WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(this));
        foreach (var t in ext) picker.FileTypeChoices.Add(t.ToUpperInvariant(), new List<string> { "." + t });
        return (await picker.PickSaveFileAsync())?.Path;
    }
    async Task Diagnostics()
    {
        var file = await SaveAs("voiceJibon-diagnostics", "txt");
        if (file != null) await File.WriteAllTextAsync(file, $"voiceJibon 0.1.0\n{Environment.OSVersion}\n{health?.Device}\n{vm.Status}");
    }
    async Task ExportSelected()
    {
        if (current is not { } item || session.ExportContext is not { } take) return;
        CheckPrivateExport(item);
        var format = Choice("Format", Media.ExportFormats);
        var filename = new TextBox { Header="File name", MaxLength=100, Text=TakeContext.ExportStem(take.Project) };
        var hint = Label("",14,false,true);
        void UpdateFormat()
        {
            hint.Text = $"{filename.Text}.{format.SelectedItem}   ·   22,050 Hz mono\n" +
                Media.FormatHint((string)format.SelectedItem);
        }
        filename.TextChanged += (_,_) => UpdateFormat();
        format.SelectionChanged += (_,_) => UpdateFormat();
        UpdateFormat();
        var summary = Col(Label(take.Project,19,true),Accent(take.Voice+"   /   "+take.Duration),
            Columns(filename,format,new(102)),hint,
            new Expander { Header="Source and technical details",Content=Col(
                Label(take.Script,14),Label("Take "+take.Id,13,false,true)) },
            Label("Choose the destination in the Windows save dialog.",14,false,true));
        if (!await Confirm("Export audio",summary,"Export to…")) return;
        if (session.ExportContext != take) throw new IOException("The selected take changed. Review it before exporting.");
        var target = await SaveAs(TakeContext.ExportStem(filename.Text), (string)format.SelectedItem);
        if (target == null) return;
        if (!System.IO.Path.GetExtension(target).Equals("."+format.SelectedItem,StringComparison.OrdinalIgnoreCase)) throw new IOException("Choose the selected file extension.");
        if (System.IO.Path.GetFullPath(target).StartsWith(App.Root + System.IO.Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new IOException("Choose a destination outside the application data folder.");
        if (session.ExportContext != take) throw new IOException("Select the take again before exporting.");
        await ExportTake(item,take,target);
        Say("Export complete.");
    }
    async Task ExportTake(Item item,TakeContext take,string target)
    {
        if(current!=item || session.ExportContext!=take) throw new IOException("Select this take before exporting.");
        CheckPrivateExport(item);
        var expected=analysis is {SampleRate:22050} selected ? selected : null;
        await ProcessAudio(take.Source,target,expectedAudio:expected,generated:item.PrivatePath!=null || item.Kind is "speech" or "cloned speech" or "conversion" or "effect"?"yes":null,
            beforeCommit:()=>{if(session.ExportContext!=take) throw new IOException("Selection changed. Export cancelled.");CheckPrivateExport(item);});
    }
    async Task ProcessAudio(string from, string to, string filter = "", string? mix = null, string? generated = null,Action? beforeCommit=null,Media.ScanResult? expectedAudio=null)
    {
        if (active != null) throw new IOException("A job is already in progress.");
        using var ct = new CancellationTokenSource(); active = ct; Stage.Text = "Processing audio"; Job.Visibility = Visibility.Visible; Progress.IsIndeterminate = true;
        try
        {
            var format=System.IO.Path.GetExtension(to).TrimStart('.').ToUpperInvariant();
            var operation=session.ExportContext is { } take && take.Source==from
                ? $"Export {format} · {take.Project}" : $"Process audio · {format}";
            await TrackWork(operation,async entry=>
            {
                entry.Update(false,null); refreshTasks?.Invoke();
                await Media.Render(from,to,ct.Token,filter,mix,generated,beforeCommit:beforeCommit,expectedAudio:expectedAudio);
                return true;
            });
        }
        finally { Job.Visibility = Visibility.Collapsed; Progress.IsIndeterminate = false; active = null; }
    }
}
