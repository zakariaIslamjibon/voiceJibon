using Microsoft.EntityFrameworkCore;
using Xunit;

namespace VoiceJibon;

public sealed class VoiceReadingTests
{
    [Fact]
    public void CategoryStorageRejectsUnknownNamesAndDuplicates()
    {
        Assert.Equal("Narration|News", VoiceCategories.Encode(["News","News","Unknown","Narration"]));
        Assert.Equal(["Dialogue","Learning"],VoiceCategories.Read("Learning|Dialogue|Learning|other"));
        Assert.Empty(VoiceCategories.Read(""));
    }

    [Theory]
    [InlineData("../recordings")]
    [InlineData("swara_mix")]
    [InlineData("bn")]
    [InlineData("tone")]
    public void NoSamplePathsForProfilesOrUnknownVoices(string name)
    {
        Assert.Null(LocalVoice.DemoFile(name,AppContext.BaseDirectory));
    }
    [Fact]
    public void MixedMalePreservesSpeakerAndRequiresBothPacks()
    {
        const string script="এখন ready আছি।";
        const string pair="bilingual_m";
        var voice=LocalVoice.Get(pair)!;
        bool Both(string id)=>id is "swara" or "en";
        Assert.Equal(pair,SignatureSession.MixedChoice(ScriptLanguage.Mixed,"swara_m",false,false,Both));
        Assert.Null(SignatureSession.MixedChoice(ScriptLanguage.Mixed,pair,false,false,Both));
        Assert.True(voice.Installed(Both));
        Assert.False(voice.Installed(id=>id=="swara"));
        Assert.Equal(SpeechState.Ready,SignatureSession.Status(script,pair,true,false,false,Both,false));
        Assert.Equal(SpeechState.ChooseVoice,SignatureSession.Status(script,pair,true,false,true,_=>true,false));
        Assert.False(Workspaces.CanNarrate(pair,true,false,_=>true));
        Assert.False(Workspaces.CanNarrate(pair,false,true,id=>id=="en"));
        Assert.Equal(.8,DraftOptions.SpeedFor(pair,.8));
        Assert.Equal(.8,DraftOptions.SpeedFor("swara_mix",.8));
    }

