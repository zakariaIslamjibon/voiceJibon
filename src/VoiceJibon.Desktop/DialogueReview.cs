#if VOICEJIBON_UI_TEST && VOICEJIBON_DESIGN_REVIEW
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    async Task VerifyDialogue(Action<string> mark, Action<string> visit, Func<string,FrameworkElement?,Task> capture)
    {
        if (!freshReview || !reviewing) throw new IOException("Use a fresh dialogue preview.");
        void Check(bool condition,string name)
        {
            if (!condition) throw new IOException(name);
            mark(name+" passed");
        }
        const string mixed="আজকের project update Windows 11-এ save করেছি।";
        const string script="Host: "+mixed+"\rঅতিথি: ধন্যবাদ। আবার দেখা হবে।\rHost: See you tomorrow.";
        visit("Create speech");
        scriptBox!.Text=script;
        await Task.Delay(300);
        reviewDialog=null;
        var handoff=CreateDialogue(script);
        await Task.Delay(500);
        if(reviewDialog?.Content is not FrameworkElement content) throw new IOException("Expected episode handoff.");
        FrameworkElement panel=content;
        while(panel.Name!="BackgroundElement" && Microsoft.UI.Xaml.Media.VisualTreeHelper.GetParent(panel) is FrameworkElement parent)
            panel=parent;
        var create=DescendantsOf<Button>(panel).First(b=>b.Name=="PrimaryButton");
        ((IInvokeProvider)new ButtonAutomationPeer(create).GetPattern(PatternInterface.Invoke)).Invoke();
        await handoff.WaitAsync(TimeSpan.FromSeconds(12));
        await Task.Delay(600);
        var store=new ProductionStore(db,"podcast");
        var project=store.Active;
        var turns=store.Read(project.Key);
        Check(page=="Podcasts" && turns.Length==3 && turns[0].Text==mixed &&
            turns[0].Voice=="bilingual" && turns[1].Voice=="swara" && turns[2].Voice=="en" &&
            db.Get("draft")==script,"Mixed turn and source draft survived handoff");
        var narrator=DescendantsOf<ComboBox>(Body).Single(x=>AutomationProperties.GetName(x)=="Narrator");
        Check(narrator.SelectedItem as string=="Tiny Swara F + Piper · Mixed","Mixed narrator is visible");
        await capture("MixedTurn",null);
        narrator.SelectedIndex=1;
        await Task.Delay(220);
        var invalid=store.Read(project.Key);
        bool stopped=false;
        try { await RenderSections(store,project,invalid,true); }
        catch(IOException ex) when(ex.Message.Contains("mixed narrator")) { stopped=true; }
        Check(stopped && invalid[0].Voice=="swara" && !db.Items.Any(),"Mismatched narrator stopped before synthesis");
        narrator.SelectedIndex=narrator.Items.Count-1;
        await Task.Delay(220);
        Check(store.Read(project.Key).SequenceEqual(turns),"Mixed narrator saved");
        var rendered=await RenderSections(store,project,turns,true);
        Check(current?.Kind=="podcast" && rendered.All(HasTake) && rendered.All(t=>db.Items.Find(t.Clip!)?.Script==t.Text),
            "Three turns rendered with exact scripts");
        var selected=session.ExportContext!;
        await ExportTake(current!,selected,Path.Combine(App.Root,"review","Dialogue.wav"));
        var rerun=await RenderSections(store,project,rendered,true,1);
        Check(rerun[0]==rendered[0] && rerun[2]==rendered[2] && rerun[1].Clip!=rendered[1].Clip &&
            HasTake(rendered[1]) && rerun.All(HasTake),"Regenerated only the guest and kept the previous take");
        var final=await RenderSections(store,project,rerun,true);
        Check(final.SequenceEqual(rerun) && store.Read(project.Key).SequenceEqual(final) && current?.Kind=="podcast",
            "Episode assembly reused completed turns");
        await ExportTake(current!,session.ExportContext!,Path.Combine(App.Root,"review","Revised.wav"));
        visit("Home");
        visit("Podcasts");
        await Task.Delay(350);
        await capture("Episode",null);
        Check(store.Read(project.Key).SequenceEqual(final) && db.Get("draft")==script,"Reopened episode preserved the speech draft");
        var changes=Chapter.AssignSpeaker(final,0,db.Get("dict"));
        Check(changes[0]==final[0] && changes[1]==final[1] && changes[2].Voice=="bilingual" && changes[2].Clip==null,
            "Speaker assignment affected only the matching changed turn");
        mark("Finished dialogue checks");
    }
}
#endif
