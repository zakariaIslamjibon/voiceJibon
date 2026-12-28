using System.Text.Json;
using Xunit;

namespace VoiceJibon;

public class PhraseReadingTests
{
    const string Mapping="coffee shop=কফি শপ\nsmall cup=স্মল কাপ";

    [Theory]
    [InlineData("bilingual",true)]
    [InlineData("bilingual_m",true)]
    [InlineData("swara",false)]
    [InlineData("auto",false)]
    [InlineData("en",false)]
    public void PairRequiresDifferentReadingsForAnOriginalMixedVoice(string voice,bool available)
    {
        const string draft="আজ coffee shop থেকে small cup নিয়ে আসুন।";
        var options=DraftOptions.Load("") with {BengaliPhraseRules=Mapping};
        var reading=options.ReadText(draft,"");
        Assert.Equal(available,PhraseReadings.CanCompare(voice,options,draft,reading));
        Assert.False(PhraseReadings.CanCompare(voice,options with {Profile="private"},draft,reading));
        Assert.False(PhraseReadings.CanCompare(voice,options with {BengaliPhraseRules=null},draft,reading));
        Assert.False(PhraseReadings.CanCompare(voice,options,draft,draft));
        Assert.False(PhraseReadings.CanCompare(voice,options,draft,""));
    }

    [Fact]
    public void OriginalProjectOnlyAndOldDraftRoundTrip()
    {
        const string text="আজ coffee shop থেকে small cup নিয়ে আসুন।";
        var plain=DraftOptions.Load("");
        var local=plain with {BengaliPhraseRules=Mapping};
        Assert.Equal(text,plain.ReadText(text,""));
        Assert.Equal("আজ কফি শপ থেকে স্মল কাপ নিয়ে আসুন।",local.ReadText(text,""));
        Assert.Equal(ScriptLanguage.Bengali,local.SpokenLanguage(text,""));
        Assert.Equal("আজ দোকান থেকে স্মল কাপ নিয়ে আসুন।",local.ReadText(text,"coffee shop=দোকান"));
        Assert.Equal(text,(local with {Profile="ref"}).ReadText(text,""));
        Assert.Equal(plain.RulesKey(""),(local with {Profile="ref"}).RulesKey(""));
        Assert.NotEqual(plain.ParagraphRulesKey(text,""),local.ParagraphRulesKey(text,""));
        Assert.Equal(local,DraftOptions.Load(JsonSerializer.Serialize(local)));
        Assert.DoesNotContain("BengaliPhraseRules",JsonSerializer.Serialize(plain));
        Assert.Equal(Mapping,PhraseReadings.Save(PhraseReadings.Parse(Mapping)));
        Assert.Null(PhraseReadings.Save([]));
    }

    [Theory]
    [InlineData("আজ Coffee Shop খোলা।")]
    [InlineData("আমি coffee shop online খুঁজছি।")]
    [InlineData("আজ coffee shop-এ যাব।")]
    [InlineData("আজ coffee\nshop খোলা।")]
    [InlineData("আজ coffee shop\rথেকে ফিরব।")]
    [InlineData("আজ coffee shop2 থেকে ফিরব।")]
    [InlineData("আজ coffee shop, তারপর ফিরব।")]
    [InlineData("বলুন। The coffee shop is open. আজ।")]
    [InlineData("ওই coffee_shop বন্ধ।")]
    [InlineData("আজ please wait বলুন। আজ science fair শুরু হবে।")]
    public void KeepsUnmatchedTextExactly(string text) =>
        Assert.Equal(text,PhraseReadings.Apply(text,Mapping));

    [Fact]
    public void EmbeddedPhrasesShareBoundariesWithoutCrossingLines()
    {
        const string input="এই  coffee\tshop থেকে small cup নিন।\rআগে coffee shop দেখুন।";
        Assert.Equal(new[]{"coffee shop","small cup"},PhraseReadings.Find(input));
        Assert.Equal("এই  কফি শপ থেকে স্মল কাপ নিন।\rআগে কফি শপ দেখুন।",PhraseReadings.Apply(input,Mapping));
        Assert.Equal("আজ নতুন কিছু এসেছে।",PhraseReadings.Apply("আজ one two three four এসেছে।","one two three four=নতুন কিছু"));
        Assert.Equal("একটি সাদা কাপ আছে।",PhraseReadings.Apply("একটি new small cup আছে।","new small cup=সাদা কাপ"));
    }

    [Theory]
    [InlineData("coffee shop=wrong")]
    [InlineData("coffee shop=ি")]
    [InlineData("coffee shop=কফি  শপ")]
    [InlineData("coffee shop=কফি শপ\ncoffee shop=দোকান")]
    [InlineData("coffee shop=কফি শপ\nnew=দোকান")]
    [InlineData("coffee shop=কফি শপ\nnot a valid rule")]
    public void DamagedRulesAreIgnoredTogether(string rules)
    {
        const string text="ওই coffee shop দেখুন।";
        Assert.Empty(PhraseReadings.Parse(rules));
        Assert.Equal(text,PhraseReadings.Apply(text,rules));
    }
}
