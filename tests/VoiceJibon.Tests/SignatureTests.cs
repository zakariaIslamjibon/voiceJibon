using System.Text.Json;
using System.Xml.Linq;
using Xunit;

namespace VoiceJibon;

public class SignatureTests
{
    [Fact]
    public void TheShortSelectionOwnsEveryExportFieldEvenAfterALateScan()
    {
        var state = new SignatureSession();
        state.Visit("Create speech");
        var longTake = new Item { Title="Full take", Script="One. Two.", Voice="swara" };
        var shortTake = new Item { Title="Short take", Script="One.", Voice="en" };
        var full = state.Select(longTake);
        Assert.True(state.CompleteSelection(full,4.46,"full"));
        var selected = state.Select(shortTake);
        Assert.Null(state.ExportContext);
        Assert.True(state.CompleteSelection(selected,1.9331,"short"));
        Assert.False(state.CompleteSelection(full,4.46,"late"));
        state.RejectSelection(full);
        var export = Assert.IsType<TakeContext>(state.ExportContext);
        Assert.Equal(shortTake.Id,export.Id);
        Assert.Equal(shortTake.FileName,export.Source);
        Assert.Equal("Short take",export.Project);
        Assert.Equal("1.93 s",export.Duration);
        Assert.Equal("One.",export.Script);
        Assert.Equal("LJ Speech",export.Voice);
        Assert.Equal("short",export.Settings);
        foreach (var suffix in new[]{"wav","flac","ogg","mp3"})
            Assert.Equal($"voiceJibon-{shortTake.Id[..8]}.{suffix}",export.SuggestedName(suffix));
        Assert.Equal("Create speech",state.Route);
        Assert.Same(shortTake,state.Selected);
        state.Select(null);
        Assert.False(state.CompleteSelection(selected,1.93,"late"));
        Assert.Null(state.ExportContext);
    }

    [Fact]
    public void NavigationIgnoresRefreshAndPreservesPreviousWorkspace()
    {
        var state = new SignatureSession();
        state.Visit("Create speech");
        state.Visit("Voice library");
        state.Visit("AI models");
        state.Visit("AI models");
        Assert.Equal("Voice library",state.Back());
        state.Visit(state.Route);
        Assert.Equal("Create speech",state.Back());
        Assert.Equal("Home",state.Back());
        Assert.False(state.CanBack);
    }

    [Fact]
    public void MixedDraftSurvivesSerializationAndShorterReplacement()
    {
        var original = new DraftOptions("নদীর আলো • Part 1",1.15,230,"ref",new(9,8,210)){ Language="Mixed" };
        var saved = DraftOptions.Load(JsonSerializer.Serialize(original));
        Assert.Equal(original,saved);
        Assert.Equal(new EditorPosition(9,3,210),saved.Position.Within(12));
        Assert.Equal(new EditorPosition(0,0,210),saved.Position.Within(0));
        Assert.Equal(1,DraftOptions.Load("{").Speed);
        var source = new Item { Script="নদী\r\nRiver" };
        Assert.True(SignatureSession.SameScript(source,new Item { Script="নদী\nRiver" }));
        Assert.False(SignatureSession.SameScript(source,new Item { Script="River" }));
    }

