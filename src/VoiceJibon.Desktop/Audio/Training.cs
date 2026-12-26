using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Automation;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    void Training(Item[] profiles)
    {
        if (profiles.Length == 0 || !Has("tone")) return;
        var selection = Choice("Voice profile", profiles.Select(i => i.Title).ToArray(),Math.Max(0,Array.FindIndex(profiles,i=>i.Id==trainingProfile)));
        var mode = Choice("Adaptation", ["Multi-take training", "Single reference"], profiles.Length >= 3 ? 0 : 1);
        var epochs = Number("Additional epochs", 1, 1, 100);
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
        var readings = Inspector("Recording guide", Col(Label("Read in a quiet room, 15–20 cm from the microphone. Record each take separately in Voice Lab. Change the words for each recording. Use one speaker only.", 14, false, true), sample, prompt));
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
        Button rollback = null!;
        rollback = Btn("Restore previous", () => Safe(async () =>
        {
            if (active != null) throw new IOException("Wait for the active job to finish.");
            var i = Selected();
            if (!await Confirm("Restore previous checkpoint?", "The current weights will become the backup. This also switches off trained playback until you enable it again.", "Restore",destructive:true)) return;
            try { new CheckpointHistory(i, db).Restore(); }
            finally { SyncTraining(); }
            Say("Restored previous checkpoint.");
        }));
        void SyncTraining(bool selectMode = true)
        {
            var i = Selected();
            trainingProfile=i.Id;
            var checkpoint = new CheckpointHistory(i, db);
            var exists = File.Exists(checkpoint.Active);
            var saved = checkpoint.Read();
            if (selectMode && saved.Metrics.Length > 0)
                mode.SelectedIndex = saved.Takes.Length == 0 ? 1 : 0;
            resume.IsEnabled = enabled.IsEnabled = exists;
            rollback.IsEnabled = exists && File.Exists(checkpoint.Previous);
            resume.IsChecked = false;
            enabled.IsChecked = exists && db.Get("trained-" + i.Id) == "yes";
            info.Text = saved.Text;
            report.Text = "";
            ShowLoss(saved.Metrics);
            dataset.Visibility = Multi() ? Visibility.Visible : Visibility.Collapsed;
            advice.Text = Multi()
                ? "Adapt 22,816 OpenVoice decoder parameters and pool a speaker embedding. Use 3–12 recordings of 5–120 seconds. Start with one epoch and a low learning rate."
                : "Use 8–25 seconds of clear speech. This updates 224 output weights. Every fifth window is held out.";
            foreach (var c in checks)
            {
                c.Visibility = (string)c.Tag == i.Id ? Visibility.Collapsed : Visibility.Visible;
                c.IsChecked = (string)c.Tag != i.Id && saved.Takes.Contains((string)c.Tag);
            }
            if (Multi() && saved.Takes.Length > 0 && !saved.Takes.SequenceEqual(Keys()))
                report.Text = "Some recordings are missing or reordered. Check the selection before training.";
        }
        enabled.Click += (_, _) => db.Put("trained-" + Selected().Id, enabled.IsChecked == true ? "yes" : "no");
        mode.SelectionChanged += (_, _) => SyncTraining(false);
        selection.SelectionChanged += (_, _) => SyncTraining();
        SyncTraining();

        async Task Start(bool inspect)
        {
            if (active != null) throw new IOException("Wait for the active job to finish.");
            var i = Selected();
            var keys = Keys();
            if (Multi() && (keys.Length is < 3 or > 12)) throw new IOException("Select between 2 and 11 additional recordings.");
            if (inspect && !Multi()) throw new IOException("Switch to multi-take training to inspect a dataset.");
            if(!inspect && (!double.IsFinite(epochs.Value) || epochs.Value!=Math.Truncate(epochs.Value)))throw new IOException("Use a whole number of epochs.");
            var continuing = resume.IsEnabled && resume.IsChecked == true;
            var summary = Multi() ? $"Use {keys.Length} recordings of the same speaker. Hold out the last take." : "Use one reference.";
            var permission=new CheckBox{Content=Label(inspect?"I have permission to analyze every selected recording.":"I own or have explicit training permission for every selected voice recording.")};
            var detail=inspect?"Analysis leaves the model unchanged.":"The app saves private weights on disk without encryption. Each completed epoch retains one previous checkpoint. Training disables checkpoint playback until enabled again.";
            if(!await Confirm("Confirm permission",Col(Label(summary),Label(detail,14,false,true),permission),inspect?"Analyze":"Train"))return;
            if(permission.IsChecked!=true) throw new IOException("Confirm permission to continue.");
            var allowed=ConfirmedReferences().Select(x=>x.Id).ToHashSet();
            if(!allowed.Contains(i.Id) || keys.Any(x=>!allowed.Contains(x))) throw new IOException("Review the selected references before continuing.");
            var checkpoint = new CheckpointHistory(i, db);
            if (!inspect)
            {
                checkpoint.BeforeChange();
                enabled.IsChecked = enabled.IsEnabled = false;
            }
            var details = "";
            Metric[] history = [];
            var containerEnabled = dataset.IsHitTestVisible;
            var before=checks.Select(x=>x.IsEnabled).ToArray();
            foreach(var box in checks)box.IsEnabled=false;
            epochs.IsEnabled=rate.IsEnabled=resume.IsEnabled=rollback.IsEnabled=enabled.IsEnabled=false;
            mode.IsEnabled = selection.IsEnabled = dataset.IsHitTestVisible = false;
            try
            {
                await Run(inspect ? "Analyzing takes" : "Training", new { action = inspect ? "inspect" : "train", profile = i.Id, dataset = keys, consent = true, epochs = (int)epochs.Value, rate = new[] { .0001, .0005, .001 }[rate.SelectedIndex], resume = continuing }, null, job =>
                {
                    var metrics = job.Metrics ?? [];
                    details = string.Join("\n", job.Report ?? []);
                    var stage=job.State switch
                    {
                        "queued"=>"Waiting for the local engine",
                        "running" when inspect=>"Analyzing takes",
                        "running"=>job.Training?.Label ?? "Preparing training",
                        _=>""
                    };
                    report.Text=string.Join("\n",new[]{stage,details}.Where(line=>line.Length>0));
                    if (history.Length == metrics.Length) return;
                    history = metrics;
                    var log = string.Join("\n", metrics.Select(m => m.Summary()));
                    info.Text = log;
                    ShowLoss(metrics);
                });
            }
            finally
            {
                mode.IsEnabled = selection.IsEnabled = true;
                dataset.IsHitTestVisible = containerEnabled;
                epochs.IsEnabled=rate.IsEnabled=true;
                for(int j=0;j<checks.Count;j++)checks[j].IsEnabled=before[j];
                if(!inspect) SyncTraining();
                else
                {
                    resume.IsEnabled=enabled.IsEnabled=File.Exists(checkpoint.Active);
                    rollback.IsEnabled=resume.IsEnabled && File.Exists(checkpoint.Previous);
                }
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
            if(active!=null)throw new IOException("Wait for the active task before exporting.");
            var weights = new CheckpointHistory(Selected(), db).Active;
            if (!File.Exists(weights)) throw new IOException("Train this voice first.");
            var path = await SaveAs("decoder", "safetensors");
            if(path==null)return;
            if(!Path.GetExtension(path).Equals(".safetensors",StringComparison.OrdinalIgnoreCase) ||
                Path.GetFullPath(path).StartsWith(Path.GetFullPath(App.Root)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
                throw new IOException("Choose a safetensors file outside the app data folder.");
            if(!await Confirm("Export private weights?","Confirm that the speaker and model terms allow this external copy. It will be outside the local library.","Export",destructive:true))return;
            if(active!=null) throw new IOException("Wait for the active task before exporting.");
            var temp=Path.Combine(Path.GetDirectoryName(path)!,Guid.NewGuid().ToString("N")+".tmp");
            try{File.Copy(weights,temp,false);File.Move(temp,path,true);}
            finally{File.Delete(temp);}
        }));
        var advanced = Inspector("Details", Col(Pair(epochs,rate,true),resume,
            Label("Use a low learning rate for the first pass. Resume requires the original recordings and order.",13,false,true)),labAdvanced);
        var configuration = Col(SectionTitle("Reference recordings"),Pair(selection,mode,true),advice,dataset,readings);
        var run = Col(SectionTitle("Training run"),advanced,Row(train,analyze),report,
            Inspector("Checkpoint and evaluation",Col(graph,info,enabled,Row(export,rollback)),labAdvanced));
        var guided = CompactChoice("Training mode",["Guided mode","Advanced mode"],labAdvanced ? 1 : 0);
        var device = Inspector("Hardware snapshot", LabHardware(),labAdvanced);
        guided.SelectionChanged += (_,_) =>
        {
            labAdvanced=guided.SelectedIndex==1;
            advanced.IsExpanded=device.IsExpanded=labAdvanced;
        };
        run.Children.Insert(1,guided);
        Add(Split(configuration,run,374),device);
    }
}
