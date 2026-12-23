using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.Diagnostics;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    const string DeveloperPage="Developer API";
    SpeechRequest handoff=new("swara_m","",1,180);
    ServiceContract? liveContract;
    int contractGeneration;
    void DeveloperDesk()
    {
        var status=Label("Reading the local contract…",14,false,true);
        var details=Col();
        var ticket=++contractGeneration;
        liveContract=null;
        Add(Pair(Heading(DeveloperPage),Row(Btn("Refresh",()=>Go(DeveloperPage)),Btn("Integrations",()=>Go("Integrations")))),
            SectionHint("Desktop session","The engine accepts authenticated requests from this PC. The desktop manages its own session. No port or access token is shared."),
            status,details);
        Safe(async ()=>
        {
            try
            {
                var sw=Stopwatch.StartNew();
                var check=await api.Check();
                var contract=await api.Contract();
                if(ticket!=contractGeneration || page!=DeveloperPage)return;
                status.Text=$"Connected   ·   Health and schema in {sw.ElapsedMilliseconds} ms   ·   {check.Models.Count(m=>m.Installed)} of {check.Models.Length} packs installed";
                var summary=Col();
                foreach(var pack in check.Models)
                    summary.Children.Add(Pair(Label(pack.Name,14),Label(pack.Installed?"Installed":"Available",14,false,true)));
                details.Children.Add(Pair(SectionHint($"{contract.Title}   ·   {contract.Version}",$"OpenAPI {contract.Standard}   ·   HTTP operations from this engine"),
                    Btn("Save schema",()=>Safe(async ()=>
                    {
                        var path=await SaveAs("voiceJibon-openapi","json");
                        if(path==null)return;
                        await DeveloperFiles.Save(path,contract.Json);Say("Saved the local OpenAPI document.");
                    }))));
                var filter=new TextBox{Header="Filter operations",PlaceholderText="Method or path",MaxLength=120};
                var operations=Col();
                void Show()
                {
                    operations.Children.Clear();
                    foreach(var line in contract.Operations.Where(x=>x.Contains(filter.Text.Trim(),StringComparison.OrdinalIgnoreCase)))
                        operations.Children.Add(Label(line,15));
                    if(operations.Children.Count==0)operations.Children.Add(Label("No matching operations.",14,false,true));
                }
                filter.TextChanged+=(_,_)=>Show();Show();
                details.Children.Add(filter);
                details.Children.Add(operations);
                details.Children.Add(FoldSet("Model availability",summary));
                details.Children.Add(Label("The contract describes HTTP requests. Event streams and the isolated Python client are documented separately in docs/API.md.",14,false,true));
                liveContract=contract;
            }
            catch
            {
                if(ticket==contractGeneration && page==DeveloperPage)
                    status.Text="The engine did not return a usable contract. Check the local installation and refresh.";
            }
        });
    }

    void HandoffDesk()
    {
        Add(Pair(Heading("Integrations"),Row(Btn(DeveloperPage,()=>Go(DeveloperPage)),Btn("AI models",()=>Go("AI models")))),
            SectionHint("Python speech request","Prepare a local JSON file for the source client. It contains your script and voice settings. Save it only in a trusted location."));
        string[] voices=["swara","swara_m","en"];
        var voice=Choice("Base voice",["Tiny Swara F · Bengali","Tiny Swara M · Bengali","Piper · English"],Array.IndexOf(voices,handoff.Voice));
        var speed=Number("Speed",handoff.Speed,.6,1.6);
        var pause=Number("Pause (ms)",handoff.Pause,0,3000);
        pause.SmallChange=10;
        var script=new TextBox{Header="Script",AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,MaxLength=50000,
            PlaceholderText="Enter a script for the selected voice",MinHeight=115,MaxHeight=250,Text=handoff.Text};
        var status=Label("",14,false,true);
        SpeechRequest Request()
        {
            if(!double.IsFinite(pause.Value) || pause.Value!=Math.Truncate(pause.Value))throw new IOException("Enter a whole number of milliseconds.");
            return new(voices[voice.SelectedIndex],script.Text,speed.Value,(int)pause.Value);
        }
        void Changed()
        {
            if(voice.SelectedIndex<0)return;
            handoff=new(voices[voice.SelectedIndex],script.Text,double.IsFinite(speed.Value)?speed.Value:1,
                double.IsFinite(pause.Value)?(int)pause.Value:180);
            var pack=handoff.Voice=="en"?"en":"swara";
            status.Text=Has(pack)?"Voice pack installed on this PC.":"Install this pack before running the Python client.";
        }
        voice.SelectionChanged+=(_,_)=>Changed();script.TextChanged+=(_,_)=>Changed();
        speed.ValueChanged+=(_,_)=>Changed();pause.ValueChanged+=(_,_)=>Changed();Changed();
        var pathInfo=Label("Run in the source repository with a new WAV destination. Install the required voice and review its terms first.",14,false,true);
        var command=new TextBox{Header="PowerShell",IsReadOnly=true,TextWrapping=TextWrapping.Wrap,
            Text=@".venv\Scripts\python.exe ai-engine\voicejibon_client.py request.json output.wav --request"};
        Add(Pair(voice,Pair(speed,pause,true),true),status,script,Row(
            Btn("Save request",()=>Safe(async ()=>
            {
                var json=Request().Json();
                var path=await SaveAs("request","json");if(path==null)return;
                await DeveloperFiles.Save(path,json);Say("Saved the speech request.");
            }),"\uE74E",true),Btn("Clear script",()=>script.Text="")),
            Rule(),Label("Run with the local client",18,true),pathInfo,command,
            Label("This form keeps its draft in this window. The file includes no credentials, references or training permissions. External services and plug-ins are unavailable.",14,false,true));
    }
}