    [Theory]
    [InlineData("বাংলা","en","en",true,SpeechState.WrongLanguage)]
    [InlineData("বাংলা","swara","en",true,SpeechState.MissingPack)]
    [InlineData("নদী","swara_m","swara",false,SpeechState.Ready)]
    [InlineData("আজ ঢাকায় তাপমাত্রা ৩২°C।","swara","swara",false,SpeechState.Ready)]
    [InlineData("৯৮.৬ °F এবং -৫ ° C।","swara_m","swara",false,SpeechState.Ready)]
    [InlineData("৩২°C","swara","swara",false,SpeechState.Ready)]
    [InlineData("আজ 32 °C।","swara","swara",false,SpeechState.Ready)]
    [InlineData("আজ ১,২০০ kg আর ১০cm।","swara","swara",false,SpeechState.Ready)]
    [InlineData("আজ ৩–৫ km যাব।","swara","swara",false,SpeechState.Ready)]
    [InlineData("ওজন “১.৫ – ২ kg” হবে।","swara_m","swara",false,SpeechState.Ready)]
    [InlineData("গতি 60–80km/h।","swara","swara",false,SpeechState.Ready)]
    [InlineData("Drive 3–5 km.","en","en",false,SpeechState.Ready)]
    [InlineData("আজ A3–5 km","swara","swara",false,SpeechState.WrongLanguage)]
    [InlineData("আজ ৩–৫ km.txt","swara","swara",false,SpeechState.WrongLanguage)]
    [InlineData("আজ -3–5 km","swara","swara",false,SpeechState.WrongLanguage)]
    [InlineData("আজ 03–05 km","swara","swara",false,SpeechState.WrongLanguage)]
    [InlineData("চায়ের দাম BDT 25.50 আর ১,২৫০ BDT।","swara","swara",false,SpeechState.Ready)]
    [InlineData("BDT ১২৫.৫০","swara_m","swara",false,SpeechState.Ready)]
    [InlineData("দাম “BDT ২৫.৫০” বা (25.50 BDT)।","swara","swara",false,SpeechState.Ready)]
    [InlineData("‘১,২৫০ BDT’","swara_m","swara",false,SpeechState.Ready)]
    [InlineData("আজ \"BDT 25 টাকা\" আর 'BDT 45'।","swara","swara",false,SpeechState.Ready)]
    [InlineData("Total (BDT 25.50).","en","en",false,SpeechState.Ready)]
    [InlineData("দাম “BDT 25.50)","swara","swara",false,SpeechState.WrongLanguage)]
    [InlineData("দাম ((BDT 25))","swara","swara",false,SpeechState.WrongLanguage)]
    [InlineData("দাম ‘25 BDT’.csv","swara","swara",false,SpeechState.WrongLanguage)]
    [InlineData("দাম (BDT 25.50) sale","swara","swara",false,SpeechState.WrongLanguage)]
    [InlineData("Total BDT 25.50","en","en",false,SpeechState.Ready)]
    [InlineData("দাম BDT 1,20","swara","swara",false,SpeechState.WrongLanguage)]
    [InlineData("দাম ২৫ BDT.txt","swara","swara",false,SpeechState.WrongLanguage)]
    [InlineData("দাম BDT 25.500","swara","swara",false,SpeechState.WrongLanguage)]
    [InlineData("২৫০ mL","swara_m","swara",false,SpeechState.Ready)]
    [InlineData("গতি 80 km/h আর তাপ 28°C।","swara_m","swara",false,SpeechState.Ready)]
    [InlineData("5 kg-এর","swara","swara",false,SpeechState.Ready)]
    [InlineData("দূরত্ব ২km-এ আর 250 mL-এর পাত্র।","swara_m","swara",false,SpeechState.Ready)]
    [InlineData("আজ 10 km/h-এর","swara","swara",false,SpeechState.WrongLanguage)]
    [InlineData("আজ 10kg-এর.txt","swara","swara",false,SpeechState.WrongLanguage)]
    [InlineData("আজ “৫ kg” চাল নিন।","swara","swara",false,SpeechState.Ready)]
    [InlineData("‘২৫০ mL’ আর (5 kg-এর)","swara_m","swara",false,SpeechState.Ready)]
    [InlineData("‘৫ kg’","swara","swara",false,SpeechState.Ready)]
    [InlineData("গতি \"৮০ km/h\" রাখুন।","swara","swara",false,SpeechState.Ready)]
    [InlineData("আজ '৫ km' হাঁটুন।","swara","swara",false,SpeechState.Ready)]
    [InlineData("Weight (5 kg).","en","en",false,SpeechState.Ready)]
    [InlineData("আজ (5 kg).txt","swara","swara",false,SpeechState.WrongLanguage)]
    [InlineData("আজ “৫ kg) চাল","swara","swara",false,SpeechState.WrongLanguage)]
    [InlineData("আজ (5\r\nkg) চাল","swara","swara",false,SpeechState.WrongLanguage)]
    [InlineData("Length 2.5 km.","en","en",false,SpeechState.Ready)]
    [InlineData("আজ 123 km. Tomorrow.","swara","swara",false,SpeechState.WrongLanguage)]
    [InlineData("দৈর্ঘ্য 10 km/h/s","swara","swara",false,SpeechState.WrongLanguage)]
    [InlineData("আজ 1,23 kg","swara","swara",false,SpeechState.WrongLanguage)]
    [InlineData("আজ #10kg অথবা A10mm","swara","swara",false,SpeechState.WrongLanguage)]
    [InlineData("আজ 5 km.txt","swara","swara",false,SpeechState.WrongLanguage)]
    [InlineData("Today 32°C.","en","en",false,SpeechState.Ready)]
    [InlineData("নদী 32°C River","swara","swara",false,SpeechState.WrongLanguage)]
    [InlineData("আজ 32°Celsius","swara","swara",false,SpeechState.WrongLanguage)]
    [InlineData("আজ 10°C/min","swara","swara",false,SpeechState.WrongLanguage)]
    [InlineData("আজ #32°C","swara","swara",false,SpeechState.WrongLanguage)]
    [InlineData("আজ 1.2.3°F","swara","swara",false,SpeechState.WrongLanguage)]
    [InlineData("নদী River","swara","swara",true,SpeechState.WrongLanguage)]
    [InlineData("নদী River","auto","bn",true,SpeechState.MissingPack)]
    [InlineData("নদী River","auto","en bn",false,SpeechState.Terms)]
    [InlineData("নদী River","auto","en bn",true,SpeechState.Ready)]
    [InlineData("River","","en",true,SpeechState.ChooseVoice)]
    [InlineData("River","en","en",false,SpeechState.Ready)]
    public void VoiceChecksAreIndependentOfEngineHealth(string text,string id,string packs,bool terms,SpeechState expected)
    {
        Func<string,bool> has = packs.Split(' ').Contains;
        Assert.Equal(expected,SignatureSession.Status(text,id,true,terms,false,has,false));
        Assert.Equal(SpeechState.Offline,SignatureSession.Status(text,id,false,terms,false,has,false));
        Assert.Equal(SpeechState.Working,SignatureSession.Status(text,id,true,terms,false,has,true));
    }

