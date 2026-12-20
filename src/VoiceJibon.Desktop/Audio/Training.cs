using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Automation;
using System.Diagnostics;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    static string Weights(Item i) => Path.ChangeExtension(i.FileName, ".safetensors");
    static string Previous(Item i) => Path.ChangeExtension(i.FileName, ".previous.safetensors");

    void Training(Item[] profiles)
    {
        if (profiles.Length == 0 || !Has("tone")) return;
        var selection = Choice("Voice profile", profiles.Select(i => i.Title).ToArray());
        var mode = Choice("Adaptation", ["Multi-take training", "Single reference"], profiles.Length >= 3 ? 0 : 1);
        var epochs = Number("Additional epochs", 3, 1, 100);
        epochs.SmallChange = 1;
        var rate = Choice("Learning rate", ["0.0001", "0.0005", "0.001"]);
        var resume = new CheckBox { Content = "Resume the last completed epoch" };
        var enabled = new CheckBox { Content = "Use this checkpoint for the selected voice" };
        var report = Label("", 13, false, true);
        var info = Label("", 13, false, true);
        var advice = Label("", 14, false, true);
        var sample = Choice("Reading practice", ["English", "Bengali", "Mixed"]);
        var prompt = Label("", 16);
        void ReadPrompt() => prompt.Text = sample.SelectedIndex switch
        {
            1 => "আজ সকালে নদীর ধারে হাঁটতে গিয়ে দেখলাম, ছোট ছোট নৌকা ভেসে যাচ্ছে। দূরে পাখিরা ডাকছে।",
            2 => "The train is almost here. আমি জানালার পাশে বসে আকাশ দেখছি। We will reach the station soon.",
            _ => "We crossed the river early this morning. Beyond the wooden bridge, the first light of day fell on a quiet garden."
        };
        sample.SelectionChanged += (_, _) => ReadPrompt();
        ReadPrompt();
        var readings = new Expander { Header = "Recording guide", HorizontalAlignment = HorizontalAlignment.Stretch,
            Content = Col(Label("Read in a quiet room, 15–20 cm from the microphone. Use Record above for each take. Change the words for each recording. Use one speaker only.", 14, false, true), sample, prompt) };
        var checks = new List<CheckBox>();
        var list = Col();
        foreach (var take in profiles)
        {
            var box = new CheckBox { Content = $"{take.Title}   ·   {take.Created.ToLocalTime():MMM d, HH:mm:ss}", Tag = take.Id };
            box.Click += (_, _) => { report.Text = ""; resume.IsChecked = false; };
            checks.Add(box);
            list.Children.Add(box);
        }
        var dataset = Col(Label("Additional recordings", 15, true),
            Label("Choose 2–11 different takes by the same speaker. The voice profile is included automatically. The last checked row in list order is held out for validation.", 13, false, true),
            new ScrollViewer { Content = list, MaxHeight = 180 });
        var graph = Col();
        Item Selected() => profiles[selection.SelectedIndex];
        bool Multi() => mode.SelectedIndex == 0;
        string[] Keys() => Multi() ? checks.Where(c => c.IsChecked == true).Select(c => (string)c.Tag).Prepend(Selected().Id).ToArray() : [];
        void ShowLoss(Metric[] series)
        {
            graph.Children.Clear();
            if (series.Length == 0) return;
            graph.Children.Add(Label("Validation loss   ·   last 10 epochs in this run", 13, true));
            var peak = Math.Max(.000001, series.Max(m => m.Validation));
            foreach (var m in series.TakeLast(10))
            {
                var bar = new ProgressBar { Minimum = 0, Maximum = peak, Value = m.Validation, VerticalAlignment = VerticalAlignment.Center };
                AutomationProperties.SetName(bar, $"Epoch {m.Epoch}, validation loss {m.Validation:F5}");
                graph.Children.Add(Pair(Label($"Epoch {m.Epoch}   ·   {m.Validation:F5}", 13), bar, true));
            }
        }
        var rollback = Btn("Restore previous", () => Safe(async () =>
        {
            if (active != null) throw new IOException("Wait for the active job to finish.");
            var i = Selected();
            if (!await Confirm("Restore previous checkpoint?", "The current weights will become the backup. This also switches off trained playback until you enable it again.", "Restore")) return;
            var temp = Path.ChangeExtension(i.FileName, ".swap");
            File.Copy(Previous(i), temp, false);
            try { File.Replace(temp, Weights(i), Previous(i)); }
            finally { File.Delete(temp); }
            db.Put("trained-" + i.Id, "no");
            db.Put("loss-" + i.Id, "Restored previous checkpoint.");
            Go("My voices");
        }));
        void SyncTraining()
        {
            var i = Selected();
            var exists = File.Exists(Weights(i));
            resume.IsEnabled = enabled.IsEnabled = exists;
            rollback.IsEnabled = exists && File.Exists(Previous(i));
            resume.IsChecked = false;
            enabled.IsChecked = exists && db.Get("trained-" + i.Id) == "yes";
            info.Text = exists ? db.Get("loss-" + i.Id, "Checkpoint available") : "No checkpoint yet";
            report.Text = "";
            graph.Children.Clear();
            dataset.Visibility = Multi() ? Visibility.Visible : Visibility.Collapsed;
            advice.Text = Multi()
                ? "Adapt 22,816 OpenVoice decoder parameters and pool a speaker embedding. Use 3–12 recordings of 5–120 seconds. Start with one epoch and a low learning rate."
                : "Use 8–25 seconds of clear speech. This updates 224 output weights. Every fifth window is held out.";
            var saved = db.Get("takes-" + i.Id, "").Split(',');
            foreach (var c in checks)
            {
                c.Visibility = (string)c.Tag == i.Id ? Visibility.Collapsed : Visibility.Visible;
                c.IsChecked = (string)c.Tag != i.Id && saved.Contains((string)c.Tag);
            }
        }
        enabled.Click += (_, _) => db.Put("trained-" + Selected().Id, enabled.IsChecked == true ? "yes" : "no");
        mode.SelectionChanged += (_, _) => SyncTraining();
        selection.SelectionChanged += (_, _) => SyncTraining();
        SyncTraining();

        async Task Start(bool inspect)
        {
            var i = Selected();
            var keys = Keys();
            if (Multi() && (keys.Length is < 3 or > 12)) throw new IOException("Select between 2 and 11 additional recordings.");
            if (inspect && !Multi()) throw new IOException("Switch to multi-take training to inspect a dataset.");
            var continuing = resume.IsEnabled && resume.IsChecked == true;
            var summary = Multi() ? $"Use {keys.Length} recordings of the same speaker. Hold out the last take." : "Use one reference.";
            if (!await Confirm("Confirm permission", $"I have permission to process all selected recordings for this voice. {summary} " +
                (inspect ? "Analysis does not change weights." : "Each epoch saves a private checkpoint and keeps one previous version. Voice likeness is not guaranteed."), inspect ? "Analyze" : "Train")) return;
            var watch = Stopwatch.StartNew();
            var details = "";
            Metric[] history = [];
            var containerEnabled = dataset.IsHitTestVisible;
            mode.IsEnabled = selection.IsEnabled = dataset.IsHitTestVisible = false;
            try
            {
                await Run(inspect ? "Analyzing takes" : "Training", new { action = inspect ? "inspect" : "train", profile = i.Id, dataset = keys, consent = true, epochs = (int)epochs.Value, rate = new[] { .0001, .0005, .001 }[rate.SelectedIndex], resume = continuing }, null, job =>
                {
                    var metrics = job.Metrics ?? [];
                    details = string.Join("\n", job.Report ?? []);
                    var eta = job.Progress is > 1 and < 100 ? $"   ·   About {watch.Elapsed.TotalSeconds * (100 - job.Progress) / job.Progress:F0} s remaining" : "";
                    report.Text = details + eta;
                    if (history.Length == metrics.Length) return;
                    history = metrics;
                    var log = string.Join("\n", metrics.Select(m => $"Epoch {m.Epoch}    ·    Loss {m.Loss:F5}    ·    Validation {m.Validation:F5}"));
                    db.Put("loss-" + i.Id, log);
                    db.Put("takes-" + i.Id, string.Join(",", keys));
                    db.Put("trained-" + i.Id, "no");
                    info.Text = log;
                    ShowLoss(metrics);
                });
            }
            finally
            {
                mode.IsEnabled = selection.IsEnabled = true;
                dataset.IsHitTestVisible = containerEnabled;
                if (history.Length > 0) { SyncTraining(); ShowLoss(history); }
                report.Text = details;
            }
            Say(inspect ? "Analysis complete. Check the last take before training." : "Checkpoint saved. Enable it to compare with the reference voice.");
        }

        var analyze = Btn("Analyze takes", () => Safe(() => Start(true)));
        analyze.Visibility = dataset.Visibility;
        mode.SelectionChanged += (_, _) => analyze.Visibility = dataset.Visibility;
        var train = Btn("Start training", () => Safe(() => Start(false)), null, true);
        var export = Btn("Export checkpoint", () => Safe(async () =>
        {
            var i = Selected();
            if (!File.Exists(Weights(i))) throw new IOException("Train this voice first.");
            var path = await SaveAs("decoder", "safetensors");
            if (path != null) File.Copy(Weights(i), path, true);
        }));
        Add(Card(Col(Label("Voice training", 18, true), Pair(selection, mode, true), advice, readings, dataset,
            Pair(epochs, rate, true), resume, Row(train, analyze), report, graph, info, enabled, Row(export, rollback))));
    }
}
