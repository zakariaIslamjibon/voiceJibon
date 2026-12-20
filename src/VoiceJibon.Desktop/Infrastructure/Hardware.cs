using System.Diagnostics;
namespace VoiceJibon;

internal static class Hardware
{
    internal static async Task<string> Detect()
    {
        var path = Path.Combine(Environment.SystemDirectory, "nvidia-smi.exe");
        if (!File.Exists(path)) return "NVIDIA driver tool unavailable";
        using var gpu = Process.Start(new ProcessStartInfo(path, "--query-gpu=name,memory.total,memory.free,driver_version --format=csv,noheader")
        {
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true
        });
        if (gpu == null) return "GPU information unavailable";
        try
        {
            var details = await gpu.StandardOutput.ReadToEndAsync().WaitAsync(TimeSpan.FromSeconds(5));
            if (!string.IsNullOrWhiteSpace(details)) return "NVIDIA GPU, total VRAM, free VRAM and driver     " + details.Trim();
        }
        catch (TimeoutException) { gpu.Kill(); }
        return "GPU information unavailable";
    }
}
