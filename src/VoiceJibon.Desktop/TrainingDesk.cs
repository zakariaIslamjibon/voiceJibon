using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Automation;
using System.Diagnostics;
using Microsoft.EntityFrameworkCore;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    const string TrainingPage="Voice training", DashboardPage="Training dashboard";
    string? trainingProfile;

    Item[] ConfirmedReferences()=>db.Items.AsNoTracking().Where(x=>x.Kind=="reference" && x.Voice=="Consent confirmed")
        .OrderByDescending(x=>x.Created).ToArray().Where(x=>Guid.TryParseExact(x.Id,"N",out _) && File.Exists(x.FileName)).ToArray();

    void TrainingDesk(bool dashboard)
    {
        var profiles=ConfirmedReferences();
        Add(Pair(Heading(dashboard?DashboardPage:"Voice Training"),Row(Btn(dashboard?TrainingPage:DashboardPage,()=>Go(dashboard?TrainingPage:DashboardPage)),Btn("My voices",()=>Go("My voices")))));
        if(!dashboard)
        {
            void Preparation()
            {
                var review=Choice("Recording plan",["Several readings","One authorized reference"]);
                var target=Label("",muted:true);
                void Update()=>target.Text=review.SelectedIndex==0
                    ? "Prepare 3 to 12 recordings. Reserve the last reading for evaluation."
                    : "Use one clean reference. A separate reading will give you a stronger evaluation.";
                review.SelectionChanged+=(_,_)=>Update();Update();
                var requirements=Col(SectionTitle("Before training"),review,target,
                    Label("1   Confirm permission for each recording."),Label("2   Check the voice pack and available storage."),
                    Label("3   Configure training and compare the result."));

                Add(Rule(),Split(requirements,Col(SectionTitle("Training configuration"),
                    Label("Choose an authorized reference and install OpenVoice V2 to unlock training settings.",muted:true),
                    Inspector("Details",LabHardware())),380));
            }
            Add(SectionHint(profiles.Length==0?"Prepare a recording":$"{profiles.Length} available references",
                "Adapt the OpenVoice decoder on this PC. A reference preview does not train a model."),
                Row(Quiet("Recording guide",()=>Go("Voice Lab"),"\uE720"),Quiet("Datasets and rights",()=>Go(DatasetPage),"\uE8B7"),
                    Quiet("Reference preview",()=>Go(ClonePage),"\uE768")),
                Label("Storage, conversion, training and redistribution need separate permission. Withdrawal cannot recall external copies.",14,false,true));
            if(!Has("tone")) Add(Pair(Label("OpenVoice V2 is required for training."),Btn("AI models",()=>Go("AI models"))));
            if(profiles.Length==0)
            {
                Add(SectionHint("Prepare your recordings","Use your own voice or explicit speaker authorization. Choose clear recordings of one person speaking different sentences."),
                    Row(Btn("Import reference",()=>Safe(()=>Import(true)),"\uE8E5",true)));
                Preparation();
                return;
            }
            if(Has("tone")) Training(profiles);
            else Add(SectionTitle("Training references"),
                Label($"{profiles.Length} reference recordings on this PC. Review the model terms before opening training settings."),
                Inspector("Processing device",LabHardware()));
            return;
        }
        var trained=profiles.Select(p=>(Source:p,History:new CheckpointHistory(p,db))).Where(x=>File.Exists(x.History.Active)).ToArray();
        Add(SectionHint($"Saved checkpoints   {trained.Length}   ·   Available references   {profiles.Length}","Validation loss measures a model objective. Check the audio separately for pronunciation, speaker match and pacing."));
        if(trained.Length==0)
            Add(Split(Col(SectionTitle("Your first evaluation"),
                Label("Hold out one recording, complete an epoch and compare two readings of the same sentence. One previous checkpoint can be restored.",15),
                Btn("Prepare a voice",()=>Go(TrainingPage),"\uE710",true)),
                Inspector("Details",LabHardware()),368));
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
            if(saved.Metrics.Length>0)
            {
                var revision=history.Revision();
                graph.Children.Add(Btn("Export metrics",()=>Safe(async ()=>{
                    var file=await SaveAs("training-metrics","csv");
                    if(file==null) return;
                    if(active!=null || !ConfirmedReferences().Any(item=>item.Id==source.Id))
                        throw new IOException("Check the source and wait for training to finish.");
                    await history.ExportMetrics(file,revision,saved.Metrics);
                    Say("Training metrics exported.");
                }),"\uE74E"));
            }
            Add(Rule(),Pair(Label(source.Title,18,true),Accent(state)),Label(backup,14,false,true),
                Row(Btn("Configure",()=>{trainingProfile=source.Id;Go(TrainingPage);}),Btn("Play reference",()=>Safe(()=>PlayItem(source))),evaluate));
            var pair=db.Get("training-pair-"+source.Id).Split('|');
            if(pair.Length==2 && db.Items.Find(pair[0]) is Item a && db.Items.Find(pair[1]) is Item b)
                Add(Row(Label("Last comparison",14,true),Btn("Reference only",()=>Safe(()=>PlayItem(a))),Btn("Fine-tuned",()=>Safe(()=>PlayItem(b)))));
            Add(Inspector("Details",Col(Label(detail),graph),labAdvanced));
        }
        Add(Rule(),Pair(SectionHint("Training tasks","View live progress or cancel a running job. A completed epoch can be resumed."),Btn("Background tasks",()=>Go("Background tasks"))));
        if(trained.Length>0) Add(Inspector("Hardware snapshot",LabHardware(),labAdvanced));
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
