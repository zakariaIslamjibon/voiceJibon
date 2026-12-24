using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Automation;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    int packFilter, languageFilter;
    string prioritizePack = "";
    void BrowseModels(string id)
    {
        prioritizePack=id;
        packFilter=languageFilter=0;
        Go("AI models");
    }
    static string PackLanguage(string id) => id switch
    {
        "en"=>"English", "swara" or "asr_bn" or "bn"=>"Bengali", "asr"=>"Multilingual", _=>"Voice conversion"
    };
    async Task ManagePack(ModelInfo model)
    {
        if (active!=null) throw new IOException("Finish the current task before changing voice packs.");
        bool install=!model.Installed;
        if (install && model.Id=="bn" && !Noncommercial) { BrowseModels("bn"); return; }
        if (install ? !await ReviewPack(model) : !await Confirm("Remove local model?",
            $"{model.Name}\nRemoving this pack stops offline use until you download it again. Your projects and recordings will stay on this PC.","Remove",destructive:true)) return;
        if (health?.Models.FirstOrDefault(m=>m.Id==model.Id)!=model)
            throw new IOException("Pack status changed. Refresh the model manager.");
        try
        {
            await Run((install?"Download · ":"Remove · ")+model.Name,
                new {action=install?"install":"remove",voice=model.Id,noncommercial=Noncommercial},
                retry: install ? ()=>ManagePack(model) : null);
        }
        finally { await Check(); }
        if (health==null || Has(model.Id)!=install) throw new IOException("Could not verify the pack. Refresh AI models.");
        Say(install ? "Pack installed. Choose the voice when you are ready." : "Model removed. Your recordings are unchanged.");
    }
    void Models()
    {
        Add(Pair(Heading("AI model manager"),Row(Quiet("Return to editor",()=>Go("Create speech"),"\uE72B"),
            Quiet("Refresh",()=>Safe(Check),"\uE72C"))));
        if (health is not { } status)
        {
            Add(Label("Model status unavailable",19,true),Label("Restart the local engine with Refresh. Saved takes are still available."),
                Btn("Generation history",()=>Go("Generation history")));
            return;
        }
        var packs=status.Models;
        var installed=packs.Where(m=>m.Installed).ToArray();
        Add(Col(Accent($"{installed.Length} installed   /   {packs.Length} packs     ·     About {installed.Sum(m=>m.Mb)} MB installed"),
            Label(status.Device+"   ·   Installed packs work offline. Downloads require your approval and a network connection.",14,false,true)));
        var filter=CompactChoice("Availability",["All packs","Installed","Available to download"],packFilter);
        var language=CompactChoice("Language",["All languages","Bengali","English","Multilingual","Voice conversion"],languageFilter);
        var rows=Col();rows.Spacing=Token("SpaceSmall");
        void Draw()
        {
            rows.Children.Clear(); packFilter=filter.SelectedIndex; languageFilter=language.SelectedIndex;
            foreach(var m in packs.OrderByDescending(m=>m.Id==prioritizePack).ThenByDescending(m=>m.Installed))
            {
                if(packFilter==1 && !m.Installed || packFilter==2 && m.Installed ||
                    languageFilter>0 && PackLanguage(m.Id)!=(string)language.SelectedItem) continue;
                var line=Col(Label(m.Name,17,true),Label(m.License,13,false,true));
                line.Spacing=4;
                var detail=$"{m.Mb} MB   ·   {PackLanguage(m.Id)}"+(m.Id=="swara"?"   ·   CPU only":"");
                line.Children.Add(m.Installed ? Accent("Installed   ·   "+detail,13) : Label("Available   ·   "+detail,13,false,true));
                var manage=Btn(m.Installed?"Remove":"Review download",()=>Safe(()=>ManagePack(m)));
                AutomationProperties.SetName(manage,manage.Content+" "+m.Name);
                var actions=Row();
                if(m.Installed)
                {
                    if(m.Id is "swara" or "bn" or "en")
                        actions.Children.Add(Quiet("Voices",()=>{filterBengali=m.Id!="en";voiceFilter=5;voiceQuery="";Go("Voice library");},"\uE720"));
                    actions.Children.Add(Quiet("Unload",()=>Safe(async ()=>{
                        await Run("Unload · "+m.Name,new {action="unload",voice=m.Id});Say("Model unloaded from memory.");
                    }),"\uE74A"));
                }
                if(m.Id=="bn")
                {
                    var terms=new CheckBox {Content=Label("I will use MMS only for noncommercial purposes."),IsChecked=Noncommercial};
                    void ConsentState()=>manage.IsEnabled=m.Installed||Noncommercial;
                    terms.Click+=(_,_)=>{db.Put("nc",terms.IsChecked==true?"yes":"no"); ConsentState();};
                    ConsentState(); line.Children.Add(terms);
                }
                actions.Children.Add(manage);
                actions.VerticalAlignment=VerticalAlignment.Center;
                rows.Children.Add(Split(line,actions,306,true));
                var divider=Rule();divider.Margin=new(0,4,0,4);rows.Children.Add(divider);
            }
            if(rows.Children.Count==0) rows.Children.Add(Label("No packs match these filters. Try All packs or All languages.",16));
        }
        filter.SelectionChanged+=(_,_)=>Draw(); language.SelectionChanged+=(_,_)=>Draw();
        Draw();
        Add(Columns(filter,language,new GridLength(1,GridUnitType.Star)),rows,Row(Quiet("Offline model folder",()=>Folder("models"),"\uE8B7"),
            Quiet("Voice library",()=>Go("Voice library"),"\uE720"),Quiet("Setup",()=>Go("First-run setup"),"\uE713")));
    }
    void Welcome()
    {
        void Finish(string route)
        {
            if(route=="Create speech" && vm.Draft.Length==0 && profile==null && db.Get("voice")=="" &&
                !Has("en") && Has("swara"))vm.Voice="swara";
            db.Put("setup","seen");Go(route);
        }
        Add(Pair(Heading("Welcome to voiceJibon"),Quiet("Skip setup",()=>Finish("Home"),"\uE72A")),
            Label("Create speech on this PC without an account.",15,false,true),
            Rule(),SectionTitle("Choose a local voice"),
            Label("You can write now and install a pack later. Downloads come from Hugging Face after you review the terms.",15,false,true));
        foreach(var id in new[]{"swara","en"})
        {
            var pack=health?.Models.FirstOrDefault(m=>m.Id==id);
            if(pack==null) continue;
            var use=Btn(pack.Installed?"Choose voice":"Review download",()=>{
                if(!pack.Installed) {Safe(()=>ManagePack(pack));return;}
                voiceQuery="";voiceFilter=id=="en"?5:6;Finish("Voice library");
            });
            AutomationProperties.SetName(use,(string)use.Content+" · "+pack.Name);
            Add(Pair(Col(Label(id=="en"?"English (US) · LJ Speech":"Bengali · Tiny Swara",17,true),
                Label($"{pack.Mb} MB   ·   CPU   ·   "+(pack.Installed?"Installed":"Available"),14,false,true)),use));
        }
        if(health==null) Add(Pair(Label(vm.Status),Btn("Refresh",()=>Safe(Check))));
        Add(Rule(),Label("Your device",17,true),Label(health==null?"Waiting for the local engine. You can still write offline.":"Both recommended voices can run on your processor. No dedicated graphics card is required.",15),
            new Expander {Header="Device details",Content=Label((health?.Device??"Checking local engine")+"   ·   "+gpuInfo,14,false,true)},
            Label("Scripts, references and audio stay in local storage. Installed voices work offline. Local files are not encrypted by voiceJibon.",15),
            Row(Btn("Start writing",()=>Finish("Create speech"),"\uE8BD",true),Quiet("All models",()=>Go("AI models"),"\uE950")));
    }
}
