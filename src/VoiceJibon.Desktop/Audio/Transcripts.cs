using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.Text.Json;
namespace VoiceJibon;

public sealed partial class MainWindow
{
    async Task Batch()
    {
        var lines = vm.Draft.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (lines.Length == 0) throw new IOException("Enter one paragraph per line.");
        var reference = profile;
        var voice = vm.Voice;
        for (int n = 0; n < lines.Length; n++)
        {
            if (vm.Voice != voice) throw new IOException("Batch stopped after changing the narrator. Finished paragraphs are saved.");
            await Speak(lines[n], reference);
        }
        Say($"Saved {lines.Length} paragraphs in Projects.");
    }
    static string Stamp(double time, bool vtt)
    {
        var t = TimeSpan.FromSeconds(time);
        return $"{(int)t.TotalHours:00}:{t.Minutes:00}:{t.Seconds:00}{(vtt ? '.' : ',')}{t.Milliseconds:000}";
    }
    void Transcription()
    {
        var item = current;
        var content = Col(Label("Speech to text", 19, true), Label("Create editable subtitles or translate speech into English. Review timing and wording before export.", 14, false, true));
        Add(Card(content));
        content.Children.Add(Label("Select Bengali for Bangla Zipformer. Auto, English and translation use Whisper. Auto can miss Bengali words.", 14, false, true));
        if (!Has("asr_bn")) content.Children.Add(Btn("Get Bangla Zipformer", () => Go("AI models")));
        if (!Has("asr")) content.Children.Add(Btn("Install Whisper", () => Go("AI models")));
        if (!Has("asr") && !Has("asr_bn")) return;
        else if (item == null) content.Children.Add(Btn("Choose a project", () => Go("Projects")));
        else
        {
            var language = Choice("Source language", ["Auto", "English", "Bengali"], Has("asr_bn") && (!Has("asr") || item.Voice is "bn" or "swara" or "swara_m") ? 2 : 0);
            var translate = new CheckBox { Content = "Translate to English" };
            var key = "captions-" + item.Id;
            content.Children.Add(Label(item.Title, 15, true));
            content.Children.Add(Pair(language, translate, true));
            content.Children.Add(Btn("Transcribe", () => Safe(async () =>
            {
                var lang = new[] { "auto", "en", "bn" }[language.SelectedIndex];
                if (lang == "bn" && translate.IsChecked != true)
                {
                    if (!Has("asr_bn")) throw new IOException("Install Bangla Zipformer in AI models for Bengali captions.");
                }
                else if (!Has("asr")) throw new IOException("Install Whisper in AI models for this task.");
                if (db.Get(key) != "" && !await Confirm("Replace saved transcript?", "This will replace edits to these captions.", "Transcribe")) return;
                Cue[] cues = [];
                await Run("Transcribing", new { action = "transcribe", source = item.Id, language = lang, translate = translate.IsChecked == true }, j => cues = j.Cues ?? []);
                db.Put(key, JsonSerializer.Serialize(cues)); Go("Tools");
            }), null, true));
            var segments = JsonSerializer.Deserialize<Cue[]>(db.Get(key, "[]")) ?? [];
            if (segments.Length == 0) return;
            var search = new TextBox { Header = "Find in transcript", PlaceholderText = "Filter cues…" };
            content.Children.Add(search);
            var edits = Col();
            var speakers = db.Items.Where(i => i.Kind == "reference").ToArray();
            var assigned = new string?[segments.Length];
            var target = Choice("Dubbing language", ["English", "Bengali • Noncommercial", "Auto", "Swara · Bengali female", "Swara · Bengali male"]);
            for (int j = 0; j < segments.Length; j++)
            {
                int k = j;
                var c = segments[j];
                var text = new TextBox { Header = $"{Stamp(c.Start, true)}    →    {Stamp(c.End, true)}", Text = c.Text, TextWrapping = TextWrapping.Wrap, AcceptsReturn = true };
                text.TextChanged += (_, _) => segments[k] = c with { Text = text.Text };
                text.LostFocus += (_, _) => db.Put(key, JsonSerializer.Serialize(segments));
                edits.Children.Add(text);
                if (speakers.Length > 0)
                {
                    var choose = Choice("Speaker", new[] { "Original voice" }.Concat(speakers.Select(i => i.Title)).ToArray());
                    choose.SelectionChanged += (_, _) => assigned[k] = choose.SelectedIndex == 0 ? null : speakers[choose.SelectedIndex - 1].Id;
                    edits.Children.Add(choose);
                }
            }
            search.TextChanged += (_, _) =>
            {
                for (int j = 0; j < segments.Length; j++)
                {
                    var visible = segments[j].Text.Contains(search.Text, StringComparison.OrdinalIgnoreCase) ? Visibility.Visible : Visibility.Collapsed;
                    edits.Children[j * (speakers.Length > 0 ? 2 : 1)].Visibility = visible;
                    if (speakers.Length > 0) edits.Children[j * 2 + 1].Visibility = visible;
                }
            };
            content.Children.Add(new ScrollViewer { MaxHeight = 310, Content = edits });
            content.Children.Add(Row(Btn("Export subtitles", () => Safe(async () =>
            {
                var path = await SaveAs("captions", "srt", "vtt", "txt", "json");
                if (path == null) return;
                var ext = Path.GetExtension(path).ToLowerInvariant();
                var vtt = ext == ".vtt";
                var result = ext == ".json" ? JsonSerializer.Serialize(segments, new JsonSerializerOptions { WriteIndented = true }) : ext == ".txt" ? string.Join("\n", segments.Select(s => s.Text)) :
                    (vtt ? "WEBVTT\n\n" : "") + string.Join("\n\n", segments.Select((s, n) => $"{n + 1}\n{Stamp(s.Start, vtt)} --> {Stamp(s.End, vtt)}\n{s.Text.Trim()}"));
                await File.WriteAllTextAsync(path, result); Say("Captions exported.");
            })), Btn("Use as script", () => Safe(async () =>
            {
                if (vm.Draft.Length > 0 && !await Confirm("Replace draft?", "Saved audio projects are kept.", "Use transcript")) return;
                vm.Draft = string.Join("\n", segments.Select(s => s.Text));
                Go("Create speech");
            }))));
            content.Children.Add(Pair(target, Btn("Render dubbed audio", () => Safe(() => Dub(segments.ToArray(), assigned.ToArray(), new[] { "en", "bn", "auto", "swara", "swara_m" }[target.SelectedIndex])))));
        }
    }
}
