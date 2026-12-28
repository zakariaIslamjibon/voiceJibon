using System.Diagnostics;
using System.Net.Http.Json;
using System.Security.Cryptography;

namespace VoiceJibon;

public record ModelInfo(string Id, string Name, string License, int Mb, bool Installed);
public record Cue(double Start, double End, string Text)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public double[]? WordStarts { get; init; }
}
public record Metric(int Epoch, double Loss, double Validation, double? Peak = null,
    double? NearFullPercent = null, int? QuietWindows = null, int? Windows = null)
{
    public string Summary()
    {
        var line = $"Epoch {Epoch}    ·    Loss {Loss:F5}    ·    Validation {Validation:F5}";
        if (Peak is not double peak || NearFullPercent is not double percent ||
            QuietWindows is not int quiet || Windows is not int count || count < 1) return line;
        var review = quiet > 0 || percent > 1 ? "  ·  Review audio" : "";
        return line + $"\nHeld-out audio  ·  peak {peak:F3}  ·  {percent:F3}% near full scale  ·  {quiet}/{count} quiet windows{review}";
    }
}
public record Acceleration(bool Requested, bool DirectML, bool Fallback, string Last, string Training, bool CudaInstalled);
public record EpochProgress(string Phase,int Epoch,int LastEpoch,int? Seconds)
{
    internal string Label => $"{Phase}   ·   Epoch {Epoch} of {LastEpoch}" +
        (Seconds is > 0 ? $"   ·   About {Seconds} s remaining" : "");
}
public record Ticket(string Id, string State, int Progress, string? Error, Cue[]? Cues, Metric[]? Metrics, string[]? Report, Acceleration? Acceleration,EpochProgress? Training=null);
public record Health(string Device, ModelInfo[] Models, Acceleration? Acceleration);
public sealed class Engine : IDisposable
{
    public bool PreferGpu { get; private set; }
    public async Task Configure(bool gpu)
    {
        await gate.WaitAsync();
        try
        {
            if (PreferGpu == gpu) return;
            PreferGpu = gpu;
            Stop();
        }
        finally { gate.Release(); }
    }
    private Process? child;
    private HttpClient? http;
    private readonly SemaphoreSlim gate = new(1);
    private bool closed;
    internal static string? SourceRoot
    {
        get
        {
            for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
                if (File.Exists(Path.Combine(d.FullName, "VoiceJibon.sln"))) return d.FullName;
            return null;
        }
    }
    private async Task<HttpClient> Connect()
    {
        await gate.WaitAsync();
        try
        {
            ObjectDisposedException.ThrowIf(closed, this);
            if (child is { HasExited: false } && http != null) return http;
            Stop();
            var exe = Path.Combine(AppContext.BaseDirectory, "engine", "python.exe");
            var packaged = File.Exists(exe);
            var source = packaged ? null : SourceRoot ?? throw new IOException("Engine missing. Repair the installation.");
            var info = new ProcessStartInfo(packaged ? exe : Path.Combine(source!, ".venv", "Scripts", "python.exe"))
            {
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = packaged ? Path.GetDirectoryName(exe)! : source!
            };
            info.Environment["VJ_ACCELERATION"] = PreferGpu ? "gpu" : "cpu";
#if VOICEJIBON_UI_TEST || VOICEJIBON_CORE
            info.Environment["LOCALAPPDATA"] = Directory.GetParent(App.Root)!.FullName;
#endif
#if VOICEJIBON_CORE
            if (!packaged) throw new IOException("Core Voice needs its local engine folder. Repair this copy.");
            info.Environment["VJ_CORE_STARTER"] = "1";
#else
            info.Environment.Remove("VJ_CORE_STARTER");
#endif
            info.ArgumentList.Add("-B");
            info.ArgumentList.Add(packaged ? "server.py" : "ai-engine/server.py");
            child = Process.Start(info)!;
            var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            await child.StandardInput.WriteLineAsync(token);
            var line = await child.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(35));
            if (!ushort.TryParse(line, out var port) || port == 0) throw new IOException("Engine did not start. Retry or repair the installation.");
            http = new(new HttpClientHandler { UseProxy = false, AllowAutoRedirect = false }) { BaseAddress = new Uri($"http://127.0.0.1:{port}/v1/"), Timeout = TimeSpan.FromSeconds(30) };
            http.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            return http;
        }
        catch { Stop(); throw; }
        finally { gate.Release(); }
    }
    internal async Task<ServiceContract> Contract()
        =>ServiceContract.Read(await (await Connect()).GetStringAsync("/openapi.json"));

    public async Task<Health> Check() => (await (await Connect()).GetFromJsonAsync<Health>("health"))!;
    public async Task<string> Run(object payload, Action<Ticket> progress, CancellationToken ct)
    {
        var client = await Connect();
        using var res = await client.PostAsJsonAsync("jobs", payload);
        if (!res.IsSuccessStatusCode) throw new IOException("Check the selected voice, model license and input text.");
        var job = (await res.Content.ReadFromJsonAsync<Ticket>())!;
        while (true)
        {
            progress(job);
            if (job.State == "done") return job.Id;
            if (job.State == "cancelled") throw new OperationCanceledException();
            if (job.State == "failed") throw new IOException(job.Error);
            if (ct.IsCancellationRequested)
            {
                using var cancel = await client.DeleteAsync("jobs/" + job.Id);
                cancel.EnsureSuccessStatusCode();
            }
            await Task.Delay(260);
            job = (await client.GetFromJsonAsync<Ticket>("jobs/" + job.Id))!;
        }
    }
    private void Stop()
    {
        http?.Dispose(); http = null;
        if (child != null)
        {
            if (!child.HasExited) { child.StandardInput.Close(); if (!child.WaitForExit(1200)) child.Kill(true); }
            child.Dispose(); child = null;
        }
    }
    public void Dispose() { closed = true; Stop(); }
}
