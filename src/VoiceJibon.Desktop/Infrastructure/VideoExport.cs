using System.Diagnostics;

namespace VoiceJibon;

internal sealed record VideoSubtitles(bool English,Caption[] Cues)
{
    internal string PlainText(int samples)
    {
        CaptionFiles.Check(Cues);
        long last=0;
        foreach(var c in Cues)
        {
            if(CaptionFiles.Millis(c.Start)<last || CaptionFiles.Millis(c.End)>CaptionFiles.Millis(samples/22050d))
                throw new IOException("Remove overlapping captions and keep each cue inside the picture.");
            if(c.Text.IndexOfAny(['<','>','{','}','\\'])>=0)
                throw new IOException("Use plain captions without markup, braces or backslashes for video.");
            last=CaptionFiles.Millis(c.End);
        }
        return CaptionFiles.Encode(Cues,".srt");
    }
}

internal static class VideoExport
{
    // Read packet timestamps for the selected video stream only. Container duration
    // can include a longer original soundtrack. Reordered frames are common.
    internal static int AudioFrames(IEnumerable<string> packets)
    {
        long first=long.MaxValue,last=long.MinValue;
        double timeBase=0;
        foreach(var row in packets)
        {
            if(row.StartsWith("#tb 0: ",StringComparison.Ordinal))
            {
                var parts=row[7..].Split('/');
                if(parts.Length==2 && int.TryParse(parts[0],out var n) && int.TryParse(parts[1],out var d) && n>0 && d>0)
                    timeBase=(double)n/d;
                continue;
            }
            if(!row.StartsWith("0,",StringComparison.Ordinal))continue;
            var fields=row.Split(',',5);
            if(fields.Length<4 || !long.TryParse(fields[2],out var pts) || !long.TryParse(fields[3],out var span) ||
                span<=0 || pts>long.MaxValue-span)
                throw new IOException("This video has incomplete frame timing.");
            first=Math.Min(first,pts);last=Math.Max(last,pts+span);
        }
        var frames=Math.Round(last*timeBase*22050);
        if(timeBase<=0 || Math.Abs(first*timeBase)>.001 || frames is <1 or >int.MaxValue)
            throw new IOException("Choose a video with a zero start time and a supported duration.");
        return (int)frames;
    }

    static async Task<int> Measure(string path,CancellationToken ct)
    {
        var start=new ProcessStartInfo(Media.FFmpeg()){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true};
        foreach(var arg in new[]{"-nostdin","-v","error","-xerror","-protocol_whitelist","file",
            "-format_whitelist","mov,mp4,m4a,3gp,3g2,mj2,matroska,webm","-i",path,
            "-map","0:V:0","-c:v","copy","-f","framecrc","pipe:1"})start.ArgumentList.Add(arg);
        using var p=Process.Start(start)??throw new IOException("Video tools could not start.");
        using var kill=ct.Register(()=>{try{if(!p.HasExited)p.Kill(true);}catch(InvalidOperationException){}});
        IEnumerable<string> Lines()
        {
            while(p.StandardOutput.ReadLine() is {} row)
            {
                ct.ThrowIfCancellationRequested();
                yield return row;
            }
            ct.ThrowIfCancellationRequested();
        }
        try
        {
            var size=await Task.Run(()=>AudioFrames(Lines()),ct);
            await p.WaitForExitAsync();
            ct.ThrowIfCancellationRequested();
            if(p.ExitCode!=0)throw new IOException("Could not inspect the video stream.");
            return size;
        }
        finally {if(!p.HasExited)p.Kill(true);}
    }

    internal static async Task ReplaceAudio(string source,string wav,string destination,CancellationToken ct,Action check,params VideoSubtitles[] subtitles)
    {
        ct.ThrowIfCancellationRequested();
        string video=Path.GetFullPath(source),audio=Path.GetFullPath(wav),target=Path.GetFullPath(destination);
        var type=Path.GetExtension(target).ToLowerInvariant();
        if(type is not (".mp4" or ".mkv") || Path.GetExtension(video).ToLowerInvariant() is not (".mov" or ".mp4" or ".mkv" or ".webm") ||
            !Path.GetExtension(audio).Equals(".wav",StringComparison.OrdinalIgnoreCase) ||
            !File.Exists(video) || !File.Exists(audio) || File.Exists(target))
            throw new IOException("Choose a local video, a saved WAV and a new MP4 or MKV destination.");
        var temp=Path.Combine(Path.GetDirectoryName(target)!,Guid.NewGuid().ToString("N")+type);
        check();
        using var original=File.Open(video,FileMode.Open,FileAccess.Read,FileShare.Read);
        using var recording=File.Open(audio,FileMode.Open,FileAccess.Read,FileShare.Read);
        var samples=await Measure(video,ct);
        check();
        var start=new ProcessStartInfo(Media.FFmpeg()){UseShellExecute=false,CreateNoWindow=true};
        void Args(params string[] args){foreach(var s in args)start.ArgumentList.Add(s);}
        if(subtitles.Select(x=>x.English).Distinct().Count()!=subtitles.Length)throw new IOException("Choose each subtitle track once.");
        var staging=new List<string>();
        try
        {
            Args("-nostdin","-n","-hide_banner","-loglevel","error","-xerror","-protocol_whitelist","file",
                "-format_whitelist","mov,mp4,m4a,3gp,3g2,mj2,matroska,webm","-i",video,
                "-protocol_whitelist","file","-format_whitelist","wav","-i",audio);
            foreach(var track in subtitles)
            {
                var text=track.PlainText(samples);
                var file=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".srt");
                staging.Add(file);
                await File.WriteAllTextAsync(file,text,ct);
                Args("-protocol_whitelist","file","-f","srt","-i",file);
            }
            Args("-map","0:V:0","-map","1:a:0","-map_metadata","-1","-map_chapters","-1");
            for(int i=0;i<subtitles.Length;i++)
            {
                var english=subtitles[i].English;
                Args("-map",$"{i+2}:s:0",$"-c:s:{i}",type==".mp4"?"mov_text":"copy",
                    $"-metadata:s:s:{i}",english?"language=eng":"language=und",
                    $"-metadata:s:s:{i}",english?"title=English":"title=Original",
                    $"-disposition:s:{i}","0");
            }
            Args("-c:v","copy","-af",$"apad=whole_len={samples},atrim=end_sample={samples}","-c:a",type==".mp4"?"aac":"pcm_s16le",
                "-metadata","comment=Soundtrack created with voiceJibon",temp);
            ct.ThrowIfCancellationRequested();
            using var p=Process.Start(start)??throw new IOException("Video tools could not start.");
            using var cancel=ct.Register(()=>{try{if(!p.HasExited)p.Kill(true);}catch(InvalidOperationException){}});
            await p.WaitForExitAsync();
            ct.ThrowIfCancellationRequested();
            if(p.ExitCode!=0 || !File.Exists(temp) || new FileInfo(temp).Length<512)
                throw new IOException("Cannot copy this video stream. Check the source, container and available space.");
            check();
            ct.ThrowIfCancellationRequested();
            File.Move(temp,target);
        }
        finally
        {
            foreach(var file in staging)File.Delete(file);
            File.Delete(temp);
        }
    }
}
