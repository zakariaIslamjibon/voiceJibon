using System.Diagnostics;
using System.Security.Cryptography;
using System.Globalization;
using NAudio.Wave;
namespace VoiceJibon;

internal static class Media
{
    internal static readonly string[] ExportFormats=["wav","mp3","flac","ogg","aiff","m4a"];
    internal static string FormatHint(string extension)=>extension switch
    {
        "aiff"=>"Lossless · AIFF 16-bit PCM",
        "m4a"=>"Lossless · Apple Lossless (ALAC)",
        "wav" or "flac"=>"Lossless",
        "mp3"=>"MP3 · 128 kbps",
        "ogg"=>"Vorbis · Quality 6",
        _=>throw new IOException("Choose a supported audio format.")
    };
    internal static string FFmpeg()
    {
        var exe = Path.Combine(AppContext.BaseDirectory, "ffmpeg.exe");
        if (!File.Exists(exe) && Engine.SourceRoot is string root)
            exe = Directory.GetFiles(Path.Combine(root, ".venv/Lib/site-packages/imageio_ffmpeg/binaries"), "*.exe").Single();
        return exe;
    }

    internal static async Task Render(string source, string target, CancellationToken ct, string filter = "", string? mix = null, string? generated = null, bool strict = false,Action? beforeCommit=null, bool overwrite = true, ScanResult? expectedAudio = null)
    {
        var exe = FFmpeg();
        var ext=Path.GetExtension(target).ToLowerInvariant();
        if(expectedAudio!=null && !ExportFormats.Contains(ext.TrimStart('.')))
            throw new IOException("Choose a supported audio format.");
        // A lossy output cannot match the source digest. Verify and lock the source instead.
        using var sourceGuard=expectedAudio!=null && (ext is ".mp3" or ".ogg")
            ? File.Open(source,FileMode.Open,FileAccess.Read,FileShare.Read) : null;
        if(sourceGuard!=null)
        {
            var actual=await Task.Run(()=>Scan(source,ct),ct);
            if(actual.SampleRate!=expectedAudio!.SampleRate || actual.PcmHash!=expectedAudio.PcmHash)
                throw new IOException("The source changed. Select the recording again before exporting.");
        }
        var temp = Path.Combine(Path.GetDirectoryName(target)!, Guid.NewGuid().ToString("N") + Path.GetExtension(target));
        var info = new ProcessStartInfo(exe) { CreateNoWindow = true, UseShellExecute = false };
        void Args(params string[] args) { foreach (var s in args) info.ArgumentList.Add(s); }
        if(strict) Args("-xerror");
        Args("-nostdin", "-v", "error", "-n", "-protocol_whitelist", "file", "-format_whitelist", "wav,mp3,flac,ogg,mov,mp4,m4a,3gp,3g2,mj2,matroska,webm,aac,aiff", "-i", source);
        if (mix != null) Args("-i", mix, "-filter_complex", filter);
        else if (filter.Length > 0) Args("-af", filter);
        Args("-vn", "-sn", "-dn", "-map_metadata", "-1", "-ac", "1", "-ar", "22050");
        if (generated != null) Args("-metadata", "comment=Generated with voiceJibon");
        if(ext==".mp3") Args("-c:a","libmp3lame","-b:a","128k");
        if(ext==".ogg") Args("-c:a","libvorbis","-q:a","6");
        if(ext==".aiff") Args("-c:a","pcm_s16be","-f","aiff");
        if(ext==".m4a") Args("-c:a","alac","-sample_fmt","s16p","-f","ipod");
        Args(temp);
        try
        {
            using var p = Process.Start(info)!;
            using var reg = ct.Register(() => { try { if (!p.HasExited) p.Kill(true); } catch (InvalidOperationException) { } });
            await p.WaitForExitAsync();
            ct.ThrowIfCancellationRequested();
            if (p.ExitCode != 0 || !File.Exists(temp) || new FileInfo(temp).Length < 100) throw new IOException("Cannot render this audio. Check the format, time range and disk space.");
            if(expectedAudio!=null)
            {
                if(ext==".wav")
                {
                    var staged=await Task.Run(()=>Scan(temp,ct),ct);
                    if(staged.SampleRate!=expectedAudio.SampleRate || staged.PcmHash!=expectedAudio.PcmHash)
                        throw new IOException("The WAV does not match the selected audio. Select the recording again and retry.");
                }
                else
                    await VerifyEncoded(temp,expectedAudio,ct);
            }
            beforeCommit?.Invoke();
            ct.ThrowIfCancellationRequested();
            try { File.Move(temp,target,overwrite); }
            catch(Exception ex) when(expectedAudio!=null && ex is IOException or UnauthorizedAccessException)
            {
                throw new IOException("Cannot save the export. Close the destination file or choose a writable folder.",ex);
            }
        }
        finally { File.Delete(temp); }
    }
    // Decode the staged file into a bounded buffer. No extra decoded file is created.
    internal static async Task VerifyEncoded(string path,ScanResult expected,CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var ext=Path.GetExtension(path).ToLowerInvariant();
        var container=ext switch
        {
            ".flac"=>"flac", ".mp3"=>"mp3", ".ogg"=>"ogg", ".aiff"=>"aiff",
            ".m4a"=>"mov,mp4,m4a,3gp,3g2,mj2",
            _=>throw new IOException("Unsupported export format.")
        };
        var info=new ProcessStartInfo(FFmpeg()){CreateNoWindow=true,UseShellExecute=false,RedirectStandardOutput=true};
        void Args(params string[] args) { foreach(var arg in args) info.ArgumentList.Add(arg); }
        Args("-nostdin","-xerror","-v","error","-protocol_whitelist","file","-format_whitelist",container);
        if(ext==".m4a") Args("-c:a","alac");
        if(ext==".aiff") Args("-c:a","pcm_s16be");
        Args("-i",path,"-map","0:a:0","-f","s16le","pipe:1");
        using var process=Process.Start(info) ?? throw new IOException("Cannot verify the staged audio.");
        using var cancel=ct.Register(()=>{try { if(!process.HasExited) process.Kill(true); } catch(InvalidOperationException) { } });
        using var hash=ext is ".flac" or ".aiff" or ".m4a" ? IncrementalHash.CreateHash(HashAlgorithmName.SHA256) : null;
        long bytes=0;
        var block=new byte[65536];
        try
        {
            var stream=process.StandardOutput.BaseStream;
            int count;
            while((count=await stream.ReadAsync(block,ct).ConfigureAwait(false))!=0)
            {
                hash?.AppendData(block,0,count);
                bytes+=count;
            }
            await process.WaitForExitAsync(ct).ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            var frames=(long)Math.Round(expected.seconds*expected.SampleRate);
            if(process.ExitCode!=0 || bytes==0 || bytes!=2*frames ||
                hash!=null && Convert.ToHexString(hash.GetHashAndReset())!=expected.PcmHash)
                throw new IOException("The encoded recording did not match the selected take. The destination has not been replaced.");
        }
        finally
        {
            try { if(!process.HasExited) process.Kill(true); } catch(InvalidOperationException) { }
            await process.WaitForExitAsync().ConfigureAwait(false);
        }
    }

