using System.Security.Cryptography;
using System.Text.Json;

namespace VoiceJibon;

internal sealed record TrainingReport(Metric[] Metrics, string[] Takes)
{
    public string Summary => string.Join("\n", Metrics.Select(m => m.Summary()));

    public bool ValidFor(string profile) =>
        Metrics is { Length: > 0 and <= 100 } &&
        Metrics.All(m => m is { Epoch: > 0 } && double.IsFinite(m.Validation) &&
            m.Validation >= 0 && double.IsFinite(m.Loss)) &&
        Takes != null && (Takes.Length == 0 || (Takes.Length is >= 3 and <= 12 &&
            Takes[0] == profile && Takes.All(t => Guid.TryParseExact(t, "N", out _)) &&
            Takes.Distinct().Count() == Takes.Length));
}

internal sealed class CheckpointHistory(Item profile, Library db)
{
    public string Active => Path.ChangeExtension(profile.FileName, ".safetensors");
    public string Previous => Path.ChangeExtension(profile.FileName, ".previous.safetensors");
    public string History => Path.ChangeExtension(profile.FileName, ".history.json");
    string Pending => Path.ChangeExtension(profile.FileName, ".backup-pending");
    string LegacyKey => "legacy-" + profile.Id;
    string EnabledKey => "trained-" + profile.Id;

    static string Digest(string path)
    {
        using var file = File.OpenRead(path);
        if (file.Length is 0 or > 256000) throw new InvalidDataException("Invalid checkpoint size.");
        return Convert.ToHexStringLower(SHA256.HashData(file));
    }

    // Before the first change, bind the old profile-wide preferences to just
    // the weights they described. Never carry them over to an unknown backup.
    public void BeforeChange()
    {
        if (File.Exists(Pending))
            throw new IOException("An interrupted checkpoint backup needs review. Preserve the .backup-pending file privately before moving it out of the audio folder.");
        if (db.Get(LegacyKey) == "")
            db.Put(LegacyKey, File.Exists(Active) && !File.Exists(History) ? Digest(Active) : "none");
        db.Put(EnabledKey, "no");
    }

    public (string Text, string[] Takes, Metric[] Metrics) Read()
    {
        if (!File.Exists(Active)) return ("No checkpoint yet", [], []);
        try
        {
            var hash = Digest(Active);
            var legacy = db.Get(LegacyKey);
            if (hash == legacy || (legacy == "" && !File.Exists(History)))
            {
                var old = db.Get("loss-" + profile.Id);
                if (old != "" && old != "Restored previous checkpoint.")
                    return (old, db.Get("takes-" + profile.Id).Split(',', StringSplitOptions.RemoveEmptyEntries), []);
            }
            if (File.Exists(History))
            {
                using var file = File.OpenRead(History);
                if (file.Length > 256000) throw new InvalidDataException();
                var reports = JsonSerializer.Deserialize<Dictionary<string, TrainingReport>>(file, JsonSerializerOptions.Web);
                if (reports?.GetValueOrDefault(hash) is { } report && report.ValidFor(profile.Id))
                    return (report.Summary, report.Takes, report.Metrics);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
        {
            // A missing or unreadable report must not prevent export or rollback.
        }
        return ("Checkpoint available. No matching report. Check your recordings before resuming.", [], []);
    }

    // Export only numeric diagnostics from the revision shown in the dashboard.
    internal string Revision()=>Digest(Active);
    internal async Task ExportMetrics(string file,string expected,Metric[] visible,CancellationToken ct=default)
    {
        ct.ThrowIfCancellationRequested();
        if(!Path.GetExtension(file).Equals(".csv",StringComparison.OrdinalIgnoreCase))
            throw new IOException("Choose a CSV file.");
        using var weights=File.OpenRead(Active);
        using var history=File.OpenRead(History);
        if(Revision()!=expected || visible.Length==0 || !Read().Metrics.SequenceEqual(visible))
            throw new IOException("The checkpoint or report changed. Reopen Training dashboard.");
        var csv=new System.Text.StringBuilder("epoch,training_loss,validation_loss,peak,near_full_percent,quiet_windows,windows\r\n");
        int last=0;
        foreach(var m in visible)
        {
            if(m.Epoch<=last || m.Loss<0 || m.Peak is <0 or >1 || m.NearFullPercent is <0 or >100 ||
                m.Windows is <=0 || m.QuietWindows is <0 || m.QuietWindows>m.Windows ||
                (m.QuietWindows==null)!=(m.Windows==null))
                throw new IOException("The checkpoint contains invalid measurements.");
            last=m.Epoch;
            csv.Append(FormattableString.Invariant($"{m.Epoch},{m.Loss:R},{m.Validation:R},{m.Peak:R},{m.NearFullPercent:R},{m.QuietWindows},{m.Windows}\r\n"));
        }
        var temp=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(file))!,Guid.NewGuid().ToString("N")+".partial");
        try
        {
            await File.WriteAllTextAsync(temp,csv.ToString(),new System.Text.UTF8Encoding(false),ct);
            ct.ThrowIfCancellationRequested();
            File.Move(temp,file,true);
        }
        finally {File.Delete(temp);}
    }

    public void DeleteFiles()
    {
        foreach (var path in new[] { Active, Previous, History, Pending,
            Path.ChangeExtension(profile.FileName, ".pending"), Path.ChangeExtension(profile.FileName, ".history.pending") })
            File.Delete(path);
    }

    public void Restore()
    {
        BeforeChange();
        var temp = Path.ChangeExtension(profile.FileName, ".swap");
        // Only reuse a staging file left behind by an interrupted copy if it
        // still matches the backup. Preserve anything unrecognised.
        if (File.Exists(temp))
        {
            if (File.GetAttributes(temp).HasFlag(FileAttributes.ReparsePoint) || Digest(temp) != Digest(Previous))
                throw new IOException("An incomplete restore file needs review. Back it up before retrying.");
        }
        else File.Copy(Previous, temp, false);
        try { File.Replace(temp, Active, Previous); }
        finally { File.Delete(temp); }
    }
}
