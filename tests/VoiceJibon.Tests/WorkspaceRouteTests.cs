using Xunit;
namespace VoiceJibon;

public class WorkspaceRouteTests
{
    [Fact]
    public void VisibleDestinationsAreOrderedUniqueAndSearchable()
    {
        string[] names=["Home","Text to Speech","Voice Changer","Speech to Text","Voice Library",
            "Voice Training","Regional Voices","Music","Audio Studio","Settings"];
        Assert.Equal(names,WorkspaceRoutes.Main.Select(d=>d.Name));
        var hits=WorkspaceRoutes.Search("").ToArray();
        Assert.Equal(hits.Length,hits.Select(WorkspaceRoutes.Resolve).Distinct().Count());
        foreach(var d in WorkspaceRoutes.Main)
        {
            Assert.Equal(d.Route,WorkspaceRoutes.Resolve(d.Name));
            Assert.Equal(d,WorkspaceRoutes.Parent(d.Route));
            Assert.Contains(d.Name,WorkspaceRoutes.Search(d.Name.ToLowerInvariant()));
        }
    }
    [Fact]
    public void HistoricalEntriesHaveAnOwnerOrAreRetired()
    {
        Assert.Equal(90,WorkspaceRoutes.Owners.Length);
        int[] retired=[2,3,23,24,26,27,28,29,30,31,32,39,40,65,70,78,79,82,83,84,85,86];
        for(int i=0;i<90;i++)
        {
            int owner=WorkspaceRoutes.Owners[i];
            if(retired.Contains(i+1))Assert.Equal(-1,owner);else Assert.InRange(owner,0,9);
            if(i<45)Assert.Equal(owner<0?null:WorkspaceRoutes.Main[owner],WorkspaceRoutes.Parent(SignatureInventory.Primary[i]));
        }
        foreach(var r in Workspaces.Pages.Select(p=>p.Name).Concat(SignatureInventory.Related))
            if(WorkspaceRoutes.Resolve(r)==null)Assert.DoesNotContain(r,WorkspaceRoutes.Search(""));
        foreach(var r in new[]{"Video Studio","Images","Flows","Developer API","AI Producer","Sound effects","unknown"})
            Assert.Null(WorkspaceRoutes.Resolve(r));
        Assert.Equal("Music generation",WorkspaceRoutes.Resolve("Music"));
        Assert.Equal("Studio",WorkspaceRoutes.Resolve("Audio cleanup"));
        Assert.Equal("Speech to Text",WorkspaceRoutes.Parent("Caption review")!.Name);
        Assert.Equal("Voice Training",WorkspaceRoutes.Parent("Dataset manager")!.Name);
    }
}
