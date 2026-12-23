using Microsoft.EntityFrameworkCore;
using NAudio.Wave;
using System.Text.Json;

namespace VoiceJibon;

internal record UsageRow(string Category,int Files,long Bytes,double Seconds);
internal record LocalUsage(UsageRow[] Categories,int Missing)
{
    internal int Count=>Categories.Sum(x=>x.Files);
    internal long Size=>Categories.Sum(x=>x.Bytes);
    internal double Duration=>Categories.Sum(x=>x.Seconds);
    internal static string Group(string kind)=>kind switch
    {
        "speech" or "cloned speech"=>"Speech","dub"=>"Dubbing","import"=>"Imports",
        "mix"=>"Mixes","audiobook"=>"Audiobooks","podcast"=>"Episodes","conversion"=>"Conversions",
        "effect"=>"Sound effects","edit"=>"Edited clips",_=>"Other"
    };
    internal static LocalUsage Measure(IEnumerable<Item> items,CancellationToken ct)
    {
        int missing=0;
        var rows=new Dictionary<string,UsageRow>();
        foreach(var item in items)
        {
            ct.ThrowIfCancellationRequested();
            if(item.Kind=="reference" || item.PrivatePath!=null) continue;
            var kind=Group(item.Kind);
            try
            {
                using var wave=new WaveFileReader(item.FileName);
                var old=rows.GetValueOrDefault(kind)??new(kind,0,0,0);
                rows[kind]=new(kind,old.Files+1,old.Bytes+new FileInfo(item.FileName).Length,old.Seconds+wave.TotalTime.TotalSeconds);
            }
            catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or FormatException or ArgumentException or InvalidOperationException)
            {missing++;}
        }
        return new(rows.Values.OrderByDescending(x=>x.Bytes).ToArray(),missing);
    }
    internal async Task Export(string path)
    {
        var target=Path.GetFullPath(path);
        if(!Path.GetExtension(target).Equals(".json",StringComparison.OrdinalIgnoreCase)) throw new IOException("Choose a JSON file.");
        var temp=Path.Combine(Path.GetDirectoryName(target)!,Guid.NewGuid().ToString("N")+".tmp");
        try
        {
            await File.WriteAllTextAsync(temp,JsonSerializer.Serialize(this,new JsonSerializerOptions{WriteIndented=true}));
            File.Move(temp,target,true);
        }
        finally {File.Delete(temp);}
    }
}
