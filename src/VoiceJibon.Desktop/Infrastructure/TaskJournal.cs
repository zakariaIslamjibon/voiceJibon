namespace VoiceJibon;

internal enum WorkState { Pending, Active, Completed, Failed, Cancelled }

internal sealed class WorkEntry(string title, Func<Task>? retry)
{
    public string Title { get; } = title;
    public DateTime Started { get; } = DateTime.Now;
    public WorkState State { get; private set; } = WorkState.Pending;
    public string Detail { get; private set; } = "";
    public int? Percent { get; private set; }
    public Func<Task>? Retry => State==WorkState.Failed ? retry : null;
    public bool Running => State is WorkState.Pending or WorkState.Active;
    public void Update(bool queued, int? progress)
    {
        if (!Running) return;
        State = queued ? WorkState.Pending : WorkState.Active;
        Percent = progress is int n ? Math.Clamp(n,0,100) : null;
    }
    public void Finish(Exception? error)
    {
        if (!Running) return;
        State = error switch { null=>WorkState.Completed, OperationCanceledException=>WorkState.Cancelled, _=>WorkState.Failed };
        Detail = error switch
        {
            null => "Finished on this PC",
            OperationCanceledException => "Cancelled by request",
            HttpRequestException => "Engine disconnected. Refresh AI models before retrying.",
            IOException => error.Message,
            _ => "Check local storage and model availability."
        };
    }
}

internal sealed class TaskJournal
{
    readonly List<WorkEntry> items = [];
    public IReadOnlyList<WorkEntry> Items => items;
    public WorkEntry Start(string caption, Func<Task>? retry=null)
    {
        var entry=new WorkEntry(caption,retry);
        items.Insert(0,entry);
        if (items.Count>50) items.RemoveAt(items.Count-1);
        return entry;
    }
}