    internal sealed record ScanResult(float[] peaks, double seconds, double Rms, long NearFullSamples,
        double? FirstNearFull, double LongestPause, double PauseStart, double QuietSeconds, string PcmHash = "", double QuietFraction = 0, int SampleRate = 0)
    {
        static string Db(double level)
        {
            if (level == 0) return "−∞";
            var rounded = Math.Round(20 * Math.Log10(level), 1);
            return rounded == 0 ? "0.0" : rounded.ToString("0.0", CultureInfo.InvariantCulture);
        }
        public string details => $"{seconds:0.0} s   ·   RMS {Db(Rms)} dBFS   ·   Peak {Db(peaks.Max())} dBFS   ·   {NearFullSamples:N0} near-full samples"
            + (LongestPause > 0 ? $"\nQuiet passages {QuietSeconds:0.00} s   ·   Longest {LongestPause:0.00} s at {PauseStart:0.00} s" : "")
            + (FirstNearFull is double first ? $"\nFirst near-full sample at {first:0.000} s. Listen for distortion before export." : "");
    }

    // The decoder can shorten a data chunk to the physical file length.
    // Refuse partial PCM before it can become a new playback or export selection.
    internal static WaveFileReader OpenWave(Stream source,CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if(source.Length<12) throw new InvalidDataException("Incomplete WAV header.");
        using var header=new BinaryReader(source,System.Text.Encoding.UTF8,true);
        if(header.ReadUInt32()==0x46464952) // RIFF, little endian
        {
            long end=header.ReadUInt32()+8L;
            if(end>source.Length || end<12 || header.ReadUInt32()!=0x45564157) // WAVE
                throw new InvalidDataException("Incomplete WAV container.");
            bool data=false;
            while(source.Position<end)
            {
                token.ThrowIfCancellationRequested();
                if(end-source.Position<8) throw new InvalidDataException("Incomplete WAV chunk.");
                uint code=header.ReadUInt32();
                long size=header.ReadUInt32();
                if(size>end-source.Position) throw new InvalidDataException("Incomplete WAV chunk.");
                if(code==0x61746164) // data
                {
                    if(data || size==0 || size%2!=0) throw new InvalidDataException("Invalid PCM data chunk.");
                    data=true;
                }
                source.Position+=size+(size&1);
            }
            if(!data) throw new InvalidDataException("Missing PCM data.");
        }
        source.Position=0;
        var wave=new WaveFileReader(source);
        var format=wave.WaveFormat;
        if(!IsPcm(format) || format.Channels!=1 || format.BitsPerSample!=16 ||
            format.BlockAlign!=2 || format.SampleRate<=0 || format.AverageBytesPerSecond!=2L*format.SampleRate ||
            wave.Length<2 || wave.Length%2!=0)
        {
            wave.Dispose();
            throw new InvalidDataException("Expected mono 16-bit PCM WAV.");
        }
        return wave;
    }

