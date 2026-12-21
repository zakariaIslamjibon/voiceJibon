using System.IO.Compression;
using Xunit;

namespace VoiceJibon;

public sealed class PreviewTests
{
    [Fact]
    public void TrainingSummarySupportsBothMetricFormats()
    {
        var single = new Metric(1, 0.21, 0.22);
        Assert.DoesNotContain("Held-out audio", single.Summary());
        var multi = System.Text.Json.JsonSerializer.Deserialize<Metric>(
            """{"epoch":2,"loss":0.2,"validation":0.3,"peak":0.999,"nearFullPercent":1.3,"quietWindows":1,"windows":6}""",
            System.Text.Json.JsonSerializerOptions.Web)!;
        Assert.Contains("1/6 quiet windows", multi.Summary());
        Assert.Contains("Review audio", multi.Summary());
        Assert.DoesNotContain("Review audio", (multi with { QuietWindows = 0, NearFullPercent = 0 }).Summary());
    }

    public sealed class ReleaseFeedFactAttribute : FactAttribute
    {
        public ReleaseFeedFactAttribute()
        {
            if (Environment.GetEnvironmentVariable("VJ_TEST_RELEASE_FEED") != "1")
                Skip = "Set VJ_TEST_RELEASE_FEED=1 to query GitHub.";
        }
    }
    private static string MakeEpub(string second)
    {
        var path = Path.Combine(App.Root, Guid.NewGuid().ToString("N") + ".epub");
        using var archive = ZipFile.Open(path, ZipArchiveMode.Create);
        void Write(string name, string xml)
        {
            using var writer = new StreamWriter(archive.CreateEntry(name).Open());
            writer.Write(xml);
        }
        Write("META-INF/container.xml", "<container><rootfile full-path='book/manifest.opf'/></container>");
        Write("book/manifest.opf", $"""
            <package><manifest>
                <item id="second" href="{second}" media-type="application/xhtml+xml"/>
                <item id="first" href="one.xhtml" media-type="application/xhtml+xml"/>
            </manifest><spine><itemref idref="first"/><itemref idref="second"/></spine></package>
            """);
        Write("book/one.xhtml", "<html><body><h1>At dawn</h1><p>First <em>light</em></p></body></html>");
        Write("book/second part.xhtml", "<html><body><p>Last line.</p></body></html>");
        return path;
    }

    [Fact]
    public void ImportInSpineOrderWithEscapedSpaces()
    {
        var text = DocumentReader.Read(MakeEpub("second%20part.xhtml"));
        Assert.Contains("First light", text);
        Assert.True(text.StartsWith("At dawn", StringComparison.Ordinal) && text.EndsWith("Last line.", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("../outside.xhtml")]
    [InlineData("%2e%2e%2foutside.xhtml")]
    public void RejectArchiveTraversal(string path)
    {
        var exception = Assert.Throws<IOException>(() => DocumentReader.Read(MakeEpub(path)));
        Assert.Equal("Invalid document path.", exception.Message);
    }

    [Fact]
    public void MissingChapterFailsClearly()
    {
        var exception = Assert.Throws<IOException>(() => DocumentReader.Read(MakeEpub("missing.xhtml")));
        Assert.Contains("incomplete", exception.Message);
    }

    [ReleaseFeedFact]
    [Trait("Category", "Live")]
    public async Task ReadOfficialReleaseFeed()
    {
        var preview = await ReleaseFeed.Check(true);
        var stable = await ReleaseFeed.Check(false);
        Assert.Contains("Latest published tag v", preview);
        Assert.Contains("never downloads or installs", preview);
        Assert.True(stable.Contains("No releases are available") || stable.Contains("Latest published tag v"));
        if (preview.Contains("Latest published tag v0.1.0-preview.1"))
        {
            Assert.Contains("First public source preview", preview);
            Assert.DoesNotContain("Latest published tag v0.1.0-preview.1", stable);
        }
    }
}
