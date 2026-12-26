using Xunit;
using Microsoft.EntityFrameworkCore;
using NAudio.Wave;

namespace VoiceJibon;

internal static class App
{
    internal static readonly string Root = Directory.CreateTempSubdirectory("vj-tests-").FullName;
}
public sealed class Tests
{
    [Fact]
    public async Task ExportedTrainingMetricsFollowRollbackAndExcludePrivateData()
    {
        Directory.CreateDirectory(Path.Combine(App.Root,"audio"));
        var owner=new Item{Title="Personal details"};
        using var db=new Library();
        db.Database.Migrate();
        var history=new CheckpointHistory(owner,db);
        File.WriteAllText(history.Active,"new");
        File.WriteAllText(history.Previous,"old");
        var revision=history.Revision();
        Metric[] metrics=[new(2,.123456789,.34,.8,.125,1,6)];
        var reports=new Dictionary<string,TrainingReport>{
            [revision]=new(metrics,[owner.Id,new Item().Id,new Item().Id]),
            [Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(history.Previous)))]=new([new(1,.2,.3)],[])
        };
        File.WriteAllText(history.History,System.Text.Json.JsonSerializer.Serialize(reports,System.Text.Json.JsonSerializerOptions.Web));
        var file=Path.Combine(App.Root,owner.Id+".csv");
        await history.ExportMetrics(file,revision,metrics);
        const string header="epoch,training_loss,validation_loss,peak,near_full_percent,quiet_windows,windows\r\n";
        string original=header+"2,0.123456789,0.34,0.8,0.125,1,6\r\n";
        Assert.Equal(original,File.ReadAllText(file));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>history.ExportMetrics(file,revision,metrics,new CancellationToken(true)));
        await Assert.ThrowsAsync<IOException>(()=>history.ExportMetrics(file,revision,[]));
        await Assert.ThrowsAsync<IOException>(()=>history.ExportMetrics(history.Active,revision,metrics));
        history.Restore();
        await Assert.ThrowsAsync<IOException>(()=>history.ExportMetrics(file,revision,metrics));
        Assert.Equal(original,File.ReadAllText(file));
        await history.ExportMetrics(file,history.Revision(),history.Read().Metrics);
        Assert.Equal(header+"1,0.2,0.3,,,,\r\n",File.ReadAllText(file));
    }

    [Fact]
    public void ReportsFollowWeightsAcrossRestoreRestartAndStagedSwap()
    {
        Directory.CreateDirectory(Path.Combine(App.Root, "audio"));
        var owner = new Item();
        string[] keys = [owner.Id, new Item().Id, new Item().Id];
        using (var db = new Library())
        {
            db.Database.Migrate();
            var files = new CheckpointHistory(owner, db);
            File.WriteAllText(files.Active, "three");
            File.WriteAllText(files.Previous, "two");
            static string Hash(string file) => Convert.ToHexStringLower(
                System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(file)));
            var entries = new Dictionary<string, TrainingReport>
            {
                [Hash(files.Active)] = new([new(3, .2, .21)], []),
                [Hash(files.Previous)] = new([new(1, .25, .27), new(2, .23, .24)], keys)
            };
            File.WriteAllText(files.History, System.Text.Json.JsonSerializer.Serialize(entries, System.Text.Json.JsonSerializerOptions.Web));
            Assert.Contains("Epoch 3", files.Read().Text);
            db.Put("trained-" + owner.Id, "yes");
            var stage = Path.ChangeExtension(owner.FileName, ".swap");
            File.WriteAllText(stage, "partial");
            Assert.Throws<IOException>(files.Restore);
            Assert.Equal("partial", File.ReadAllText(stage));
            Assert.Equal("three", File.ReadAllText(files.Active));
            File.Copy(files.Previous, stage, true);
            files.Restore();
            Assert.False(File.Exists(stage));
        }
        using var reopened = new Library();
        var pair = new CheckpointHistory(owner, reopened);
        Assert.Equal("no", reopened.Get("trained-" + owner.Id));
        Assert.Equal("two", File.ReadAllText(pair.Active));
        Assert.Equal(keys, pair.Read().Takes);
        Assert.Equal(2, pair.Read().Metrics.Length);
        Assert.DoesNotContain("Epoch 3", pair.Read().Text);
        pair.Restore();
        Assert.Equal("three", File.ReadAllText(pair.Active));
        Assert.Empty(pair.Read().Takes);
        Assert.Contains("Epoch 3", pair.Read().Text);
        File.WriteAllText(pair.History, "{");
        Assert.Contains("No matching report", pair.Read().Text);
        Assert.Equal("three", File.ReadAllText(pair.Active));
    }

    [Fact]
    public void LegacyReportStaysWithOriginalCheckpointOnly()
    {
        Directory.CreateDirectory(Path.Combine(App.Root, "audio"));
        using var db = new Library();
        db.Database.Migrate();
        var owner = new Item();
        var pair = new CheckpointHistory(owner, db);
        File.WriteAllText(pair.Active, "current");
        File.WriteAllText(pair.Previous, "unknown");
        db.Put("loss-" + owner.Id, "Epoch 4");
        db.Put("takes-" + owner.Id, owner.Id);
        pair.Restore();
        Assert.Contains("No matching report", pair.Read().Text);
        Assert.Empty(pair.Read().Takes);
        pair.Restore();
        Assert.Equal("Epoch 4", pair.Read().Text);
        Assert.Equal(owner.Id, Assert.Single(pair.Read().Takes));
    }

    private static Media.ScanResult Inspect(params (int Frames, float Level)[] runs)
    {
        var file = Path.Combine(App.Root, Guid.NewGuid().ToString("N") + ".wav");
        using (var writer = new WaveFileWriter(file, new WaveFormat(16000, 1)))
            foreach (var (frames, level) in runs)
                for (int i = 0; i < frames; i++) writer.WriteSample(i % 2 == 0 ? level : -level);
        return Media.Scan(file);
    }

    [Fact]
    public void TracksQuietRunsAcrossBuffersAndIncludesTheTail()
    {
        var scan = Inspect((4800, 0), (8000, .2f), (12800, 0), (800, 1f), (9602, 0));
        Assert.Equal(168, scan.peaks.Length);
        Assert.Equal(.8, scan.PauseStart, 5);
        Assert.Equal(.8, scan.LongestPause, 5);
        Assert.Equal(1.700125, scan.QuietSeconds, 6);
        Assert.Equal(1.6, scan.FirstNearFull!.Value, 5);
        Assert.Equal(800, scan.NearFullSamples);
        Assert.Contains("Listen for distortion", scan.details);
    }

    [Fact]
    public void FiftyMillisecondWindowsStayAlignedAtNativeSampleRate()
    {
        var file = Path.Combine(App.Root, Guid.NewGuid().ToString("N") + ".wav");
        using (var writer = new WaveFileWriter(file, new WaveFormat(22050, 1)))
        {
            for (var i = 0; i < 6615; i++) writer.WriteSample(0);
            writer.WriteSample(1);
        }
        var scan = Media.Scan(file);
        Assert.Equal(.3, scan.LongestPause, 6);
        Assert.Equal(.3, scan.FirstNearFull!.Value, 6);
        Assert.DoesNotContain("Peak -0.0", scan.details);
    }
    [Fact]
    public void SeparatesQuietSamplesFromSustainedSilence()
    {
        var signal = Inspect((16000, .25f), (4000, 0), (16000, .25f));
        Assert.Null(signal.FirstNearFull);
        Assert.Equal(0, signal.LongestPause);
        Assert.InRange(signal.Rms, .23, .24);
        Assert.DoesNotContain("Quiet passages", signal.details);
        var quiet = Inspect((20001, 0));
        Assert.Equal(quiet.seconds, quiet.LongestPause);
        Assert.Equal(0, quiet.PauseStart);
        Assert.Equal(0, quiet.Rms);
        Assert.Equal(0, quiet.peaks.Max());
    }

    [Fact]
    public void MigrationsAndPersistence()
    {
        using (var db = new Library())
        {
            db.Database.Migrate();
            db.Put("theme", "Dark"); db.Put("theme", "Light");
            db.Items.Add(new() { Kind = "reference", Title = "অডিও", Voice = "Consent confirmed" });
            db.SaveChanges();
        }
        using var reopened = new Library();
        reopened.Database.Migrate();
        Assert.Equal("Light", reopened.Get("theme"));
        Assert.Equal("অডিও", reopened.Items.Single().Title);
        Assert.Empty(reopened.Database.GetPendingMigrations());
    }
    [Fact]
    public void RejectPathInjection()
    {
        Assert.Throws<FormatException>(() => new Item { Id = "../other" }.FileName);
    }
    [Fact]
    public void MixWithOffset()
    {
        string a = Path.Combine(App.Root, "track.wav"), b = Path.Combine(App.Root, "mix.wav");
        using (var writer = new WaveFileWriter(a, new WaveFormat(22050, 1)))
            for (int i = 0; i < 22050; i++) writer.WriteSample(.12f);
        Mixer.Render([new(a, 0, 0), new(a, .5, -3)], b, default);
        var scan = Media.Scan(b);
        Assert.InRange(scan.seconds, 1.499, 1.501);
        Assert.InRange(scan.peaks.Max(), .20f, .21f);
    }
    [Fact]
    public void JoinsWithSubtitleGaps()
    {
        string a = Path.Combine(App.Root, "cue.wav"), b = Path.Combine(App.Root, "dub.wav");
        using (var writer = new WaveFileWriter(a, new WaveFormat(22050, 1))) for (int i = 0; i < 22050; i++) writer.WriteSample(.12f);
        Sequence.Assemble([new(a), new(a, 2)], b, default);
        Assert.Equal(3, Media.Scan(b).seconds);
    }
    [Fact]
    public void DocumentTextAndEntities()
    {
        var path = Path.Combine(App.Root, "text.docx");
        using (var zip = System.IO.Compression.ZipFile.Open(path, System.IO.Compression.ZipArchiveMode.Create))
        {
            using var s = new StreamWriter(zip.CreateEntry("word/document.xml").Open());
            s.Write("""<w:p xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:t>Hello</w:t><w:t> world</w:t></w:p>""");
        }
        Assert.Equal("Hello world", DocumentReader.Read(path));
        Assert.Throws<IOException>(() => DocumentReader.Read("other.exe"));
    }
    [Fact]
    public async Task RealEffects()
    {
        var path = Path.Combine(App.Root, "dry.wav");
        using (var writer = new WaveFileWriter(path, new WaveFormat(22050, 1))) for (int j = 0; j < 44100; j++) writer.WriteSample((float)(.25 * Math.Sin(j * .25)));
        for (int j = 0; j < Effects.Names.Length; j++)
        {
            var result = Path.Combine(App.Root, $"effect{j}.wav");
            await Media.Render(path, result, default, "anull" + Effects.Apply(j, 2, 1.2));
            Assert.InRange(Media.Scan(result).seconds, 1.5, 1.9);
        }
        Assert.Throws<IOException>(() => Effects.Apply(0, double.NaN, 1));
    }
    [Theory]
    [InlineData("mp3")]
    [InlineData("ogg")]
    [InlineData("flac")]
    [InlineData("wav")]
    public async Task RenderAudio(string format)
    {
        var source = Path.Combine(App.Root, "source-" + format + ".wav");
        using (var writer = new WaveFileWriter(source, new WaveFormat(22050, 1)))
        {
            for (int j = 0; j < 44100; j++) writer.WriteSample((float)(.35 * Math.Sin(j * 2 * Math.PI * 440 / 22050)));
        }
        var result = Path.Combine(App.Root, "sample." + format);
        await Media.Render(source, result, default, "atrim=end=1,afade=t=in:d=0.2", generated: "yes");
        var decoded = result + ".wav";
        await Media.Render(result, decoded, default);
        var scan = Media.Scan(decoded);
        Assert.InRange(scan.seconds, .92, 1.1);
        Assert.True(scan.peaks.Max() > .25);
        Assert.Equal(2, Media.Scan(source).seconds);
    }
    [Fact]
    public async Task FailurePreservesExistingOutput()
    {
        var result = Path.Combine(App.Root, "keep.wav");
        File.WriteAllText(result, "keep");
        await Assert.ThrowsAsync<IOException>(() => Media.Render(Path.Combine(App.Root, "missing.wav"), result, default));
        Assert.Equal("keep", File.ReadAllText(result));
    }
}
