using Microsoft.EntityFrameworkCore;
using System.Text;
using Xunit;

namespace VoiceJibon;

public sealed class CaptionTests : IDisposable
{
    readonly string folder=Directory.CreateTempSubdirectory().FullName;
    string FileAt(string file)=>Path.Combine(folder,file);
    [Fact]
    [Trait("Mode","LocalPdf")]
    public async Task PdfUsesOnlyLocalWindowsWriterAndPaginatesWhenEnabled()
    {
        var path=FileAt("cues.pdf");
        await Assert.ThrowsAsync<IOException>(()=>CaptionFiles.Export(path,[]));
        Assert.False(File.Exists(path));
        if(Environment.GetEnvironmentVariable("VJ_TEST_LOCAL_PDF")!="1")return;
        Assert.True(TranscriptPdf.Available);
        var cues=Enumerable.Range(0,34).Select(i=>new Caption(i,i+.75,"নদীর ধারে সকাল। Next stop, Sylhet & Dhaka.\nSecond line.","Host","local-reference")).ToArray();
        await CaptionFiles.Export(path,cues,true);
        using var bytes=File.OpenRead(path);
        using var stream=bytes.AsRandomAccessStream();
        var doc=await Windows.Data.Pdf.PdfDocument.LoadFromStreamAsync(stream);
        Assert.InRange(doc.PageCount,2u,8u);
        using var page=doc.GetPage(0);
        using var image=new Windows.Storage.Streams.InMemoryRandomAccessStream();
        await page.RenderToStreamAsync(image);
        Assert.True(image.Size>1000);
    }
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ReadableDocumentsPreserveBengaliAndOmitVoiceReferences(bool labels)
    {
        Caption[] rows=[new(.125,3.781,"নদীর ধারে & <script>\nPlease wait.","Host & guest","private-reference")];
        var htmlPath=FileAt("export.HTML");
        await CaptionFiles.Export(htmlPath,rows,labels);
        var html=await File.ReadAllTextAsync(htmlPath,Encoding.UTF8);
        Assert.Contains("নদীর ধারে &amp; &lt;script&gt;\nPlease wait.",html);
        Assert.DoesNotContain("<script>",html);
        Assert.Contains("00:00:03.781",html);
        Assert.Equal(labels,html.Contains("Host &amp; guest: "));
        Assert.DoesNotContain("private-reference",html);
        var wordPath=FileAt("captions.docx");
        await CaptionFiles.Export(wordPath,rows,labels);
        using var archive=System.IO.Compression.ZipFile.OpenRead(wordPath);
        Assert.Equal(3,archive.Entries.Count);
        foreach(var part in archive.Entries)
        {
            using var stream=part.Open();
            var document=System.Xml.Linq.XDocument.Load(stream);
            Assert.DoesNotContain("private-reference",document.ToString());
            if(part.FullName!="word/document.xml")continue;
            System.Xml.Linq.XNamespace word="http://schemas.openxmlformats.org/wordprocessingml/2006/main";
            Assert.Single(document.Descendants(word+"br"));
            var body=document.Root!.Element(word+"body")!.Value;
            Assert.Contains("নদীর ধারে & <script>",body);
            Assert.Contains("Please wait.",body);
            Assert.Contains("00:00:00.125",body);
            Assert.Equal(labels,body.Contains("Host & guest: "));
        }
        Assert.NotNull(archive.GetEntry("word/document.xml"));
        Assert.NotNull(archive.GetEntry("_rels/.rels"));
        Assert.NotNull(archive.GetEntry("[Content_Types].xml"));
    }

