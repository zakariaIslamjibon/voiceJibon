using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
namespace VoiceJibon;

public sealed partial class MainWindow
{
    const string WorkspacePage="Workspace management",UsagePage="Usage analytics",AboutPage="About voiceJibon";
    CancellationTokenSource? measuring;
    void LocalDesk()
    {
        Add(Pair(Heading(WorkspacePage),Row(Btn(UsagePage,()=>Go(UsagePage)),Btn("Settings",()=>Go("Settings")))));
        var title=new TextBox{Header="Local workspace name",Text=db.Get("local-name","Local workspace"),MaxLength=50};
        Add(Pair(title,Btn("Save name",()=>Safe(()=>{
            string name=title.Text.Trim();
            if(name.Length==0 || name.Any(char.IsControl))throw new IOException("Enter a workspace name on one line.");
            db.Put("local-name",name);
            RefreshWorkspaceLabel();Say("Workspace name saved on this PC.");return Task.CompletedTask;
        }))),Label("This Windows account owns one local library. Projects share its assets. Changing the name keeps every file in place.",14,false,true));
        foreach(var (kind,route,caption) in new[]{("book","Audiobooks","Books"),("podcast","Podcasts","Episodes"),("mix","Timeline","Mixes")})
        {
            var store=new ProductionStore(db,kind);
            var sets=store.All();
            var pick=Choice(caption,sets.Select(x=>x.Name).ToArray(),Array.IndexOf(sets,store.Active));
            Add(Pair(pick,Btn("Open "+route,()=>Safe(()=>{
                if(pick.SelectedIndex<0) throw new IOException("Select a project first.");
                store.Open(sets[pick.SelectedIndex].Key);Go(route);return Task.CompletedTask;
            }))));
        }
        Add(Rule(),Pair(SectionHint("Scripts and recordings",$"{Documents.All().Length} script projects   ·   {db.Items.Count(x=>x.Kind!="reference")} library items"),
            Row(Btn("Projects",()=>Go("Projects")),Btn("Asset library",()=>Go("Asset library")))),
            Pair(SectionHint("Private voice data","Inspect recording permissions and linked profiles in Dataset manager."),Btn("Dataset manager",()=>Go(DatasetPage))));
    }
    void RefreshWorkspaceLabel()
    {
        var title=db.Get("local-name","Local workspace");
        WorkspaceTitle.Text=title;
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(WorkspaceButton,title);
        ToolTipService.SetToolTip(WorkspaceButton,title);
    }
    async Task UsageDesk()
    {
        var source=measuring=new CancellationTokenSource();
        var ct=source.Token;
        try
        {
            var range=Choice("Items created",["All dates","Last 7 days","Last 30 days"],int.TryParse(db.Get("usage-range"),out var n)?Math.Clamp(n,0,2):0);
            var days=new[]{0,7,30}[range.SelectedIndex];
            range.SelectionChanged+=(_,_)=>{
                if(range.IsLoaded && range.SelectedIndex>=0)Safe(()=>{
                    db.Put("usage-range",range.SelectedIndex.ToString());Go(UsagePage);return Task.CompletedTask;
                });
            };
            Add(Pair(Heading(UsagePage),Btn("Refresh",()=>Go(UsagePage),"\uE72C")),
                Pair(SectionHint("Audio on this PC","Counts saved library audio, including imports. Private references, datasets and temporary takes are excluded."),range));
            var results=Col(Label("Reading local file headers…",14,false,true));
            Add(results);
            var items=db.Items.AsNoTracking().Where(i=>i.Kind!="reference");
            var after=DateTime.UtcNow.AddDays(-days);
            if(days>0)items=items.Where(i=>i.Created>=after);
            var files=items.ToArray();
            var report=await Task.Run(()=>LocalUsage.Measure(files,ct),ct);
            if(ct.IsCancellationRequested || page!=UsagePage) return;
            results.Children.Clear();
            results.Children.Add(Rule());
            results.Children.Add(Pair(Accent($"{report.Count:N0} files   ·   {Time(report.Duration)}   ·   {SizeLabel(report.Size)}",18),
                Btn("Export summary",()=>Safe(async ()=>{
                    var path=await SaveAs("voiceJibon-usage","json");
                    if(path!=null){await report.Export(path);Say("Saved aggregate counts without names or scripts.");}
                }),"\uE74E")));
            foreach(var row in report.Categories)
            {
                var meter=new ProgressBar{Minimum=0,Maximum=report.Size,Value=row.Bytes,Height=4};
                Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(meter,row.Category+" storage share");
                results.Children.Add(Pair(Col(Label(row.Category,15,true),meter),Label($"{row.Files:N0} files   ·   {Time(row.Seconds)}   ·   {SizeLabel(row.Bytes)}")));
            }
            if(report.Count==0)results.Children.Add(Label("No readable audio in this date range."));
            if(report.Missing>0)results.Children.Add(Pair(Label($"{report.Missing} files are missing or unreadable."),Btn("Asset library",()=>Go("Asset library"))));
            var entries=operations.Items;
            using var process=Process.GetCurrentProcess();
            results.Children.Add(Rule());
            results.Children.Add(Pair(SectionHint("Current session",$"{entries.Count} recent tasks   ·   {entries.Count(x=>x.State==WorkState.Completed)} completed   ·   {entries.Count(x=>x.State==WorkState.Failed)} failed"),
                Btn("Background tasks",()=>Go("Background tasks"))));
            results.Children.Add(Label($"Desktop memory now   {process.WorkingSet64/1048576d:N0} MiB   ·   Task history covers the last 50 jobs in this session.",14,false,true));
        }
        catch(OperationCanceledException) when(ct.IsCancellationRequested){}
        finally {if(measuring==source)measuring=null;source.Dispose();}
    }
    void AboutDesk()
    {
        Add(Heading(AboutPage),Accent("Your Voice. Your Freedom.",21),Label("Created by Zakaria Islam Jibon",17,true),
            Label($"Version {ReleaseFeed.Version}   ·   Windows desktop   ·   {System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture}",14,false,true),
            Rule(),SectionHint("Local processing","Your scripts and recordings are processed on this PC. Local library files can contain readable text and audio. New conditioned profiles and previews use Windows account protection."),
            Row(Btn("Privacy and storage",()=>Go("Settings")),Btn("AI models",()=>Go("AI models"))),
            Rule(),SectionHint("Source and licenses","voiceJibon source code uses AGPL-3.0-only. Individual models, datasets and third-party components have separate terms. These links open GitHub in your browser."),
            Row(Link("Source code",""),Link("License","/blob/codex/signature-native-pilot/LICENSE"),Link("Third-party notices","/blob/codex/signature-native-pilot/THIRD_PARTY_NOTICES.md")),
            Rule(),Pair(SectionHint("Updates","Review official release information before updating. This build does not install updates automatically."),Btn("Check release information",()=>Safe(ReviewReleases))));
        Button Link(string label,string suffix)=>Btn(label,()=>Safe(()=>{
            Process.Start(new ProcessStartInfo(ReleaseFeed.Project+suffix){UseShellExecute=true});return Task.CompletedTask;
        }),"\uE8A7");
    }
    async Task ReviewReleases()
    {
        var notes=await ReleaseFeed.Check(db.Get("preview-feed","yes")=="yes");
        if(await Confirm("Published versions",new ScrollViewer{MaxHeight=360,Content=Label(notes)},"View releases"))
            Process.Start(new ProcessStartInfo(ReleaseFeed.Project+"/releases"){UseShellExecute=true});
    }
}