    static bool IsPcm(WaveFormat format)
    {
        if(format.Encoding==WaveFormatEncoding.Pcm) return true;
        if(format.Encoding!=WaveFormatEncoding.Extensible) return false;
        // WaveFileReader may expose the WAVEFORMATEXTENSIBLE suffix as raw extra
        // bytes. Its first two fields are valid bits (2) and channel mask (4).
        var pcm=new Guid("00000001-0000-0010-8000-00aa00389b71");
        if(format is WaveFormatExtensible typed) return typed.SubFormat==pcm;
        return format is WaveFormatExtraData {ExtraSize:>=22, ExtraData.Length:>=22} extra &&
            new Guid(extra.ExtraData.AsSpan(6,16))==pcm;
    }

    // Library lookups only need the sample identity. Do not rebuild a waveform for every candidate.
    internal static string PcmIdentity(WaveFileReader wave,IncrementalHash hash,byte[] buffer,CancellationToken token)
    {
        long bytes=0;
        while(bytes<wave.Length)
        {
            token.ThrowIfCancellationRequested();
            var n=wave.Read(buffer,0,buffer.Length);
            if(n<=0 || n%2!=0) throw new InvalidDataException("Incomplete audio data.");
            hash.AppendData(buffer,0,n);
            bytes+=n;
        }
        token.ThrowIfCancellationRequested();
        if(bytes!=wave.Length) throw new InvalidDataException("Unexpected audio length.");
        return Convert.ToHexString(hash.GetHashAndReset());
    }

    internal static bool MatchesSpeechPcm(string path,string expected,CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        using var source=File.OpenRead(path);
        using var wave=OpenWave(source,token);
        if(wave.WaveFormat.SampleRate!=Track.Rate)return false;
        using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var digest=PcmIdentity(wave,hash,new byte[65536],token);
        // A legacy preview without a saved digest must still decode to the end.
        return expected.Length==0 || digest==expected;
    }

    internal static ScanResult Scan(string path, CancellationToken ct = default)
    {
        using var source=File.OpenRead(path);
        using var f=OpenWave(source,ct);
        var rate=f.WaveFormat.SampleRate;
        using var hash = System.Security.Cryptography.IncrementalHash.CreateHash(System.Security.Cryptography.HashAlgorithmName.SHA256);
        var peaks = new float[168];
        var buffer = new byte[32768];
        long n = 0, clipped = 0, quiet = 0, longest = 0, pauseStart = 0, run = 0;
        double energy = 0, windowEnergy = 0;
        double? first = null;
        int window = 0;
        long nextWindow = rate, lowSamples = 0;

        void EndRun(long end)
        {
            if (run >= rate * 0.30)
            {
                quiet += run;
                if (run > longest) { longest = run; pauseStart = end - run; }
            }
            run = 0;
        }
        void CheckWindow()
        {
            if (windowEnergy <= 0.005 * 0.005 * window) { run += window; lowSamples += window; }
            else EndRun(n - window);
            window = 0;
            windowEnergy = 0;
        }

        int read;
        while ((read = f.Read(buffer, 0, buffer.Length)) > 0)
        {
            ct.ThrowIfCancellationRequested();
            hash.AppendData(buffer,0,read);
            if (read % 2 != 0) throw new IOException("Incomplete WAV sample.");
            for (int i = 0; i < read; i += 2)
            {
                var v = Math.Abs(BitConverter.ToInt16(buffer, i) / 32768f);
                var bin = (int)(n * peaks.Length / (f.Length / 2));
                peaks[bin] = Math.Max(peaks[bin], v);
                energy += v * v;
                windowEnergy += v * v;
                if (v > .995) { clipped++; first ??= (double)n / rate; }
                n++;
                window++;
                // Compare in twentieths of a sample so 22,050 Hz never accumulates half-frame drift.
                if (n * 20 >= nextWindow)
                {
                    CheckWindow();
                    nextWindow += rate;
                }
            }
        }
        if (n != f.Length / 2) throw new IOException("Incomplete WAV stream.");
        if (window > 0) CheckWindow();
        EndRun(n);
        return new(peaks, (double)n / rate, Math.Sqrt(energy / n), clipped, first,
            (double)longest / rate, (double)pauseStart / rate, (double)quiet / rate, Convert.ToHexString(hash.GetHashAndReset()), (double)lowSamples / n, rate);
    }
    public static string Sec(double d) => d.ToString("0.###", CultureInfo.InvariantCulture);
}
