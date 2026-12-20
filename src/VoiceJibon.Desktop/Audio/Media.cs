using System.Diagnostics;
using System.Globalization;
using NAudio.Wave;
namespace VoiceJibon;

internal static class Media
{
    internal static async Task Render(string source, string target, CancellationToken ct, string filter = "", string? mix = null, string? generated = null)
    {
        var exe = Path.Combine(AppContext.BaseDirectory, "ffmpeg.exe");
        if (!File.Exists(exe) && Engine.SourceRoot is string root)
            exe = Directory.GetFiles(Path.Combine(root, ".venv/Lib/site-packages/imageio_ffmpeg/binaries"), "*.exe").Single();
        var temp = Path.Combine(Path.GetDirectoryName(target)!, Guid.NewGuid().ToString("N") + Path.GetExtension(target));
        var info = new ProcessStartInfo(exe) { CreateNoWindow = true, UseShellExecute = false };
        void Args(params string[] args) { foreach (var s in args) info.ArgumentList.Add(s); }
        Args("-nostdin", "-v", "error", "-n", "-protocol_whitelist", "file", "-format_whitelist", "wav,mp3,flac,ogg,mov,mp4,m4a,3gp,3g2,mj2,matroska,webm,aac,aiff", "-i", source);
        if (mix != null) Args("-i", mix, "-filter_complex", filter);
        else if (filter.Length > 0) Args("-af", filter);
        Args("-vn", "-sn", "-dn", "-map_metadata", "-1", "-ac", "1", "-ar", "22050");
        if (generated != null) Args("-metadata", "comment=Generated with voiceJibon");
        if (Path.GetExtension(target).Equals(".ogg", StringComparison.OrdinalIgnoreCase)) Args("-c:a", "libvorbis");
        Args(temp);
        try
        {
            using var p = Process.Start(info)!;
            using var reg = ct.Register(() => { try { if (!p.HasExited) p.Kill(true); } catch (InvalidOperationException) { } });
            await p.WaitForExitAsync();
            ct.ThrowIfCancellationRequested();
            if (p.ExitCode != 0 || !File.Exists(temp) || new FileInfo(temp).Length < 100) throw new IOException("Cannot render this audio. Check the format, time range and disk space.");
            File.Move(temp, target, true);
        }
        finally { File.Delete(temp); }
    }
    internal static (float[] peaks, string details, double seconds) Scan(string path)
    {
        using var f = new WaveFileReader(path);
        if (f.WaveFormat.BitsPerSample != 16 || f.WaveFormat.Channels != 1 || f.Length < 2) throw new IOException("Expected mono 16-bit WAV.");
        var peaks = new float[168]; var buffer = new byte[32768]; long n = 0, quiet = 0, clipped = 0; double energy = 0;
        int read;
        while ((read = f.Read(buffer, 0, buffer.Length)) > 0)
            for (int i = 0; i < read; i += 2)
            {
                var v = Math.Abs(BitConverter.ToInt16(buffer, i) / 32768f);
                var bin = (int)(n++ * peaks.Length / (f.Length / 2));
                peaks[bin] = Math.Max(peaks[bin], v);
                energy += v * v;
                if (v < .003) quiet++;
                if (v > .995) clipped++;
            }
        var seconds = f.TotalTime.TotalSeconds;
        return (peaks, $"{seconds:0.0} s   ·   RMS {10 * Math.Log10(Math.Max(1e-10, energy / n)):0} dBFS   ·   {100.0 * quiet / n:0}% quiet samples   ·   {clipped} near clipping", seconds);
    }
    public static string Sec(double d) => d.ToString("0.###", CultureInfo.InvariantCulture);
}
