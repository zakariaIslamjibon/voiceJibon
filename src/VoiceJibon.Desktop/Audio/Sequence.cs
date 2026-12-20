using NAudio.Wave;

namespace VoiceJibon;

public record Segment(string File, double? At = null);
public static class Sequence
{
    public static void Assemble(IEnumerable<Segment> segments, string dest, CancellationToken ct)
    {
        var tmp = dest + ".partial";
        try
        {
            using (var writer = new WaveFileWriter(tmp, new WaveFormat(22050, 1)))
            {
                var buffer = new byte[65536];
                foreach (var s in segments)
                {
                    using var input = new WaveFileReader(s.File);
                    if (input.WaveFormat.SampleRate != 22050 || input.WaveFormat.Channels != 1 || input.WaveFormat.BitsPerSample != 16)
                        throw new IOException("Use imported mono WAV audio.");
                    if (s.At is double start)
                    {
                        Array.Clear(buffer);
                        long bytes = (long)Math.Round(start * 22050) * 2;
                        while (writer.Length < bytes)
                        {
                            ct.ThrowIfCancellationRequested();
                            writer.Write(buffer, 0, (int)Math.Min(bytes - writer.Length, buffer.Length));
                        }
                    }
                    int n;
                    while ((n = input.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        ct.ThrowIfCancellationRequested();
                        writer.Write(buffer, 0, n);
                    }
                }
            }
            File.Move(tmp, dest);
        }
        finally { File.Delete(tmp); }
    }
}
