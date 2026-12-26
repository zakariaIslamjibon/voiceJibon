namespace VoiceJibon;

// Stable names are persisted in existing drafts and back stacks. Captions are presentation only.
internal sealed record Destination(string Name, string Route, string Glyph, string Keywords);
internal static class WorkspaceRoutes
{
    internal static readonly Destination[] Main = [
        new("Home","Home","\uE80F","start recent"),
        new("Text to Speech","Create speech","\uE8BD","tts script narration Bengali"),
        new("Voice Changer","Voice changer","\uE7F6","conversion convert"),
        new("Speech to Text","Speech to text","\uE90F","transcribe transcript recognition"),
        new("Voice Library","Voice library","\uE77B","voices favorites"),
        new("Voice Training","Voice training","\uE9D9","adaptation training"),
        new("Regional Voices","Regional voices","\uE774","Bangladesh districts Sylhet"),
        new("Music","Music generation","\uE8D6","composition instrumental background"),
        new("Audio Studio","Timeline","\uE9E9","mix tracks timeline"),
        new("Settings","Settings","\uE713","appearance privacy shortcuts")
    ];

    // 01-45 follow SignatureInventory.Primary. 46-90 denote state ownership, not new routes.
    // -1 is retired. The two former directories are replaced by Home actions.
    internal static readonly int[] Owners = [
        0,-1,-1,1,4,4,4,5,4,4,6,5,5,5,2,2,3,3,3,8,8,8,-1,-1,7,
        -1,-1,-1,-1,-1,-1,-1,0,0,0,1,9,0,-1,-1,9,9,9,9,9,
        1,1,1,1,1,1,1,0,0,1,0,0,1,9,6,0,1,1,1,-1,1,5,8,8,-1,
        1,9,1,1,1,3,3,-1,-1,8,9,-1,-1,-1,-1,-1,5,3,1,0
    ];
    static readonly Dictionary<string,int> Parents = Build();
    static Dictionary<string,int> Build()
    {
        var result = new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
        for(int i=0;i<SignatureInventory.Primary.Length;i++)
            result.Add(SignatureInventory.Primary[i],Owners[i]);
        foreach(var route in SignatureInventory.Related)
            result.Add(route,route switch {
                "Timeline"=>8, "Help" or "Display and contrast"=>9, "Notifications"=>0,
                "Documentary script"=>1, "Music"=>7, _=>-1 });
        return result;
    }
    internal static string? Resolve(string route)
    {
        route=route switch { "Tools"=>"Speech to text","Caption review"=>"Subtitle editor",
            "Audio cleanup"=>"Studio","Noise reduction"=>"Voice isolator","Recording guide"=>"Voice Lab",
            "Audio files"=>"Asset library","History"=>"Generation history",_=>route };
        var top=Main.FirstOrDefault(d=>d.Name.Equals(route,StringComparison.OrdinalIgnoreCase));
        if(top!=null)return top.Route;
        return Parents.GetValueOrDefault(route,-1)<0 ? null :
            Parents.Keys.First(r=>r.Equals(route,StringComparison.OrdinalIgnoreCase));
    }
    internal static Destination? Parent(string route) =>
        Resolve(route) is { } key ? Main[Parents[key]] : null;
    internal static string Caption(string route) => Main.FirstOrDefault(x=>x.Route==route)?.Name ??
        route switch { "Studio"=>"Audio cleanup", "Voice Lab"=>"Recording guide",
            "Voice isolator"=>"Noise reduction", "Asset library"=>"Audio files",
            "Generation history"=>"History",_=>route };
    internal static IEnumerable<string> Search(string query)
    {
        var term=query.Trim();
        foreach(var item in Main)
            if($"{item.Name} {item.Route} {item.Keywords}".Contains(term,StringComparison.OrdinalIgnoreCase))
                yield return item.Name;
        foreach(var (key,index) in Parents)
            if(index>=0 && key!="Music" && !Main.Any(x=>x.Route==key) &&
                Caption(key).Contains(term,StringComparison.OrdinalIgnoreCase))
                yield return Caption(key);
    }
}
