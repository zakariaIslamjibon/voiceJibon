#if VOICEJIBON_UI_TEST && VOICEJIBON_DESIGN_REVIEW
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    async Task CheckLibrarySelection(string folder,Action<string> mark,Func<string,FrameworkElement?,Task> capture,bool restart)
    {
        void Check(bool value,string label)
        {
            if(!value) throw new IOException("Failed library selection "+label);
            mark("Pass "+label);
        }
        T Find<T>(string name) where T:FrameworkElement =>
            DescendantsOf<T>(Body).FirstOrDefault(x=>AutomationProperties.GetName(x)==name)
                ?? throw new IOException("Failed library selection control "+name);
        async Task Click(string label)
        {
            var button=Find<Button>(label);
            Check(button.IsEnabled,label+" enabled");
            ((IInvokeProvider)new ButtonAutomationPeer(button).GetPattern(PatternInterface.Invoke)).Invoke();
            await Task.Delay(420);
            Root.UpdateLayout();
        }
        async Task Library(bool compatible=false)
        {
            voiceFilter=compatible ? 1 : 0;
            voiceQuery="";voiceStyle=0;
            Go("Voice library");
            await Task.Delay(420);
            Check(page=="Voice library","Opened Voice Library");
        }
        async Task Choose(string id,bool pitch)
        {
            var voice=LocalVoice.Get(id)!;
            await Click("Use in speech for "+voice.Title);
            Check(page=="Create speech" && vm.Voice==id && profile==null &&
                Find<ComboBox>("Language").SelectedItem as string==voice.Language &&
                (Find<ComboBox>("Voice and model").SelectedItem as string)?.StartsWith(voice.Title)==true,
                id+" editor choice");
            var advanced=Find<Expander>("Advanced settings");
            advanced.IsExpanded=true;
            await Task.Delay(380);
            var visible=true;
            for(DependencyObject? c=Find<Slider>("Voice pitch");c!=null;c=VisualTreeHelper.GetParent(c))
                if(c is UIElement{Visibility:Visibility.Collapsed}) visible=false;
            Check(visible==pitch,id+" pitch availability");
            Check(Documents.Read(Documents.Active) is { } p && p.Options.Language==voice.Language &&
                p.Voice==id && p.Script==vm.Draft,id+" saved settings");
        }
        const string mixed="আজ নদীর ধারে বৃষ্টি হচ্ছে। We will wait here.";
        const string draft="আজ VJ নদীর ধারে হাঁটব।";
        const string rules="VJ=আমরা";
        var proof=Path.Combine(folder,"voice-choices.txt");
        muted=true;
        Check(Has("swara") && Has("en") && !Has("bn"),"Tiny Swara and Piper only");
        if(!restart)
        {
            Check(freshReview && !db.Items.Any(),"Isolated empty project store");
            var a=ScriptProject.New("Rain","Speech",mixed,"en");
            await UseProject(a);
            await Task.Delay(360);
            await Library();
            await Choose("bilingual",false);
            Check(generateButton!.IsEnabled,"Mixed script ready");
            await Generate(mixed);
            var first=current!;
            Check(first.Voice=="bilingual" && first.Script==mixed,"Rendered mixed original");
            await Library();
            await Choose("swara",true);
            Check(!generateButton!.IsEnabled && Readiness(mixed)==SpeechState.WrongLanguage &&
                scriptBox!.Text==mixed && current?.Id==first.Id,"Incompatible draft and current audio protected");
            await Generate(mixed);
            Check(db.Items.Count()==1 && current?.Id==first.Id,"No unintended generation");
            await Library();
            await Click("Review packs for MMS Bengali");
            Check(page=="AI models" && prioritizePack=="bn" && vm.Draft==mixed && vm.Voice=="swara" &&
                current?.Id==first.Id && !Has("bn"),"Missing model review preserved draft and take");
            await Library();
            await Choose("bilingual",false);
            Check(current?.Id==first.Id && generateButton!.IsEnabled,"Returned to installed original");
            var b=ScriptProject.New("Walk","Speech",draft,"bilingual");
            await UseProject(b with {Options=b.Options with {ProjectRules=rules,Pitch=1,Speed=1.1}});
            await Task.Delay(350);
            await Library(true);
            Check(!DescendantsOf<Button>(Body).Any(c=>AutomationProperties.GetName(c)=="Use in speech for LJ Speech"),
                "Compatible filter excludes English");
            await Choose("swara",true);
            Check(generateButton!.IsEnabled && ScriptReading(draft)=="আজ আমরা নদীর ধারে হাঁটব।",
                "Bengali project pronunciation used");
            await Generate(draft);
            var female=current!;
            Check(female.Voice=="swara" && female.Script==draft,"Original text kept for Swara F");
            await Library(true);
            await Choose("swara_m",true);
            Check(current?.Id==female.Id && Documents.Read(b.Id)!.Selected==female.Id &&
                Find<Slider>("Voice pitch").Value==1 && options.ProjectRules==rules,"Retained original selection and pitch");
            await capture("PreviousVoice",null);
            await Generate(draft);
            var male=current!;
            Check(male.Voice=="swara_m" && male.Script==draft && male.Id!=female.Id,"Saved Swara M independently");
            await UseProject(Documents.Read(a.Id)!);
            await Task.Delay(350);
            Check(current?.Id==first.Id && vm.Voice=="bilingual" && scriptBox!.Text==mixed &&
                options.Pitch==0 && options.ProjectRules==null,"Mixed project fully restored");
            await UseProject(Documents.Read(b.Id)!);
            await Task.Delay(350);
            Check(current?.Id==male.Id && vm.Voice=="swara_m" && scriptBox!.Text==draft &&
                options.Pitch==1 && options.ProjectRules==rules,"Bengali project fully restored");
            SaveDraft();
            File.WriteAllLines(proof,[a.Id,b.Id,first.Id,female.Id,male.Id]);
            mark("Finished library selection generation");
            return;
        }
        var proofIds=File.ReadAllLines(proof);
        await ResumeSpeech();
        await Task.Delay(400);
        Check(Documents.Active==proofIds[1] && current?.Id==proofIds[4] && vm.Voice=="swara_m" &&
            scriptBox!.Text==draft && options.ProjectRules==rules && options.Pitch==1 &&
            Math.Abs(vm.Speed-1.1)<.001 && db.Items.Count()==3,"Exact Bengali selection reopened");
        Check(generateButton!.IsEnabled && Find<ComboBox>("Voice and model").SelectedItem as string=="Tiny Swara M",
            "Reopened editor ready");
        await ExportTake(current!,session.ExportContext!,Path.Combine(folder,"library-bengali.wav"));
        await UseProject(Documents.Read(proofIds[0])!);
        await Task.Delay(350);
        Check(current?.Id==proofIds[2] && vm.Voice=="bilingual" && scriptBox!.Text==mixed &&
            options.Pitch==0 && options.ProjectRules==null && generateButton!.IsEnabled,"Reopened mixed project");
        await ExportTake(current!,session.ExportContext!,Path.Combine(folder,"library-mixed.wav"));
        mark("Finished library selection restart");
    }
}
#endif
