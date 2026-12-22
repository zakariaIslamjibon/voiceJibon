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
}
