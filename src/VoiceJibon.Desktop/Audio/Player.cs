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
    Item? current;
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
        current = null; analysis = null; clock.Stop();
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
        timer!.Text = Time(scrub.Value) + " / " + Time(scrub.Maximum);
        if (output?.PlaybackState != PlaybackState.Playing) { play!.Content = "Play"; clock.Stop(); }
        seeking = false;
    }
    async Task Preview(Item i)
    {
        ClearPlayer();
        current = i;
        var data = await Task.Run(() => Media.Scan(i.FileName));
        if (current != i) return;
        analysis = data;
        reader = new AudioFileReader(i.FileName);
        play = Btn("Play", () =>
        {
            if (output == null)
            {
                try { output = new(); output.Init(reader); } catch { output?.Dispose(); output = null; throw new IOException("Select an available audio output device."); }
            }
            if (output.PlaybackState == PlaybackState.Playing) { output.Pause(); Sync(); }
            else
            {
                if (reader.CurrentTime.TotalSeconds >= data.seconds - .01) reader.Position = 0;
                output.Play(); play!.Content = "Pause"; clock.Start();
            }
        }, null, true);
        var stop = Btn("Stop", () => { output?.Stop(); reader.Position = 0; Sync(); });
        timer = Label("", 12, false, true);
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
        Player.Children.Add(new Border
        {
            Padding = new(32, 12, 32, 8),
            Style = Design("TopLine"),
            BorderThickness = new(0, 1, 0, 0),
            Child = Col(
            Pair(title, timer), Pair(Pair(chart, Row(play, stop)), Row(Btn("Export", () => Safe(() => Export(i)), "\uE896"), Btn("Close", ClearPlayer))))
        });
        Sync();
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
    async Task Export(Item item)
    {
        var target = await SaveAs("voiceJibon-" + item.Id[..6], "wav", "mp3", "flac", "ogg");
        if (target == null) return;
        if (System.IO.Path.GetFullPath(target).StartsWith(App.Root + System.IO.Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new IOException("Choose a destination outside the application data folder.");
        await ProcessAudio(item.FileName, target, generated: item.Kind is "speech" or "cloned speech" or "conversion" ? "yes" : null);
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
