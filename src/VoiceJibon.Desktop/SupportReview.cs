#if VOICEJIBON_UI_TEST && VOICEJIBON_DESIGN_REVIEW
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    async Task VerifySupportingViews(Action<string> mark, Action<string> visit, Func<string,FrameworkElement?,Task> capture,
        Func<string,Func<Task>,Task> modal)
    {
        if(!freshReview || !reviewing)throw new IOException("Use a fresh review profile.");
        async Task Press(DependencyObject parent,string name)
        {
            var target=DescendantsOf<Button>(parent).First(x=>AutomationProperties.GetName(x)==name);
            ((IInvokeProvider)new ButtonAutomationPeer(target).GetPattern(PatternInterface.Invoke)).Invoke();
            await Task.Delay(420);
        }
        async Task Popup(string name,MenuFlyout menu)
        {
            try
            {
                await Task.Delay(350);
                var layers=VisualTreeHelper.GetOpenPopupsForXamlRoot(Root.XamlRoot);
                var presenter=layers.Select(p=>p.Child).OfType<FrameworkElement>().First(e=>
                    e is MenuFlyoutPresenter || DescendantsOf<MenuFlyoutPresenter>(e).Any());
                await capture("Menu-"+name,presenter);
                mark($"Menu {name} · {menu.Items.Count} choices");
            }
            finally {menu.Hide();}
            await Task.Delay(230);
        }
        await Task.Delay(300);
        visit("Home");
        await capture("Support-NoPacks",null);
        foreach(var group in new[]{"Create","Studio","Automation","Library","Voices"})
        {
            reviewMenu=null;
            await Press(Nav,group+" tools");
            await Popup(group,reviewMenu??throw new IOException("Menu did not open."));
        }
        await modal("Support-Search",()=>{ Find(Search,new RoutedEventArgs());return Task.Delay(250); });
        vm.Voice="swara";vm.Draft="নদীর পাশে ছোট নৌকা।";
        visit("Create speech"); await Task.Delay(380);
        var optionsPanel=DescendantsOf<Expander>(Body).First(e=>e.Header as string=="Advanced settings");
        optionsPanel.IsExpanded=true;
        await Task.Delay(300);
        await capture("Support-Advanced",null);
        optionsPanel.IsExpanded=false;
        await capture("Support-MissingPack",null);
        await UseProject(ScriptProject.New("Documentary","Narration",vm.Draft,"swara"));
        visit("Projects");await Task.Delay(400);
        var owner=DescendantsOf<Button>(Body).First(b=>b.Flyout is MenuFlyout);
        var projectMenu=(MenuFlyout)owner.Flyout;
        projectMenu.ShowAt(owner);
        await Popup("Project",projectMenu);
        var doc=Documents.All().First();
        var row=new LibraryRow(doc.Name,doc.Type,doc.Modified,doc,null);
        reviewDialog=null;
        var grouping=SetCollection(row);
        await Task.Delay(550);
        if(reviewDialog?.Content is not FrameworkElement form)throw new IOException("Missing collection dialog.");
        const string tag="নদীর গল্প · River";
        DescendantsOf<TextBox>(form).Single().Text=tag;
        var panel=form;
        while(panel.Name!="BackgroundElement" && VisualTreeHelper.GetParent(panel) is FrameworkElement parent)panel=parent;
        await capture("Support-Collection",panel);
        var save=DescendantsOf<Button>(panel).First(b=>b.Content as string=="Save");
        ((IInvokeProvider)new ButtonAutomationPeer(save).GetPattern(PatternInterface.Invoke)).Invoke();
        await grouping.WaitAsync(TimeSpan.FromSeconds(5));
        if(db.Get(CollectionKey(row))!=tag)throw new IOException("Missing saved collection.");
        visit("Home");visit("Projects");await Task.Delay(360);
        var filter=DescendantsOf<ComboBox>(Body).First(b=>b.Items.Contains(tag));
        filter.SelectedIndex=filter.Items.IndexOf(tag);
        await Task.Delay(300);
        if(projectsView.Collection!=tag)throw new IOException("Missing collection filter.");
        await capture("Support-GroupedProjects",null);
        mark("Bilingual collection saved and filtered after navigation");
        await Import(false,Path.Combine(AppContext.BaseDirectory,"fixtures","dub.wav"));
        var source=current!;
        new CaptionTrack(db,source.Id).Save([new(.125,2.35,"আমার নাম জাকির।"),new(2.4,5.1,"বাংলাদেশে থাকি।")]);
        new CaptionTrack(db,source.Id,true).Save([new(.125,2.35,"My name is Zakir."),new(2.4,5.1,"I live in Bangladesh.")]);
        visit(SpeechText);await Task.Delay(450);
        if(Has("asr_bn"))
        {
            DescendantsOf<ComboBox>(Body).First(b=>b.Header as string=="Spoken language").SelectedIndex=2;
            await modal("Support-Batch",()=>Press(Body,"Batch"));
        }
        DescendantsOf<ComboBox>(Body).First(b=>b.Header as string=="Transcript").SelectedIndex=1;
        await Task.Delay(400);
        await capture("Support-Translation",null);
        await modal("Support-CaptionExport",()=>Press(Body,"Export captions"));
        visit("Flows");await Task.Delay(400);
        Scroll.ChangeView(null,Scroll.ScrollableHeight,null,true);
        await capture("Support-OrderedSteps",null);
        visit(TrainingPage);await capture("Support-Training",null);
        Fullscreen();await Task.Delay(540);
        if(AppWindow.Presenter.Kind!=Microsoft.UI.Windowing.AppWindowPresenterKind.FullScreen)throw new IOException("Full screen failed.");
        await capture("Support-Fullscreen",null);
        Fullscreen();await Task.Delay(520);
        mark("Full screen restored "+(AppWindow.Presenter.Kind!=Microsoft.UI.Windowing.AppWindowPresenterKind.FullScreen));
        mark("Finished supporting checks");
    }
}
#endif