    [Fact]
    public void FamiliarWordsAreOptInAndRespectPronunciationAndReferenceScope()
    {
        const string text="আজ আমি office থেকে বাসায় ফিরেছি।";
        var original=DraftOptions.Load("");
        var custom=original with {BengaliLoanwords=true};
        Assert.Equal(text,original.ReadText(text,""));
        Assert.Equal("আজ আমি অফিস থেকে বাসায় ফিরেছি।",custom.ReadText(text,""));
        Assert.Equal(ScriptLanguage.Bengali,custom.SpokenLanguage(text,""));
        Assert.Equal(ScriptLanguage.Mixed,original.SpokenLanguage(text,""));
        Assert.Equal("আজ আমি কর্মস্থল থেকে বাসায় ফিরেছি।",custom.ReadText(text,"office=কর্মস্থল"));
        Assert.Equal(text,(custom with {Profile="ref"}).ReadText(text,""));
        Assert.Equal("আজ আমি দপ্তর থেকে বাসায় ফিরেছি।",
            (custom with {ProjectRules="office=দপ্তর"}).ReadText(text,"office=কর্মস্থল"));
        Assert.Equal("আমি  ফোন করে\tফাইল পাঠাব।",custom.ReadText("আমি  phone করে\tfile পাঠাব।",""));
        Assert.NotEqual(original.RulesKey(""),custom.RulesKey(""));
        Assert.Equal(custom,DraftOptions.Load(System.Text.Json.JsonSerializer.Serialize(custom)));
    }

    [Theory]
    [InlineData("এই project update দেখুন।")]
    [InlineData("আজ Office থেকে OFFICE খুলেছি।")]
    [InlineData("আজ myoffice থেকে office2 লিখুন।")]
    [InlineData("আগামীকাল office@example.org বা https://office.net দেখুন।")]
    [InlineData("এখন office-এ যাব।")]
    [InlineData("আজ\roffice থেকে আসব।")]
    [InlineData("আজ office\nথেকে আসব।")]
    [InlineData("আজ ৪ office ৫ দেখুন।")]
    [InlineData("Enter the office before lunch.")]
    public void KeepEnglishPhrasesNamesLinksAndBoundaries(string text)
    {
        var custom=DraftOptions.Load("") with {BengaliLoanwords=true};
        Assert.Equal(text,custom.ReadText(text,""));
    }