    [Fact]
    public void StylesSurviveReloadAndManualOverrides()
    {
        foreach(var s in ReadingStyle.Choices)
        {
            var opts=DraftOptions.Load("") with {Speed=s.Speed,Pause=s.Pause,Pitch=s.Pitch,ParagraphPause=s.Paragraph};
            var read=DraftOptions.Load(System.Text.Json.JsonSerializer.Serialize(opts));
            Assert.Equal(s,ReadingStyle.Choices[ReadingStyle.Match(read.Speed,read.Pause,read.ParagraphPause,read.Pitch,true)]);
            Assert.Equal(s,ReadingStyle.Choices[ReadingStyle.Match(read.Speed,read.Pause,read.ParagraphPause,0,false)]);
            Assert.Equal(-1,ReadingStyle.Match(read.Speed,read.Pause+1,read.ParagraphPause,read.Pitch,true));
        }
    }
    [Fact]
    public void MixedDeliverySurvivesProjectRestartWithoutBorrowingPrivateVoice()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var database = Path.Combine(directory.FullName, "test.db");
            const string script = "ঢাকা থেকে Hello.\rপরবর্তী stop চট্টগ্রাম।";
            var mixed = Assert.Single(VoiceReading.RemixVoices, v => v.Id == "bilingual");
            var reading = new VoiceReading(mixed, script, script);
            var project = reading.CreateProject("  River tour  ", 1.15, 240);
            var original = ScriptProject.New("Existing", "Narration", "আগের লেখা", "swara");
            original = original with { Options = original.Options with { Profile = Guid.NewGuid().ToString("N") } };
            using (var db = new Library(database))
            {
                db.Database.Migrate();
                var store = new ProjectStore(db);
                store.Activate(original);
                store.Activate(project);
            }
            using var reopened = new Library(database);
            var saved = new ProjectStore(reopened);
            var result = Assert.IsType<ScriptProject>(saved.Read(saved.Active));
            Assert.Equal(project.Id, saved.Active);
            Assert.Equal("River tour", result.Name);
            Assert.Equal(script, result.Script);
            Assert.Equal(script, reopened.Get("draft"));
            Assert.Equal("bilingual", result.Voice);
            Assert.Equal("bilingual", reopened.Get("voice"));
            Assert.Equal(1.15, result.Options.Speed);
            Assert.Equal(240, result.Options.Pause);
            Assert.Null(result.Options.Profile);
            Assert.Equal(result.Options, DraftOptions.Load(reopened.Get("signature-draft")));
            Assert.Equal(original.Script, saved.Read(original.Id)!.Script);
            Assert.Equal(original.Options, saved.Read(original.Id)!.Options);
            Assert.Empty(reopened.Items);
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            directory.Delete(true);
        }
    }

    [Theory]
    [InlineData("swara", "Dr. রায়", "Dr.=ডাক্তার", true)]
    [InlineData("swara_m", "আজ সভা", "সভা=meeting", false)]
    [InlineData("en", "Welcome", "Welcome=স্বাগতম", false)]
    [InlineData("bilingual", "আজ সভা", "সভা=meeting", true)]
    [InlineData("bilingual", "Salut!", "Salut=你好", false)]
    [InlineData("bilingual", "  ", "", false)]
    public void HandoffUsesSpokenLanguageAndSavesOriginal(string narrator, string script, string rules, bool allowed)
    {
        var voice = Assert.Single(VoiceReading.RemixVoices, v => v.Id == narrator);
        var spoken = PronunciationRules.Apply(script, rules);
        var reading = new VoiceReading(voice, script, spoken);
        Assert.Equal(allowed, reading.Matches);
        if (!allowed)
        {
            Assert.Throws<IOException>(() => reading.CreateProject("Test", 1, 180));
            return;
        }
        Assert.Equal(script, reading.CreateProject("Test", 1, 180).Script);
        Assert.Throws<IOException>(() => reading.CreateProject(" ", 1, 180));
    }

    [Fact]
    public void AdjustedReadingCarriesOnlySupportedSettings()
    {
        const string line="শুভ সকাল।";
        var local=new VoiceReading(LocalVoice.Get("swara")!,line,line);
        var saved=local.CreateProject("Adjusted",.9,320,-3);
        Assert.Equal(-3,saved.Options.Pitch);
        Assert.Equal(.9,saved.Options.Speed);
        Assert.Equal(320,saved.Options.Pause);
        Assert.Null(saved.Options.Profile);
        Assert.Equal(0,local.CreateProject("Natural",1,180).Options.Pitch);
        Assert.Throws<IOException>(()=>local.CreateProject("Invalid",double.NaN,180));
        Assert.Throws<IOException>(()=>local.CreateProject("Invalid",1,3000));
        Assert.Throws<IOException>(()=>local.CreateProject("Invalid",1,180,4));
        var english=new VoiceReading(LocalVoice.Get("en")!,"Morning.","Morning.");
        Assert.Throws<IOException>(()=>english.CreateProject("English",1,180,2));
    }

    [Fact]
    public void RemixOnlyOffersRateCapableOriginalVoicesAndFindsBothMixedPacks()
    {
        Assert.Equal(new[]{"en","swara","swara_m","bilingual","bilingual_m"}, VoiceReading.RemixVoices.Select(v => v.Id));
        var voice = VoiceReading.RemixVoices.Single(v => v.Id == "bilingual");
        Assert.Equal("en", voice.PackToReview(id => id == "swara"));
        Assert.Equal("swara", voice.PackToReview(id => id == "en"));
        Assert.False(voice.Installed(id => id == "swara"));
        Assert.True(voice.Installed(id => id is "swara" or "en"));
        Assert.False(Workspaces.CanNarrate(voice.Id, true, false, _ => true));
    }
}