    [Theory]
    [InlineData("html")]
    [InlineData("docx")]
    public async Task InvalidOrCancelledDocumentLeavesOriginal(string ext)
    {
        var path=FileAt("original."+ext);
        await File.WriteAllTextAsync(path,"keep");
        await Assert.ThrowsAsync<IOException>(()=>CaptionFiles.Export(path,[new(2,1,"bad")]));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>CaptionFiles.Export(path,[new(1,2,"ok")],ct:new CancellationToken(true)));
        Assert.Equal("keep",await File.ReadAllTextAsync(path));
        Assert.Single(Directory.GetFiles(folder));
    }
    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(folder,true);
    }
    [Fact]
    public void BengaliHintsAreScopedToTheSourceAndTrackSave()
    {
        using var db=new Library(FileAt("terms.db"));
        db.Database.Migrate();
        var track=new CaptionTrack(db,"first");
        var old=track.Version;
        var key=CaptionTrack.HintKey("first");
        var terms=CaptionTrack.Hints("কোড   পিন\r\nকোড");
        Assert.Equal(new[]{"কোড","পিন"},terms);
        foreach(var invalid in new[]{"বাংলা/নদী","ডাক:৫","ক9","Word","া",new string('ক',41)})
            Assert.Throws<IOException>(()=>CaptionTrack.Hints(invalid));
        Assert.Empty(CaptionTrack.Hints(" \r\n "));
        track.Save([new(0,1,"আজ")],old,(key,string.Join(" ",terms)));
        Assert.Throws<IOException>(()=>track.Save(track.Rows,old,(key,"নদী")));
        db.ChangeTracker.Clear();
        Assert.Equal("কোড পিন",db.Get(key));
        Assert.Empty(db.Get(CaptionTrack.HintKey("second")));
        Assert.DoesNotContain("পিন",db.Get(track.TrackKey));
        track.Save(track.Rows,track.Version,(key,""));
        Assert.Empty(db.Get(key));
    }

    [Fact]
    public void SpeakerAssignmentIsAtomicReversibleAndKeepsWordTiming()
    {
        using var db=new Library(FileAt("assign.db"));
        db.Database.Migrate();
        var track=new CaptionTrack(db,"clip");
        var translated=new CaptionTrack(db,"clip",true);
        string voice=Guid.NewGuid().ToString("N");
        Caption[] rows=[new(0,1,"আবার","রিমা",voice),new(1,2,"Hello","Ben"),
            new Caption(2,3,"নদী আছে","রিমা").WithStarts([2.1,2.5],new string('a',64)),new(3,4,"Today")];
        track.Save(rows);
        translated.Save(rows);
        var original=track.Version;
        Assert.Throws<IOException>(()=>track.AssignSpeaker("",voice,original,_=>true));
        Assert.Throws<IOException>(()=>track.AssignSpeaker("রিমা",voice,original,_=>false));
        Assert.Throws<IOException>(()=>track.AssignSpeaker("রিমা",voice,"stale",_=>true));
        Assert.Equal(original,track.Version);
        track.AssignSpeaker("রিমা",voice,original,id=>id==voice);
        Assert.Equal(new string?[]{voice,null,voice,null},track.Rows.Select(r=>r.Reference));
        Assert.Equal(new double[]{2.1,2.5},track.Rows[2].Observed);
        Assert.DoesNotContain(voice,CaptionFiles.Encode(track.Rows,".json"));
        Assert.Equal(original,translated.Version);
        track.Undo();
        Assert.Equal(original,track.Version);
        track.Undo(true);
        db.ChangeTracker.Clear();
        var reopened=new CaptionTrack(db,"clip");
        Assert.Equal(track.Version,reopened.Version);
        reopened.AssignSpeaker("রিমা",null,reopened.Version,_=>false);
        Assert.All(reopened.Rows,r=>Assert.Null(r.Reference));
        Assert.Throws<IOException>(()=>track.AssignSpeaker("রিমা",null,track.Version,_=>true));
        Assert.Equal(original,new CaptionTrack(db,"clip",true).Version);
    }

    [Fact]
    public void BengaliWordStartsSurviveSpeakerLabelsAndFollowAccurateSplits()
    {
        using var db=new Library(FileAt("words.db"));
        db.Database.Migrate();
        var track=new CaptionTrack(db,"words");
        var cue=new Cue(.1,3.2,"আমাদের একটি নদী আছে।"){WordStarts=[.12,.8,1.76,2.48]};
        var fingerprint=new string('c',64);
        var first=Caption.Recognized(cue,fingerprint);
        track.Save([first]);
        var saved=new CaptionTrack(db,"words");
        Assert.Equal(4,saved.Rows[0].Observed!.Length);
        var range=saved.Rows[0].WordRange(2);
        Assert.Equal("নদী",range.Text);
        Assert.Equal(1.76,range.Start);
        Assert.Equal(2.48,range.End);
        Assert.Equal(3.2,saved.Rows[0].WordRange(3).End);
        saved.Save([saved.Rows[0] with {Speaker="Guest"}]);
        saved.Split(0,cue.Text.IndexOf("নদী",StringComparison.Ordinal));
        Assert.Equal(1.76,saved.Rows[0].End);
        Assert.Equal(1.76,saved.Rows[1].Start);
        Assert.Equal(new[]{.12,.8},saved.Rows[0].Observed);
        Assert.Equal(new[]{1.76,2.48},saved.Rows[1].Observed);
        saved.Merge(0);
        Assert.Equal(cue.WordStarts,saved.Rows[0].Observed);
        saved.Shift(.1);
        Assert.Null(saved.Rows[0].Positions);
        saved.Undo();
        Assert.NotNull(saved.Rows[0].Observed);
        saved.Save([saved.Rows[0] with{Text="একটি ভিন্ন বাক্য।"}]);
        Assert.Null(saved.Rows[0].Positions);
        Assert.Throws<IOException>(()=>saved.Rows[0].WordRange(0));
        var encoded=CaptionFiles.Encode([first],".json");
        Assert.Contains("WordStarts",encoded);
        Assert.DoesNotContain(fingerprint,encoded);
        Assert.DoesNotContain("WordStarts",CaptionFiles.Encode([new Caption(.1,2,"Plain")],".json"));
        var path=FileAt("outside.json");
        File.WriteAllText(path,System.Text.Json.JsonSerializer.Serialize(new[]{first}));
        Assert.Null(CaptionFiles.Read(path).Single().Positions);
    }

    [Fact]
    public void InvalidWordTimesLeaveTheTranscriptUsable()
    {
        var hash=new string('f',64);
        var row=new Caption(.2,2.0,"এক দুই");
        foreach(double[] times in new double[][]{[],[.2],[.2,.2],[.1,.9],[.5,2],[.8,.4],[double.NaN,.9]})
            Assert.Null(row.WithStarts(times,hash).Observed);
        Assert.Null(row.WithStarts([.4,.9],null).Observed);
        var good=row.WithStarts([.4,.9],hash);
        Assert.Null((good with {Text="এক তিন"}).Observed);
        Assert.Null((good with {End=1.9}).Observed);
        Assert.Throws<IOException>(()=>good.WordRange(2));
        Assert.Throws<IOException>(()=>good.WordRange(-1));
    }

    static readonly Caption[] lines=[new(.123,2.9999,"আজকে নদী।\r\nRiver & <sky> -->", "বক্তা","private-local-id"),
        new(3601.001,3603.456,"আগামীকাল ৩০°")];

    [Fact]
    public void VideoCaptionsKeepPlainWordsAndRejectOverlapsAndExcessDuration()
    {
        var cue=new Caption(.15,.55,"নদীর পাশে\nBeside the river","Speaker","private");
        var plain=new VideoSubtitles(false,[cue]).PlainText(22050);
        Assert.Contains(cue.Text,plain);
        Assert.DoesNotContain("private",plain);
        Assert.DoesNotContain("Speaker",plain);
        Assert.Throws<IOException>(()=>new VideoSubtitles(true,[cue,cue]).PlainText(22050));
        Assert.Throws<IOException>(()=>new VideoSubtitles(false,[cue]).PlainText(2205));
        Assert.Throws<IOException>(()=>new VideoSubtitles(false,[cue with{Text="<tag>"}]).PlainText(22050));
    }

    [Fact]
    public void EnglishOnlyMixReopensOnTheTransferredTrack()
    {
        using var db=new Library(FileAt("mix.db"));db.Database.Migrate();
        var asset=new Item{PrivatePath=FileAt("input.wav")};
        using(var w=new NAudio.Wave.WaveFileWriter(asset.FileName,new NAudio.Wave.WaveFormat(22050,1)))
            w.Write(new byte[44100],0,44100);
        var sources=new Dictionary<string,Item>{{asset.Id,asset}};
        var output=new Item{Kind="mix"};
        Track[] clips=[new(asset.Id)];
        Assert.Throws<IOException>(()=>MixCaptions.Prepare(db,output,clips,sources));
        new CaptionTrack(db,asset.Id,true).Save([new(.2,.5,"River","Host","local")]);
        db.Preferences.AddRange(MixCaptions.Prepare(db,output,clips,sources));
        db.SaveChanges();
        Assert.Equal("en",db.Get("caption-language-"+output.Id));
        Assert.Empty(new CaptionTrack(db,output.Id).Rows);
        var copied=Assert.Single(new CaptionTrack(db,output.Id,true).Rows);
        Assert.Equal("River",copied.Text);
        Assert.Null(copied.Reference);
    }

    [Fact]
    public void RebaseTrimmedCuesAcrossSplitExcludeSilencedClipsAndRemoveAssignments()
    {
        var source=new Track("a",2,Trim:.5,Length:2);
        var (left,right)=source.Split(.63,4);
        Caption[] original=[new(.2,1.5,"বাংলা\nEnglish","Narrator","private"),new(2,3,"End"),new(3,4,"Omit")];
        var second=new Track("b",2.25);
        var mapped=MixCaptions.Place([(left,4,original),(right,4,original),(second,2,[new Caption(0,1,"Other")])]);
        Assert.Equal(3,mapped.Length);
        Assert.Equal(new Caption(2,3,"বাংলা\nEnglish","Narrator"),mapped[0]);
        Assert.Equal(49612,Track.Frames(mapped[1].Start));
        Assert.Equal(71662,Track.Frames(mapped[1].End));
        Assert.Equal("Other",mapped[1].Text);
        Assert.Equal(2250,CaptionFiles.Millis(mapped[1].Start));
        Assert.Equal(new Caption(3.5,4,"End"),mapped[2]);
        Assert.Equal("private",original[0].Reference);
        Assert.Equal([second],MixCaptions.Audible([source with{Muted=true},second]));
        Assert.Equal([source with{Solo=true}],MixCaptions.Audible([source with{Solo=true},second]));
        Assert.Empty(MixCaptions.Audible([source with{Solo=true,Muted=true},second]));
        Assert.Throws<IOException>(()=>MixCaptions.Place([(source,4,[new Caption(1,2,"")])]));
        Assert.Empty(MixCaptions.Place([(source,4,[new Caption(3,4,"Outside")])]));
    }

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
    public void DubbingRejectsSampleOverlapHiddenByMillisecondDisplay()
    {
        Caption[] cues=[new(0,.5004,"ঢাকা"),new(.4996,1,"River")];
        Assert.Equal(CaptionFiles.Millis(cues[0].End),CaptionFiles.Millis(cues[1].Start));
        Assert.Equal(18,Track.Frames(cues[0].End)-Track.Frames(cues[1].Start));
        CaptionFiles.Check(cues);
        Assert.Throws<IOException>(()=>CaptionFiles.Check(cues,true));
    }

    [Fact]
    public void DubUsesExactFrameDurationsAndTrimsBeforePaddingTheLastCue()
    {
        CaptionFiles.Check([new(0,.5004,"ঢাকা"),new(.5004,1,"River")],true);
        CaptionFiles.Check([new(0,.1,"A"),new(.1,.2,"B")],true);
        CaptionFiles.Check([new(.03,.13,"A"),new(.13,.23,"B")],true);
        Assert.Throws<IOException>(()=>CaptionFiles.Check([new(0,.0996,"Short")],true));
        var cue=new Cue(1,2,"দুই");
        Assert.Equal("atempo=1,atrim=end_sample=22050,apad=whole_len=22050",
            CaptionFiles.DubFilter(cue,22049,88200,false));
        Assert.Equal("atempo=1.000045351,atrim=end_sample=22050,apad=whole_len=66150",
            CaptionFiles.DubFilter(cue,22051,88200,true));
        Assert.Equal("atempo=1,atrim=end_sample=22049,apad=whole_len=22049",
            CaptionFiles.DubFilter(cue,22049,44099,true));
        Assert.Throws<IOException>(()=>CaptionFiles.DubFilter(cue,22050,22050,true));
        Assert.Throws<IOException>(()=>CaptionFiles.DubFilter(cue,2205001,88200,true));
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
