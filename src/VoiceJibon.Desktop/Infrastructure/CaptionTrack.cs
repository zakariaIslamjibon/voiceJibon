using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using CommunityToolkit.Mvvm.ComponentModel;

namespace VoiceJibon;

// Keep the original cue fields readable by previous versions. Speaker labels are
// descriptive. Only a separately selected, available reference can affect audio.
internal record Caption(double Start, double End, string Text, string Speaker = "", string? Reference = null)
{
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)]
    public WordTiming? Positions {get;init;}
    internal Cue Speech => new(Start,End,Text);
    internal string[] Words=>Text.Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries);
    internal double[]? Observed=>Positions?.Matches(this)==true?Positions.Starts:null;

    internal static Caption Recognized(Cue cue,string? sourceHash)
    {
        var row=new Caption(Math.Round(cue.Start,3),Math.Round(cue.End,3),cue.Text);
        return row.WithStarts(cue.WordStarts,sourceHash);
    }
    internal Caption WithStarts(double[]? starts,string? sourceHash)
    {
        var map=starts!=null && sourceHash?.Length==64
            ? new WordTiming(starts,sourceHash,WordTiming.Fingerprint(this)) : null;
        return this with {Positions=map?.Matches(this)==true?map:null};
    }
    internal Caption WordRange(int index)
    {
        if(Observed is not { } positions || (uint)index>=(uint)positions.Length)
            throw new IOException("Choose a word from the current transcript.");
        return new(positions[index],index+1<positions.Length?positions[index+1]:End,Words[index],Speaker);
    }
    internal string Timing => CaptionFiles.Stamp(Start,true)+"   →   "+CaptionFiles.Stamp(End,true);
}
internal sealed record WordTiming(double[] Starts,string Source,string Identity)
{
    internal static string Fingerprint(Caption cue)=>Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
        JsonSerializer.SerializeToUtf8Bytes(new {cue.Start,cue.End,cue.Text})));
    internal bool Matches(Caption cue)
    {
        if(Starts is not {Length:>0} || Source?.Length!=64 || Identity!=Fingerprint(cue) ||
            cue.Words.Length!=Starts.Length) return false;
        for(int i=0;i<Starts.Length;i++)
            if(!double.IsFinite(Starts[i]) || Starts[i]<cue.Start || Starts[i]>=cue.End ||
                i>0 && Starts[i]<=Starts[i-1]) return false;
        return true;
    }
}

internal static class CaptionFiles
{
    const int Limit = 8_388_608;
    static readonly UTF8Encoding Utf8 = new(false,true);
    static readonly Regex Timing = new(@"^(?<a>(?:\d{2,}:)?[0-5]\d:[0-5]\d[.,]\d{3})[ \t]+-->[ \t]+(?<b>(?:\d{2,}:)?[0-5]\d:[0-5]\d[.,]\d{3})$",RegexOptions.CultureInvariant|RegexOptions.NonBacktracking);
    internal static long Millis(double time)
    {
        if(!double.IsFinite(time) || time<0 || time>=359999.9995) throw new IOException("Use times between 0 and 99:59:59.999.");
        return (long)Math.Round(time*1000,MidpointRounding.AwayFromZero);
    }
    internal static string Stamp(double time,bool web)
    {
        var ms=Millis(time);
        return FormattableString.Invariant($"{ms/3600000:00}:{ms/60000%60:00}:{ms/1000%60:00}{(web?'.':',')}{ms%1000:000}");
    }
    static double ParseStamp(string s)
    {
        var f=s.Replace(',','.').Split(':');
        var last=double.Parse(f[^1],CultureInfo.InvariantCulture);
        return last+int.Parse(f[^2],CultureInfo.InvariantCulture)*60d+(f.Length==3?int.Parse(f[0],CultureInfo.InvariantCulture)*3600d:0);
    }
    internal static void Check(IReadOnlyList<Caption> cues,bool dub=false)
    {
        if(cues.Count is 0 or > 20000) throw new IOException("Use 1 to 20,000 cues.");
        long last=-1,untilFrame=0;
        for(int i=0;i<cues.Count;i++)
        {
            var c=cues[i];
            if(c==null || string.IsNullOrWhiteSpace(c.Text) || c.Text.Contains('\0')) throw new IOException($"Enter text for cue {i+1} or remove it.");
            if(c.Text.ReplaceLineEndings("\n").Trim().Split('\n').Any(string.IsNullOrWhiteSpace))
                throw new IOException($"Remove the blank line in cue {i+1} before exporting.");
            var a=Millis(c.Start);
            var b=Millis(c.End);
            if(b<=a || a<last || b>=360000000) throw new IOException($"Check the start, end and order of cue {i+1}.");
            if(dub)
            {
                // Imported JSON and recognizer cues can overlap below the displayed millisecond.
                if(Track.Frames(c.Start)<untilFrame || c.End-c.Start<.1-1e-10)
                    throw new IOException($"Allow at least 0.1 s and remove overlap at cue {i+1} before dubbing.");
                untilFrame=Track.Frames(c.End);
            }
            last=a;
        }
    }

