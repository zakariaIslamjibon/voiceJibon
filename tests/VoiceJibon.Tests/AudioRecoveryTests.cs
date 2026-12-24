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
        await Assert.ThrowsAsync<IOException>(()=>Media.Render(other,target,default,expectedAudio:expected));
        Assert.Equal(saved,File.ReadAllBytes(target));
        Assert.Equal(3,Directory.GetFiles(folder).Length);
        await Assert.ThrowsAsync<IOException>(()=>Media.VerifyEncoded(target,expected with {seconds=3},default));
        if(extension==".flac")
            await Assert.ThrowsAsync<IOException>(()=>Media.VerifyEncoded(target,Media.Scan(other),default));
        using var cancelled=new CancellationTokenSource();
        cancelled.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>Media.VerifyEncoded(target,expected,cancelled.Token));
        File.WriteAllBytes(target,saved[..(saved.Length/2)]);
        await Assert.ThrowsAsync<IOException>(()=>Media.VerifyEncoded(target,expected,default));
    }

    [Theory]
    [InlineData(".wav")]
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
