using Xunit;

namespace VoiceJibon;

public class PhaseFourTests
{
    [Theory]
    [InlineData(0,"00:00.00")]
    [InlineData(3.10268,"00:03.10")]
    [InlineData(59.999,"01:00.00")]
    [InlineData(3672.122,"61:12.12")]
    public void PlaybackClockUsesConsistentHundredths(double seconds,string expected) =>
        Assert.Equal(expected,SignatureSession.PlaybackTime(seconds));

    [Fact]
    public async Task TaskTransitionsAndRetryAreScopedToTheOperation()
    {
        int attempts=0;
        var journal=new TaskJournal();
        var operation=journal.Start("Install",()=>{attempts++;return Task.CompletedTask;});
        Assert.Equal(WorkState.Pending,operation.State);
        operation.Update(true,0);
        Assert.Null(operation.Retry);
        operation.Update(false,105);
        Assert.Equal(WorkState.Active,operation.State);
        Assert.Equal(100,operation.Percent);
        operation.Finish(new IOException("Could not verify"));
        Assert.Equal(WorkState.Failed,operation.State);
        Assert.Equal("Could not verify",operation.Detail);
        await operation.Retry!();
        Assert.Equal(1,attempts);
        var cancelled=journal.Start("Speech");
        cancelled.Finish(new OperationCanceledException());
        cancelled.Update(false,80);
        cancelled.Finish(null);
        Assert.Equal(WorkState.Cancelled,cancelled.State);
        Assert.Null(cancelled.Retry);
        Assert.Same(cancelled,journal.Items[0]);
    }

    [Fact]
    public void SessionJournalLimitsRetentionAndDoesNotInventSuccess()
    {
        var journal=new TaskJournal();
        for(int i=0;i<53;i++) journal.Start(i.ToString()).Finish(null);
        Assert.Equal(50,journal.Items.Count);
        Assert.Equal("3",journal.Items[^1].Title);
        Assert.All(journal.Items,i=>Assert.Equal(WorkState.Completed,i.State));
        var failed=journal.Start("Generate");
        failed.Finish(new InvalidOperationException("Internal details"));
        Assert.DoesNotContain("Internal details",failed.Detail);
        Assert.Null(failed.Retry);
    }

    [Fact]
    public void SelectingAnotherTakeImmediatelyInvalidatesThePreviousExport()
    {
        var session=new SignatureSession();
        var signals=new List<string?>();
        session.PropertyChanged+=(_,e)=>signals.Add(e.PropertyName);
        var a=session.Select(new Item {Title="Full"});
        Assert.True(session.CompleteSelection(a,9,"slow"));
        var b=session.Select(new Item {Title="নদী"});
        Assert.Null(session.ExportContext);
        Assert.False(session.CompleteSelection(a,9,"slow"));
        Assert.True(session.CompleteSelection(b,3,"normal"));
        Assert.Equal("নদী",session.ExportContext!.Project);
        Assert.Equal(2,signals.Count(x=>x==nameof(SignatureSession.Selected)));
        session.Select(null);
        Assert.Null(session.Selected);
        Assert.Null(session.ExportContext);
    }
}
