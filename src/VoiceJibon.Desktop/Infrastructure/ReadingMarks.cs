using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace VoiceJibon;

internal sealed record ReadingMark(long Frame,string Name)
{
    internal string Display => SignatureSession.PlaybackTime((double)Frame / Track.Rate)+"   ·   "+Name;
}

// Time points belong to the exact saved recording, independent of script revisions and exports.
internal sealed record ReadingMarks(string Take,string Pcm,long Frames,ReadingMark[] Points)
{
    internal const int Capacity=100;
    internal const string Prefix="reading-marks/";
    internal static bool Eligible(Item? item,Media.ScanResult? media)=>
        item is {Kind:"speech",PrivatePath:null} && Guid.TryParseExact(item.Id,"N",out _) &&
        media is {SampleRate:Track.Rate,PcmHash.Length:64} && media.seconds>0 && double.IsFinite(media.seconds);

    static string Label(string name)
    {
        var clean=name.Trim();
        if(clean.Length is 0 or >80 || clean.Any(char.IsControl))
            throw new IOException("Use a bookmark name of 1 to 80 characters on one line.");
        return clean;
    }

    internal ReadingMarks SaveAt(long frame,string name)
    {
        if(frame<0 || frame>=Frames) throw new IOException("Choose a position within the recording.");
        if(Points.Any(x=>x.Frame==frame)) throw new IOException("This position is already bookmarked. Select it to rename it.");
        if(Points.Length>=Capacity) throw new IOException("Remove a bookmark before adding another one.");
        return this with {Points=Points.Append(new(frame,Label(name))).OrderBy(x=>x.Frame).ToArray()};
    }
    internal ReadingMarks Edit(long frame,string? name)
    {
        if(!Points.Any(x=>x.Frame==frame)) throw new IOException("Select a current bookmark.");
        return this with {Points=name==null ? Points.Where(x=>x.Frame!=frame).ToArray() :
            Points.Select(x=>x.Frame==frame ? x with {Name=Label(name)} : x).ToArray()};
    }

    internal static ReadingMarks Read(Library db,Item item,Media.ScanResult media)
    {
        if(!Eligible(item,media) || db.Get(AudioRecovery.Key(item))!=media.PcmHash ||
            !db.Items.AsNoTracking().Any(i=>i.Id==item.Id && i.Kind=="speech"))
            throw new IOException("Select a saved original reading first.");
        var frames=checked((long)Math.Round(media.seconds*Track.Rate));
        var raw=db.Get(Prefix+item.Id);
        if(raw=="") return new(item.Id,media.PcmHash,frames,[]);
        try
        {
            if(raw.Length<=65536 && JsonSerializer.Deserialize<ReadingMarks>(raw) is {Points.Length:<=Capacity} marks &&
                marks.Take==item.Id && marks.Pcm==media.PcmHash && marks.Frames==frames &&
                marks.Points.All(p=>p is {Frame:>=0,Name.Length:>0 and <=80} && p.Frame<frames && !p.Name.Any(char.IsControl)) &&
                marks.Points.Select(p=>p.Frame).SequenceEqual(marks.Points.Select(p=>p.Frame).Distinct().Order()))
                return marks;
        }
        catch(JsonException) { }
        throw new IOException("These bookmarks do not match the recording. Restore the original audio and try again.");
    }

    internal void Store(Library db,ReadingMarks previous)
    {
        if(Take!=previous.Take || Pcm!=previous.Pcm || Frames!=previous.Frames)
            throw new IOException("The selected recording changed. Reopen bookmarks.");
        var preferenceName=Prefix+Take;
        using var tx=db.Database.BeginTransaction();
        var stored=db.Preferences.AsNoTracking().SingleOrDefault(p=>p.Key==preferenceName)?.Value??"";
        if(stored!=(previous.Points.Length==0 ? "" : JsonSerializer.Serialize(previous)) ||
            !db.Items.AsNoTracking().Any(i=>i.Id==Take && i.Kind=="speech") ||
            !db.Preferences.AsNoTracking().Any(p=>p.Key=="audio-pcm/"+Take && p.Value==Pcm))
            throw new IOException("The recording or bookmarks changed. Reopen the selection.");
        try
        {
            db.Put(preferenceName, Points.Length == 0 ? "" : JsonSerializer.Serialize(this));
            tx.Commit();
        }
        catch
        {
            if(db.Preferences.Local.FindEntry(preferenceName) is { } entry) entry.State=EntityState.Detached;
            throw;
        }
    }
}