    [Theory]
    [InlineData("ticket","টিকিট")]
    [InlineData("station","স্টেশন")]
    [InlineData("park","পার্ক")]
    [InlineData("class","ক্লাস")]
    [InlineData("school","স্কুল")]
    [InlineData("report","রিপোর্ট")]
    [InlineData("card","কার্ড")]
    public void AdditionalWordsRespectProjectChoiceAndRecovery(string stem,string word)
    {
        var plain=DraftOptions.Load("");
        var words=plain with {BengaliLoanwords=true};
        var forms=plain with {BengaliMixedForms=true};
        string script=$"আজ {stem} দেখেছি।";
        string inflected=$"আজ {stem}-এর কথা বলব।";
        Assert.Equal(script,plain.ReadText(script,""));
        Assert.Equal($"আজ {word} দেখেছি।",words.ReadText(script,""));
        Assert.Equal($"আজ {word}ের কথা বলব।",forms.ReadText(inflected,""));
        Assert.Equal(inflected,words.ReadText(inflected,""));
        Assert.Equal(script,forms.ReadText(script,""));
        Assert.Equal(script,(words with {Profile="private"}).ReadText(script,""));
        Assert.NotEqual(words.RulesKey(""),words.ParagraphRulesKey(script,""));
        Assert.NotEqual(forms.RulesKey(""),forms.ParagraphRulesKey(inflected,""));
        Assert.Equal(forms.RulesKey(""),forms.ParagraphRulesKey(script,""));
        Assert.Equal(words.RulesKey(""),words.ParagraphRulesKey(inflected,""));
        var local=words with {ProjectRules=stem+"=অন্য"};
        Assert.Equal("আজ অন্য দেখেছি।",local.ReadText(script,""));
        Assert.Equal(local.RulesKey(""),local.ParagraphRulesKey(script,""));
    }

    [Fact]
    public void ExpandedWordsKeepExistingParagraphsAndEnglishPhrases()
    {
        var options=DraftOptions.Load("") with {BengaliLoanwords=true,BengaliMixedForms=true};
        const string original="আজ office থেকে ফিরেছি। আজ meeting-এর পর PIN ৩৪ ৫৬ দিন।";
        Assert.Equal(options.RulesKey(""),options.ParagraphRulesKey(original,""));
        const string phrase="আগে school bus দেখুন। আজ Station থেকে ticket.com খুলুন। আজ card\rদেখান।";
        Assert.Equal(phrase,options.ReadText(phrase,""));
        Assert.Equal(options.RulesKey(""),options.ParagraphRulesKey(phrase,""));
        const string script="আজ school থেকে station-এ গিয়ে ticket কিনেছি।";
        Assert.Equal("আজ স্কুল থেকে স্টেশনে গিয়ে টিকিট কিনেছি।",options.ReadText(script,""));
        Assert.Equal(ScriptLanguage.Bengali, options.SpokenLanguage(script,""));
    }

