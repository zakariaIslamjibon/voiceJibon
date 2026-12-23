using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.Text.Json;
using NAudio.Wave;
namespace VoiceJibon;

public sealed record Chapter(string Title, string Text, string Voice = "en", string? Profile = null, string? Clip = null);

public sealed partial class MainWindow
{
    async Task Combine(Segment[] files, string title, string kind)
    {
        if (files.Length == 0 || active != null) throw new IOException("Choose completed clips and wait for other jobs.");
        var item = new Item { Title = title, Kind = kind, Voice = "Mono" };
        using var ct = new CancellationTokenSource(); active = ct; Stage.Text = "Assembling audio"; Progress.IsIndeterminate = true; Job.Visibility = Visibility.Visible;
        try
        {
            await Task.Run(() => Sequence.Assemble(files, item.FileName, ct.Token));
            db.Items.Add(item); db.SaveChanges(); await Preview(item);
        }
        finally { active = null; Job.Visibility = Visibility.Collapsed; Progress.IsIndeterminate = false; }
    }
    void Book()
    {
        var chapters = JsonSerializer.Deserialize<List<Chapter>>(db.Get("book", "[]")) ?? [];
        var refs = db.Items.Where(i => i.Kind == "reference").ToArray();
        var names = new[] { "Original" }.Concat(refs.Select(i => i.Title)).ToArray();
        string[] languages = ["en", "bn", "auto", "swara", "swara_m"];
        void Save() => db.Put("book", JsonSerializer.Serialize(chapters));
        bool Exists(Chapter c) => c.Clip != null && File.Exists(new Item { Id = c.Clip }.FileName);
        async Task Narrate(int index)
        {
            var c = chapters[index];
            if (c.Profile != null && !refs.Any(i => i.Id == c.Profile)) throw new IOException("Select an available voice profile.");
            var item = await Speak(c.Text, c.Profile, null, c.Voice, c.Title);
            var latest = JsonSerializer.Deserialize<List<Chapter>>(db.Get("book", "[]"))!;
            if (index < latest.Count && latest[index] == c)
            {
                latest[index] = c with { Clip = item.Id };
                db.Put("book", JsonSerializer.Serialize(latest));
                chapters = latest;
            }
            else throw new IOException("Chapter changed during rendering. Previous audio is in Projects.");
        }
        Add(Label("Build a book one chapter at a time. Edits are saved on this device. Render individual chapters to preview or export them.", 14, false, true));
        var commands = Row(Btn("Add chapter", () => { chapters.Add(new($"Chapter {chapters.Count + 1}", "")); Save(); Go(page); }, null, true),
            Btn("Import book", () => Safe(async () =>
            {
                var path = await Pick(".txt", ".docx", ".epub");
                if (path != null) { chapters.Add(new(Path.GetFileNameWithoutExtension(path), await Task.Run(() => DocumentReader.Read(path)))); Save(); Go(page); }
            })), Btn("Render book", () => Safe(async () =>
            {
                for (int i = 0; i < chapters.Count; i++) if (!Exists(chapters[i])) await Narrate(i);
                await Combine(chapters.Select(c => new Segment(new Item { Id = c.Clip! }.FileName)).ToArray(), "Audiobook · " + DateTime.Now.ToString("MMM d"), "audiobook");
                if (page == "Audiobooks") Go(page);
            })));
        commands.Children[2].Visibility = chapters.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        Add(commands);
        if (chapters.Count == 0) Add(Card(Col(Label("No chapters yet", 18, true),
            Label("Import TXT, DOCX or EPUB, or add a chapter to write your first passage."))));
        for (int n = 0; n < chapters.Count; n++)
        {
            int k = n; var c = chapters[n];
            var title = new TextBox { Header = "Chapter name", Text = c.Title };
            var script = new TextBox { Header = "Script", Text = c.Text, TextWrapping = TextWrapping.Wrap, AcceptsReturn = true, Height = 140 };
            var lang = Choice("Language", ["English", "Bengali • Noncommercial", "Auto", "Swara · Bengali female", "Swara · Bengali male"], Array.IndexOf(languages, c.Voice));
            var voice = Choice("Character", names, Array.FindIndex(refs, i => i.Id == c.Profile) + 1);
            var preview = Btn("Preview", () => Safe(() => Preview(db.Items.Find(chapters[k].Clip!)!)));
            preview.IsEnabled = Exists(c);
            void Changed()
            {
                chapters[k] = new(title.Text, script.Text, languages[lang.SelectedIndex], voice.SelectedIndex == 0 ? null : refs[voice.SelectedIndex - 1].Id);
                preview.IsEnabled = false; Save();
            }
            script.TextChanged += (_, _) => Changed(); title.TextChanged += (_, _) => Changed();
            lang.SelectionChanged += (_, _) => Changed(); voice.SelectionChanged += (_, _) => Changed();
            Add(Card(Col(title, script, Pair(lang, voice, true), Row(Btn("Render chapter", () => Safe(async () => { await Narrate(k); if (page == "Audiobooks") Go(page); }), null, true), preview,
                Btn("Remove", () => Safe(async () => { if (await Confirm("Remove chapter?", chapters[k].Title+"\n\nThis removes the chapter text from this book. Saved recordings remain in your library.", "Remove",destructive:true)) { chapters.RemoveAt(k); Save(); Go(page); } }))))));
        }
    }
    async Task Dub(Cue[] cues, string?[] voices, string language,long totalFrames)
    {
        var tracks = new List<Segment>();
        var temps = new List<string>();
        try
        {
            for (int k = 0; k < cues.Length; k++)
            {
                var cue = cues[k];
                if (string.IsNullOrWhiteSpace(cue.Text)) continue;
                var clip = await Speak(cue.Text, voices[k], null, language, $"Dub {k + 1}");
                using var wav = new WaveFileReader(clip.FileName);
                var duration = cue.End - cue.Start;
                if (duration <= 0) throw new IOException("Check subtitle timings.");
                var path = Path.Combine(App.Root,"audio",Guid.NewGuid().ToString("N")+".wav");
                temps.Add(path);
                var limit=k==cues.Length-1?totalFrames:(long)Math.Round(cue.End*22050);
                var count=limit-(long)Math.Round(cue.Start*22050);
                var ratio=Math.Max(1,wav.TotalTime.TotalSeconds/duration);
                if(ratio>100 || count<1) throw new IOException("Increase the cue length before rendering.");
                await ProcessAudio(clip.FileName,path,$"atempo={Media.Sec(ratio)},apad=whole_len={count},atrim=end_sample={count}");
                tracks.Add(new(path, cue.Start));
            }
            await Combine(tracks.ToArray(), "Dub · " + DateTime.Now.ToString("HH:mm"), "dub");
        }
        finally { foreach (var tmp in temps) File.Delete(tmp); }
    }
}
