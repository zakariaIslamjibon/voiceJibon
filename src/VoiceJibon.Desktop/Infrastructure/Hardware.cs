using System.Diagnostics;
namespace VoiceJibon;

internal static class Hardware
{
    internal static async Task<string> Detect()
    {
        var path = Path.Combine(Environment.SystemDirectory, "nvidia-smi.exe");
        if (!File.Exists(path)) return "CPU mode · NVIDIA driver tool unavailable";
        using var gpu = Process.Start(new ProcessStartInfo(path, "--query-gpu=name,memory.total,driver_version --format=csv,noheader")
        {
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true
        });
        if (gpu == null) return "CPU mode";
        try
        {
            var details = await gpu.StandardOutput.ReadToEndAsync().WaitAsync(TimeSpan.FromSeconds(5));
            if (!string.IsNullOrWhiteSpace(details)) return "GPU, VRAM and driver     " + details.Trim() + "\nThis build uses CPU inference.";
        }
        catch (TimeoutException) { gpu.Kill(); }
        return "CPU mode · GPU information unavailable";
    }
}
