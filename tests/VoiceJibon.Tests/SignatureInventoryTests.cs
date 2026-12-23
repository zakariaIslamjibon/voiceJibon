using Xunit;

namespace VoiceJibon;

public class SignatureInventoryTests
{
    [Fact]
    public void DirectoryAndReviewUseUniqueStableDestinations()
    {
        var primary = SignatureInventory.Primary;
        var related = SignatureInventory.Related;
        Assert.Equal(45, primary.Length);
        Assert.Equal(14, related.Length);
        var routes = primary.Concat(related).ToArray();
        Assert.Equal(routes.Length, routes.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Equal("Video Studio", primary[22]);
        Assert.Equal("Flows", primary[29]);
        Assert.Equal("About voiceJibon", primary[44]);
        Assert.All(Workspaces.Pages, page => Assert.Contains(page.Name, routes));
        Assert.All(Workspaces.Plans, plan => Assert.Contains(plan.Name, routes));
    }

    [Fact]
    public void SharedFieldsDoNotOverwriteOlderBriefsOrOtherWorkspaces()
    {
        var session = new PlanningSession();
        var names = new[] { "Music", "Music generation", "Video generation", "Avatar creation" };
        foreach (var name in names)
        {
            session.Set(name, "text", name + " · ভোরের নদী\nTake two");
            session.Set(name, "notes", "অধ্যায় " + name);
        }
        foreach (var name in names)
        {
            Assert.Equal(name + " · ভোরের নদী\nTake two", session.Get(name, "text"));
            Assert.Equal("অধ্যায় " + name, session.Get(name, "notes"));
        }
        Assert.Empty(session.Get("Lip synchronization", "text"));
        Assert.Empty(new PlanningSession().Get("Music", "text"));
    }
}
