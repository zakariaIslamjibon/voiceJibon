#if VOICEJIBON_UI_TEST && VOICEJIBON_DESIGN_REVIEW
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using System.Text.Json;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    MenuFlyout? reviewMenu;
    // PilotReview gates this path on a completely new, isolated application profile.
    async Task VerifySignature(Action<string> mark, Action<string> visit, Func<string,FrameworkElement?,Task> capture,
        Func<string,Func<Task>,Task> modal)
    {
        muted=true;
        var mode=Environment.GetEnvironmentVariable("VJ_MEDIA_CHECK");
        if(mode=="passage")
        {
            const string line="প্রকল্পের অগ্রগতি নিয়ে কথা হবে।";
            const string draft="সভা শুরু।\r"+line+"\rসভা শেষ।";
            vm.Voice="swara";
            visit("Create speech");
            scriptBox!.Text=draft;
            await Task.Delay(350);
            scriptBox.Select(draft.IndexOf(line,StringComparison.Ordinal),line.Length);
            rejectReviewRequest=true;
            try { await Generate(scriptBox.SelectedText,passageOnly:true); }
            finally { rejectReviewRequest=false; Note.IsOpen=false; }
            scriptBox.Select(0,0);
            await Task.Delay(300);
            SaveDraft();
            if(failedPassage?.Text!=line || db.Get("draft")!=draft || db.Items.Any())
                throw new IOException("Unexpected rejected selection state.");
            await capture("BeforeRestart",null);
            var other=ScriptProject.New("Second script","Speech",draft,"swara");
            await UseProject(other);
            await Task.Delay(300);
            if(failedPassage!=null || db.Get(PassageRetry.Key(other.Id))!="")
                throw new IOException("The second script inherited a passage.");
            var owner=Documents.All().Single(x=>x.Id!=other.Id);
            await UseProject(owner);
            await Task.Delay(350);
            if(failedPassage?.Text!=line || Documents.Active!=owner.Id || db.Get("draft")!=draft)
                throw new IOException("The original passage did not follow its project.");
            await capture("OriginalProject",null);
            mark("Matching scripts preserved separate passage recovery");
            mark("Ready for isolated passage restart");
            return;
        }
        if(mode=="dictionary"){await VerifyProjectRules(mark,capture);return;}
        if(mode=="insert"){await VerifyInsert(mark,visit,capture);return;}
        if(mode=="words"){await VerifyWordPositions(mark,visit,capture);return;}
        if(mode=="pair"){await VerifyPair(mark,visit,capture);return;}
        if(mode=="pauses"){await VerifyPauses(mark,capture);return;}
        if(mode=="pitch"){await VerifyPitch(mark,visit,capture);return;}
        if(mode=="book"){await VerifyBookRecovery(mark,visit,capture);return;}
        if(mode=="noise"){await VerifyNoiseProfile(mark,visit,capture);return;}
        if(mode=="metrics"){await VerifyMetricExport(mark,visit,capture);return;}
        if(mode=="profiles"){await VerifyPrivateSearch(mark,visit,capture);return;}
        if(mode=="speaker"){await VerifySpeakerAssignment(mark,visit,capture);return;}
        if(mode=="spoken"){await VerifySpokenDub(mark,visit,capture);return;}
        if(mode=="paragraphs"){await VerifyParagraphs(mark,visit,capture);return;}
        if(mode=="dialogue"){await VerifyDialogue(mark,visit,capture);return;}
        if(mode=="bengali"){await VerifyBengaliSpeech(mark,visit,capture);return;}
        if(mode=="polish"){await VerifyPolish(mark,visit,capture);return;}
        if(mode=="voice"){await VerifyVoiceDesk(mark,capture,modal);return;}
        if(mode=="editors"){await VerifyEditorDesk(mark,capture);mark("Finished editor review"); return;}
        if(mode=="creative"){await VerifyCreativeDesk(mark);mark("Finished creative review");return;}
        if(mode=="support"){await VerifySupportingViews(mark,visit,capture,modal);return;}
        var folder=Path.Combine(App.Root,"review");
        var checks=Path.Combine(folder,"controls.csv");
        File.WriteAllText(checks,"view,visibleButtons,unnamedButtons,outerOverflow,body,viewport,scale,scrollHeight\n");
        async Task Resize(int w,int h)
        {
            AppWindow.Resize(new(w,h));await Task.Delay(260);Root.UpdateLayout();
        }
        async Task Shot(string file,string route)
        {
            Note.IsOpen=false;
            visit(route);
            Scroll.ChangeView(null,0,null,true);
            await Task.Delay(route==VideoPage?1600:100);
            if (page!=route || Body.Children.Count<1)throw new IOException($"Unexpected route for {file}");
            await capture(file,null);
            var left=Body.TransformToVisual(Root).TransformPoint(default).X;
            var overflow=Scroll.ScrollableWidth>1 || left<Side.ActualWidth-1 || left+Body.ActualWidth>Root.ActualWidth+1;
            var buttons=DescendantsOf<Button>(Body).Where(b=>b.ActualWidth>0 && b.IsTabStop).ToList();
            int missing=buttons.Count(b=>string.IsNullOrWhiteSpace(AutomationProperties.GetName(b)) &&
                b.Content is not string && b.Content is not TextBlock && b.Name=="");
            File.AppendAllText(checks,FormattableString.Invariant($"{file},{buttons.Count},{missing},{overflow},{Body.ActualWidth},{Scroll.ViewportWidth},{Root.XamlRoot.RasterizationScale},{Scroll.ScrollableHeight}\n"));
            if(overflow)mark($"Overflow {file}");
        }
        await Resize(1460,970);
        await Shot("State-FirstVisit","Home");
        await Shot("State-EmptyProjects","Projects");
        await Shot("State-EmptyEditor","Create speech");
        const string text="ভোরের আলোয় নদীর পাড়ে পাখিরা গান গায়।";
        vm.Voice="swara";vm.Draft=text;options=options with {Title="River at dawn"};
        visit("Create speech");
        scriptBox!.Text=text+"\r\nA morning by the river.";
        await capture("State-Mixed",null);
        scriptBox.Text=text; SaveDraft();
        visit("Voice library");visit("Create speech");
        if(scriptBox!.Text!=text)throw new IOException("Bengali edit lost.");
        mark("Bengali text survived library visit");
        if(Has("swara"))
        {
            rejectReviewRequest=true;
            try {await Generate(text);await capture("State-RejectedRequest",null);}
            finally {rejectReviewRequest=false;Note.IsOpen=false;generationFailure="";refreshNarrator?.Invoke();}
            var generation=Generate(text);
            if(active!=null) await capture("State-Generating",null);
            if(active!=null) await modal("Dialog-KeepRunning",ReviewCancellation);
            await generation;
            if(current?.Script!=text || current.Voice!="swara") throw new IOException("Real Bengali take not selected.");
            mark($"Swara generated selected take {session.ExportContext!.Seconds:0.000} seconds");
            await capture("State-Generated",null);
            vm.Speed=1.12;
            await Speak(text,null,customTitle:"Second reading");
            vm.Speed=1;
            await modal("Dialog-Compare",Compare);
            await modal("Dialog-History",History);
            await modal("Dialog-Export",ExportSelected);
            if(current is {} selected && session.ExportContext is {} selectedContext)
            {
                var output=Path.Combine(folder,"selected.wav");
                await ExportTake(selected,selectedContext,output);
                if(Media.Scan(selected.FileName).PcmHash!=Media.Scan(output).PcmHash)throw new IOException("Selected audio mismatch.");
                mark("Selected WAV export identical");
            }
        }
        await modal("Dialog-Project",()=>NewProject());
        await modal("Dialog-Pronunciation",Pronunciation);
        if(health?.Models.FirstOrDefault(m=>!m.Installed) is {} pack)
            await modal("Dialog-ModelTerms",()=>ReviewPack(pack));
        var data=Path.Combine(AppContext.BaseDirectory,"fixtures");
        await Import(false,Path.Combine(data,"dub.wav"));
        var source=current!;
        flowSource=source.Id;
        new CaptionTrack(db,source.Id).Save([new(.125,2.35,"আমার নাম জাকির।"),new(2.4,5.1,"বাংলাদেশে থাকি।")]);
        new CaptionTrack(db,source.Id,true).Save([new(.125,2.35,"My name is Zakir."),new(2.4,5.1,"I live in Bangladesh.")]);
        localVideo=Path.Combine(data,"নদী.mp4");
        var store=new ProductionStore(db,"mix");
        store.Create("River dialogue");
        db.Put(store.Active.Key,JsonSerializer.Serialize(new[]{new Track(source.Id,.17,-4,Trim:.12,Length:2.26,Fade:.175,FadeOut:.31),
            new Track(source.Id,2.49,-6,Trim:2.4,Length:2.1,Fade:.14,FadeOut:.16)}));
        new ProductionStore(db,"book").CreateWithData("River at dawn",JsonSerializer.Serialize(new[]{new Chapter("The river",text,"swara"),new Chapter("The boat","A boat passes the bridge.")}));
        new ProductionStore(db,"podcast").CreateWithData("Morning conversations",JsonSerializer.Serialize(Chapter.Import("","Host: Welcome to the river.\nGuest: "+text,true)));
        db.Put("tool/Voice library","yes");
        db.Put("tool/Timeline","yes");
        db.Put("tool/Subtitle editor","yes");
        if(mode!="interaction")
        {
            foreach(var view in new[]{"Light","Dark","Compact"})
            {
                Root.RequestedTheme=view=="Light"?ElementTheme.Light:ElementTheme.Dark;
                if(view=="Compact")await Resize(640,490);
                else if(view=="Dark")await Resize(1280,720);
                else await Resize(1460,970);
                int i=0;
                foreach(string route in SignatureInventory.Primary.Concat(SignatureInventory.Related))
                {
                    string file=$"{view}-{++i:00}-{route.Replace(" ","")}";
                    try { await Shot(file,route); }
                    catch(Exception ex){mark($"Failed {file} {ex.GetType().Name} {ex.Message}");}
                }
                toolsView.Grid=true;
                await Shot(view+"-ToolGrid","All tools");
                toolsView.Grid=false;
                mark($"Finished {view}");
            }
            var sizes=Path.Combine(folder,"sizes.csv");
            File.WriteAllText(sizes,"route,requested,divisor,actualWidth,actualHeight,realScale,overflow,bodyWidth,viewportHeight\n");
            foreach(var route in new[]{"Create speech","Timeline","Flows","All tools","Video Studio","Subtitle editor"})
            {
                visit(route);
                foreach (var (width,height) in new[]{(1280,720),(1366,768),(1600,900),(1920,1080),(2560,1440),(3840,2160)})
                foreach(var factor in new[]{1,1.25,1.5,1.75,2})
                {
                    AppWindow.Resize(new((int)(width/factor),(int)(height/factor)));
                    await Task.Delay(86);
                    Root.UpdateLayout();
                    File.AppendAllText(sizes,FormattableString.Invariant($"{route},{width}x{height},{factor},{Root.ActualWidth},{Root.ActualHeight},{Root.XamlRoot.RasterizationScale},{Scroll.ScrollableWidth},{Body.ActualWidth},{Scroll.ViewportHeight}\n"));
                }
            }
            if (AppWindow.Presenter is Microsoft.UI.Windowing.OverlappedPresenter presenter)
            {
                presenter.Maximize(); await Task.Delay(440);
                await Shot("State-Maximized","Timeline");
                presenter.Restore();
            }
        }
        await Resize(1370,850);
        Root.RequestedTheme=ElementTheme.Light;
        visit("Documentary script");
        var field=DescendantsOf<TextBox>(Body).First(b=>b.Header as string=="Narration");
        field.Text=text;
        var add=DescendantsOf<Button>(Body).First(b=>AutomationProperties.GetName(b)=="Add scene");
        ((IInvokeProvider)new ButtonAutomationPeer(add).GetPattern(PatternInterface.Invoke)).Invoke();
        await Task.Delay(330);
        if(documentary.Count!=2 || documentary[0].script!=text) throw new IOException("Lost scene.");
        mark("Documentary preserves previous narration");
        await capture("State-Documentary",null);
        await VerifyCreativeDesk(mark);
        mark("Finished signature checks");
    }
}
#endif