    [Fact]
    public void MixedFormsAreIndependentScopedAndInvalidatedForRetry()
    {
        const string input="আজ office-এ meeting-এর পর PIN ৩৪ ৫৬ দিন।";
        var plain=DraftOptions.Load("");
        var enabled=plain with {BengaliMixedForms=true};
        Assert.Equal(input,plain.ReadText(input,""));
        Assert.Equal(input,(plain with {BengaliLoanwords=true}).ReadText(input,""));
        Assert.Equal("আজ অফিসে মিটিংয়ের পর পিন ৩৪ ৫৬ দিন।",enabled.ReadText(input,""));
        Assert.Equal(ScriptLanguage.Bengali,enabled.SpokenLanguage(input,""));
        Assert.Equal("আজ দপ্তরে মিটিংয়ের পর পিন ৩৪ ৫৬ দিন।",
            (enabled with {ProjectRules="office-এ=দপ্তরে"}).ReadText(input,"office-এ=কর্মস্থলে"));
        Assert.Equal(input,(enabled with {Profile="ref"}).ReadText(input,""));
        Assert.NotEqual(plain.RulesKey(""),enabled.RulesKey(""));
        Assert.Equal(plain.RulesKey(""),(enabled with {Profile="ref"}).RulesKey(""));
        Assert.Equal(enabled,DraftOptions.Load(System.Text.Json.JsonSerializer.Serialize(enabled)));
        Assert.Equal("আমি অফিস থেকে ফাইলটি নিলাম।",
            (enabled with {BengaliLoanwords=true}).ReadText("আমি office থেকে file-টি নিলাম।",""));
    }

    [Theory]
    [InlineData("OTP: 123 456 দিন।","ওটিপি: 123 456 দিন।")]
    [InlineData("এখন PIN 0123","এখন পিন 0123")]
    [InlineData("PIN: ২৩-৪৫","পিন: ২৩-৪৫")]
    [InlineData("আজ video-এর পর project-এর file-গুলোতে","আজ ভিডিওর পর প্রজেক্টের ফাইলগুলোতে")]
    [InlineData("phone-এ online-এ meeting-এ","ফোনে অনলাইনে মিটিংয়ে")]
    public void BengaliFormsUseExplicitEndingsAndCodeContext(string text,string reading) =>
        Assert.Equal(reading,PronunciationRules.BengaliMixedForms(text));

    [Theory]
    [InlineData("আজ OTP 2026-12-24, PIN 123.45 এবং OTP 123,456।")]
    [InlineData("আজ OTP 123 4567 এবং PIN 010 2345 6789 দিন।")]
    [InlineData("আজ #PIN 1234 বা A-OTP 3456।")]
    [InlineData("আজ Office-এ electronic-এ office-এবং file-টির.xls")]
    [InlineData("আগে https://site/file-টি user@office-এ।")]
    [InlineData("Your PIN is 1234. OTP: 123456 now.")]
    [InlineData("আজ OTP\r1234। PIN 1234\nদিন।")]
    public void MixedFormsKeepAmbiguousText(string text) =>
        Assert.Equal(text,PronunciationRules.BengaliMixedForms(text));

    [Fact]
    public void LibraryCompatibilityUsesTheSamePronunciationRulesAsTheEditor()
    {
        var options=DraftOptions.Load("");
        const string source="আজ VJ নদীর ধারে।";
        Assert.Equal(ScriptLanguage.Bengali,options.SpokenLanguage(source,"VJ=আমরা"));
        var scoped=options with {ProjectRules=""};
        Assert.Equal(ScriptLanguage.Mixed,scoped.SpokenLanguage(source,"VJ=আমরা"));
        scoped=scoped with {ProjectRules="VJ=ওরা"};
        Assert.Equal(ScriptLanguage.Bengali,scoped.SpokenLanguage(source,"VJ=River"));
        Assert.False(LocalVoice.Get("en")!.Accepts(scoped.SpokenLanguage(source,"")));
        Assert.True(LocalVoice.Get("swara_m")!.Accepts(scoped.SpokenLanguage(source,"")));
    }

    [Fact]
    public void SelectingAnOriginalVoiceClearsOnlyTheReferenceAndUpdatesTheLanguage()
    {
        var saved=DraftOptions.Load("") with {Profile="old",Language="Mixed",Pitch=2,Speed=1.2,
            ProjectRules="VJ=নদী",ParagraphPause=0,Position=new(8,4,9)};
        var bengali=saved.WithOriginalVoice(LocalVoice.Get("swara_m")!);
        Assert.Equal(saved with {Profile=null,Language="Bengali"},bengali);
        Assert.Equal(2,bengali.PitchFor("swara_m",null));
        var mixed=bengali.WithOriginalVoice(LocalVoice.Get("bilingual")!);
        Assert.Equal(0,mixed.PitchFor("bilingual",null));
        Assert.Equal("Mixed",mixed.Language);
        Assert.Equal(bengali,mixed.WithOriginalVoice(LocalVoice.Get("swara")!));
    }

