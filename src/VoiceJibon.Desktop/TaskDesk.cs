using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Automation;
namespace VoiceJibon;

public sealed partial class MainWindow
{
    readonly TaskJournal operations = new();
    Action? refreshTasks;
    async Task<T> TrackWork<T>(string caption,Func<WorkEntry,Task<T>> execute,Func<Task>? retry=null)
    {
        var entry=operations.Start(caption,retry);
        refreshTasks?.Invoke();
        try
        {
            var result=await execute(entry);
            entry.Finish(null);
            return result;
        }
        catch(Exception error) {entry.Finish(error);throw;}
        finally {refreshTasks?.Invoke();}
    }
    void TaskDesk()
    {
        Add(Pair(Heading("Background tasks"),Quiet("Generation history",()=>Go("Generation history"),"\uE81C")),
            Label("This session   ·   One local operation at a time   ·   Latest 50 tasks",14,false,true));
        var filters=Choice("Show tasks",["All tasks","Active","Pending","Completed","Failed","Cancelled"]);
        var rows=Col();
        WorkEntry? visible=null;
        ProgressBar? live=null;
        TextBlock? status=null;
        string lastFilter="";
        void Draw()
        {
            var head=operations.Items.FirstOrDefault();
            string filter=(string)filters.SelectedItem;
            // Update in place during polling so keyboard focus stays on the current action.
            if (head!=null && head==visible && lastFilter==filter && head.Running && live!=null &&
                status!=null && filter=="All tasks")
            {
                live.IsIndeterminate=head.Percent==null;
                live.Value=head.Percent??0;
                status.Text=head.State+(head.Percent is int n?$"   ·   {n}%":"");
                return;
            }
            visible=head;lastFilter=filter; live=null;status=null;
            rows.Children.Clear();
            foreach(var entry in operations.Items.Where(x=>filter=="All tasks"||x.State.ToString()==filter))
            {
                var name=Label(entry.Title,17,true);
                var detail=Col(name,Label(entry.Started.ToString("HH:mm:ss")+"   ·   "+(entry.Running?"Local engine":entry.Detail),14,false,true));
                if(entry.Running)
                {
                    live=new ProgressBar {Maximum=100,Value=entry.Percent??0,IsIndeterminate=entry.Percent==null};
                    AutomationProperties.SetName(live,entry.Title);
                    status=Accent(entry.State+(entry.Percent is int n?$"   ·   {n}%":""));
                    detail.Children.Add(live);
                    rows.Children.Add(Pair(detail,status));
                }
                else
                {
                    var stateLabel = entry.State==WorkState.Completed ? Accent("Completed") : Label(entry.State.ToString(),14,true);
                    if(entry.State==WorkState.Failed) stateLabel.Style=Design("TaskError");
                    var actions=Row(stateLabel);
                    if(entry.Retry is { } retry) actions.Children.Add(Btn("Retry",()=>Safe(retry)));
                    rows.Children.Add(Pair(detail,actions));
                }
                rows.Children.Add(Rule());
            }
            if(rows.Children.Count==0) rows.Children.Add(Label(filter=="All tasks"?"No activity yet. Generate speech or install a pack to see progress here.":"No tasks in this category.",16,false,true));
        }
        refreshTasks=Draw;
        filters.SelectionChanged+=(_,_)=>Draw();
        Draw();
        filters.MaxWidth=290;filters.HorizontalAlignment=HorizontalAlignment.Left;
        Add(filters,Rule(),rows);
    }
}
