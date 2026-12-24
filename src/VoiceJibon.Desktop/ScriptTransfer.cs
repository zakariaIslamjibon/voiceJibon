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
        if(folder==null)
        {
            if(!await Confirm("Back up script",Col(
                Label(project.Name,17,true),
                Label("This unencrypted file includes your script, voice settings and linked original readings and revisions. Choose a private folder."),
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
        await TransferScript("Back up script",token=>Task.Run(()=>copy.Write(Path.Combine(folder,file),token),token));
        Say("Saved and verified "+file);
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
