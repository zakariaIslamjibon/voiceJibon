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
        var project=Documents.Active;
        for (int n = 0; n < lines.Length; n++)
        {
            if (vm.Voice != voice) throw new IOException("Batch stopped after changing the narrator. Finished paragraphs are saved.");
            await Speak(lines[n], reference, projectId:project);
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
        var dedicated = page == "Caption review";
        var destination = page;
        var content = Col(Label(dedicated ? "Source audio" : "Speech to text", 19, true), Label("Create editable subtitles or translate speech into English. Review timing and wording before export.", 14, false, true));
        var source = Card(content);
        Add(source);
        content.Children.Add(Label("Select Bengali for Bangla Zipformer. Auto, English and translation use Whisper. Auto can miss Bengali words.", 14, false, true));
        if (!Has("asr_bn")) content.Children.Add(Btn("Get Bangla Zipformer", () => Go("AI models")));
        if (!Has("asr")) content.Children.Add(Btn("Install Whisper", () => Go("AI models")));
        if (dedicated)
        {
            var clips = db.Items.Where(i => i.Kind != "reference").OrderByDescending(i => i.Created).ToArray();
            if (clips.Length > 0)
            {
                var picker = Choice("Project", clips.Select(i => i.Title).ToArray(), Array.FindIndex(clips, i => i.Id == item?.Id));
                picker.PlaceholderText = "Choose local audio";
                picker.SelectionChanged += (_, _) =>
                {
                    if (picker.SelectedIndex < 0) return;
                    var clip = clips[picker.SelectedIndex];
                    Safe(async () =>
                    {
                        await Preview(clip);
                        if (page == destination && current == clip) Go(destination);
                    });
                };
                content.Children.Add(picker);
            }
            else content.Children.Add(Label("No local audio yet. Import a clip in Studio or create speech to get started."));
        }
        else content.Children.Add(Btn("Open caption review", () => Go("Caption review")));
        if (item == null)
        {
            content.Children.Add(Row(Btn("Choose a project", () => Go("Projects")), Btn("Open Studio", () => Go("Studio"))));
        }
        else
        {
            var language = Choice("Source language", ["Auto", "English", "Bengali"], Has("asr_bn") && (!Has("asr") || item.Voice is "bn" or "swara" or "swara_m") ? 2 : 0);
            var translate = new CheckBox { Content = "Translate to English" };
            var key = "captions-" + item.Id;
            if (!dedicated || item.Kind == "reference") content.Children.Add(Label(item.Title, 15, true));
            content.Children.Add(Pair(language, translate, true));
            var transcribe = Btn("Transcribe", () => Safe(async () =>
            {
                var lang = new[] { "auto", "en", "bn" }[language.SelectedIndex];
                if (lang == "bn" && translate.IsChecked != true)
                {
                    if (!Has("asr_bn")) throw new IOException("Install Bangla Zipformer in AI models for Bengali captions.");
                }
                else if (!Has("asr")) throw new IOException("Install Whisper in AI models for this task.");
                if (db.Get(key) != "" && !await Confirm("Replace saved transcript?", "This will replace edits to these captions.", "Transcribe",destructive:true)) return;
                Cue[] cues = [];
                await Run("Transcribing", new { action = "transcribe", source = item.Id, language = lang, translate = translate.IsChecked == true }, j => cues = j.Cues ?? []);
                db.Put(key, JsonSerializer.Serialize(cues));
                if (page == destination && current == item) Go(destination);
            }), null, true);
            void Availability()
            {
                translate.IsEnabled = Has("asr");
                transcribe.IsEnabled = language.SelectedIndex == 2 && translate.IsChecked != true ? Has("asr_bn") : Has("asr");
            }
            language.SelectionChanged += (_, _) => Availability();
            translate.Click += (_, _) => Availability();
            Availability();
            content.Children.Add(transcribe);
            var segments = JsonSerializer.Deserialize<Cue[]>(db.Get(key, "[]")) ?? [];
            if (segments.Length == 0)
            {
                if (dedicated) Add(Label("No cues to review. Transcribe this clip with a compatible local model.", 14, false, true));
                return;
            }
            if (dedicated)
            {
                // Keep existing cues above the fold when revisiting a transcript.
                Body.Children.Remove(source);
                source.Child = null;
                Add(new Expander
                {
                    Header = "Source and transcription settings",
                    Content = content,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    HorizontalContentAlignment = HorizontalAlignment.Stretch
                });
                content = Col(Label("Timed cues", 19, true));
                Add(content);
            }
            var search = new TextBox { Header = "Find in transcript", PlaceholderText = "Filter cues…" };
            var count = Label("", 13, false, true);
            content.Children.Add(Pair(search, count));
            var edits = Col();
            var speakers = db.Items.Where(i => i.Kind == "reference").ToArray();
            var assigned = new string?[segments.Length];
            var target = Choice("Dubbing language", ["English", "Bengali • Noncommercial", "Auto", "Swara · Bengali female", "Swara · Bengali male"]);
            string[] narrators = ["en", "bn", "auto", "swara", "swara_m"];
            var dub = Btn("Render dubbed audio", () => Safe(() => Dub(segments.ToArray(), assigned.ToArray(), narrators[target.SelectedIndex])));
            var requirement = Label("", 13, false, true);
            void UpdateDub()
            {
                dub.IsEnabled = Workspaces.CanNarrate(narrators[target.SelectedIndex], assigned.Any(a => a != null), Noncommercial, Has);
                requirement.Text = dub.IsEnabled ? "" : "Review narrator packs and terms in AI models before dubbing.";
                requirement.Visibility = dub.IsEnabled ? Visibility.Collapsed : Visibility.Visible;
            }
            target.SelectionChanged += (_, _) => UpdateDub();
            UpdateDub();
            for (int j = 0; j < segments.Length; j++)
            {
                int k = j;
                var c = segments[j];
                var text = new TextBox { Header = $"{Stamp(c.Start, true)}    →    {Stamp(c.End, true)}", Text = c.Text, TextWrapping = TextWrapping.Wrap, AcceptsReturn = true };
                var lines = Label("", 13, false, true);
                void Measure()
                {
                    var parts = text.Text.ReplaceLineEndings("\n").Split('\n');
                    var longest = parts.Max(part => new System.Globalization.StringInfo(part).LengthInTextElements);
                    lines.Text = string.IsNullOrWhiteSpace(text.Text) ? "Empty cue" :
                        $"Lines  {parts.Length}   ·   Longest line  {longest} characters";
                }
                text.TextChanged += (_, _) => { segments[k] = c with { Text = text.Text }; Measure(); };
                text.LostFocus += (_, _) => Safe(() => { db.Put(key, JsonSerializer.Serialize(segments)); return Task.CompletedTask; });
                Measure();
                var cue = Col(text);
                if (dedicated)
                {
                    var seek = Btn($"Go to cue {k + 1}", () => Safe(async () =>
                    {
                        if (current != item || reader == null) await Preview(item);
                        if (current != item || reader == null) return;
                        reader.CurrentTime = TimeSpan.FromSeconds(Math.Clamp(c.Start, 0, reader.TotalTime.TotalSeconds));
                        Sync();
                    }));
                    cue.Children.Add(Pair(lines, seek));
                }
                if (speakers.Length > 0)
                {
                    var choose = Choice("Speaker", new[] { "Original voice" }.Concat(speakers.Select(i => i.Title)).ToArray());
                    choose.SelectionChanged += (_, _) =>
                    {
                        assigned[k] = choose.SelectedIndex == 0 ? null : speakers[choose.SelectedIndex - 1].Id;
                        UpdateDub();
                    };
                    cue.Children.Add(choose);
                }
                edits.Children.Add(cue);
            }
            void Filter()
            {
                int visible = 0;
                for (int j = 0; j < segments.Length; j++)
                {
                    var matches = segments[j].Text.Contains(search.Text, StringComparison.OrdinalIgnoreCase);
                    edits.Children[j].Visibility = matches ? Visibility.Visible : Visibility.Collapsed;
                    if (matches) visible++;
                }
                count.Text = visible == 0 ? "No matching cues" : $"{visible} of {segments.Length} shown";
            }
            search.TextChanged += (_, _) => Filter();
            Filter();
            content.Children.Add(new ScrollViewer { MaxHeight = dedicated ? 460 : 310, Content = edits });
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
                if (vm.Draft.Length > 0 && !await Confirm("Replace draft?", "This replaces your current text. Saved audio projects are kept.", "Use transcript",destructive:true)) return;
                vm.Draft = string.Join("\n", segments.Select(s => s.Text));
                Go("Create speech");
            }))));
            content.Children.Add(Pair(target, dub));
            content.Children.Add(requirement);
        }
    }
}
