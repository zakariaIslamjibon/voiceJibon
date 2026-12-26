using Xunit;

namespace VoiceJibon;

public sealed class TakeSpeedTests
{
    [Theory]
    [InlineData("1,15×",1.15)]
    [InlineData("0.85×",.85)]
    [InlineData("0٫70×",.70)]
    [InlineData("1.60×",1.6)]
    public void HistoryReadsLegacyDecimalSeparators(string text,double expected)
    {
        Assert.True(DraftOptions.TryTakeSpeed(text,out var rate));
        Assert.Equal(expected,rate);
    }

    [Theory]
    [InlineData("1,150.0×")]
    [InlineData("NaN")]
    [InlineData("2×")]
    [InlineData("1e0")]
    public void InvalidRatesDoNotBecomeMaximumSpeed(string text)
    {
        Assert.False(DraftOptions.TryTakeSpeed(text,out _));
    }

    [Fact]
    public void UseNaturalSpeedForFixedVoices()
    {
        foreach(var model in new[]{"en","swara","swara_m","bilingual"})
            Assert.Equal(.75,DraftOptions.SpeedFor(model,.75));
        foreach(var model in new[]{"bn","auto","unknown"})
            Assert.Equal(1,DraftOptions.SpeedFor(model,1.25));
        Assert.Equal(1,DraftOptions.SpeedFor("en",double.NaN));
    }
}
