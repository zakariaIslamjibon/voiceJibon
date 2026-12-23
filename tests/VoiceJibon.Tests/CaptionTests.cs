using Microsoft.EntityFrameworkCore;
using System.Text;
using Xunit;

namespace VoiceJibon;

public sealed class CaptionTests : IDisposable
{
    readonly string folder=Directory.CreateTempSubdirectory().FullName;
    string FileAt(string file)=>Path.Combine(folder,file);
    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(folder,true);
    }
    static readonly Caption[] lines=[new(.123,2.9999,"আজকে নদী।\r\nRiver & <sky> -->", "বক্তা","private-local-id"),
        new(3601.001,3603.456,"আগামীকাল ৩০°")];

    [Theory]
    [InlineData(".srt")]
    [InlineData(".vtt")]
    [InlineData(".json")]
    [InlineData(".txt")]
    public async Task CopyPreservesMixedTextTimingAndOmitsReference(string ext)
    {
        string path=FileAt("গান"+ext);
        await CaptionFiles.Export(path,lines);
        var result=File.ReadAllText(path);
        Assert.DoesNotContain("private-local-id",result);
        Assert.False(File.ReadAllBytes(path).AsSpan().StartsWith(Encoding.UTF8.Preamble));
        if(ext==".txt") {Assert.Equal("আজকে নদী।\nRiver & <sky> -->\nআগামীকাল ৩০°\n",result);return;}
        if(ext==".vtt")Assert.Contains("WEBVTT\n\n1\n00:00:00.123 --> 00:00:03.000\nআজকে নদী।\nRiver &amp; &lt;sky&gt; --&gt;",result);
        if(ext==".srt")Assert.Contains("2\n01:00:01,001 --> 01:00:03,456",result);
        var imported=CaptionFiles.Read(path);
        Assert.Equal(2,imported.Length);
        for(int j=0;j<2;j++)
        {
            Assert.Equal(lines[j].Text.ReplaceLineEndings("\n"),imported[j].Text.ReplaceLineEndings("\n"));
            Assert.Equal(lines[j].Start,imported[j].Start,3);
            Assert.Equal(lines[j].End,imported[j].End,3);
            Assert.Null(imported[j].Reference);
        }
        if(ext==".json")Assert.Equal("বক্তা",imported[0].Speaker);
    }

    [Fact]
    public async Task FailedWriteAndInvalidCuesKeepDestination()
    {
        string path=FileAt("keep.srt");
        File.WriteAllText(path,"keep");
        foreach(var c in new Caption[]{new(0,0,"bad"),new(0,.0001,"short"),new(1,2," \t"),new(0,1,"a\n\nb"),new(double.NaN,2,"bad")})
            await Assert.ThrowsAsync<IOException>(()=>CaptionFiles.Export(path,[c]));
        using(var locked=File.Open(path,FileMode.Open,FileAccess.ReadWrite,FileShare.None))
            await Assert.ThrowsAnyAsync<IOException>(()=>CaptionFiles.Export(path,lines));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>CaptionFiles.Export(path,lines,ct:new(true)));
        Assert.Equal("keep",File.ReadAllText(path));
        Assert.Single(Directory.GetFiles(folder));
        Assert.Throws<IOException>(()=>CaptionFiles.Check([]));
        Assert.Throws<IOException>(()=>CaptionFiles.Check([lines[1],lines[0]]));
        Assert.Throws<IOException>(()=>CaptionFiles.Check([lines[0],new(1,2,"conflict")],true));
    }

    [Fact]
    public void MultilingualEditUndoSeparateTranslationAndRestart()
    {
        string path=FileAt("test.db");
        using(var db=new Library(path))
        {
            db.Database.Migrate();
            db.Put("captions-id","""[{"Start":0,"End":3,"Text":"আমি ভালো আছি"}]""");
            var track=new CaptionTrack(db,"id");
            var old=new CaptionTrack(db,"id");
            track.Split(0,4);
            Assert.Equal(2,track.Rows.Length);
            Assert.Equal(track.Rows[0].End,track.Rows[1].Start);
            Assert.Throws<IOException>(()=>old.Save(lines));
            track.Merge(0);
            track.Shift(.025);
            Assert.Throws<IOException>(()=>track.Shift(-1));
            track.Undo();Assert.Equal(0,track.Rows[0].Start);
            track.Undo(true);Assert.Equal(.025,track.Rows[0].Start);
            new CaptionTrack(db,"id",true).Save([new(0,3,"Separate")]);
        }
        using var reopened=new Library(path);
        Assert.Equal("আমি\nভালো আছি",new CaptionTrack(reopened,"id").Rows[0].Text);
        Assert.Equal("Separate",new CaptionTrack(reopened,"id",true).Rows[0].Text);
    }

    [Fact]
    public void RejectMalformedFileAndExternalReferences()
    {
        var path=FileAt("captions.json");
        File.WriteAllText(path,"""[{"Start":0,"End":2,"Text":"Test","Reference":"injected"}]""");
        Assert.Null(Assert.Single(CaptionFiles.Read(path)).Reference);
        path=FileAt("bad.vtt");
        File.WriteAllText(path,"WEBVTT\n\n00:00.123 --> 00:02.345\nText\n00:04.010 --> 00:06.020\nNext");
        Assert.Throws<IOException>(()=>CaptionFiles.Read(path));
        File.WriteAllBytes(path,[0xff,0xfc]);
        Assert.Throws<DecoderFallbackException>(()=>CaptionFiles.Read(path));
    }
}
