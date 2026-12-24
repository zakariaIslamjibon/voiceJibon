using Microsoft.UI.Xaml;
using Windows.Storage.Pickers;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    async Task TransferScript(string label,Func<CancellationToken,Task> work)
    {
        if(active!=null) throw new IOException("Wait for the current task or cancel it first.");
        using var ct=new CancellationTokenSource();
        active=ct;
        Stage.Text=label;
        Progress.IsIndeterminate=true;
        Job.Visibility=Visibility.Visible;
        try
        {
            await TrackWork(label,async entry=>{
                entry.Update(false,null);
                await work(ct.Token);
                return true;
            });
        }
        finally { Job.Visibility=Visibility.Collapsed;Progress.IsIndeterminate=false;active=null; }
    }

    async Task BackUpScript(ScriptProject project,string? folder=null)
    {
        if(active!=null) throw new IOException("Finish the current task first.");
        var copy=ScriptBackup.Capture(db,project.Id);
        await SaveBackup(copy,project.Name,"script",folder);
    }

    async Task SaveBackup(ScriptBackup copy,string title,string kind,string? folder=null)
    {
        var action="Back up "+kind;
        if(folder==null)
        {
            if(!await Confirm(action,Col(
                Label(title,17,true),
                Label("This unencrypted file includes your text, voice settings and linked recordings. Choose a private folder."),
                Label("Models, captions, private voices and other projects stay here.",14,false,true)),"Choose folder")) return;
            var picker=new FolderPicker();
            WinRT.Interop.InitializeWithWindow.Initialize(picker,WinRT.Interop.WindowNative.GetWindowHandle(this));
            picker.FileTypeFilter.Add("*");
            var location=await picker.PickSingleFolderAsync();
            if(location==null) return;
            folder=location.Path;
        }
        if(string.IsNullOrEmpty(folder)) throw new IOException("Choose an available local folder.");
        var file=$"voiceJibon-{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid().ToString("N")[..6]}.vjb";
        await TransferScript(action,token=>Task.Run(()=>copy.Write(Path.Combine(folder,file),token),token));
        Say("Saved and verified "+file);
    }

    async Task RestoreProduction(string kind,string? path=null)
    {
        if(active!=null) throw new IOException("Finish the current task first.");
        var route=page;
        var store=new ProductionStore(db,kind);
        var previous=store.Active;
        path??=await Pick(".vjb");
        if(path==null) return;
        Production? restored=null;
        await TransferScript(kind=="book"?"Restore book":"Restore episode",async token=>{
            using var copy=await Task.Run(()=>ScriptBackup.Read(path,token,kind),token);
            restored=copy.CommitProduction(db,token);
        });
        if(page==route && store.Active==previous)
        {
            store.Open(restored!.Key);
            Go(page);
        }
        Say("Restored a separate project · "+restored!.Name);
    }

    async Task RestoreScript(string? path=null)
    {
        if(active!=null) throw new IOException("Finish the current task first.");
        path??=await Pick(".vjb");
        if(path==null) return;
        ScriptProject? restored=null;
        await TransferScript("Restore script",async token=>{
            using var copy=await Task.Run(()=>ScriptBackup.Read(path,token),token);
            token.ThrowIfCancellationRequested();
            restored=copy.Commit(db,token);
        });
        if(page=="Projects")
        {
            projectsView.Query=projectsView.Type=projectsView.Collection="";
            projectsView.Order=0;
            Go(page);
        }
        Say("Restored a separate project · "+restored!.Name);
    }
}
