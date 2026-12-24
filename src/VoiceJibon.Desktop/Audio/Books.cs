using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using NAudio.Wave;
namespace VoiceJibon;

public sealed partial class MainWindow
{
    async Task<Item> Combine(Segment[] files, string title, string kind,
        (ProductionStore Store,string Key,Chapter[] Chapters)? production=null)
    {
        if (files.Length == 0 || active != null) throw new IOException("Choose completed clips and wait for other jobs.");
        var item = new Item { Title = title, Kind = kind, Voice = "Mono" };
        using var ct = new CancellationTokenSource(); active = ct; Stage.Text = "Assembling audio"; Progress.IsIndeterminate = true; Job.Visibility = Visibility.Visible;
        try
        {
            await Task.Run(() => Sequence.Assemble(files, item.FileName, ct.Token));
            try
            {
                ct.Token.ThrowIfCancellationRequested();
                if(production is { } snapshot)
                {
                    var data=await Task.Run(()=>Media.Scan(item.FileName,ct.Token),ct.Token);
                    ct.Token.ThrowIfCancellationRequested();
                    ProductionAudio.Save(db,snapshot.Store,snapshot.Key,snapshot.Chapters,item,data);
                }
                else
                {
                    db.Items.Add(item);
                    db.SaveChanges();
                }
            }
            catch
            {
                db.Entry(item).State=Microsoft.EntityFrameworkCore.EntityState.Detached;
                File.Delete(item.FileName);
                throw;
            }
            if(production==null || production.Value.Store.Active.Key==production.Value.Key)
                await Preview(item);
            return item;
        }
        finally { active = null; Job.Visibility = Visibility.Collapsed; Progress.IsIndeterminate = false; }
    }
    async Task Dub(CaptionTrack track,string language,long totalFrames)
    {
        var cues=track.Rows;
        var version=track.Version;
        var comparison=DubComparison.RequestFor(track,language);
        var speed=vm.Speed;
        var gap=pause;
        var rules=db.Get("dict");
        void CheckSettings()
        {
            if(!track.Current(version) || speed!=vm.Speed || gap!=pause || rules!=db.Get("dict"))
                throw new IOException("The script or voice settings changed. Saved lines are in Asset library.");
        }
        var tracks = new List<Segment>();
        var temps = new List<string>();
        var reused=0;
        try
        {
            for (int k = 0; k < cues.Length; k++)
            {
                CheckSettings();
                var cue=cues[k];
                var key=DubLine.Key(track.TrackKey,k);
                var request=DubLine.RequestFor(key,cue,Pronounced(cue.Text),language,speed,gap);
                var clip=await DubLine.Find(db,key,request,cue,language);
                CheckSettings();
                if(clip==null)
                {
                    clip=await Speak(cue.Text,cue.Reference,null,language,$"Dub {k+1}");
                    CheckSettings();
                    db.Put(key,DubLine.Save(request,clip,db.Get(AudioRecovery.Key(clip))));
                }
                else reused++;
                using var wav = new WaveFileReader(clip.FileName);
                if(wav.WaveFormat.SampleRate!=Track.Rate) throw new IOException("Use speech at 22,050 Hz for dubbing.");
                var filter=CaptionFiles.DubFilter(cue.Speech,wav.Length/wav.WaveFormat.BlockAlign,totalFrames,k==cues.Length-1);
                var path = Path.Combine(App.Root,"audio",Guid.NewGuid().ToString("N")+".wav");
                temps.Add(path);
                await ProcessAudio(clip.FileName,path,filter);
                tracks.Add(new(path, cue.Start));
            }
            CheckSettings();
            var saved=await Combine(tracks.ToArray(), "Dub · " + DateTime.Now.ToString("HH:mm"), "dub");
            CheckSettings();
            DubComparison.Save(db,track,comparison,saved);
            Say($"Dub saved. Reused {reused} of {cues.Length} lines.");
        }
        finally { foreach (var tmp in temps) File.Delete(tmp); }
    }
}
