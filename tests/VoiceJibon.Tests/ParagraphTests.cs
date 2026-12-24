using Xunit;

namespace VoiceJibon;

public class ParagraphTests
{
    [Fact]
    public void ProgressMatchesExactInputsAndOnlyExistingOriginalTakes()
    {
        using var file=new FileStream(Path.GetTempFileName(),FileMode.Open,FileAccess.ReadWrite,
            FileShare.Read,1,FileOptions.DeleteOnClose);
        var first=new Item { Script="সকাল।",Voice="swara",PrivatePath=file.Name };
        string[] lines=[first.Script,first.Script,"শেষ।"];
        var draft=string.Join("\r",lines);
        var checkpoint=ParagraphProgress.Open("",draft,lines,"swara",1,180,"",_=>null);
        checkpoint.Takes[0]=checkpoint.Takes[1]=first.Id;
        checkpoint.Takes[2]=Guid.NewGuid().ToString("N");
        var saved=checkpoint.Save();
        ParagraphProgress Read(string? script=null,string voice="swara",double speed=1,int pause=180,string rules="") =>
            ParagraphProgress.Open(saved,script??draft,lines,voice,speed,pause,rules,id=>id==first.Id?first:null);
        Assert.Equal(new string?[]{first.Id,null,null},Read().Takes);
        Assert.Null(Read(draft+" ").Takes[0]);
        Assert.Null(Read(voice:"swara_m").Takes[0]);
        Assert.Null(Read(speed:1.1).Takes[0]);
        Assert.Null(Read(pause:350).Takes[0]);
        Assert.Null(Read(rules:"a=b").Takes[0]);
        Assert.NotEqual(ParagraphProgress.Key("a"),ParagraphProgress.Key("b"));
        first.Kind="reference";
        Assert.Null(Read().Takes[0]);
        first.Kind="speech";
        first.Script="অন্য কথা।";
        Assert.Null(Read().Takes[0]);
        first.Script=lines[0];
        file.Dispose();
        Assert.Null(Read().Takes[0]);
    }

    [Theory]
    [InlineData("{")]
    [InlineData("null")]
    [InlineData("{}")]
    public void InvalidProgressRestartsWithoutTouchingTheLibrary(string damaged)
    {
        var state=ParagraphProgress.Open(damaged,"Text",["Text"],"en",1,0,"",_=>throw new InvalidOperationException());
        Assert.Null(Assert.Single(state.Takes));
    }
}
