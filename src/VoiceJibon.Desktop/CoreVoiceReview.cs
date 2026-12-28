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
    async Task ReviewCoreVoice(string folder,Action<string> mark,Func<string,FrameworkElement?,Task> capture,bool restart)
    {
        muted=true;
        const string script="নদীর ধারে ছোট্ট একটি বাড়ি। Please keep your ticket ready.\rস্টেশনে পৌঁছাতে সময় লাগবে ২৫–৩০ মিনিট।";
        var proof=Path.Combine(folder,"mixed-project.txt");
        void Check(bool ok,string label)
        {
            if(!ok) throw new IOException("Core Voice check failed. "+label);
            mark("Pass "+label);
        }
        ComboBox ListControl(string title)=>DescendantsOf<ComboBox>(Body).Single(b=>AutomationProperties.GetName(b)==title);
        ComboBox StyleControl()=>ListControl("Reading style");
        Slider Rate()=>DescendantsOf<Slider>(Body).Single(b=>AutomationProperties.GetName(b)=="Speaking speed");
        async Task Categories(bool save)
        {
            reviewDialog=null;
            var task=EditCategories(()=>Go("Voice library"));
            for(int n=0;n<50 && reviewDialog==null;n++) await Task.Delay(80);
            await Task.Delay(450);
            if(reviewDialog?.Content is not FrameworkElement panel)throw new IOException("Missing categories");
            var actor=DescendantsOf<ComboBox>(panel).Single();
            actor.SelectedItem="Tiny Swara M + Piper";
            foreach(string name in new[]{"Narration","Learning"})
                DescendantsOf<CheckBox>(panel).Single(b=>b.Content as string==name).IsChecked=true;
            actor.SelectedItem="Tiny Swara F";
            DescendantsOf<CheckBox>(panel).Single(b=>b.Content as string=="Learning").IsChecked=true;
            while(panel.Name!="BackgroundElement" && VisualTreeHelper.GetParent(panel) is FrameworkElement parent)
                panel=parent;
            if(save) await capture("VoiceCategories",panel);
            var button=DescendantsOf<Button>(panel).First(b=>b.Name==(save?"PrimaryButton":"CloseButton"));
            ((IInvokeProvider)new ButtonAutomationPeer(button).GetPattern(PatternInterface.Invoke)).Invoke();
            await task.WaitAsync(TimeSpan.FromSeconds(12));
            await Task.Delay(400);
        }
        Check(Has("swara") && Has("en") && Has("tone") && Has("asr_bn") && Has("asr") && !Has("bn"),
            "Five offline packs and no MMS dependency");
        if(!restart)
        {
            Check(freshReview && !db.Items.Any(),"Clean isolated library");
            foreach(string narrator in new[]{"swara","swara_m","en","bilingual","bilingual_m"})
            {
                await Audition(narrator);
                await Task.Delay(300);
                Check(auditionReader?.FileName==Demo(narrator) && auditionReader!.CurrentTime.TotalSeconds>0 &&
                    current==null && !db.Items.Any(),"Initial sample "+narrator);
                StopAudition();
            }
            Go("Voice library");
            await Task.Delay(500);
            await Categories(false);
            Check(db.Get(VoiceCategories.Key("bilingual_m"))=="","Cancel category changes");
            await Categories(true);
            ListControl("Filter voices").SelectedItem="Learning";
            await Task.Delay(350);
            var cards=DescendantsOf<Button>(Body).Select(b=>AutomationProperties.GetName(b))
                .Where(n=>n.StartsWith("Use in speech for ")).ToArray();
            Check(cards.Length==2 && cards.Contains("Use in speech for Tiny Swara M + Piper") &&
                cards.Contains("Use in speech for Tiny Swara F"),"Filter original voices by category");
            await capture("CoreLibrary",null);
            var project=ScriptProject.New("Core Voice","Speech",script,"bilingual");
            await UseProject(project);
            await Task.Delay(500);
            var voice=ListControl("Voice and model");
            voice.SelectedIndex=Array.FindIndex(voice.Items.Cast<string>().ToArray(),s=>s.Contains("Swara M"));
            await Task.Delay(200);
            Check(vm.Voice=="bilingual_m" && Readiness(script)==SpeechState.Ready,"Select mixed male Bengali narrator");
            var style=StyleControl();
            var seconds=new List<double>();
            foreach(var name in new[]{"Calm","Lively","Storytelling"})
            {
                style.SelectedItem=name;
                await Task.Delay(200);
                var expected=ReadingStyle.Choices.Single(x=>x.Name==name);
                Check(style.SelectedIndex>=0 && Math.Abs(vm.Speed-expected.Speed)<.001 &&
                    pause==expected.Pause && options.ParagraphPause==expected.Paragraph,name+" controls");
                SaveDraft();
                await Generate(script);
                Check(current is {Voice:"bilingual_m",Script:script} && analysis!.seconds>2,name+" mixed speech");
                seconds.Add(analysis!.seconds);
                mark($"{name} {analysis.seconds:F3} s");
            }
            Check(seconds[1]<seconds[2] && seconds[2]<seconds[0],"Rendered delivery lengths");
            var take=current!;
            File.WriteAllLines(proof,[project.Id,take.Id,Media.Scan(take.FileName).PcmHash]);
            await UseProject(ScriptProject.New("Other project","Speech","সবার জন্য শুভকামনা।","swara_m"));
            await Task.Delay(400);
            StyleControl().SelectedItem="Calm";
            await Task.Delay(150);
            Check(options.Pitch==-1 && pause==400 && options.ParagraphPause==850,"Original voice pitch and pauses");
            Rate().Value=1.25;
            Check(StyleControl().SelectedIndex==-1,"Slider edit shows custom delivery");
            StyleControl().SelectedItem="Natural";
            await Task.Delay(180);
            Check(vm.Speed==1 && pause==180 && options.ParagraphPause==null && options.Pitch==0,"Natural resets linked pauses and pitch");
            await UseProject(Documents.Read(project.Id)!);
            await Task.Delay(450);
            Check(current?.Id==take.Id && StyleControl().SelectedItem as string=="Storytelling","Restored project and selected take");
            await capture("CoreVoice",null);
            mark("Finished core render");
            return;
        }
        await ResumeSpeech();
        await Task.Delay(500);
        var saved=File.ReadAllLines(proof);
        Check(db.Get(VoiceCategories.Key("bilingual_m"))=="Narration|Learning" &&
            db.Get(VoiceCategories.Key("swara"))=="Learning","Multiple voice categories across restart");
        Check(Documents.Active==saved[0] && vm.Voice=="bilingual_m" && current?.Id==saved[1] &&
            StyleControl().SelectedItem as string=="Storytelling" && scriptBox!.Text==script &&
            Documents.Read(saved[0])!.Takes.Length==3,"Cold launch with original text, style, narrator and three takes");
        await Audition("bilingual_m");
        Check(auditionReader?.FileName==current?.FileName,"Saved take preferred over demo");
        StopAudition();
        PlayDemo("bilingual_m");
        Check(auditionReader?.FileName==Demo("bilingual_m") && current?.Id==saved[1],"Sample leaves selected recording intact");
        StopAudition();
        var path=Path.Combine(folder,"core-voice.wav");
        await ExportTake(current!,session.ExportContext!,path);
        Check(Media.Scan(path).PcmHash==saved[2],"Exact selected PCM after restart");
        mark("Finished core restart");
    }
}
#endif
