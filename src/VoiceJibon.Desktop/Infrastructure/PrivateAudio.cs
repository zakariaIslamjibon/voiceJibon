using System.Security.Cryptography;
using NAudio.Wave;

namespace VoiceJibon;

// Temporary files live outside the public audio directory. Each operation owns a
// lock so another running instance cannot reclaim an active capture or render.
internal sealed class AudioStage : IDisposable
{
    internal static string Root=>Path.Combine(App.Root,"voice-staging");
    readonly FileStream lease;
    readonly string folder;
    internal string Key=>Path.GetFileName(folder);
    internal string Sample(string id)=>Path.Combine(folder,Guid.ParseExact(id,"N").ToString("N")+".wav");
    internal string Output=>Path.Combine(folder,"normalized.wav");
    internal string Capture=>Path.Combine(folder,"microphone.wav");
    internal AudioStage()
    {
        folder=Directory.CreateDirectory(Path.Combine(Root,Guid.NewGuid().ToString("N"))).FullName;
        lease=File.Open(Path.Combine(folder,"active"),FileMode.CreateNew,FileAccess.Write,FileShare.None);
    }
    internal static void Recover(string? directory=null)
    {
        try { RecoverAbandoned(directory??Root); }
        catch(IOException) { }
        catch(UnauthorizedAccessException) { }
    }
    static void RecoverAbandoned(string directory)
    {
        if(!Directory.Exists(directory) || File.GetAttributes(directory).HasFlag(FileAttributes.ReparsePoint)) return;
        foreach(var path in Directory.EnumerateDirectories(directory))
        {
            if(!Guid.TryParseExact(Path.GetFileName(path),"N",out _) ||
                File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint)) continue;
            try
            {
                using(var gate=File.Open(Path.Combine(path,"active"),FileMode.Open,FileAccess.ReadWrite,FileShare.None))
                    Clean(path);
                File.Delete(Path.Combine(path,"active"));
                Directory.Delete(path);
            }
            catch(IOException) { }
            catch(UnauthorizedAccessException) { }
        }
    }
    static void Clean(string path)
    {
        foreach(var file in Directory.EnumerateFiles(path,"*.wav"))
            if(Path.GetFileName(file) is "normalized.wav" or "microphone.wav" ||
               Guid.TryParseExact(Path.GetFileNameWithoutExtension(file),"N",out _)) File.Delete(file);
    }
    public void Dispose()
    {
        try
        {
            Clean(folder);
            lease.Dispose();
            File.Delete(Path.Combine(folder,"active"));
            Directory.Delete(folder);
        }
        catch(IOException) { }
        catch(UnauthorizedAccessException) { }
        finally { lease.Dispose(); }
    }
}

internal sealed class PrivateAudio : IDisposable
{
    readonly AudioStage stage;
    internal VoiceClip Info {get;}
    PrivateAudio(AudioStage stage,VoiceClip clip) {this.stage=stage;Info=clip;}
    internal static readonly string[] Types=[".wav",".flac",".ogg",".mp3",".m4a",".aac",".aiff"];
    internal static async Task<PrivateAudio> Prepare(string source,CancellationToken ct,bool microphone=false)
    {
        ct.ThrowIfCancellationRequested();
        if(!Types.Contains(Path.GetExtension(source),StringComparer.OrdinalIgnoreCase) || new Uri(Path.GetFullPath(source)).IsUnc)
            throw new IOException("Choose a compatible local audio file.");
        var stage=new AudioStage();
        try
        {
            string format=Path.GetExtension(source).TrimStart('.').ToUpperInvariant();
            if(format=="WAV")
            {
                using var header=new BinaryReader(File.OpenRead(source));
                header.BaseStream.Position=4;
                if(header.ReadUInt32()+8L>header.BaseStream.Length) throw new InvalidDataException();
                using var original=new WaveFileReader(source);
                format+=$" · {original.WaveFormat.SampleRate:N0} Hz · {original.WaveFormat.Channels} ch";
            }
            await Media.Render(source,stage.Output,ct,strict:true);
            var info=Media.Scan(stage.Output,ct);
            var clip=new VoiceClip(Guid.NewGuid().ToString("N"),Guid.NewGuid().ToString("N"),
                microphone?"Microphone take":Path.GetFileNameWithoutExtension(source),"",info.PcmHash,
                new FileInfo(stage.Output).Length,info.seconds,info.Rms,info.NearFullSamples,info.QuietFraction,info.peaks,format);
            return new PrivateAudio(stage,clip);
        }
        catch(OperationCanceledException){stage.Dispose();throw;}
        catch(Exception error)
        {
            stage.Dispose();
            throw new IOException("Cannot decode this recording. Check for damage, free space and local media support.",error);
        }
    }
    internal void CopyTo(Stream target,CancellationToken ct)
    {
        using var source=File.OpenRead(stage.Output);
        using var wave=new WaveFileReader(source);
        if(Digest(wave,ct)!=Info.Digest || source.Length!=Info.Bytes) throw new IOException("Staged audio changed. Retry import.");
        source.Position=0;
        Transfer(source,target,ct);
    }
    internal static string Digest(WaveFileReader reader,CancellationToken ct)
    {
        using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer=new byte[65536];
        int read;
        while((read=reader.Read(buffer,0,buffer.Length))>0)
        {
            ct.ThrowIfCancellationRequested();
            hash.AppendData(buffer,0,read);
        }
        return Convert.ToHexString(hash.GetHashAndReset());
    }
    internal static FileStream Scratch()=>new(Path.Combine(App.Root,Guid.NewGuid().ToString("N")+".preview"),
        FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None,65536,FileOptions.DeleteOnClose);
    internal static void Transfer(Stream input,Stream output,CancellationToken ct)
    {
        var data=new byte[65536];
        int read;
        while((read=input.Read(data,0,data.Length))>0)
        {
            ct.ThrowIfCancellationRequested();
            output.Write(data,0,read);
        }
    }
    public void Dispose()=>stage.Dispose();
}
