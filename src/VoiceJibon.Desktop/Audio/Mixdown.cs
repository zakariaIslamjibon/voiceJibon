using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace VoiceJibon;

public record MixSource(string File, double Offset, double Db);
internal static class Mixer
{
    public static void Render(MixSource[] tracks, string path, CancellationToken ct)
    {
        var readers = new List<AudioFileReader>();
        var temp = path + ".partial";
        try
        {
            var mix = new MixingSampleProvider(WaveFormat.CreateIeeeFloatWaveFormat(22050, 1));
            foreach (var t in tracks)
            {
                var r = new AudioFileReader(t.File); readers.Add(r);
                var gain = new VolumeSampleProvider(r) { Volume = (float)Math.Pow(10, t.Db / 20) };
                mix.AddMixerInput(new OffsetSampleProvider(gain) { DelayBy = TimeSpan.FromSeconds(t.Offset) });
            }
            using (var writer = new WaveFileWriter(temp, new WaveFormat(22050, 1)))
            {
                var data = new float[16384]; int count;
                while ((count = mix.Read(data, 0, data.Length)) > 0)
                {
                    ct.ThrowIfCancellationRequested();
                    for (int j = 0; j < count; j++) data[j] = Math.Clamp(data[j], -1, 1);
                    writer.WriteSamples(data, 0, count);
                }
            }
            File.Move(temp, path);
        }
        finally { foreach (var r in readers) r.Dispose(); File.Delete(temp); }
    }
}
