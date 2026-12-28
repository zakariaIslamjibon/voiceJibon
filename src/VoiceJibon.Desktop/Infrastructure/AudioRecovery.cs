using NAudio.Wave;

namespace VoiceJibon;

/// <summary>Stage a local WAV and verify its decoded samples before publishing a missing copy.</summary>
internal sealed class AudioRecovery : IDisposable
{
    readonly string staging;
    readonly Item item;
    internal Media.ScanResult Scan {get;}
    internal static string Key(Item item)=>"audio-pcm/"+item.Id;
    internal static Task<bool> Matches(Item item,string expected,CancellationToken token=default,bool referenceOutput=false)
    {
        token.ThrowIfCancellationRequested();
        if(item.Kind!=(referenceOutput?"cloned speech":"speech") || item.PrivatePath!=null)
            return Task.FromResult(false);
        return MatchesWave(item.FileName,expected,token);
    }

    internal static async Task<bool> MatchesWave(string path,string expected,CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if(expected.Length!=64 || !File.Exists(path)) return false;
        try
        {
            return await Task.Run(()=>Media.MatchesSpeechPcm(path,expected,token),token);
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or InvalidDataException or
            FormatException or ArgumentException or OverflowException or NotSupportedException)
        {
            return false;
        }
    }

    AudioRecovery(Item item,string staging,Media.ScanResult scan)
    {
        this.item=item;
        this.staging=staging;
        Scan=scan;
    }
    internal static bool Eligible(Item item,string expected,bool linked) =>
        item.Kind!="reference" && (expected.Length>0 || item.Kind=="import" && !linked);

    // Reject aliases into app-owned storage, including directory junctions.
    static bool IsLocalBackup(string path)
    {
        if(new Uri(path).IsUnc || !string.Equals(Path.GetExtension(path),".wav",StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith(Path.TrimEndingDirectorySeparator(App.Root)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase) ||
            new DriveInfo(Path.GetPathRoot(path)!).DriveType == DriveType.Network) return false;
        for(string? part=path;part!=null;part=Path.GetDirectoryName(part))
            if(File.GetAttributes(part).HasFlag(FileAttributes.ReparsePoint)) return false;
        return true;
    }

    internal static async Task<AudioRecovery> Prepare(Item item,string source,string expected,bool linked,CancellationToken ct)
    {
        if(!Eligible(item,expected,linked)) throw new IOException("This recording has no saved match. Restore the original from backup.");
        var directory=Path.GetDirectoryName(item.FileName)!;
        var full=Path.GetFullPath(source);
        if(!IsLocalBackup(full))
            throw new IOException("Choose a local WAV backup outside the private library.");
        if(File.Exists(item.FileName)) throw new IOException("The original file is already present.");
        var staging=Path.Combine(directory,Guid.NewGuid().ToString("N")+".restore");
        try
        {
            await using(var input=new FileStream(full,FileMode.Open,FileAccess.Read,FileShare.Read,65536,true))
            await using(var output=new FileStream(staging,FileMode.CreateNew,FileAccess.Write,FileShare.None,65536,true))
                await input.CopyToAsync(output,ct);
            ct.ThrowIfCancellationRequested();
            using(var header=File.OpenRead(staging))
            using(var bytes=new BinaryReader(header))
            {
                header.Position=4;
                if(bytes.ReadUInt32()+8L!=header.Length) throw new InvalidDataException();
            }
            using var wave=new WaveFileReader(staging);
            var format=wave.WaveFormat;
            if(format.Encoding!=WaveFormatEncoding.Pcm || format.SampleRate!=22050 || format.Channels!=1 ||
               format.BitsPerSample!=16 || format.BlockAlign!=2 || wave.Length<=0)
                throw new InvalidDataException();
            var scan=Media.Scan(staging,ct);
            if(expected.Length>0 && scan.PcmHash!=expected)
                throw new IOException("The audio differs from the saved recording. Choose its original WAV backup.");
            return new(item,staging,scan);
        }
        catch(Exception ex)
        {
            File.Delete(staging);
            if(ex is OperationCanceledException or IOException) throw;
            throw new IOException("Choose a readable 22,050 Hz mono 16-bit PCM WAV backup.",ex);
        }
    }
    internal void Restore(string expected,bool linked)
    {
        if(!Eligible(item,expected,linked) || expected.Length>0 && expected!=Scan.PcmHash)
            throw new IOException("The recording or its links changed. Check the library again.");
        File.Move(staging,item.FileName,false);
    }
    public void Dispose()=>File.Delete(staging);
}
