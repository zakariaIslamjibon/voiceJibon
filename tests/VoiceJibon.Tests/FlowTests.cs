using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using Xunit;

namespace VoiceJibon;

public sealed class FlowTests : IDisposable
{
    readonly string path = Path.Combine(App.Root, $"{Guid.NewGuid():N}.db");
    readonly List<string> files = [];
    readonly Library db;
    readonly Item audio = new() { Title = "বৃষ্টি", Kind = "import" };

    public FlowTests()
    {
        Directory.CreateDirectory(Path.Combine(App.Root, "audio"));
        db = new Library(path);
        db.Database.Migrate();
        new SoundPatch(Duration: 1.5).Render(audio.FileName, default);
        files.Add(audio.FileName);
        db.Items.Add(audio);
        db.SaveChanges();
    }

    public void Dispose()
    {
        db.Dispose();
        foreach (var file in files) File.Delete(file);
    }

    [Fact]
    public void ValidatesTypesLimitsAndStoredOperations()
    {
        foreach (var text in new[] { "null", "[]", "[null]", "[\"Dry\"]", "[\"aecho=1\"]", "{" })
            Assert.Throws<IOException>(() => AudioFlow.Restore(text));
        var steps = AudioFlow.Steps(AudioFlow.Speech);
        Assert.Equal("anull" + Effects.Apply(1, 0, 1) + Effects.Apply(3, 0, 1) + Effects.Apply(4, 0, 1),
            AudioFlow.Compile(steps));
        Assert.Throws<IOException>(() => AudioFlow.Compile(steps[1..]));
        Assert.Throws<IOException>(() => AudioFlow.Compile(steps[..^1]));
        steps[1] = steps[1] with { Input = "Text" };
        Assert.Throws<IOException>(() => AudioFlow.Compile(steps));
        Assert.Throws<IOException>(() => AudioFlow.Compile(AudioFlow.Steps(Enumerable.Repeat("Low cut", 9))));
        db.Put(AudioFlow.SavedKey, JsonSerializer.Serialize(AudioFlow.Speech));
        using var reopened = new Library(path);
        Assert.Equal(AudioFlow.Speech, AudioFlow.Restore(reopened.Get(AudioFlow.SavedKey)));
    }

    [Fact]
    public async Task EachRunWritesANewCopyAndUsesTheRequestedOrder()
    {
        string Hash(Item i) => Media.Scan(i.FileName).PcmHash;
        var before = Hash(audio);
        async Task<Item> Run(params string[] effects)
        {
            var result = await AudioFlow.Run(db, audio.Id, AudioFlow.Steps(effects), default);
            files.Add(result.FileName);
            return result;
        }
        var first = await Run("Room echo", "Compressor");
        var replay = await Run("Room echo", "Compressor");
        var reverse = await Run("Compressor", "Room echo");
        Assert.NotEqual(first.Id, replay.Id);
        Assert.NotEqual(before, Hash(first));
        Assert.Equal(before, Hash(audio));
        Assert.Equal(Hash(first), Hash(replay));
        Assert.NotEqual(Hash(first), Hash(reverse));
        using var reopened = new Library(path);
        Assert.Equal(4, reopened.Items.Count());
        Assert.Contains("Room echo → Compressor", reopened.Get("take-" + first.Id));
    }

    [Fact]
    public async Task RejectsReferencesMissingFilesAndCancelledJobs()
    {
        var steps = AudioFlow.Steps(AudioFlow.Speech);
        audio.Kind = "reference";
        db.SaveChanges();
        await Assert.ThrowsAsync<IOException>(() => AudioFlow.Run(db, audio.Id, steps, default));
        audio.Kind = "import";
        db.SaveChanges();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            AudioFlow.Run(db, audio.Id, steps, new CancellationToken(true)));
        File.Delete(audio.FileName);
        await Assert.ThrowsAsync<IOException>(() => AudioFlow.Run(db, audio.Id, steps, default));
        Assert.Single(db.Items);
    }

    [Fact]
    public async Task CancellationAtCommitAndCollidingExportsPreserveTheDestination()
    {
        var target = Path.Combine(App.Root, $"{Guid.NewGuid():N}.wav");
        files.Add(target);
        File.WriteAllText(target, "original");
        using var stop = new CancellationTokenSource();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            Media.Render(audio.FileName, target, stop.Token, beforeCommit: stop.Cancel));
        await Assert.ThrowsAsync<IOException>(() => Media.Render(audio.FileName, target, default, overwrite: false));
        Assert.Equal("original", File.ReadAllText(target));
    }
}
