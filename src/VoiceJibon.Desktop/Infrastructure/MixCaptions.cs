using NAudio.Wave;
using System.Text.Json;

namespace VoiceJibon;

internal static class MixCaptions
{
    internal static Track[] Audible(IEnumerable<Track> tracks)
    {
        var solo=tracks.Any(t=>t.Solo);
        return tracks.Where(t=>!t.Muted && (!solo || t.Solo)).ToArray();
    }

    // Project the source windows onto the same sample grid as the audio renderer.
    internal static Caption[] Place(IEnumerable<(Track Track,double Seconds,Caption[] Cues)> inputs)
    {
        // Five decimals still identify every individual 22,050 Hz sample in the editor.
        static double Time(long frame)=>Math.Round(frame/(double)Track.Rate,5);
        var placed=new List<Caption>();
        var previous=new Dictionary<(string,int), (long SourceEnd,long MixEnd,int Row)>();
        foreach(var (track,seconds,cues) in inputs)
        {
            if(cues.Length==0)continue;
            CaptionFiles.Check(cues);
            var start=Track.Frames(track.Trim);
            var stop=start+Track.Frames(track.Duration(seconds));
            var offset=Track.Frames(track.Offset);
            for(int i=0;i<cues.Length;i++)
            {
                var cue=cues[i];
                var from=Math.Max(start,Track.Frames(cue.Start));
                var to=Math.Min(stop,Track.Frames(cue.End));
                if(to<=from)continue;
                var key=(track.Id,i);
                var first=offset+from-start;
                var last=offset+to-start;
                if(previous.TryGetValue(key,out var before) && before.SourceEnd==from && before.MixEnd==first)
                {
                    placed[before.Row]=placed[before.Row] with{End=Time(last)};
                    previous[key]=(to,last,before.Row);
                    continue;
                }
                if(placed.Count>=20000) throw new IOException("Use a shorter mix with at most 20,000 captions per language.");
                previous[key]=(to,last,placed.Count);
                placed.Add(cue with{Start=Time(first),End=Time(last),Reference=null,Positions=null});
            }
        }
        return placed.Where(c=>CaptionFiles.Millis(c.Start)<CaptionFiles.Millis(c.End)).OrderBy(c=>c.Start).ToArray();
    }

    internal static Preference[] Prepare(Library db,Item output,Track[] tracks,IReadOnlyDictionary<string,Item> library)
    {
        var result=new List<Preference>();
        foreach(var english in new[]{false,true})
        {
            var sources=new Dictionary<string,(double Duration,Caption[] Cues)>();
            foreach(var id in tracks.Select(t=>t.Id).Distinct())
            {
                using var reader=new WaveFileReader(library[id].FileName);
                sources.Add(id,(reader.TotalTime.TotalSeconds,new CaptionTrack(db,id,english).Rows));
            }
            var rows=Place(tracks.Select(t=>(t,sources[t.Id].Duration,sources[t.Id].Cues)));
            if(rows.Length>0)result.Add(new(CaptionTrack.Key(output.Id,english),JsonSerializer.Serialize(rows)));
        }
        if(result.Count==1 && result[0].Key==CaptionTrack.Key(output.Id,true))
            result.Add(new("caption-language-"+output.Id,"en"));
        if(result.Count==0)throw new IOException("No saved captions overlap the audible ranges. Uncheck Include captions for an audio-only mix.");
        return result.ToArray();
    }
}
