using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace VoiceJibon;

// Recipes store approved operation names only. File paths and FFmpeg expressions
// are resolved by the application for each run.
internal static class AudioFlow
{
    internal const int Limit = 8;
    internal const string SavedKey = "flows/audio/v1";
    internal static readonly string[] Options = [.. Effects.Names.Skip(1), "Reduce noise", "Normalize loudness"];
    internal static readonly string[] Speech = ["Low cut", "Compressor", "Peak limiter"];
    internal static readonly FlowStep Source = new("Library audio", "Start", "Audio");
    internal static readonly FlowStep Destination = new("Save a copy", "Audio", "File");

    internal static FlowStep[] Steps(IEnumerable<string> effects) =>
        [Source, .. effects.Select(x => new FlowStep(x, "Audio", "Audio")), Destination];

    internal static string Compile(IReadOnlyList<FlowStep> steps)
    {
        if (steps.Count is < 3 or > Limit + 2 || steps[0] != Source || steps[^1] != Destination)
            throw new IOException($"Use a library input, 1–{Limit} effects and a new audio output.");
        var filter = "anull";
        for (int i = 1; i < steps.Count - 1; i++)
        {
            if (steps[i] is not { Input: "Audio", Output: "Audio", Name: { } name } ||
                !Options.Contains(name))
                throw new IOException($"Choose a supported audio effect for step {i + 1}.");
            filter += name switch
            {
                "Reduce noise" => ",afftdn",
                "Normalize loudness" => ",loudnorm=I=-16:TP=-1.5:LRA=11",
                _ => Effects.Apply(Array.IndexOf(Effects.Names, name), 0, 1)
            };
        }
        return filter;
    }

    internal static string[] Restore(string json)
    {
        try
        {
            var effects = JsonSerializer.Deserialize<string[]>(json);
            if (effects is not { Length: > 0 and <= Limit }) throw new JsonException();
            Compile(Steps(effects));
            return effects;
        }
        catch (JsonException) { throw new IOException("This saved flow is damaged. Choose a preset and save again."); }
    }

    internal static Item Input(Library db, string id)
    {
        if (!Guid.TryParseExact(id, "N", out _) ||
            db.Items.AsNoTracking().SingleOrDefault(i => i.Id == id && i.Kind != "reference") is not { } item ||
            item.PrivatePath != null || !File.Exists(item.FileName))
            throw new IOException("Choose an available library recording. Voice references cannot be used.");
        return item;
    }

    internal static async Task<Item> Run(Library db, string id, IReadOnlyList<FlowStep> steps, CancellationToken stop)
    {
        stop.ThrowIfCancellationRequested();
        var filter = Compile(steps);
        var source = Input(db, id);
        var result = new Item { Title = "Flow · " + source.Title, Kind = "edit", Voice = "Mono" };
        var settings = new Preference("take-" + result.Id, string.Join(" → ", steps.Select(s => s.Name)));
        using var guard = File.Open(source.FileName, FileMode.Open, FileAccess.Read, FileShare.Read);
        await Media.Render(source.FileName, result.FileName, stop, filter, generated:"yes", strict:true, overwrite:false);
        try
        {
            await Task.Run(() => Media.Scan(result.FileName, stop), stop);
            Input(db, id);
            stop.ThrowIfCancellationRequested();
            db.Items.Add(result);
            db.Preferences.Add(settings);
            db.SaveChanges();
            return result;
        }
        catch
        {
            db.Entry(settings).State = EntityState.Detached;
            db.Entry(result).State = EntityState.Detached;
            File.Delete(result.FileName);
            throw;
        }
    }
}
