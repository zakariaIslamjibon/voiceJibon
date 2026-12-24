namespace VoiceJibon;

internal sealed record SectionFile(string Title,string Source,string Digest)
{
    internal static SectionFile Resolve(Library db,Chapter row,int index)
    {
        if(!Guid.TryParseExact(row.Clip,"N",out _) || db.Items.Find(row.Clip!) is not {PrivatePath:null} item ||
            item.Script!=row.Text || item.Voice!=row.Voice || item.Kind!=(row.Profile==null?"speech":"cloned speech") ||
            db.Get(AudioRecovery.Key(item)) is not {Length:64} digest || !File.Exists(item.FileName))
            throw new IOException($"Check the recording for section {index+1}. Render it again before exporting.");
        return new(row.Title,item.FileName,digest);
    }

    internal void Verify(Media.ScanResult scan,int index)
    {
        if(scan.SampleRate!=Track.Rate || scan.PcmHash!=Digest)
            throw new IOException($"The recording for section {index+1} changed. Restore or render it again.");
    }

    internal static string Name(int index,int total,string title)
    {
        var number=(index+1).ToString("D"+Math.Max(2,total.ToString().Length),System.Globalization.CultureInfo.InvariantCulture);
        return number+" - "+TakeContext.ExportStem(title)+".wav";
    }

    internal static async Task<string> Export(string parent,string project,bool podcast,SectionFile[] files,
        CancellationToken token,Action validate,Action<int> progress)
    {
        token.ThrowIfCancellationRequested();
        if(files.Length==0) throw new IOException("Render at least one section first.");
        parent=Path.TrimEndingDirectorySeparator(Path.GetFullPath(parent));
        var library=Path.TrimEndingDirectorySeparator(Path.GetFullPath(App.Root));
        if(!Directory.Exists(parent) || parent.Equals(library,StringComparison.OrdinalIgnoreCase) ||
            parent.StartsWith(library+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
            throw new IOException("Choose a folder outside the private library.");
        var target=Path.Combine(parent,TakeContext.ExportStem(project)+(podcast?" - Turns":" - Chapters"));
        if(Path.Exists(target)) throw new IOException("The export folder already exists. Choose another folder or rename the previous export.");
        validate();
        var staging=Path.Combine(parent,".voiceJibon-"+Guid.NewGuid().ToString("N"));
        var created=new List<string>();
        Directory.CreateDirectory(staging);
        try
        {
            for(int i=0;i<files.Length;i++)
            {
                token.ThrowIfCancellationRequested();
                var file=files[i];
                using var guard=File.Open(file.Source,FileMode.Open,FileAccess.Read,FileShare.Read);
                var scan=await Task.Run(()=>Media.Scan(file.Source,token),token);
                file.Verify(scan,i);
                var path=Path.Combine(staging,Name(i,files.Length,file.Title));
                await Media.Render(file.Source,path,token,generated:"yes",strict:true,overwrite:false,expectedAudio:scan);
                created.Add(path);
                progress(i+1);
            }
            token.ThrowIfCancellationRequested();
            validate();
            token.ThrowIfCancellationRequested();
            // Rename on the same volume. A concurrent export can never be overwritten.
            Directory.Move(staging,target);
            return target;
        }
        catch
        {
            foreach(var path in created) File.Delete(path);
            Directory.Delete(staging,false);
            throw;
        }
    }
}
