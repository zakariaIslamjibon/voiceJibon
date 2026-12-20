using System.Text.Json;
namespace VoiceJibon;

internal static class ReleaseFeed
{
    internal const string Project = "https://github.com/zakariaIslamjibon/voiceJibon";
    public static async Task<string> Check(bool includePreview)
    {
        using var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(15) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("voiceJibon/0.2.0");
        var res = await client.GetAsync("https://api.github.com/repos/zakariaIslamjibon/voiceJibon/releases?per_page=30");
        if (!res.IsSuccessStatusCode) throw new IOException("Release feed unavailable. Check your connection and try again later.");
        using var data = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        foreach (var item in data.RootElement.EnumerateArray())
        {
            if (item.GetProperty("draft").GetBoolean() || (!includePreview && item.GetProperty("prerelease").GetBoolean())) continue;
            var tag = item.GetProperty("tag_name").GetString();
            return $"Installed 0.2.0 preview · Latest published tag {tag}\n\n{item.GetProperty("body").GetString()}\n\nThis preview never downloads or installs updates automatically.";
        }
        return "No releases are available for this channel.";
    }
}
