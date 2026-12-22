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
    bool seeking;
    Slider? scrub;
    Button? play;
    TextBlock? timer;
    void ClearPlayer()
    {
        session.Select(null); analysis = null; clock.Stop();
        output?.Stop(); output?.Dispose(); reader?.Dispose();
        output = null; reader = null; scrub = null; play = null;
        Player.Children.Clear();
    }
    static string Time(double sec) => $"{(int)sec / 60:00}:{(int)sec % 60:00}";
    void Sync()
    {
        if (reader == null || scrub == null) return;
        seeking = true;
        scrub.Value = reader.CurrentTime.TotalSeconds;
        timer!.Text = Time(scrub.Value) + " / " + session.ExportContext?.Duration;
        if (output?.PlaybackState != PlaybackState.Playing) { play!.Content = "Play"; clock.Stop(); }
        seeking = false;
    }
    async Task Preview(Item i)
    {
        ClearPlayer();
        var request = session.Select(i);
        Media.ScanResult data;
        try { data = await Task.Run(() => Media.Scan(i.FileName)); }
        catch { session.RejectSelection(request); throw; }
        if (!session.CompleteSelection(request, data.seconds, db.Get("take-" + i.Id, "Settings not recorded"))) return;
        analysis = data;
        try { reader = new AudioFileReader(i.FileName); }
        catch { ClearPlayer(); throw; }
        reader.Volume = (float)volume;
        play = Btn("Play", ToggleAudio, null, true);
        var level = new Slider { Minimum = 0, Maximum = 1, StepFrequency = .01, Value = volume, Width = 86 };
        AutomationProperties.SetName(level,"Playback volume");
        ToolTipService.SetToolTip(level,"Volume");
        level.ValueChanged += (_,e) => { volume = e.NewValue; if (reader != null) reader.Volume = (float)volume; };

        timer = Label("", 14, false, true);
        var strip = new Microsoft.UI.Xaml.Shapes.Path { Style = Design("Wave"), StrokeThickness = 1.6, Opacity = .7 };
        var geo = new PathGeometry();
        for (int j = 0; j < data.peaks.Length; j++)
        {
            var h = Math.Max(1, Math.Sqrt(data.peaks[j]) * 17);
            var fig = new PathFigure { StartPoint = new(j * 4, 18 - h) };
            fig.Segments.Add(new LineSegment { Point = new(j * 4, 18 + h) });
            geo.Figures.Add(fig);
        }
        strip.Data = geo;
        scrub = new Slider { Minimum = 0, Maximum = data.seconds, StepFrequency = .01, Margin = new(0, -10, 0, -6) };
        AutomationProperties.SetName(scrub, "Playback position in seconds");
        scrub.ValueChanged += (_, e) => { if (!seeking && reader != null) { reader.CurrentTime = TimeSpan.FromSeconds(e.NewValue); Sync(); } };
        var chart = Col(new Viewbox { Height = 36, Stretch = Stretch.Fill, Child = strip }, scrub);
        var title = Label(i.Title, 14, true); title.MaxLines = 1; title.TextTrimming = TextTrimming.CharacterEllipsis;
        var controls = Row(play, Quiet("", () => { output?.Stop(); reader.Position = 0; Sync(); }, "\uE71A", "Stop"),
            timer, level, Quiet("Export", () => Safe(ExportSelected), "\uE896"),
            Quiet("", ClearPlayer, "\uE711", "Close player"));
        Player.Children.Add(new Border
        {
            Padding = new(20,8,20,8), Style = Design("TopLine"), BorderThickness = new(0,1,0,0),
            Child = Split(Col(title,chart),controls,490)
        });
        Sync();
    }
    void ToggleAudio()
    {
        if (reader == null || play == null) return;
        if (output == null)
        {
            try { output = new(); output.Init(reader); }
            catch { output?.Dispose(); output = null; throw new IOException("Select an available audio output device."); }
        }
        if (output.PlaybackState == PlaybackState.Playing) { output.Pause(); Sync(); }
        else
        {
            if (reader.CurrentTime.TotalSeconds >= reader.TotalTime.TotalSeconds - .01) reader.Position = 0;
            output.Play(); play.Content = "Pause"; clock.Start();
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
        var format = Choice("Format", ["wav","mp3","flac","ogg"]);
        var filename = Label(take.SuggestedName("wav"),15,true);
        format.SelectionChanged += (_,_) => filename.Text = take.SuggestedName((string)format.SelectedItem);
        var summary = Col(Label(take.Project,18,true),Label(take.Voice+"   /   "+take.Duration+"   /   "+item.Kind),
            Label("Take "+take.Id,13,false,true),
            new ScrollViewer { MaxHeight=120, Content=Label(take.Script,15) },format,filename);
        if (!await Confirm("Export audio",summary,"Choose destination")) return;
        if (session.ExportContext != take) throw new IOException("The selected take changed. Review it before exporting.");
        var target = await SaveAs(System.IO.Path.GetFileNameWithoutExtension(filename.Text), (string)format.SelectedItem);
        if (target == null) return;
        if (System.IO.Path.GetFullPath(target).StartsWith(App.Root + System.IO.Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new IOException("Choose a destination outside the application data folder.");
        if (session.ExportContext != take) throw new IOException("Select the take again before exporting.");
        await ProcessAudio(take.Source, target, generated: item.Kind is "speech" or "cloned speech" or "conversion" ? "yes" : null);
        Say("Export complete.");
    }
    async Task ProcessAudio(string from, string to, string filter = "", string? mix = null, string? generated = null)
    {
        if (active != null) throw new IOException("A job is already in progress.");
        using var ct = new CancellationTokenSource(); active = ct; Stage.Text = "Processing audio"; Job.Visibility = Visibility.Visible; Progress.IsIndeterminate = true;
        try { await Media.Render(from, to, ct.Token, filter, mix, generated); }
        finally { Job.Visibility = Visibility.Collapsed; Progress.IsIndeterminate = false; active = null; }
    }
}