    internal static string DubFilter(Cue cue,long speechFrames,long totalFrames,bool last)
    {
        var start=Track.Frames(cue.Start);
        var window=Math.Min(Track.Frames(cue.End),totalFrames)-start;
        var output=last ? totalFrames-start : window;
        if(window<1 || speechFrames<1 || speechFrames>100d*window)
            throw new IOException("Increase the cue length before rendering.");
        var tempo=Math.Max(1,(double)speechFrames/window);
        // Trim before padding. Tempo processing may produce extra samples after the last cue.
        return FormattableString.Invariant($"atempo={tempo:0.#########},atrim=end_sample={window},apad=whole_len={output}");
    }

    internal static Caption[] Read(string path)
    {
        using var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read);
        if(stream.Length>Limit) throw new IOException("Use a subtitle file up to 8 MiB.");
        var bytes=new byte[stream.Length];
        stream.ReadExactly(bytes);
        var data=Utf8.GetString(bytes).TrimStart('\uFEFF').ReplaceLineEndings("\n").Trim();
        if(data.Contains('\0')) throw new IOException("Choose a UTF-8 subtitle file.");
        var ext=Path.GetExtension(path).ToLowerInvariant();
        if(ext==".json")
        {
            var list=JsonSerializer.Deserialize<Caption[]>(data,new JsonSerializerOptions{PropertyNameCaseInsensitive=true})??[];
            Check(list);
            // External files may carry labels, never local reference grants.
            return list.Select(x=>x with {Reference=null,Positions=null,Speaker=x.Speaker??""}).ToArray();
        }
        bool web=ext==".vtt";
        if(web && !data.StartsWith("WEBVTT\n",StringComparison.Ordinal) || !web && ext!=".srt")
            throw new IOException("Choose a plain SRT, WebVTT or voiceJibon JSON file.");
        var result=new List<Caption>();
        foreach(var block in Regex.Split(web?data[6..].TrimStart():data,@"\n[ \t]*\n+"))
        {
            if(string.IsNullOrWhiteSpace(block)) continue;
            var lines=block.Split('\n');
            int n=lines[0].Contains("-->")?0:1;
            if(n+1>=lines.Length || !Timing.Match(lines[n].Trim()).Success || lines.Skip(n+1).Any(x=>Timing.IsMatch(x.Trim())))
                throw new IOException($"Check cue {result.Count+1}. Use plain timed lines separated by a blank line.");
            var match=Timing.Match(lines[n].Trim());
            var text=string.Join("\n",lines.Skip(n+1));
            if(web && text.Contains('<')) throw new IOException("Import plain WebVTT without styling or inline timestamps.");
            result.Add(new(ParseStamp(match.Groups["a"].Value),ParseStamp(match.Groups["b"].Value),web?WebUtility.HtmlDecode(text):text));
        }
        Check(result);
        return result.ToArray();
    }
    internal static string Encode(Caption[] cues,string extension,bool labels=false)
    {
        Check(cues);
        string Line(Caption x)=>((labels && !string.IsNullOrWhiteSpace(x.Speaker)?x.Speaker.Trim().ReplaceLineEndings(" ")+": ":"")+x.Text.Trim()).ReplaceLineEndings("\n");
        if(extension==".json") return JsonSerializer.Serialize(cues.Select(c=>new {c.Start,c.End,c.Text,c.Speaker,WordStarts=c.Observed}),
            new JsonSerializerOptions{WriteIndented=true,DefaultIgnoreCondition=JsonIgnoreCondition.WhenWritingNull});
        if(extension==".txt") return string.Join("\n",cues.Select(Line))+"\n";
        if(extension==".html")
        {
            var html=new StringBuilder("<!doctype html><html lang=\"en\"><meta charset=\"utf-8\"><title>Transcript</title>"+
                "<style>body{max-width:48em;margin:auto;padding:2em;font:16px/1.65 'Segoe UI','Nirmala UI',sans-serif;color:#192c32}"+
                "article{break-inside:avoid;border-top:1px solid #dae5e6;padding:1em 0}small{color:#35655a}"+
                "p{margin:.4em 0;white-space:pre-wrap;overflow-wrap:anywhere}</style><body><h1>Transcript</h1>");
            foreach(var cue in cues)
                html.Append("<article><small>").Append(WebUtility.HtmlEncode(cue.Timing)).Append("</small><p dir=\"auto\">")
                    .Append(WebUtility.HtmlEncode(Line(cue))).Append("</p></article>");
            return html.Append("</body></html>").ToString();
        }
        var web=extension==".vtt";
        if(!web && extension!=".srt") throw new IOException("Choose SRT, WebVTT, TXT, JSON, DOCX, HTML or PDF.");
        var sb=new StringBuilder(web?"WEBVTT\n\n":"");
        for(int i=0;i<cues.Length;i++)
        {
            var c=cues[i];
            var raw=Line(c);
            if(web) raw=raw.Replace("&","&amp;").Replace("<","&lt;").Replace(">","&gt;");
            sb.Append(i+1).Append('\n').Append(Stamp(c.Start,web)).Append(" --> ").Append(Stamp(c.End,web)).Append('\n').Append(raw).Append("\n\n");
        }
        return sb.ToString();
    }
    internal static async Task Export(string path,Caption[] cues,bool labels=false,CancellationToken ct=default)
    {
        ct.ThrowIfCancellationRequested();
        var extension=Path.GetExtension(path).ToLowerInvariant();
        var target=Path.GetFullPath(path);
        var temp=Path.Combine(Path.GetDirectoryName(target)!,Guid.NewGuid().ToString("N")+".tmp");
        try
        {
            if(extension==".pdf")await Task.Run(()=>TranscriptPdf.Write(temp,cues,labels,ct),ct);
            else
            {
                var data=extension==".docx" ? TranscriptDocument.Write(cues,labels,ct) : Utf8.GetBytes(Encode(cues,extension,labels));
                await File.WriteAllBytesAsync(temp,data,ct);
            }
            ct.ThrowIfCancellationRequested();
            File.Move(temp,target,true);
        }
        catch(UnauthorizedAccessException e) {throw new IOException("Close the destination file or choose a writable folder.",e);}
        finally {File.Delete(temp);}
    }
}

