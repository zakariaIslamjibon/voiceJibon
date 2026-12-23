using System.Text.Json;

namespace VoiceJibon;

internal sealed record ServiceContract(string Title,string Version,string Standard,string[] Operations,string Json)
{
    internal static ServiceContract Read(string json)
    {
        if(json.Length>2_000_000)throw new IOException("The local API document is too large.");
        using var doc=JsonDocument.Parse(json);
        var root=doc.RootElement;
        var meta=root.GetProperty("info");
        var methods=new List<string>();
        foreach(var path in root.GetProperty("paths").EnumerateObject())
        {
            if(!path.Name.StartsWith("/v1/",StringComparison.Ordinal))continue;
            foreach(var method in path.Value.EnumerateObject())
            {
                if(method.Name is not ("get" or "post" or "put" or "delete" or "patch"))continue;
                var summary=method.Value.TryGetProperty("summary",out var s)?s.GetString():"";
                methods.Add($"{method.Name.ToUpperInvariant()}   {path.Name}   ·   {summary}");
            }
        }
        if(methods.Count==0)throw new IOException("The engine returned no v1 operations.");
        return new(meta.GetProperty("title").GetString()!,meta.GetProperty("version").GetString()!,
            root.GetProperty("openapi").GetString()!,methods.ToArray(),
            JsonSerializer.Serialize(root,new JsonSerializerOptions {WriteIndented=true}));
    }
}

internal sealed record SpeechRequest(string Voice,string Text,double Speed,int Pause)
{
    internal string Json()
    {
        if(Voice is not ("en" or "swara" or "swara_m") || string.IsNullOrWhiteSpace(Text) || Text.Length>50000 ||
            !double.IsFinite(Speed) || Speed is <.6 or >1.6 || Pause is <0 or >3000)
            throw new IOException("Check the script, voice, speed and pause.");
        return JsonSerializer.Serialize(new {action="speech",voice=Voice,text=Text,speed=Speed,pause=Pause},
            new JsonSerializerOptions{WriteIndented=true,Encoder=System.Text.Encodings.Web.JavaScriptEncoder.Create(
                System.Text.Unicode.UnicodeRanges.BasicLatin,System.Text.Unicode.UnicodeRanges.Bengali)});
    }
}

internal static class DeveloperFiles
{
    internal static async Task Save(string path,string json)
    {
        if(!Path.GetExtension(path).Equals(".json",StringComparison.OrdinalIgnoreCase))throw new IOException("Choose a JSON file.");
        var temp=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!,Guid.NewGuid().ToString("N")+".tmp");
        try
        {
            await File.WriteAllTextAsync(temp,json);
            File.Move(temp,path,true);
        }
        finally { File.Delete(temp); }
    }
}
