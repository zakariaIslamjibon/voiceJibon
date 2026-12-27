using NAudio.Wave;

namespace VoiceJibon;

public record Segment(string File, double? At = null, int PauseAfterMs = 0);
public static class Sequence
{
    // Carry fractional frames across turns. Two 50 ms gaps at 22,050 Hz
    // need 2,205 frames in total, not two independently rounded gaps.
    internal static int PauseFrames(int milliseconds,ref long elapsedMs)
    {
        if(milliseconds is <0 or >2000) throw new IOException("Choose a turn pause from 0 to 2,000 ms.");
        long before=elapsedMs*22050/1000;
        elapsedMs+=milliseconds;
        return (int)(elapsedMs*22050/1000-before);
    }

    public static void Assemble(IEnumerable<Segment> segments, string dest, CancellationToken ct)
    {
        var tmp = dest + ".partial";
        try
        {
            using (var writer = new WaveFileWriter(tmp, new WaveFormat(22050, 1)))
            {
                var buffer = new byte[65536];
                long elapsedMs=0;
                int pending=0;
                foreach (var s in segments)
                {
                    ct.ThrowIfCancellationRequested();
                    // Only insert the preceding turn's gap if another turn follows.
                    if(pending>0)
                    {
                        Array.Clear(buffer);
                        while(pending>0)
                        {
                            int count=Math.Min(pending,buffer.Length);
                            writer.Write(buffer,0,count);
                            pending-=count;
                        }
                    }
                    pending=PauseFrames(s.PauseAfterMs,ref elapsedMs)*2;
                    using var source=File.OpenRead(s.File);
                    using var input=Media.OpenWave(source,ct);
                    if (input.WaveFormat.SampleRate != 22050)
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
                    long copied=0;
                    while ((n = input.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        ct.ThrowIfCancellationRequested();
                        writer.Write(buffer, 0, n);
                        copied+=n;
                    }
                    if(copied!=input.Length) throw new IOException("Incomplete audio in the selected section.");
                }
            }
            File.Move(tmp, dest);
        }
        finally { File.Delete(tmp); }
    }
}
