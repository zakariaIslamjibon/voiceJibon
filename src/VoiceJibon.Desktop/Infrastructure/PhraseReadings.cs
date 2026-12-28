using System.Text.RegularExpressions;

namespace VoiceJibon;

// A project can change an embedded phrase without changing that phrase in
// English sentences, titles or other projects. Never interpret a user's regex.
internal static class PhraseReadings
{
    internal const int MaxRules=32;
    internal const int MaxReading=64;
    internal static bool CanCompare(string voice,DraftOptions options,string baseline,string reading) =>
        LocalVoice.IsPair(voice) && options.Profile==null && !string.IsNullOrWhiteSpace(options.BengaliPhraseRules) &&
        !string.IsNullOrWhiteSpace(reading) && baseline!=reading &&
        SignatureSession.Detect(baseline)==ScriptLanguage.Mixed &&
        SignatureSession.Detect(reading) is ScriptLanguage.Bengali or ScriptLanguage.Mixed;
    const string Word=@"[a-z]{1,24}";
    const string Phrase=Word+@"(?:[ \t]{1,8}"+Word+@"){1,3}";
    static readonly Regex Embedded=new(
        @"(?<=[\u0981-\u09CD\u09CE\u09D7\u09DC-\u09E3])([ \t]+)(" + Phrase +
        @")(?=[ \t]+[\u0985-\u09B9\u09CE\u09DC-\u09E1])");
    static readonly Regex Key=new(@"\A"+Phrase+@"\z",RegexOptions.NonBacktracking);
    static readonly Regex Spacing=new(@"[ \t]+");
    static bool IsLetter(char value)=>value is >= '\u0985' and <= '\u09ff' && char.IsLetter(value);
    internal static bool Valid(string reading)
    {
        if(reading.Length is 0 or >MaxReading)return false;
        bool initial=true;
        foreach(var c in reading)
        {
            if(initial && !IsLetter(c))return false;
            if(c!=' ' && !IsLetter(c) && !(c is >= '\u0980' and <= '\u09ff' &&
                char.GetUnicodeCategory(c) is System.Globalization.UnicodeCategory.NonSpacingMark
                    or System.Globalization.UnicodeCategory.SpacingCombiningMark))return false;
            initial=c==' ';
        }
        return !initial;
    }

    internal static string[] Find(string text) => Embedded.Matches(text)
        .Select(m=>Spacing.Replace(m.Groups[2].Value," ")).Distinct(StringComparer.Ordinal).Take(MaxRules+1).ToArray();

    internal static Dictionary<string,string> Parse(string? rules)
    {
        var values=new Dictionary<string,string>(StringComparer.Ordinal);
        if(string.IsNullOrWhiteSpace(rules) || rules.Length>8192)return values;
        using var reader=new StringReader(rules);
        while(reader.ReadLine() is { } line)
        {
            var pair=line.Split('=',2);
            if(pair.Length!=2 || !Key.IsMatch(pair[0]) || !Valid(pair[1]) ||
                values.Count>=MaxRules || !values.TryAdd(Spacing.Replace(pair[0]," "),pair[1]))return [];
        }
        return values;
    }

    internal static string? Save(IEnumerable<KeyValuePair<string,string>> rules)
    {
        var selected=rules.Where(p=>!string.IsNullOrWhiteSpace(p.Value)).OrderBy(p=>p.Key,StringComparer.Ordinal).ToArray();
        if(selected.Length==0)return null;
        var text=string.Join("\n",selected.Select(p=>p.Key+"="+p.Value.Trim()));
        if(Parse(text).Count!=selected.Length)throw new IOException("Check the Bengali readings for this project.");
        return text;
    }

    internal static string Apply(string text,string rules)
    {
        var values=Parse(rules);
        if(values.Count==0)return text;
        long length=text.Length;
        long limit=Math.Max(1000000L,text.Length*2L);
        bool exceeded=false;
        string result=Embedded.Replace(text,m=>{
            if(exceeded || !values.TryGetValue(Spacing.Replace(m.Groups[2].Value," "),out var spoken))return m.Value;
            length+=spoken.Length-m.Groups[2].Length;
            if(length>limit){exceeded=true;return m.Value;}
            return m.Groups[1].Value+spoken;
        });
        return exceeded?"":result;
    }
}
