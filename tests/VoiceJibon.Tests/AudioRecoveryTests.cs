using NAudio.Wave;
using Xunit;

namespace VoiceJibon;

public sealed class AudioRecoveryTests : IDisposable
{
    readonly string folder=Directory.CreateTempSubdirectory("vj-backup-").FullName;
    readonly Item item=new(){Kind="import"};
    string Wave(int sample=64,int rate=22050)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(item.FileName)!);
        var path=Path.Combine(folder,Guid.NewGuid()+".wav");
        using var writer=new WaveFileWriter(path,new WaveFormat(rate,16,1));
        writer.WriteSamples(Enumerable.Repeat((short)sample,22050).ToArray(),0,22050);
        return path;
    }
    public void Dispose()
    {
        File.Delete(item.FileName);
        Directory.Delete(folder,true);
    }

    [Fact]
    public void EmphasisRequiresAnOriginalFullReadingInItsOwnProject()
    {
        var source=new Item{Script="আজ Monday।",Voice="bilingual_m"};
        var p=ScriptProject.New("Speech","Speech",source.Script,source.Voice).Attach(source.Id);
        Assert.True(AudioCrop.CanEmphasize(p,source));
        Assert.False(AudioCrop.CanEmphasize(null,source));
        Assert.False(AudioCrop.CanEmphasize(p with {Takes=[]},source));
        Assert.False(AudioCrop.CanEmphasize(p with {Script="Monday"},source));
        Assert.False(AudioCrop.CanEmphasize(p with {Options=p.Options with {Profile=source.Id}},source));
        Assert.False(AudioCrop.CanEmphasize(p,new Item{Id=source.Id,Voice=source.Voice,Script=source.Script,PrivatePath="private"}));
        source.Kind="cloned speech";
        Assert.False(AudioCrop.CanEmphasize(p,source));
    }

    [Theory]
    [InlineData(2,5000)]
    [InlineData(4,-5000)]
    [InlineData(6,5000)]
    public void EmphasisHasSmoothEdgesAndPreservesTheRestAcrossBlocks(int db,int level)
    {
        var path=Wave();
        var samples=Enumerable.Repeat((short)level,77000).ToArray();
        samples[46000]=short.MinValue;
        samples[46001]=short.MaxValue;
        samples[46002]=-31000;
        samples[46003]=31000;
        using(var writer=new WaveFileWriter(path,new WaveFormat(Track.Rate,16,1)))
            writer.WriteSamples(samples,0,samples.Length);
        var original=Media.Scan(path).PcmHash;
        var target=Path.Combine(folder,"reading.wav");
        var result=AudioCrop.Write(path,target,original,1,3,default,emphasis:db);
        Assert.Equal(samples.Length,Track.Frames(result.seconds));
        Assert.Equal(original,Media.Scan(path).PcmHash);
        using var reader=new WaveFileReader(target);
        byte[] bytes=new byte[2*samples.Length];
        reader.ReadExactly(bytes);
        var actual=System.Runtime.InteropServices.MemoryMarshal.Cast<byte,short>(bytes.AsSpan());
        Assert.True(actual[..22051].SequenceEqual(samples.AsSpan(0,22051)));
        Assert.True(actual[66149..].SequenceEqual(samples.AsSpan(66149)));
        Assert.Equal((short)Math.Round(level*Math.Pow(10,db/20d)),actual[32768]);
        Assert.Equal(actual[32767],actual[32768]);
        Assert.InRange(Math.Abs((int)actual[22150]),Math.Abs(level)+1,Math.Abs((int)actual[32768])-1);
        Assert.Equal(short.MinValue,actual[46000]);
        Assert.Equal(short.MaxValue,actual[46001]);
        Assert.InRange((int)actual[46002],-32766,-31000);
        Assert.Equal(-actual[46002],(int)actual[46003]);
    }

    [Fact]
    public void InvalidOrSilentEmphasisNeverPublishesAFile()
    {
        var source=Wave(0);
        var sha=Media.Scan(source).PcmHash;
        var target=Path.Combine(folder,"never.wav");
        foreach(var (start,end,level) in new[]{(0d,1d,2),(.1,.11,4),(.1,.8,9),(.1,.8,6)})
            Assert.Throws<IOException>(()=>AudioCrop.Write(source,target,sha,start,end,default,emphasis:level));
        Assert.Throws<IOException>(()=>AudioCrop.Write(Wave(3000),target,sha,.1,.8,default,emphasis:2));
        Assert.ThrowsAny<OperationCanceledException>(()=>AudioCrop.Write(source,target,sha,.1,.8,new(true),emphasis:2));
        Assert.False(File.Exists(target));
        Assert.Empty(Directory.GetFiles(folder,"*.partial"));
    }

    [Fact]
    public void StreamingLookupChecksEveryBlockAndRejectsBadFormats()
    {
        var path=Wave(512);
        using(var writer=new WaveFileWriter(path,new WaveFormat(Track.Rate,16,1)))
            writer.WriteSamples(new short[120000],0,120000);
        var identity=Media.Scan(path).PcmHash;
        Assert.True(Media.MatchesSpeechPcm(path,identity,default));
        Assert.True(Media.MatchesSpeechPcm(path,"",default));
        using(var stream=File.OpenWrite(path))
        {
            stream.Position=stream.Length-1;
            stream.WriteByte(127);
        }
        Assert.False(Media.MatchesSpeechPcm(path,identity,default));
        Assert.False(Media.MatchesSpeechPcm(Wave(512,16000),"",default));
        Assert.ThrowsAny<OperationCanceledException>(()=>Media.MatchesSpeechPcm(path,identity,new(true)));
        using(var stereo=new WaveFileWriter(path,new WaveFormat(Track.Rate,16,2)))
            stereo.WriteSamples(new short[1000],0,1000);
        Assert.Throws<InvalidDataException>(()=>Media.MatchesSpeechPcm(path,"",default));
    }

    [Theory]
    [InlineData("sample removed")]
    [InlineData("truncated chunk")]
    [InlineData("partial sample")]
    [InlineData("duplicate data")]
    [InlineData("byte rate")]
    [InlineData("alignment")]
    public void RefuseDamagedContainersBeforePreviewReuseOrAssembly(string damage)
    {
        var file=Wave(345);
        var bytes=File.ReadAllBytes(file);
        var offset=bytes.AsSpan().IndexOf("data"u8);
        Assert.True(offset>32);
        switch(damage)
        {
            case "sample removed": bytes=bytes[..^2]; break;
            case "truncated chunk": BitConverter.GetBytes(44102).CopyTo(bytes,offset+4);break;
            case "partial sample": BitConverter.GetBytes(44099).CopyTo(bytes,offset+4);break;
            case "duplicate data":
                bytes=[..bytes,.."data"u8,..BitConverter.GetBytes(2),1,0];
                BitConverter.GetBytes(bytes.Length-8).CopyTo(bytes,4);
                break;
            case "byte rate": BitConverter.GetBytes(22050).CopyTo(bytes,28);break;
            case "alignment": bytes[32]=4;break;
        }
        File.WriteAllBytes(file,bytes);
        Assert.Throws<InvalidDataException>(()=>Media.Scan(file));
        Assert.Throws<InvalidDataException>(()=>Media.MatchesSpeechPcm(file,"",default));
        Assert.Equal(1,DuplicateAudio.Scan([new("broken",file,"")],default).Skipped);
        var output=Path.Combine(folder,"episode.wav");
        Assert.Throws<InvalidDataException>(()=>Sequence.Assemble([new(Wave()),new(file)],output,default));
        Assert.False(File.Exists(output));
        Assert.False(File.Exists(output+".partial"));
    }

    [Fact]
    public void PreserveOddLengthPaddedMetadataAndExtendedPcm()
    {
        var file=Wave(700);
        var digest=Media.Scan(file).PcmHash;
        var pcm=File.ReadAllBytes(file);
        var offset=pcm.AsSpan().IndexOf("data"u8);
        byte[] tagged=[..pcm[..offset],.."JUNK"u8,..BitConverter.GetBytes(3),1,2,3,0,..pcm[offset..]];
        BitConverter.GetBytes(tagged.Length-8).CopyTo(tagged,4);
        File.WriteAllBytes(file,tagged);
        Assert.True(Media.MatchesSpeechPcm(file,digest,default));
        Assert.Equal(digest,Media.Scan(file).PcmHash);
        using(var writer=new WaveFileWriter(file,new WaveFormatExtensible(22050,16,1)))
            writer.WriteSamples(Enumerable.Repeat((short)700,22050).ToArray(),0,22050);
        Assert.Equal(digest,Media.Scan(file).PcmHash);
        Assert.True(Media.MatchesSpeechPcm(file,digest,default));
        var extended=File.ReadAllBytes(file);
        var subtype=extended.AsSpan().IndexOf(new Guid("00000001-0000-0010-8000-00aa00389b71").ToByteArray());
        Assert.True(subtype>32);
        extended[subtype]=3; // IEEE float is not a PCM16 recording.
        File.WriteAllBytes(file,extended);
        Assert.Throws<InvalidDataException>(()=>Media.Scan(file));
    }

    [Fact]
    public void DuplicatesCheckRateAndPcmWithoutTrustingPriorDigests()
    {
        var path=Wave(345);
        var other=Wave(694);
        var duplicate=Wave(345);
        var digest=Media.Scan(path).PcmHash;
        var damaged=Path.Combine(folder,"damaged.wav");
        File.WriteAllText(damaged,"incomplete");
        var original=File.ReadAllBytes(path);
        var check=DuplicateAudio.Scan([
            new("a",path,digest),new("b",duplicate,""),new("c",other,""),
            new("d",Wave(345,16000),""),new("e",other,digest),
            new("f",damaged,""),new("g",Path.Combine(folder,"missing.wav"),""),
            new("h",Wave(694),"")
        ],default);
        Assert.Equal(5,check.Checked);
        Assert.Equal(3,check.Skipped);
        Assert.Equal(2,check.Groups);
        Assert.Equal(4,check.Matches.Count);
        Assert.Equal(check.Matches["a"],check.Matches["b"]);
        Assert.Equal(check.Matches["c"],check.Matches["h"]);
        Assert.NotEqual(check.Matches["a"],check.Matches["h"]);
        Assert.Equal(original,File.ReadAllBytes(path));
        Assert.Equal("incomplete",File.ReadAllText(damaged));
    }

    [Fact]
    public void DuplicateScanOmitsPrivateAndInvalidEntriesAndRespectsCancellation()
    {
        var normal=new Item();
        var chosen=DuplicateAudio.Collect([normal,normal,new Item{Kind="cloned speech"},new Item{Kind="reference"},
            new Item{Kind="conversion"},new Item{PrivatePath=Wave()},new Item{Id="invalid"}],
            new Dictionary<string,string>{{AudioRecovery.Key(normal),"expected"}});
        Assert.Equal(normal.Id,Assert.Single(chosen).Id);
        Assert.Equal("expected",chosen[0].Expected);
        Assert.Empty(DuplicateAudio.Scan([],default).Matches);
        Assert.ThrowsAny<OperationCanceledException>(()=>DuplicateAudio.Scan(chosen,new(true)));
    }

    [Fact]
    public void PassageRequiresFullProjectTextOriginalVoiceAndLinkedTakes()
    {
        var a=new Item{Voice="swara",Script="আমাদের গ্রামে একটি নদী আছে।"};
        var b=new Item{Voice="swara",Script="একটি নদী"};
        var p=ScriptProject.New("River","Speech",a.Script,a.Voice).Attach(a.Id).Attach(b.Id);
        Assert.True(PassageInsert.Eligible(p,a,b));
        Assert.False(PassageInsert.Eligible(null,a,b));
        Assert.False(PassageInsert.Eligible(p with {Takes=[a.Id]},a,b));
        Assert.False(PassageInsert.Eligible(p with {Takes=[b.Id]},a,b));
        Assert.False(PassageInsert.Eligible(p with {Script=a.Script+"!"},a,b));
        Assert.False(PassageInsert.Eligible(p with {Options=p.Options with {Profile=b.Id}},a,b));
        Assert.False(PassageInsert.Eligible(p,b,a));
        b.Kind="cloned speech";
        Assert.False(PassageInsert.Eligible(p,a,b));
        b.Kind="speech";
        b.Voice="swara_m";
        Assert.False(PassageInsert.Eligible(p,a,b));
        b.Voice="swara";
        b.Script="এক নদী";
        Assert.False(PassageInsert.Eligible(p,a,b));
        b.Script=a.Script;
        Assert.False(PassageInsert.Eligible(p,a,b));
    }

    [Theory]
    [InlineData(false,0)]
    [InlineData(true,0)]
    [InlineData(true,47)]
    [InlineData(false,13100)]
    [InlineData(true,13100)]
    public void ReplacementPreservesTimeAndSamplesAcrossBlocks(bool blend,int padding)
    {
        var source=Path.Combine(folder,"original.wav");
        using(var writer=new WaveFileWriter(source,new WaveFormat(22050,16,1)))
            writer.WriteSamples(Enumerable.Repeat((short)11000,81000).ToArray(),0,81000);
        var clip=Wave(-22000);
        var original=Media.Scan(source);
        var hash=Media.Scan(clip).PcmHash;
        var result=Path.Combine(folder,"combined.wav");
        const int first=32745;
        int stop=first+22050+padding;
        var output=AudioCrop.Write(source,result,original.PcmHash,first/22050d,stop/22050d,default,new(clip,hash,blend));
        Assert.Equal(81000,Track.Frames(output.seconds));
        using var wav=new WaveFileReader(result);
        var bytes=new byte[81000*2];
        wav.ReadExactly(bytes);
        for(int frame=0;frame<81000;frame++)
        {
            double expected=11000;
            if(frame>=first && frame<stop)
            {
                var i=frame-first;
                expected=i<22050?-22000:0;
                if(blend)
                {
                    var originalWeight=Math.Max(0,110-Math.Min(i,stop-1-frame));
                    var retakeWeight=Math.Clamp(Math.Min(i,22049-i),0,110);
                    expected=100*originalWeight-200*retakeWeight;
                }
            }
            if(BitConverter.ToInt16(bytes,frame*2)!=(short)expected)
                Assert.Fail($"Unexpected replacement at sample {frame}.");
        }
        Assert.Equal(original.PcmHash,Media.Scan(source).PcmHash);
        Assert.Equal(hash,Media.Scan(clip).PcmHash);
    }

    [Fact]
    public void InvalidRetakeOrSelectionLeavesBothOriginalsAndNoOutput()
    {
        var full=Wave(1500);
        var clip=Path.Combine(folder,"part.wav");
        using(var writer=new WaveFileWriter(clip,new WaveFormat(22050,16,1)))
            writer.WriteSamples(Enumerable.Repeat((short)-700,5000).ToArray(),0,5000);
        var hash=Media.Scan(full).PcmHash;
        var retake=new PassageInsert(clip,Media.Scan(clip).PcmHash,true);
        var target=Path.Combine(folder,"result.wav");
        Assert.Throws<IOException>(()=>AudioCrop.Write(full,target,hash,0,1,default,retake));
        Assert.Throws<IOException>(()=>AudioCrop.Write(full,target,hash,.3,.4,default,retake));
        Assert.Throws<IOException>(()=>AudioCrop.Write(full,target,hash,.3,.6,default,retake with {Hash=hash}));
        Assert.Throws<IOException>(()=>AudioCrop.Write(full,target,retake.Hash,.3,.6,default,retake));
        Assert.Throws<IOException>(()=>AudioCrop.Write(full,target,hash,.3,.6,default,retake with {Path=Wave(44,16000)}));
        Assert.ThrowsAny<OperationCanceledException>(()=>AudioCrop.Write(full,target,hash,.3,.6,new(true),retake));
        Assert.False(File.Exists(target));
        Assert.Empty(Directory.GetFiles(folder,"*.partial"));
        Assert.Equal(hash,Media.Scan(full).PcmHash);
        Assert.Equal(retake.Hash,Media.Scan(clip).PcmHash);
    }

    [Fact]
    public void CropPreservesExactSamplesAcrossReadBlocksAndRoundedEnds()
    {
        var path=Path.Combine(folder,"long.wav");
        short[] samples=Enumerable.Range(0,76003).Select(n=>(short)(n%60001-30000)).ToArray();
        using(var output=new WaveFileWriter(path,new WaveFormat(22050,16,1)))
            output.WriteSamples(samples,0,samples.Length);
        var original=Media.Scan(path);
        foreach(var (left,right) in new[]{(0,1),(32767,65538),(75000,samples.Length),(0,samples.Length)})
        {
            var dest=Path.Combine(folder,Guid.NewGuid()+".wav");
            var start=left/22050d;
            var stop=right==samples.Length?Math.Round(original.seconds,3):right/22050d;
            var result=AudioCrop.Write(path,dest,original.PcmHash,start,stop,default);
            using var wave=new WaveFileReader(dest);
            var actual=new byte[wave.Length];
            wave.ReadExactly(actual);
            var expected=new byte[actual.Length];
            Buffer.BlockCopy(samples,left*2,expected,0,(right-left)*2);
            Assert.Equal((right-left)*2,actual.Length);
            Assert.Equal(expected,actual);
            Assert.Equal(right-left,Track.Frames(result.seconds));
        }
        Assert.Equal(original.PcmHash,Media.Scan(path).PcmHash);
    }

    [Fact]
    public void CropRejectsChangedOrInvalidAudioAndLeavesNoPartialFile()
    {
        var input=Wave(340);
        var other=Wave(502);
        var correct=Media.Scan(input).PcmHash;
        var target=Path.Combine(folder,"selection.wav");
        Assert.Throws<IOException>(()=>AudioCrop.Write(other,target,correct,.1,.7,default));
        Assert.Throws<IOException>(()=>AudioCrop.Write(input,target,correct,double.NaN,.7,default));
        Assert.Throws<IOException>(()=>AudioCrop.Write(input,target,correct,.8,.7,default));
        Assert.Throws<IOException>(()=>AudioCrop.Write(input,target,correct,.1,2,default));
        Assert.Throws<IOException>(()=>AudioCrop.Write(input,target,correct,-1,.2,default));
        Assert.ThrowsAny<OperationCanceledException>(()=>AudioCrop.Write(input,target,correct,.1,.2,new(true)));
        Assert.False(File.Exists(target));
        File.WriteAllText(target,"Previous");
        Assert.Throws<IOException>(()=>AudioCrop.Write(input,target,correct,.1,.2,default));
        Assert.Equal("Previous",File.ReadAllText(target));
        Assert.Empty(Directory.GetFiles(folder,"*.partial"));
    }
    [Fact]
    public async Task SectionFolderPreservesNamesOrderAndPreviousCopies()
    {
        var first=Wave(121);
        var second=Wave(76);
        var a=new SectionFile("বার্তা: ১",first,Media.Scan(first).PcmHash);
        var b=new SectionFile("বার্তা: ১",second,Media.Scan(second).PcmHash);
        var counts=new List<int>();
        int checks=0;
        var saved=await SectionFile.Export(folder,"../Story",false,[b,a],default,()=>checks++,counts.Add);
        Assert.Equal(2,checks);
        Assert.Equal([1,2],counts);
        Assert.Equal(folder,Path.GetDirectoryName(saved));
        Assert.Equal(b.Digest,Media.Scan(Path.Combine(saved,"01 - বার্তা- ১.wav")).PcmHash);
        Assert.Equal(a.Digest,Media.Scan(Path.Combine(saved,"02 - বার্তা- ১.wav")).PcmHash);
        Assert.Equal("002 - _CON.wav",SectionFile.Name(1,101,"CON"));
        Assert.Equal("01 - voiceJibon.wav",SectionFile.Name(0,1,"..."));
        await Assert.ThrowsAsync<IOException>(()=>SectionFile.Export(folder,"../Story",false,[a,b],default,()=>{},_=>{}));
        Assert.Equal(b.Digest,Media.Scan(Path.Combine(saved,"01 - বার্তা- ১.wav")).PcmHash);
        Assert.Single(Directory.GetDirectories(folder));
    }

    [Theory]
    [InlineData("cancel")]
    [InlineData("switch")]
    [InlineData("replace")]
    [InlineData("conflict")]
    public async Task PartialSectionExportsNeverReplaceAnotherFolder(string cause)
    {
        var original=Wave(89);
        var a=new SectionFile("Host",original,Media.Scan(original).PcmHash);
        var b=cause=="replace"?a with{Source=Wave(33)}:a;
        var final=Path.Combine(folder,"Show - Turns");
        using var cancel=new CancellationTokenSource();
        int copied=0;
        void Check()
        {
            if(cause=="switch" && copied>0) throw new IOException("Project changed.");
        }
        void Report(int n)
        {
            copied=n;
            if(cause=="cancel") cancel.Cancel();
            if(cause=="conflict" && n==1)
            {
                Directory.CreateDirectory(final);
                File.WriteAllText(Path.Combine(final,"prior.txt"),"Original");
            }
        }
        Task Export()=>SectionFile.Export(folder,"Show",true,[a,b],cancel.Token,Check,Report);
        if(cause=="cancel") await Assert.ThrowsAnyAsync<OperationCanceledException>(Export);
        else await Assert.ThrowsAnyAsync<IOException>(Export);
        Assert.Equal(cause is "cancel" or "replace"?1:2,copied);
        if(cause=="conflict")
        {
            Assert.Equal("Original",File.ReadAllText(Path.Combine(final,"prior.txt")));
            Assert.Single(Directory.GetFileSystemEntries(final));
            Assert.Single(Directory.GetDirectories(folder));
        }
        else Assert.Empty(Directory.GetDirectories(folder));
        Assert.Equal(a.Digest,Media.Scan(original).PcmHash);
    }

    [Fact]
    public async Task SectionExportRequiresLinkedSpeechOutsideTheLibrary()
    {
        var source=Wave();
        var a=new SectionFile("Host",source,Media.Scan(source).PcmHash);
        await Assert.ThrowsAsync<IOException>(()=>SectionFile.Export(App.Root,"Episode",true,[a],default,()=>{},_=>{}));
        await Assert.ThrowsAsync<IOException>(()=>SectionFile.Export(folder,"Episode",true,[],default,()=>{},_=>{}));
    }

    [Fact]
    public async Task AVerifiedExportRejectsUnsupportedExtensionsBeforeEncoding()
    {
        var source=Wave();
        var target=Path.Combine(folder,"take.aac");
        await Assert.ThrowsAsync<IOException>(()=>Media.Render(source,target,default,expectedAudio:Media.Scan(source)));
        Assert.False(File.Exists(target));
        Assert.Contains("ALAC",Media.FormatHint("m4a"));
        Assert.Contains("PCM",Media.FormatHint("aiff"));
        Assert.All(Media.ExportFormats,ext=>Assert.NotEmpty(Media.FormatHint(ext)));
    }

    [Fact]
    public async Task ExportVerifiesSamplesBeforeReplacingDestination()
    {
        var original=Wave(126);
        var other=Wave(64);
        var target=Wave(22);
        var previous=File.ReadAllBytes(target);
        var expected=Media.Scan(original);
        var committed=false;
        await Assert.ThrowsAsync<IOException>(()=>Media.Render(other,target,default,
            beforeCommit:()=>committed=true,expectedAudio:expected));
        Assert.False(committed);
        Assert.Equal(previous,File.ReadAllBytes(target));
        Assert.Equal(3,Directory.GetFiles(folder).Length);
        await Media.Render(original,target,default,generated:"yes",expectedAudio:expected);
        var result=Media.Scan(target);
        Assert.Equal(22050,result.SampleRate);
        Assert.Equal(expected.PcmHash,result.PcmHash);
    }
    [Theory]
    [InlineData(".aiff")]
    [InlineData(".m4a")]
    [InlineData(".flac")]
    [InlineData(".mp3")]
    [InlineData(".ogg")]
    public async Task EncodedExportRequiresMatchingSelectionAndFullDecode(string extension)
    {
        var original=Wave(126);
        var other=Wave(64);
        var target=Path.Combine(folder,"take"+extension);
        var expected=Media.Scan(original);
        await Media.Render(original,target,default,expectedAudio:expected);
        var saved=File.ReadAllBytes(target);
        if(extension==".mp3")
        {
            Assert.Contains("128 kbps",Media.FormatHint("mp3"));
            Assert.True(saved.Length>=expected.seconds*16000);
        }
        if(extension==".ogg") Assert.Contains("Quality 6",Media.FormatHint("ogg"));
        await Assert.ThrowsAsync<IOException>(()=>Media.Render(other,target,default,expectedAudio:expected));
        Assert.Equal(saved,File.ReadAllBytes(target));
        Assert.Equal(3,Directory.GetFiles(folder).Length);
        await Assert.ThrowsAsync<IOException>(()=>Media.VerifyEncoded(target,expected with {seconds=3},default));
        if(extension is ".flac" or ".aiff" or ".m4a")
            await Assert.ThrowsAsync<IOException>(()=>Media.VerifyEncoded(target,Media.Scan(other),default));
        using var cancelled=new CancellationTokenSource();
        cancelled.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>Media.VerifyEncoded(target,expected,cancelled.Token));
        File.WriteAllBytes(target,saved[..(saved.Length/2)]);
        await Assert.ThrowsAsync<IOException>(()=>Media.VerifyEncoded(target,expected,default));
    }

    [Theory]
    [InlineData(".wav")]
    [InlineData(".aiff")]
    [InlineData(".m4a")]
    [InlineData(".flac")]
    [InlineData(".mp3")]
    [InlineData(".ogg")]
    public async Task LockedOrCancelledExportPreservesExistingFile(string ext)
    {
        var source=Wave(512);
        var target=Path.Combine(folder,"older"+ext);
        var original=new byte[]{1,5,7,9};
        await File.WriteAllBytesAsync(target,original);
        var expected=Media.Scan(source);
        using(var locked=File.Open(target,FileMode.Open,FileAccess.Read,FileShare.Read))
            await Assert.ThrowsAnyAsync<IOException>(()=>Media.Render(source,target,default,expectedAudio:expected));
        Assert.Equal(original,File.ReadAllBytes(target));
        using var abort=new CancellationTokenSource();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>Media.Render(source,target,abort.Token,
            beforeCommit:abort.Cancel,expectedAudio:expected));
        Assert.Equal(original,File.ReadAllBytes(target));
        Assert.Equal(2,Directory.GetFiles(folder).Length);
    }

    [Fact]
    public async Task MatchingSamplesRestoreTheSameIdWithoutChangingBackup()
    {
        item.Kind="speech";
        var file=Wave();
        var before=File.ReadAllBytes(file);
        var hash=Media.Scan(file).PcmHash;
        using var copy=await AudioRecovery.Prepare(item,file,hash,true,default);
        File.WriteAllBytes(file,[1,2,3]);
        copy.Restore(hash,true);
        Assert.Equal(before,File.ReadAllBytes(item.FileName));
        Assert.Equal(3,new FileInfo(file).Length);
    }
    [Fact]
    public async Task DiscardOrConcurrentChangeDoesNotOverwrite()
    {
        var file=Wave();
        using(var copy=await AudioRecovery.Prepare(item,file,"",false,default))
            Assert.Throws<IOException>(()=>copy.Restore("",true));
        Assert.False(File.Exists(item.FileName));
        using var candidate=await AudioRecovery.Prepare(item,file,"",false,default);
        File.WriteAllText(item.FileName,"other");
        Assert.Throws<IOException>(()=>candidate.Restore("",false));
        Assert.Equal("other",File.ReadAllText(item.FileName));
    }
    [Fact]
    public async Task WrongFormatShortReadMismatchAndCancellationFailClosed()
    {
        var file=Wave();
        var hash=Media.Scan(file).PcmHash;
        await Assert.ThrowsAsync<IOException>(()=>AudioRecovery.Prepare(item,Wave(33),hash,true,default));
        await Assert.ThrowsAsync<IOException>(()=>AudioRecovery.Prepare(item,Wave(rate:16000),"",false,default));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>AudioRecovery.Prepare(item,file,hash,true,new(true)));
        using(var stream=File.OpenWrite(file)) stream.SetLength(3000);
        await Assert.ThrowsAsync<IOException>(()=>AudioRecovery.Prepare(item,file,"",false,default));
        Assert.False(File.Exists(item.FileName));
    }
    [Theory]
    [InlineData("reference",false,"known")]
    [InlineData("speech",false,"")]
    [InlineData("import",true,"")]
    public async Task ProtectsPrivateAndUnverifiableLinkedOrGeneratedAudio(string kind,bool linked,string expected)
    {
        item.Kind=kind;
        await Assert.ThrowsAsync<IOException>(()=>AudioRecovery.Prepare(item,Wave(),expected,linked,default));
    }
    [Fact]
    public async Task InternalSourceCannotBeUsedAsBackup()
    {
        var other=new Item{Kind="reference"};
        File.Copy(Wave(),other.FileName);
        try { await Assert.ThrowsAsync<IOException>(()=>AudioRecovery.Prepare(item,other.FileName,"",false,default)); }
        finally {File.Delete(other.FileName);}
    }
}