internal sealed class CaptionTrack : ObservableObject
{
    readonly Library db;
    readonly string key;
    string version;
    readonly Stack<Caption[]> history=new(),future=new();
    Caption[] rows;
    internal Caption[] Rows { get=>rows; private set=>SetProperty(ref rows,value); }
    internal bool CanUndo=>history.Count>0;
    internal bool CanRedo=>future.Count>0;
    internal string Version=>version;
    internal string TrackKey=>key;
    internal bool Current(string expected)=>expected==version && db.Get(key)==version;
    internal static string Key(string id,bool translated)=> (translated?"english-captions-":"captions-")+id;
    internal CaptionTrack(Library db,string id,bool translated=false)
    {
        this.db=db; key=Key(id,translated);
        version=db.Get(key);
        rows=version==""?[]:JsonSerializer.Deserialize<Caption[]>(version)??[];
    }
    internal static string HintKey(string id)=>"asr-bn-hints-"+id;
    internal static string[] Hints(string input)
    {
        var terms=input.Normalize().Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries).Distinct().ToArray();
        if(terms.Length>24 || terms.Any(word=>word.Length>40 || !char.IsLetter(word[0]) ||
            word.Any(c=>c<'\u0980' || c>'\u09ff' || !(char.IsLetter(c) || char.GetUnicodeCategory(c) is
                UnicodeCategory.SpacingCombiningMark or UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark))))
            throw new IOException("Use up to 24 Bengali words of at most 40 letters and marks each, without numbers or punctuation.");
        return terms;
    }
    internal void Save(Caption[] next,string? expected=null,params (string Key,string Value)[] settings)
    {
        if(next.Any(row=>row.Positions!=null && row.Observed==null))
            next=next.Select(row=>row.Positions!=null && row.Observed==null?row with{Positions=null}:row).ToArray();
        if(Rows.SequenceEqual(next))
        {
            if(!Current(expected??version)) throw new IOException("The transcript changed. Reopen it before saving.");
            if(settings.Length>0) db.PutTogether(settings);
            return;
        }
        var old=Rows;
        Commit(next,expected??version,settings);
        if(history.Count>=Math.Clamp(100_000/Math.Max(1,old.Length),2,30)) history.Clear();
        history.Push(old);
        future.Clear();
    }
    void Commit(Caption[] next,string expected,params (string Key,string Value)[] settings)
    {
        if(!Current(expected)) throw new IOException("The transcript changed. Reopen it before saving.");
        var value=JsonSerializer.Serialize(next);
        db.PutTogether([(key,value),..settings]);
        version=value;
        Rows=next;
    }
    internal void Undo(bool redo=false)
    {
        var from=redo?future:history;
        if(!from.TryPeek(out var target)) return;
        var old=Rows;
        Commit(target,version);
        from.Pop();
        (redo?history:future).Push(old);
    }
    internal void AssignSpeaker(string speaker,string? reference,string expected,Func<string,bool> available)
    {
        if(string.IsNullOrWhiteSpace(speaker) || !Rows.Any(row=>row.Speaker==speaker))
            throw new IOException("Enter a speaker label first.");
        if(reference!=null && !available(reference))
            throw new IOException("Choose an available reference with confirmed permission.");
        var next=Rows.Select(row=>row.Speaker==speaker ? row with {Reference=reference} : row).ToArray();
        Save(next,expected);
    }
    internal void Split(int at,int position)
    {
        var c=Rows[at];
        var parts=StringInfo.ParseCombiningCharacters(c.Text);
        int n=Array.IndexOf(parts,position);
        if(n<1 || string.IsNullOrWhiteSpace(c.Text[..position]) || string.IsNullOrWhiteSpace(c.Text[position..]))
            throw new IOException("Place the cursor between two words in this cue.");
        if(c.Observed is { } starts && (char.IsWhiteSpace(c.Text[position-1]) || char.IsWhiteSpace(c.Text[position])))
        {
            var before=c.Text[..position].TrimEnd();
            var after=c.Text[position..].TrimStart();
            int count=before.Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries).Length;
            if(count>0 && count<starts.Length)
            {
                var first=(c with {End=starts[count],Text=before}).WithStarts(starts[..count],c.Positions!.Source);
                var second=(c with {Start=starts[count],Text=after}).WithStarts(starts[count..],c.Positions.Source);
                Save([..Rows[..at],first,second,..Rows[(at+1)..]]);
                return;
            }
        }
        var mid=Math.Round(c.Start+(c.End-c.Start)*n/parts.Length,3);
        if(mid<=c.Start || mid>=c.End) throw new IOException("Allow more time before splitting this cue.");
        Save([..Rows[..at],c with {End=mid,Text=c.Text[..position].TrimEnd()},c with {Start=mid,Text=c.Text[position..].TrimStart()},..Rows[(at+1)..]]);
    }
    internal void Merge(int at)
    {
        var c=Rows[at];
        if(at+1>=Rows.Length || Rows[at+1].Speaker!=c.Speaker || Rows[at+1].Reference!=c.Reference)
            throw new IOException("Choose consecutive cues with the same speaker and reference.");
        var b=Rows[at+1];
        var merged=c with {End=Math.Max(c.End,b.End),Text=c.Text.TrimEnd()+"\n"+b.Text.TrimStart(),Positions=null};
        if(c.Observed is { } left && b.Observed is { } right && c.End<=b.Start && c.Positions!.Source==b.Positions!.Source)
            merged=merged.WithStarts([..left,..right],c.Positions.Source);
        Save([..Rows[..at],merged,..Rows[(at+2)..]]);
    }
    internal void Shift(double seconds)
    {
        var next=Rows.Select(c=>c with {Start=Math.Round(c.Start+seconds,3),End=Math.Round(c.End+seconds,3)}).ToArray();
        CaptionFiles.Check(next);
        Save(next);
    }
}
