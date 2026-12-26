using NAudio.Wave;
using System.Security.Cryptography;

namespace VoiceJibon;

internal static class DuplicateAudio
{
    internal sealed record Candidate(string Id,string Path,string Expected);
    internal sealed record Match(int Group,int Count);
    internal sealed record Result(Dictionary<string,Match> Matches,int Groups,int Checked,int Skipped);

    internal static Candidate[] Collect(IEnumerable<Item> items,IReadOnlyDictionary<string,string> known) =>
        items.Where(x=>x.Kind is not ("reference" or "cloned speech" or "conversion") && x.PrivatePath==null &&
            Guid.TryParseExact(x.Id,"N",out _)).DistinctBy(x=>x.Id)
            .Select(x=>new Candidate(x.Id,x.FileName,known.GetValueOrDefault(AudioRecovery.Key(x),""))).ToArray();

    // Compare the data chunk and sample rate. Container metadata and file names may differ.
    internal static Result Scan(Candidate[] files,CancellationToken token,IProgress<int>? progress=null)
    {
        token.ThrowIfCancellationRequested();
        var groups=new Dictionary<(int Rate,string Hash),List<string>>();
        var buffer=new byte[65536];
        using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        int skipped=0;
        for(int i=0;i<files.Length;i++)
        {
            token.ThrowIfCancellationRequested();
            var file=files[i];
            try
            {
                using var held=File.Open(file.Path,FileMode.Open,FileAccess.Read,FileShare.Read);
                using var wave=new WaveFileReader(held);
                var digest=Media.PcmIdentity(wave,hash,buffer,token);
                if(file.Expected.Length!=0 && file.Expected!=digest)
                { skipped++;continue; }
                var key=(wave.WaveFormat.SampleRate,digest);
                if(!groups.TryGetValue(key,out var copies)) groups[key]=copies=[];
                copies.Add(file.Id);
            }
            catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or InvalidDataException or
                FormatException or ArgumentException or OverflowException or NotSupportedException)
            {
                hash.GetHashAndReset();
                skipped++;
            }
            finally
            {
                if((i+1)%20==0 || i+1==files.Length) progress?.Report(i+1);
            }
        }
        token.ThrowIfCancellationRequested();
        var matches=new Dictionary<string,Match>();
        int number=0;
        foreach(var group in groups.Values.Where(g=>g.Count>1))
        {
            var info=new Match(++number,group.Count);
            foreach(var id in group) matches.Add(id,info);
        }
        return new(matches,number,files.Length-skipped,skipped);
    }
}
