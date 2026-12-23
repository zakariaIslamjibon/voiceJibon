using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Automation;
using System.Diagnostics;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    const string TrainingPage="Voice training", DashboardPage="Training dashboard";
    string? trainingProfile;

    Item[] ConfirmedReferences()=>db.Items.Where(x=>x.Kind=="reference" && x.Voice=="Consent confirmed")
        .OrderByDescending(x=>x.Created).ToArray().Where(x=>File.Exists(x.FileName)).ToArray();

    void TrainingDesk(bool dashboard)
    {
        var profiles=ConfirmedReferences();
        Add(Pair(Heading(page),Row(Btn(dashboard?TrainingPage:DashboardPage,()=>Go(dashboard?TrainingPage:DashboardPage)),Btn("My voices",()=>Go("My voices")))));
        if(!dashboard)
        {
            Add(Label("Fine-tune part of the OpenVoice decoder on this PC. A personal reference needs separate training permission. Private datasets and conditioned previews stay outside this workflow.",15,false,true));
            if(!Has("tone")) Add(Pair(Label("OpenVoice V2 is required."),Btn("AI models",()=>Go("AI models"))));
            if(profiles.Length==0)
            {
                Add(SectionHint("Prepare your recordings","Use your own voice or explicit speaker authorization. Choose clear recordings of one person speaking different sentences."),
                    Row(Btn("Import reference",()=>Safe(()=>Import(true)),"\uE8E5",true),Btn("Voice Lab",()=>Go("Voice Lab"))));
                return;
            }
            if(Has("tone")) Training(profiles);
            return;
        }
        var trained=profiles.Select(p=>(Source:p,History:new CheckpointHistory(p,db))).Where(x=>File.Exists(x.History.Active)).ToArray();
        Add(SectionHint($"Saved checkpoints   {trained.Length}   ·   Available references   {profiles.Length}","Validation loss measures a model objective. Check the audio separately for pronunciation, speaker match and pacing."));
        if(trained.Length==0)
            Add(Btn("Prepare a voice",()=>Go(TrainingPage),"\uE710",true));
        foreach(var (source,history) in trained)
        {
            var saved=history.Read();
            var enabled=db.Get("trained-"+source.Id)=="yes";
            var state=enabled?"Enabled":"Disabled";
            var detail=saved.Metrics.LastOrDefault() is Metric metric
                ?$"Epoch {metric.Epoch}   ·   Loss {metric.Loss:F5}   ·   Validation {metric.Validation:F5}"
                :"No matching epoch report";
            var backup=File.Exists(history.Previous)?"Previous checkpoint available":"No previous checkpoint";
            var graph=Col();
            var peak=Math.Max(.000001,saved.Metrics.Select(m=>m.Validation).DefaultIfEmpty().Max());
            foreach(var m in saved.Metrics.TakeLast(10))
            {
                var bar=new ProgressBar{Maximum=peak,Value=m.Validation};
                AutomationProperties.SetName(bar,$"Epoch {m.Epoch} validation loss {m.Validation:F5}");
                graph.Children.Add(Pair(Label($"Epoch {m.Epoch}   ·   {m.Validation:F5}"),bar,true));
            }
            graph.Children.Add(Label(saved.Text,14,false,true));
            var takeNames=saved.Takes.Select(id=>profiles.FirstOrDefault(p=>p.Id==id)?.Title??"Missing reference").ToArray();
            if(takeNames.Length>0)graph.Children.Add(Label("Selected recordings in order\n"+string.Join("\n",takeNames),14));
            var evaluate=Btn("Compare speech",()=>Safe(async ()=>{
                var script=new TextBox{Header="Test sentence",Text=CloneSession.Scripts[0],AcceptsReturn=true,MaxLength=300,TextWrapping=TextWrapping.Wrap,MinHeight=90};
                var voice=Choice("Source voice",["Tiny Swara F · Bengali","Tiny Swara M · Bengali","Piper · English"]);
                var grant=new CheckBox{Content=Label("I have permission to generate and save both comparison clips in the ordinary local library.")};
                if(!await Confirm("Compare this checkpoint",Col(voice,script,grant,Label("This creates two library items. Existing trained playback settings stay unchanged.",14,false,true)),"Generate pair"))return;
                if(grant.IsChecked!=true) throw new IOException("Confirm permission before generating a comparison.");
                await CompareCheckpoint(source,script.Text,new[]{"swara","swara_m","en"}[voice.SelectedIndex]);
                if(page==DashboardPage)Go(page);
            }));
            evaluate.IsEnabled=saved.Metrics.Length>0 && Has("tone");
            Add(Rule(),Pair(Label(source.Title,18,true),Accent(state)),Label(detail),Label(backup,14,false,true),
                Row(Btn("Configure",()=>{trainingProfile=source.Id;Go(TrainingPage);}),Btn("Play reference",()=>Safe(()=>PlayItem(source))),evaluate));
            var pair=db.Get("training-pair-"+source.Id).Split('|');
            if(pair.Length==2 && db.Items.Find(pair[0]) is Item a && db.Items.Find(pair[1]) is Item b)
                Add(Row(Label("Last comparison",14,true),Btn("Reference only",()=>Safe(()=>PlayItem(a))),Btn("Fine-tuned",()=>Safe(()=>PlayItem(b)))));
            Add(FoldSet("Epoch report and recordings",graph));
        }
        Add(Rule(),Pair(SectionHint("Training tasks","View live progress or cancel a running job. A completed epoch can be resumed."),Btn("Background tasks",()=>Go("Background tasks"))));
    }

    async Task CompareCheckpoint(Item source,string text,string model)
    {
        if(text.Length>300 || string.IsNullOrWhiteSpace(text) || LocalVoice.Get(model)?.Accepts(SignatureSession.Detect(text))!=true)
            throw new IOException("Use a matching voice and up to 300 characters.");
        if(!ConfirmedReferences().Any(s=>s.Id==source.Id) || new CheckpointHistory(source,db).Read().Metrics.Length==0)
            throw new IOException("The selected checkpoint or reference is unavailable.");
        var a=await Speak(text,source.Id,null,model,source.Title+" · Reference only",useCheckpoint:false);
        var b=await Speak(text,source.Id,null,model,source.Title+" · Fine-tuned",useCheckpoint:true);
        db.Put("training-pair-"+source.Id,a.Id+"|"+b.Id);
    }
}
