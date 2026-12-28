using System.Text.Json;
using System.Text.RegularExpressions;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace VoiceJibon;

public enum ScriptLanguage { Empty, English, Bengali, Mixed, Other }
public enum SpeechState { Empty, Offline, ChooseVoice, WrongLanguage, MissingPack, Terms, Ready, Working }
internal static class PronunciationRules
{
    // Match a single lowercase loanword between Bengali words on the same line.
    // The adjoining letters are lookarounds so a second match can share a neighbour.
    static readonly Regex BetweenBengaliWords=new(
        @"(?<=[\u0981-\u09CD\u09D7\u09DC-\u09E3])([ \t]+)([a-z]{3,12})(?=[ \t]+[\u0985-\u09B9\u09CE\u09DC-\u09E1])");
    static readonly Dictionary<string,string> Loanwords=new(StringComparer.Ordinal)
    {
        ["office"]="অফিস", ["meeting"]="মিটিং", ["file"]="ফাইল", ["phone"]="ফোন",
        ["email"]="ইমেইল", ["video"]="ভিডিও", ["online"]="অনলাইন", ["laptop"]="ল্যাপটপ",
        ["project"]="প্রজেক্ট", ["update"]="আপডেট", ["train"]="ট্রেন", ["coffee"]="কফি"
    };

    static readonly Dictionary<string,string> AdditionalWords=new(StringComparer.Ordinal)
    {
        ["ticket"]="টিকিট", ["school"]="স্কুল", ["station"]="স্টেশন", ["report"]="রিপোর্ট",
        ["class"]="ক্লাস", ["card"]="কার্ড", ["park"]="পার্ক"
    };

    static string? Lookup(string stem,bool extended) =>
        Loanwords.GetValueOrDefault(stem) ?? (extended?AdditionalWords.GetValueOrDefault(stem):null);

    internal static string BengaliLoanwords(string text,bool extended=true) =>
        BetweenBengaliWords.Replace(text,m=>Lookup(m.Groups[2].Value,extended) is { } word
            ? m.Groups[1].Value+word : m.Value);

    // Only a complete lower-case stem and an explicit Bengali ending.
    // The spelling of the case marker depends on how the stem ends.
    static readonly Regex Inflected=new(
        @"(?<!\S)([a-z]{3,12})-(এ|এর|তে|কে|টি|টির|টা|টার|গুলো|গুলোর|গুলোতে)(?=$|[\s।,!?;:”’)]|\.(?=\s|$))");
    static readonly Regex AccessLabel=new(
        @"(?<!\S)(PIN|OTP)(?=(?:[ \t]{1,4}|[ \t]{0,2}:[ \t]{0,4})" +
        @"(?<value>[0-9০-৯]{2}[ \t-][0-9০-৯]{2}|[0-9০-৯]{3}[ \t-][0-9০-৯]{3}|[0-9০-৯]{4}[ \t-][0-9০-৯]{4}|[0-9০-৯]{3,8})" +
        @"(?=$|[\s।,!?;:]|\.(?=\s|$))(?!(?:[.,:]|[ \t]+)[0-9০-৯])(?<after>[ \t]{1,8}[অ-হড়ঢ়য়])?)");

    internal static string BengaliMixedForms(string text,bool extended=true)
    {
        var expanded=Inflected.Replace(text,m=>{
            var stem=m.Groups[1].Value;
            if(Lookup(stem,extended) is not { } word) return m.Value;
            var ending=m.Groups[2].Value;
            return word+((stem,ending) switch {
                ("meeting","এ")=>"য়ে", ("meeting","এর")=>"য়ের",
                ("coffee" or "video","এ")=>"তে", ("coffee" or "video","এর")=>"র",
                (_,"এ")=>"ে", (_,"এর")=>"ের", _=>ending
            });
        });
        return AccessLabel.Replace(expanded,m=>{
            // A bare English label with ASCII digits needs a Bengali neighbour.
            var before=m.Index-1;
            while(before>=0 && expanded[before] is ' ' or '\t') before--;
            if(!m.Groups["after"].Success && !m.Groups["value"].Value.Any(c=>c is >= '০' and <= '৯') &&
                (before<0 || expanded[before] is < '\u0981' or > '\u09e3')) return m.Value;
            return m.Value=="PIN"?"পিন":"ওটিপি";
        });
    }

