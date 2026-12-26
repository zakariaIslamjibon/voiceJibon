#if VOICEJIBON_UI_TEST && VOICEJIBON_DESIGN_REVIEW
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    async Task ReviewSpeakingSpeed(string folder,Action<string> mark)
    {
        void Check(bool valid,string label)
        {
            if(!valid)throw new IOException("Failed rate check "+label);
            mark("Pass "+label);
        }
        muted=true;
        Check(freshReview && !db.Items.Any() && Has("swara") && Has("en"),"Fresh speed library");
        const string bn="আজ সকালে আমরা নদীর পাড় ধরে হেঁটে বাজারে গেলাম।";
        const string en="We walked along the river to the market this morning.";
        Slider Rate()=>DescendantsOf<Slider>(Body).Single(b=>AutomationProperties.GetName(b)=="Speaking speed");
        foreach(var (voice,text) in new[]{("en",en),("swara",bn),("bilingual",bn+" "+en)})
        {
            var project=ScriptProject.New(voice,"Speech",text,voice);
            await UseProject(project);
            await Task.Delay(350);
            var seconds=new List<double>();
            foreach(var speed in new[]{.80,1.25})
            {
                Rate().Value=speed;
                await Task.Delay(160);
                SaveDraft();
                await Generate(text);
                var take=current??throw new IOException("Missing speed take");
                Check(take.Script==text && take.Voice==voice && Math.Abs(FromTake(take).Options.Speed-speed)<.001,
                    voice+" take settings "+speed);
                seconds.Add(analysis!.seconds);
            }
            Check(seconds[1]<seconds[0]*.95,voice+" actual durations "+string.Join(", ",seconds));
            var selected=current!;
            await UseProject(ScriptProject.New("Switch","Speech","","en"));
            await UseProject(Documents.Read(project.Id)!);
            await Task.Delay(350);
            Check(current?.Id==selected.Id && Math.Abs(Rate().Value-1.25)<.001 && scriptBox!.Text==text,
                voice+" selection and rate restored");
            var file=Path.Combine(folder,voice+"-fast.wav");
            await ExportTake(current!,session.ExportContext!,file);
            Check(Media.Scan(file).PcmHash==analysis!.PcmHash,voice+" restored export");
            var reset=DescendantsOf<Button>(Body).Single(b=>AutomationProperties.GetName(b)=="Reset speed to 1.00x");
            ((IInvokeProvider)new ButtonAutomationPeer(reset).GetPattern(PatternInterface.Invoke)).Invoke();
            await Task.Delay(200);
            Check(vm.Speed==1 && Rate().Value==1 && current?.Id==selected.Id,voice+" reset kept take");
        }
        mark("Finished rate checks");
    }
}
#endif
