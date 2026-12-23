using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.Text.Json;

namespace VoiceJibon;



public sealed partial class MainWindow
{
    string? timelineId;
    List<Track> tracks = [];
    double zoom = 1;
    readonly Stack<string> timelineUndo = new(), timelineRedo = new();
    void Timeline()
    {
        var store=new ProductionStore(db,"mix");
        var project=store.Active;
        var timelineKey=project.Key;
        if(timelineId!=timelineKey){timelineUndo.Clear();timelineRedo.Clear();timelineId=timelineKey;}
        ProductionPicker(store,"Mix");
        var library = db.Items.Where(i => i.Kind != "reference").ToDictionary(i => i.Id);
        tracks = (JsonSerializer.Deserialize<List<Track>>(db.Get(timelineKey, "[]")) ?? []).Where(t => library.ContainsKey(t.Id)).ToList();
        if(tracks.Any(t=>!File.Exists(library[t.Id].FileName)))
        {
            Add(Label("A track needs recovery. Restore the recording before editing this mix."),Btn("Asset library",()=>Go("Asset library")));
            return;
        }
        var list = Col();
        var choices = library.Values.ToList();
        if (choices.Count == 0)
        {
            Add(Card(Col(Label("Start an arrangement", 18, true),
                Label("Import audio or create narration, then add clips here to set timing, volume and solo tracks."),
                Row(Btn("Import audio", () => Safe(() => Import(false)), "\uE8E5", true), Btn("Create speech", () => Go("Create speech"))))));
            return;
        }
        var choice = Choice("Add a clip", choices.Select(i => i.Title).ToArray(), choices.FindIndex(i => i.Id == current?.Id));
        if (choice.SelectedIndex < 0 && choices.Count > 0) choice.SelectedIndex = 0;
        var scale = new Slider { Minimum = 1, Maximum = 8, Value = zoom, Header = "Zoom", StepFrequency = .5 };
        var visual = Col();
        var lanes = new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollMode = ScrollMode.Enabled, Content = visual, MaxHeight = 300 };
        void Draw()
        {
            visual.Children.Clear();
            var length = 1.0;
            var times = tracks.Select(t =>
            {
                using var file = new WaveFileReader(library[t.Id].FileName);
                var duration = t.Duration(file.TotalTime.TotalSeconds);
                length = Math.Max(length, t.Offset + duration);
                return duration;
            }).ToArray();
            double width = 560 * zoom;
            if (tracks.Count > 0) visual.Children.Add(Label($"00:00    /    {Time(length)}", 12, false, true));
            for (int i = 0; i < tracks.Count; i++)
            {
                var track = tracks[i];
                var clip = Card(Label($"{i + 1}   {library[track.Id].Title}", 12, true));
                clip.Padding = new(8, 4, 8, 4); clip.Width = Math.Max(4, width * times[i] / length); clip.Height = 34;
                clip.Opacity = track.Muted || (!track.Solo && tracks.Any(t => t.Solo)) ? .4 : 1;
                clip.HorizontalAlignment = HorizontalAlignment.Left;
                clip.Margin = new(width * track.Offset / length, 0, 0, 0);
                visual.Children.Add(new Grid { Width = width + 8, Children = { clip } });
            }
        }
        void Commit()
        {
            timelineUndo.Push(db.Get(timelineKey, "[]")); timelineRedo.Clear();
            db.Put(timelineKey, JsonSerializer.Serialize(tracks)); Draw();
        }
        void RestoreTimeline(Stack<string> from, Stack<string> to)
        {
            if (!from.TryPop(out var snapshot)) return;
            to.Push(db.Get(timelineKey, "[]")); db.Put(timelineKey, snapshot); Go("Timeline");
        }
        scale.ValueChanged += (_, e) => { zoom = e.NewValue; Draw(); };
        Add(Pair(choice, Btn("Add track", () =>
        {
            if (choice.SelectedIndex < 0) throw new IOException("Import audio in Studio first.");
            tracks.Add(new(choices[choice.SelectedIndex].Id)); Commit(); Go("Timeline");
        })), Pair(scale, Row(Btn("Undo", () => RestoreTimeline(timelineUndo, timelineRedo)), Btn("Redo", () => RestoreTimeline(timelineRedo, timelineUndo)))), lanes, list);
        Draw();
        for (int i = 0; i < tracks.Count; i++)
        {
            int j = i;
            var t = tracks[j];
            var move = Number("Start (s)", t.Offset, 0, 86400);
            var gain = Number("Gain (dB)", t.Db, -60, 12);
            var mute = new CheckBox { Content = "Mute", IsChecked = t.Muted };
            var solo = new CheckBox { Content = "Solo", IsChecked = t.Solo };
            void Change()
            {
                if (!double.IsFinite(move.Value + gain.Value)) return;
                if(!list.IsLoaded || tracks[j].Locked)return;
                tracks[j] = tracks[j] with { Offset = move.Value, Db = gain.Value, Muted = mute.IsChecked == true, Solo = solo.IsChecked == true }; Commit();
            }
            move.ValueChanged += (_, _) => Change(); gain.ValueChanged += (_, _) => Change();
            mute.Click += (_, _) => Change(); solo.Click += (_, _) => Change();
            var pin=new CheckBox{Content="Lock",IsChecked=t.Locked};
            pin.Click+=(_,_)=>{tracks[j]=tracks[j] with{Locked=pin.IsChecked==true};Commit();Go("Timeline");};
            move.IsEnabled=gain.IsEnabled=mute.IsEnabled=solo.IsEnabled=!t.Locked;
            var trim=Number("Trim start (s)",t.Trim,0,86400);
            var length=Number("Length (s, 0 to end)",t.Length,0,86400);
            var fade=Number("Fade both ends (s)",t.Fade,0,3600);
            var apply=Btn("Apply range",()=>Safe(()=>{
                using var reader=new WaveFileReader(library[t.Id].FileName);
                var next=tracks[j] with{Trim=trim.Value,Length=length.Value,Fade=fade.Value};
                next.Duration(reader.TotalTime.TotalSeconds);
                tracks[j]=next;Commit();Go("Timeline");return Task.CompletedTask;
            }));
            var range=FoldSet("Range and fades",Col(Pair(trim,length,true),Pair(fade,apply)));
            range.IsEnabled=!t.Locked;
            list.Children.Add(Card(Col(Pair(Label($"{j + 1}   {library[t.Id].Title}", 15, true), Btn("Remove", () => Safe(async () => {
                if(tracks[j].Locked) throw new IOException("Unlock this track before removing it.");
                if(!await Confirm("Remove track?","Remove this track from the timeline. Its original audio stays in the library.","Remove",destructive:true)) return;
                tracks.RemoveAt(j); Commit(); Go("Timeline");
            }))), Pair(Pair(move, gain, true), Row(mute, solo,pin)),range)));
        }
        if (tracks.Count > 0) Add(Btn("Render mix", () => Safe(async () =>
        {
            if (active != null) throw new IOException("Wait for the current operation.");
            var use = tracks.Where(t => !t.Muted && (!tracks.Any(x => x.Solo) || t.Solo)).ToArray();
            if (use.Length == 0) throw new IOException("Unmute a track first.");
            var item = new Item { Title = project.Name+" · Mix", Kind = "mix", Voice = "Mono" };
            using var ct = new CancellationTokenSource(); active = ct;
            Job.Visibility = Visibility.Visible; Stage.Text = "Mixing"; Progress.IsIndeterminate = true;
            try
            {
                await Task.Run(() => Mixer.Render(use.Select(t => t.Source(library[t.Id].FileName)).ToArray(), item.FileName, ct.Token));
                db.Items.Add(item); db.SaveChanges(); await Preview(item);
            }
            finally { active = null; Job.Visibility = Visibility.Collapsed; Progress.IsIndeterminate = false; }
        }), null, true));
    }
}