    [Fact]
    public void GeographyIsManyToManyAndInstallationAloneNeverQualifiesASample()
    {
        var sample = new RegionalVoice("Fixture","Bengali",["Dhaka","Sylhet"],"","","","",false,"bn");
        Assert.True(sample.Matches("Dhaka","All districts","fix"));
        Assert.True(sample.Matches("Sylhet","Sylhet",""));
        Assert.False(sample.Matches("Dhaka","Sylhet",""));
        Assert.False(sample.Matches("Dhaka","Dhaka","absent"));
        Assert.False(sample.Available(_=>true));
        Assert.False((sample with {Validated=true}).Available(_=>false));
    }

    [Fact]
    public void ThemeDictionariesCoverTheSameRolesAndRespectWindowsColors()
    {
        var xaml = XDocument.Load(Path.Combine(Engine.SourceRoot!,"src","VoiceJibon.Desktop","Design.xaml"));
        XName key = XName.Get("Key","http://schemas.microsoft.com/winfx/2006/xaml");
        var themes = xaml.Root!.Elements().First().Elements().ToDictionary(x=>x.Attribute(key)!.Value,
            x=>x.Elements().ToDictionary(b=>b.Attribute(key)!.Value,b=>b.Attribute("Color")!.Value));
        Assert.Equal(themes["Light"].Keys.Order(),themes["Default"].Keys.Order());
        Assert.Equal(themes["Light"].Keys.Order(),themes["HighContrast"].Keys.Order());
        Assert.All(themes["HighContrast"].Values,v=>Assert.StartsWith("{ThemeResource SystemColor",v));
        Assert.NotEqual(themes["Light"]["Paper"],themes["Default"]["Paper"]);
    }

    [Theory]
    [InlineData(845,800,false)]
    [InlineData(846,560,true)]
    [InlineData(1200,559,false)]
    [InlineData(500,360,false)]
    public void InspectorMovesOutOfTheWay(double width, double height, bool inline) =>
        Assert.Equal(inline,SignatureSession.InspectorFits(width,height));

    [Fact]
    public void CancellationConfirmationBelongsOnlyToTheOriginalJob()
    {
        using var next = new CancellationTokenSource();
        var previous = new CancellationTokenSource();
        previous.Dispose();
        Assert.False(SignatureSession.ConfirmCancellation(previous,null,true));
        Assert.False(SignatureSession.ConfirmCancellation(previous,next,true));
        Assert.False(SignatureSession.ConfirmCancellation(next,next,false));
        Assert.False(next.IsCancellationRequested);
        Assert.True(SignatureSession.ConfirmCancellation(next,next,true));
        Assert.True(next.IsCancellationRequested);
        Assert.False(SignatureSession.ConfirmCancellation(next,next,true));
    }

    [Theory]
    [InlineData("  ... ","voiceJibon")]
    [InlineData("CON","_CON")]
    [InlineData("lpt1.v2","_lpt1.v2")]
    [InlineData(" নদী: River. ","নদী- River")]
    public void ExportPreservesSafeMultilingualNames(string input,string expected) =>
        Assert.Equal(expected,TakeContext.ExportStem(input));

    [Fact]
    public void OfflineMapMatchesTheGeographicList()
    {
        var path = Path.Combine(Engine.SourceRoot!,"src","VoiceJibon.Desktop","Divisions.json");
        var map = JsonSerializer.Deserialize<Dictionary<string,double[][][]>>(File.ReadAllText(path))!;
        Assert.Equal(8,map.Count);
        Assert.Equal(Workspaces.Divisions.Order(),map.Keys.Order());
        Assert.All(map.Values,rings =>
        {
            Assert.NotEmpty(rings);
            Assert.All(rings,ring =>
            {
                Assert.True(ring.Length>=4);
                Assert.Equal(ring[0],ring[^1]);
                Assert.All(ring,point =>
                {
                    Assert.Equal(2,point.Length);
                    Assert.InRange(point[0],0,308);
                    Assert.InRange(point[1],0,432);
                });
            });
        });
    }
}