    // WinUI uses CR for new paragraphs. Imported dictionaries can contain CRLF or LF.
    internal static string Apply(string script, string rules,bool scoped=false)
    {
        if (script.Length==0 || rules.Length==0) return script;
        if(scoped && rules.Length>8192) return "";
        int count=0;
        long limit=Math.Max(1000000L,script.Length*2L);
        using var lines=new StringReader(rules);
        while (lines.ReadLine() is { } line)
        {
            if(string.IsNullOrWhiteSpace(line)) continue;
            var pair=line.Split('=',2,StringSplitOptions.TrimEntries);
            if(scoped)
            {
                if(++count>128 || pair.Length!=2 || pair[0].Length==0) return "";
                int growth=pair[1].Length-pair[0].Length;
                if(growth>0)
                {
                    // Bound expansion before allocating a replacement, including rules from a backup.
                    long size=script.Length;
                    for(int i=0;(i=script.IndexOf(pair[0],i,StringComparison.OrdinalIgnoreCase))>=0;i+=pair[0].Length)
                        if((size+=growth)>limit) return "";
                }
            }
            if (pair.Length==2 && pair[0].Length>0)
                script=script.Replace(pair[0],pair[1],StringComparison.OrdinalIgnoreCase);
        }
        return script;
    }
}
public record EditorPosition(int Start, int Length, double Vertical)
{
    public EditorPosition Within(int count)
    {
        var start = Math.Clamp(Start, 0, count);
        return new(start, Math.Clamp(Length, 0, count - start), Math.Max(0, Vertical));
    }
}
// Styles select actual synthesis parameters. Keep the values in the draft
// so older projects and saved takes never depend on future preset edits.
internal sealed record ReadingStyle(string Name,double Speed,int Pause,int? Paragraph,int Pitch)
{
    internal static readonly ReadingStyle[] Choices=[
        new("Natural",1,180,null,0),
        new("Conversation",1.05,150,350,1),
        new("Storytelling",.95,300,650,0),
        new("Calm",.85,400,850,-1),
        new("Lively",1.15,150,300,2),
        new("News",1.10,200,450,0)
    ];

