using Microsoft.UI.Xaml.Controls;
namespace VoiceJibon;

public sealed partial class MainWindow
{
    static string Weights(Item i) => Path.ChangeExtension(i.FileName, ".safetensors");
    void Training(Item[] profiles)
    {
        if (profiles.Length == 0 || !Has("tone")) return;
        var selection = Choice("Reference", profiles.Select(i => i.Title).ToArray());
        var epochs = Number("Additional epochs", 3, 1, 100);
        epochs.SmallChange = 1;
        var rate = Choice("Learning rate", ["0.0001", "0.0005", "0.001"], 1);
        var resume = new CheckBox { Content = "Continue from the last checkpoint", IsChecked = true };
        var info = Label("", 13, false, true);
        var enabled = new CheckBox { Content = "Use this checkpoint for this voice" };
        void SyncTraining()
        {
            var i = profiles[selection.SelectedIndex];
            var exists = File.Exists(Weights(i));
            resume.IsEnabled = enabled.IsEnabled = exists;
            enabled.IsChecked = exists && db.Get("trained-" + i.Id) == "yes";
            info.Text = exists ? db.Get("loss-" + i.Id, "Checkpoint available") : "No checkpoint yet";
        }
        enabled.Click += (_, _) => db.Put("trained-" + profiles[selection.SelectedIndex].Id, enabled.IsChecked == true ? "yes" : "no");
        selection.SelectionChanged += (_, _) => SyncTraining();
        SyncTraining();
        var train = Btn("Fine-tune", () => Safe(async () =>
        {
            var i = profiles[selection.SelectedIndex];
            var continuing = resume.IsEnabled && resume.IsChecked == true;
            if (!await Confirm("Confirm training permission", $"I own or have permission to train on “{i.Title}”. Each completed epoch replaces this profile’s decoder checkpoint. Compare by ear before enabling it.", "Start training")) return;
            await Run("Fine-tuning", new { action = "train", profile = i.Id, consent = true, epochs = (int)epochs.Value, rate = new[] { .0001, .0005, .001 }[rate.SelectedIndex], resume = continuing }, job =>
            {
                var metrics = job.Metrics ?? [];
                db.Put("loss-" + i.Id, string.Join("\n", metrics.Select(m => $"Epoch {m.Epoch}    •    Loss {m.Loss:F5}    •    Validation {m.Validation:F5}")));
            });
            SyncTraining();
            Say("Checkpoint saved. Enable it in My voices to compare with zero-shot generation.");
        }), null, true);
        Add(Card(Col(Label("Experimental fine-tuning", 18, true),
            Label("Use 8–25 seconds of clear speech. Updates 224 weights in the OpenVoice output layer on CPU. Every fifth one-second clip is held out for validation. This may reduce quality.", 14, false, true),
            selection, Pair(epochs, rate, true), resume, Row(train, Btn("Export checkpoint", () => Safe(async () =>
            {
                var i = profiles[selection.SelectedIndex];
                if (!File.Exists(Weights(i))) throw new IOException("Train this voice first.");
                var path = await SaveAs("decoder", "safetensors");
                if (path != null) File.Copy(Weights(i), path, true);
            }))), info, enabled)));
    }
}
