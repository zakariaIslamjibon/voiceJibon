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