    internal static int Match(double speed,int gap,int? paragraph,int pitch,bool hasPitch) =>
        Array.FindIndex(Choices,s=>Math.Abs(s.Speed-speed)<.0001 && s.Pause==gap &&
            s.Paragraph==paragraph && (!hasPitch || s.Pitch==pitch));
}
public record DraftOptions(string Title, double Speed, int Pause, string? Profile, EditorPosition Position)
{
    // Null follows shared rules. An empty private list reads the script as written.
    public string? ProjectRules { get; init; }
    public bool BengaliLoanwords { get; init; }
    public bool BengaliMixedForms { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? BengaliPhraseRules { get; init; }
    bool UsePhraseRules => Profile==null && !string.IsNullOrWhiteSpace(BengaliPhraseRules);
    bool UseLoanwords => BengaliLoanwords && Profile==null;
    bool UseMixedForms => BengaliMixedForms && Profile==null;
    internal string ReadText(string script,string shared)
    {
        var spoken=PronunciationRules.Apply(script,ProjectRules??shared,ProjectRules!=null);
        return ApplyReading(spoken,true);
    }
    string ApplyReading(string spoken,bool extended)
    {
        if(UsePhraseRules) spoken=PhraseReadings.Apply(spoken,BengaliPhraseRules!);
        if(UseMixedForms) spoken=PronunciationRules.BengaliMixedForms(spoken,extended);
        return UseLoanwords?PronunciationRules.BengaliLoanwords(spoken,extended):spoken;
    }
    // Keep earlier paragraph checkpoints unless the spoken text actually
    // changes. Compute once per batch, outside the per-paragraph loop.
    internal string ParagraphRulesKey(string script,string shared)
    {
        var key=RulesKey(shared);
        if(!UseLoanwords && !UseMixedForms) return key;
        var spoken=PronunciationRules.Apply(script,ProjectRules??shared,ProjectRules!=null);
        return ApplyReading(spoken,false)==ApplyReading(spoken,true)?key:"\0bn-words-v2\0"+key;
    }
    internal ScriptLanguage SpokenLanguage(string script,string shared) =>
        SignatureSession.Detect(ReadText(script,shared));
    internal DraftOptions WithOriginalVoice(LocalVoice voice) =>
        this with { Language=voice.Language,Profile=null };
    internal string RulesKey(string shared)
    {
        var rules=ProjectRules==null?shared:"\0project\0"+ProjectRules;
        if(UsePhraseRules) rules="\0bn-phrases-v1\0"+BengaliPhraseRules+"\0"+rules;
        if(UseMixedForms) rules="\0bn-forms-v1\0"+rules;
        return UseLoanwords?"\0bn-loanwords-v1\0"+rules:rules;
    }
    public string? Language { get; init; }
    public int Pitch { get; init; }
    // Older projects follow the sentence pause. An explicit zero removes only paragraph gaps.
    public int? ParagraphPause { get; init; }
    internal int ParagraphGap => ParagraphPause ?? Pause;
    internal static bool HasSpeed(string voice)=>voice is "en" or "swara" or "swara_m" or "swara_mix" or "bilingual" or "bilingual_m";
    internal static double SpeedFor(string voice,double requested)=>
        HasSpeed(voice) && double.IsFinite(requested) ? Math.Clamp(requested,.6,1.6) : 1;
    internal static bool TryTakeSpeed(string label,out double rate)
    {
        // Older Windows settings used the regional decimal separator. Never parse grouping.
        var value=label.Trim().TrimEnd('×').Replace(',','.').Replace('٫','.');
        return double.TryParse(value,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out rate)
            && rate is >=.6 and <=1.6;
    }
    internal static bool HasPitch(string voice,string? reference)=>reference==null && voice is "swara" or "swara_m";
    internal int PitchFor(string voice,string? reference)=>HasPitch(voice,reference)?Math.Clamp(Pitch,-3,3):0;
    internal static string PitchLabel(int pitch)=>pitch switch
    {
        0=>"Natural",<0=>$"Lower {-pitch}",_=>$"Higher {pitch}"
    };
    public static DraftOptions Load(string json)
    {
        try
        {
            if (JsonSerializer.Deserialize<DraftOptions>(json) is { Title: not null, Position: not null } saved)
                return saved with { ParagraphPause = saved.ParagraphPause is int gap ? Math.Clamp(gap,0,2000) : null, Pitch = Math.Clamp(saved.Pitch,-3,3), Speed = Math.Clamp(saved.Speed, .6, 1.6), Pause = Math.Clamp(saved.Pause, 0, 2000) };
        }
        catch (JsonException) { }
        return new("", 1, 180, null, new(0, 0, 0));
    }
}
public record LocalVoice(string Id, string Title, string Language, string Model, string Pack)
{
    public static readonly LocalVoice[] Catalog =
    [
        new("en", "LJ Speech", "English (US)", "Piper", "en"),
        new("swara", "Tiny Swara F", "Bengali", "Tiny Swara", "swara"),
        new("swara_m", "Tiny Swara M", "Bengali", "Tiny Swara", "swara"),
        new("bn", "MMS Bengali", "Bengali", "MMS · Noncommercial", "bn"),
        new("auto", "English + Bengali", "Mixed", "Piper + MMS · Noncommercial", "bn"),
        new("bilingual", "Tiny Swara F + Piper", "Mixed", "Tiny Swara", "swara"),
        new("bilingual_m", "Tiny Swara M + Piper", "Mixed", "Tiny Swara", "swara")
    ];
    internal static bool IsPair(string? id) => id is "bilingual" or "bilingual_m";
    internal static string? DemoFile(string voice,string directory)
    {
        if (voice is not ("swara" or "swara_m" or "en" or "bilingual" or "bilingual_m")) return null;
        string file=Path.Combine(directory,"voice-samples",voice+".wav");
        return File.Exists(file) ? file : null;
    }
    public bool Accepts(ScriptLanguage language) => language == ScriptLanguage.Empty ||
        (language != ScriptLanguage.Other && (Language == "Mixed" || language == ScriptLanguage.English && Id == "en" ||
            language == ScriptLanguage.Bengali && Id is "swara" or "swara_m" or "bn"));
    public bool Installed(Func<string, bool> has) => has(Pack) && (Language != "Mixed" || has("en"));
    public string PackToReview(Func<string, bool> has) =>
        Language == "Mixed" && has(Pack) && !has("en") ? "en" : Pack;
    public static LocalVoice? Get(string id) => Catalog.FirstOrDefault(v => v.Id == id);
}
public record RegionalVoice(string Variety, string Language, string[] Districts, string Accent,
    string Style, string ProfileId, string ModelVersion, bool Validated, string? Narrator)
{
    public string? Locality { get; init; }
    public bool InResearch { get; init; }
    public bool Matches(string division, string district, string query) =>
        Workspaces.Districts.TryGetValue(division, out var area) &&
        Districts.Any(d => area.Contains(d) && (district == "All districts" || d == district)) &&
        Variety.Contains(query.Trim(), StringComparison.OrdinalIgnoreCase);
    // Geography alone never qualifies a voice for use.
    public bool Available(Func<string,bool> installed) =>
        Validated && Narrator is not null && LocalVoice.Get(Narrator)?.Installed(installed) == true;
}
public record TakeContext(string Id, string Project, string Script, string Voice, string Source, double Seconds, string Settings)
{
    public static TakeContext From(Item item, double seconds, string settings) =>
        new(item.Id, item.Title, item.Script, LocalVoice.Get(item.Voice)?.Title ?? item.Voice, item.FileName, seconds, settings);
    public string Duration => Seconds.ToString("0.00", CultureInfo.InvariantCulture) + " s";
    public static string ExportStem(string title)
    {
        var safe = new string(title.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '-' : c).ToArray()).Trim(' ','.');
        if (safe.Length>100) safe=safe[..(char.IsHighSurrogate(safe[99]) ? 99 : 100)].TrimEnd(' ','.');
        if (System.Text.RegularExpressions.Regex.IsMatch(safe,@"^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])(\.|$)",System.Text.RegularExpressions.RegexOptions.IgnoreCase))
            safe="_"+safe;
        return safe.Length == 0 ? "voiceJibon" : safe;
    }
    public string SuggestedName(string format) => $"voiceJibon-{Id[..8]}.{format}";
}
public sealed class SignatureSession : ObservableObject
{
    internal static string? MixedChoice(ScriptLanguage script, string voice, bool busy, bool terms,
        Func<string, bool> installed, bool reference = false)
    {
        if (script != ScriptLanguage.Mixed || busy || !installed("en")) return null;
        bool mms = terms && installed("bn");
        bool swara = !reference && installed("swara");
        if (voice == "auto" && mms || LocalVoice.IsPair(voice) && swara) return null;
        if (swara) return voice == "swara_m" ? "bilingual_m" : "bilingual";
        return mms ? "auto" : null;
    }

