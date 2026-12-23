using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using NAudio.Wave;
namespace VoiceJibon;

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
