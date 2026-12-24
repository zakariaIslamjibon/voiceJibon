using Xunit;

namespace VoiceJibon;

public class DesignTests
{
    [Theory]
    [InlineData("\r")]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void PronunciationUnderstandsNativeAndImportedLines(string newline)
    {
        const string original="Dr. রায়, VJ ২০২৬।";
        var rules=string.Join(newline,"Dr. = ডাক্তার", "","ignored","=empty", "vj=জীবন", "২০২৬=বছর=২০২৬");
        var result=PronunciationRules.Apply(original,rules);
        Assert.Equal("ডাক্তার রায়, জীবন বছর=২০২৬।",result);
        Assert.Equal(ScriptLanguage.Bengali,SignatureSession.Detect(result));
        Assert.Equal(ScriptLanguage.Mixed,SignatureSession.Detect(original));
        Assert.Equal("শেষ",PronunciationRules.Apply("প্রথম","প্রথম=মাঝে\rমাঝে=শেষ"));
    }

    [Fact]
    public void DeveloperRequestsIncludeOnlyPortableFields()
    {
        var request=new SpeechRequest("swara_m","সকাল",1,230);
        using var doc=System.Text.Json.JsonDocument.Parse(request.Json());
        Assert.Equal("সকাল",doc.RootElement.GetProperty("text").GetString());
        Assert.Equal(["action","voice","text","speed","pause"],doc.RootElement.EnumerateObject().Select(p=>p.Name).ToArray());
        foreach(var invalid in new[]{request with{Voice="tone"},request with{Speed=double.NaN},
            request with{Pause=3001},request with{Text=" "},request with{Text=new string('a',50001)}})
            Assert.Throws<IOException>(()=>invalid.Json());
        var schema=ServiceContract.Read("""{"openapi":"3.1.0","info":{"title":"voiceJibon","version":"1"},"paths":{"/v1/jobs":{"post":{"summary":"Create"},"parameters":[]}}}""");
        Assert.Single(schema.Operations);
        Assert.StartsWith("POST",schema.Operations[0]);
    }

    [Theory]
    [InlineData("en", false, false, "en", true)]
    [InlineData("en", true, false, "en", false)]
    [InlineData("en", true, false, "en tone", true)]
    [InlineData("bn", false, false, "bn", false)]
    [InlineData("auto", false, true, "bn", false)]
    [InlineData("auto", false, true, "bn en", true)]
    [InlineData("swara_m", false, false, "swara", true)]
    [InlineData("swara", false, false, "", false)]
    [InlineData("unknown", false, true, "en bn swara", false)]
    public void SpeechControlsRequireModelsAndTerms(string voice, bool reference, bool accepted, string packs, bool enabled)
    {
        Assert.Equal(enabled, Workspaces.CanNarrate(voice, reference, accepted, packs.Split(' ').Contains));
    }

    [Theory]
    [InlineData("OpenAPI", "Developer API")]
    [InlineData("SDK", "Integrations")]
    [InlineData(" SRT ", "Speech to text")]
    [InlineData("cue editor", "Subtitle editor")]
    [InlineData("district", "Regional voices")]
    [InlineData("TTS", "Create speech")]
    [InlineData("checkpoints", "My voices")]
    [InlineData("templates", "Quickstarts")]
    public void SearchByTask(string query, string page) =>
        Assert.Contains(Workspaces.Match(query), p => p.Name == page);

    [Fact]
    public void EveryPageHasAUniqueSearchableName()
    {
        Assert.Equal(Workspaces.Pages.Length, Workspaces.Pages.Select(p => p.Name).Distinct().Count());
        foreach (var page in Workspaces.Pages) Assert.Contains(page, Workspaces.Match(page.Name));
        foreach (var plan in Workspaces.Plans)
        {
            Assert.NotEmpty(plan.Limit);
            Assert.NotEmpty(plan.Choices);
            Assert.Single(Workspaces.Pages, p => p.Group == "Planning" && p.Name == plan.Name);
        }
        Assert.Empty(Workspaces.Match("not-a-matching-tool"));
    }

    [Fact]
    public void RegionalNotesStaySeparateAndExpire()
    {
        var session = new PlanningSession();
        Assert.Equal(8, Workspaces.Divisions.Distinct().Count());
        var districts = Workspaces.Districts.Values.SelectMany(values => values).ToArray();
        Assert.Equal(64, districts.Length);
        Assert.Equal(64, districts.Distinct().Count());
        Assert.Contains("Cox's Bazar", Workspaces.Districts["Chattogram"]);
        const string text = "বাংলা ১\nMixed ২";
        session.Set("Study Dhaka", "Speech varieties", text);
        Assert.Equal(text, session.Get("Study Dhaka", "Speech varieties"));
        Assert.Empty(session.Get("Study Sylhet", "Speech varieties"));
        Assert.Empty(new PlanningSession().Get("Study Dhaka", "Speech varieties"));
    }

    [Fact]
    public void OnlyCompatibleStepsFollowAnOutput()
    {
        var steps = new List<FlowStep>();
        Assert.All(FlowStep.Next(steps), step => Assert.Equal("Start", step.Input));
        foreach (var name in new[] { "Write script", "Create image", "Animate", "Export video" })
        {
            var next = FlowStep.Next(steps);
            Assert.DoesNotContain(next, step => step.Name == "Export audio");
            steps.Add(next.Single(step => step.Name == name));
        }
        Assert.Empty(FlowStep.Next(steps));
        steps.RemoveAt(3);
        Assert.Equal("Video", Assert.Single(FlowStep.Next(steps)).Input);
    }
}