    readonly Stack<string> history = new();
    public string Route { get; private set; } = "Home";
    public bool CanBack => history.Count > 0;
    public void Visit(string route)
    {
        if (route == Route) return;
        history.Push(Route);
        Route = route;
    }
    public string Back() => Route = history.TryPop(out var previous) ? previous : "Home";
    public Item? Selected { get; private set; }
    public TakeContext? ExportContext { get; private set; }
    int revision;
    public int Select(Item? item)
    {
        Selected = item;
        ExportContext = null;
        OnPropertyChanged(nameof(Selected));
        OnPropertyChanged(nameof(ExportContext));
        return ++revision;
    }
    public void RejectSelection(int request)
    {
        if (revision == request) Select(null);
    }
    public bool CompleteSelection(int request, double seconds, string settings)
    {
        if (request != revision || Selected == null) return false;
        ExportContext = TakeContext.From(Selected, seconds, settings);
        OnPropertyChanged(nameof(ExportContext));
        return true;
    }
    public static bool ConfirmCancellation(CancellationTokenSource? requested, CancellationTokenSource? active, bool confirmed)
    {
        if (!confirmed || requested == null || requested != active || requested.IsCancellationRequested) return false;
        requested.Cancel();
        return true;
    }
    public static bool SameScript(Item a, Item b) =>
        a.Script.ReplaceLineEndings() == b.Script.ReplaceLineEndings();
    // Keep the desktop language check aligned with bangla_text.TEMPERATURE.
    // Only the letter in an explicit temperature scale is language neutral.
    static readonly System.Text.RegularExpressions.Regex TemperatureScale = new(
        @"(?<![\wঀ-৿৳#+/-])(?<!\d[.,:])[+-]?\d{1,4}(?:\.\d{1,3})?[ \t]{0,4}°[ \t]{0,2}[CF](?![\wঀ-৿%/+°-])");

