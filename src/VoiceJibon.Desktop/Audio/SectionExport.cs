using Microsoft.UI.Xaml;
using Windows.Storage.Pickers;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    async Task ExportSections(ProductionStore store,Production project,Chapter[] rows,bool podcast,string? parent=null)
    {
        if(active!=null) throw new IOException("Wait for the current task or cancel it first.");
        var route=page;
        var files=rows.Select((row,i)=>SectionFile.Resolve(db,row,i)).ToArray();
        void Check()
        {
            if(page!=route || store.Active!=project || !store.Read(project.Key).SequenceEqual(rows) ||
                !rows.Select((row,i)=>SectionFile.Resolve(db,row,i)).SequenceEqual(files))
                throw new IOException("The project changed. Reopen it before exporting.");
        }
        if(parent==null)
        {
            var picker=new FolderPicker();
            WinRT.Interop.InitializeWithWindow.Initialize(picker,WinRT.Interop.WindowNative.GetWindowHandle(this));
            picker.FileTypeFilter.Add("*");
            var folder=await picker.PickSingleFolderAsync();
            if(folder==null) return;
            parent=folder.Path;
        }
        if(active!=null) throw new IOException("Wait for the current task or cancel it first.");
        using var ct=new CancellationTokenSource();
        active=ct;
        var label=podcast?"turns":"chapters";
        Job.Visibility=Visibility.Visible;
        Progress.IsIndeterminate=false;
        try
        {
            var folder=await TrackWork($"Export {label} · {project.Name}",entry=>
            {
                void Report(int done)
                {
                    Stage.Text=$"Exporting {label} · {done} of {files.Length}";
                    var percent=files.Length==0?0:100*done/files.Length;
                    Progress.Value=percent;
                    entry.Update(false,percent);
                    refreshTasks?.Invoke();
                }
                Report(0);
                return SectionFile.Export(parent,project.Name,podcast,files,ct.Token,Check,Report);
            });
            Say($"Saved {files.Length} WAV files in {Path.GetFileName(folder)}.");
        }
        finally
        {
            active=null;
            Progress.Value=0;
            Job.Visibility=Visibility.Collapsed;
        }
    }
}
