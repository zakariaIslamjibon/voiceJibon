using Xunit;
using Microsoft.EntityFrameworkCore;

namespace VoiceJibon;

[Collection("Project storage")]
public class ProjectTests
{
    [Fact]
    public void IndependentPausesSurviveReloadAndOldProjectsFollowTheSentenceSlider()
    {
        var original=DraftOptions.Load("""{"Title":"Old","Speed":1,"Pause":320,"Position":{}}""");
        Assert.Null(original.ParagraphPause);
        Assert.Equal(320,original.ParagraphGap);
        Assert.Equal(0,(original with {Pause=0}).ParagraphGap);
        using var db=new Library();
        db.Database.Migrate();
        using var tx=db.Database.BeginTransaction();
        var store=new ProjectStore(db);
        var first=ScriptProject.New("River","Speech","আজ। Next.\rনদী।","bilingual");
        var second=first.Duplicate();
        store.Activate(first);
        store.Save(first.Script,first.Voice,original with {ParagraphPause=0});
        store.Activate(second);
        store.Save(second.Script,second.Voice,original with {Pause=0,ParagraphPause=2000});
        db.ChangeTracker.Clear();
        var reopened=new ProjectStore(db);
        Assert.Equal(0,reopened.Read(first.Id)!.Options.ParagraphPause);
        Assert.Equal(320,reopened.Read(first.Id)!.Options.Pause);
        Assert.Equal(0,reopened.Read(second.Id)!.Options.Pause);
        Assert.Equal(2000,reopened.Read(second.Id)!.Options.ParagraphGap);
        Assert.Equal(2000,DraftOptions.Load(db.Get("signature-draft")).ParagraphPause);
    }

    [Fact]
    public void PronunciationScopeKeepsLegacyRulesAndRejectsRunawayExpansion()
    {
        const string shared="VJ=স্কুল";
        const string line="VJ ও vj";
        var settings=DraftOptions.Load("");
        Assert.Equal("স্কুল ও স্কুল",settings.ReadText(line,shared));
        Assert.Equal(shared,settings.RulesKey(shared));
        var local=settings with {ProjectRules="VJ=নদী\rনদী=নদীর ঘাট"};
        Assert.Equal("নদীর ঘাট ও নদীর ঘাট",local.ReadText(line,shared));
        Assert.Equal("VJ ও vj",(local with {ProjectRules=""}).ReadText(line,shared));
        Assert.NotEqual(settings.RulesKey(shared),(settings with {ProjectRules=shared}).RulesKey(shared));
        Assert.Equal(local.RulesKey(shared),local.RulesKey("VJ=changed"));
        Assert.Equal("",PronunciationRules.Apply(line,"missing separator",true));
        Assert.Equal("",PronunciationRules.Apply("a",string.Join("\n",Enumerable.Repeat("a=aaaaaaaaaa",12)),true));
        Assert.Equal("",PronunciationRules.Apply(line,string.Join("\n",Enumerable.Repeat("a=b",129)),true));
        Assert.Equal(line,PronunciationRules.Apply(line,"missing separator"));
    }

    [Fact]
    public void SameScriptRestoresDistinctPronunciationRulesAfterReload()
    {
        using var db=new Library();
        db.Database.Migrate();
        using var tx=db.Database.BeginTransaction();
        var docs=new ProjectStore(db);
        var p=ScriptProject.New("River","Speech","VJ","swara");
        var other=p.Duplicate();
        db.Put("dict","VJ=স্কুল");
        docs.Activate(p);
        docs.Save(p.Script,p.Voice,p.Options with {ProjectRules="VJ=নদী"});
        docs.Activate(other);
        db.ChangeTracker.Clear();
        Assert.Equal("স্কুল",DraftOptions.Load(db.Get("signature-draft")).ReadText("VJ",db.Get("dict")));
        docs.Activate(docs.Read(p.Id)!);
        db.ChangeTracker.Clear();
        Assert.Equal("নদী",DraftOptions.Load(db.Get("signature-draft")).ReadText("VJ",db.Get("dict")));
        Assert.Equal("VJ",db.Get("draft"));
        Assert.Equal("VJ=স্কুল",db.Get("dict"));
    }

    [Fact]
    public void TemplatePreservesExistingDraftAndRestoresSettings()
    {
        using var db=new Library();
        db.Database.Migrate();
        using var tx=db.Database.BeginTransaction();
        var docs=new ProjectStore(db);
        var options=new DraftOptions("সিলেট",1.15,250,null,new(3,4,26));
        docs.Save("আগের খসড়া ০১। Hello","swara_m",options);
        var starter=ScriptStarter.All[0];
        var story=ScriptProject.New("সিলেট","Story",starter.Text,"swara");
        docs.Activate(story);
        db.ChangeTracker.Clear();
        var old=Assert.Single(docs.All().Where(p=>p.Id!=story.Id).ToArray());
        Assert.Equal(options,old.Options);
        Assert.Equal("আগের খসড়া ০১। Hello",old.Script);
        Assert.Equal("swara_m",old.Voice);
        docs.Save("সম্পাদিত গল্প","swara",story.Options);
        docs.Activate(old);
        Assert.Equal(old.Script,db.Get("draft"));
        Assert.Equal("সম্পাদিত গল্প",docs.Read(story.Id)!.Script);
        Assert.Throws<InvalidOperationException>(()=>docs.Delete(old.Id));
    }

    [Fact]
    public void SharedTakesStayProtectedUntilEveryLinkIsGone()
    {
        using var db=new Library();
        db.Database.Migrate();
        using var tx=db.Database.BeginTransaction();
        var docs=new ProjectStore(db);
        var id=Guid.NewGuid().ToString("N");
        var doc=ScriptProject.New("Narration","Speech","river","en").Attach(id).Attach(id);
        var copy=doc.Duplicate();
        Assert.Single(copy.Takes);
        Assert.NotEqual(doc.Id,copy.Id);
        docs.Store(doc);docs.Store(copy);
        Assert.Equal(2,docs.Usage(id).Length);
        docs.Delete(doc.Id);
        Assert.Equal(copy.Name,Assert.Single(docs.Usage(id)));
        db.Put("timeline-1",id);db.Put("book",id);
        docs.Delete(copy.Id);
        Assert.Equal(new[]{"Timeline","Audiobooks"},docs.Usage(id));
    }

    [Fact]
    public void TemplatesHaveSupportedLanguagesAndUniqueEditableContent()
    {
        Assert.Equal(11,ScriptStarter.All.Select(t=>t.Text).Distinct().Count());
        Assert.Equal(11,ScriptStarter.All.Select(t=>t.Name).Distinct().Count());
        foreach(var template in ScriptStarter.All)
            Assert.Equal(template.Language=="Bengali"?ScriptLanguage.Bengali:ScriptLanguage.English,SignatureSession.Detect(template.Text));
    }
}

[CollectionDefinition("Project storage",DisableParallelization=true)]
public class ExclusiveStorage { }