    // Mirror bangla_text.paired_amount. Only skip the unit letters. The numeral
    // itself can be the only Bengali content in a short draft.
    const string MeasureWhole=@"(?:[1-9১-৯]\d{0,8}|[0০]|[1-9১-৯]\d{0,2}(?:,\d{3}){1,2}|[1-9১-৯]\d?(?:,\d{2}){1,2},\d{3})";
    const string MoneyAmount=@"[+-]?"+MeasureWhole+@"(?:\.\d{1,2})?";
    const string UnsignedMeasure=MeasureWhole+@"(?:\.\d{1,6})?";
    const string MetricAmount=@"(?:[+-]?"+UnsignedMeasure+"|"+UnsignedMeasure+@"[ \t]{0,4}–[ \t]{0,4}"+UnsignedMeasure+")";
    const string AmountStart=@"(?<!\S)(?:(?<paren>\()|(?<curly>“)|(?<single>‘)|(?<plain>"")|(?<apostrophe>'))?";
    const string AmountEnd=@"(?(paren)\))(?(curly)”)(?(single)’)(?(plain)"")(?(apostrophe)')(?=[।,!?;.:]{0,4}(?:\s|$))";
    static readonly Regex TakaCode=new(
        AmountStart+@"(?:(?<code>BDT)[ \t]{1,8}"+MoneyAmount+"|"+MoneyAmount+
        @"[ \t]{1,8}(?<code>BDT))(?:[ \t]{1,8}টাকা)?"+AmountEnd);
    static readonly Regex MetricUnit=new(
        AmountStart + MetricAmount +
        @"[ \t]{0,8}(?:(?<unit>km/h)|(?<unit>kg|km|cm|mm|ml|mL)(?:-এর?)?)" +
        AmountEnd);

    public static ScriptLanguage Detect(string text)
    {
        bool bn = false, en = false;
        var scale = text.Contains('°') ? TemperatureScale.Match(text) : null;
        var taka = text.Contains("BDT",StringComparison.Ordinal) ? TakaCode.Match(text) : null;
        var metric = text.AsSpan().IndexOfAny('k','c','m')>=0 ? MetricUnit.Match(text) : null;
        for (int i = 0; i < text.Length; i++)
        {
            if(taka is {Success:true} && i==taka.Groups["code"].Index)
            {
                i+=taka.Groups["code"].Length-1;
                taka=taka.NextMatch();
                continue;
            }
            if(metric is {Success:true} && i==metric.Groups["unit"].Index)
            {
                i+=metric.Groups["unit"].Length-1;
                metric=metric.NextMatch();
                continue;
            }
            if (scale is { Success: true } && i == scale.Index + scale.Length - 1)
            {
                scale = scale.NextMatch();
                continue;
            }
            char c = text[i];
            if (c is >= '\u0980' and <= '\u09ff') bn = true;
            else if (char.IsAsciiLetter(c)) en = true;
            else if (char.IsLetter(c)) return ScriptLanguage.Other;
        }
        return bn ? en ? ScriptLanguage.Mixed : ScriptLanguage.Bengali :
            string.IsNullOrWhiteSpace(text) ? ScriptLanguage.Empty : ScriptLanguage.English;
    }
    public static SpeechState Status(string script, string id, bool online, bool terms, bool reference,
        Func<string,bool> installed, bool busy)
    {
        var language = Detect(script);
        if (busy) return SpeechState.Working;
        if (language == ScriptLanguage.Empty) return SpeechState.Empty;
        if (!online) return SpeechState.Offline;
        if (LocalVoice.Get(id) is not { } voice) return SpeechState.ChooseVoice;
        if (!voice.Accepts(language)) return SpeechState.WrongLanguage;
        if (LocalVoice.IsPair(id) && reference) return SpeechState.ChooseVoice;
        if (!voice.Installed(installed) || reference && !installed("tone")) return SpeechState.MissingPack;
        return Workspaces.CanNarrate(id, reference, terms, installed) ? SpeechState.Ready : SpeechState.Terms;
    }
    public static string PlaybackTime(double seconds)
    {
        var ticks = (long)Math.Round(Math.Max(0,seconds)*100,MidpointRounding.AwayFromZero);
        return FormattableString.Invariant($"{ticks/6000:00}:{ticks/100%60:00}.{ticks%100:00}");
    }
    public static bool InspectorFits(double width, double height) => width >= 846 && height >= 560;
}
