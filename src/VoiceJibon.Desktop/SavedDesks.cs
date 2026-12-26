using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Automation;
using Microsoft.EntityFrameworkCore;
namespace VoiceJibon;

public sealed partial class MainWindow
{
    string historyQuery="", historyVoice="", referenceQuery="";
    int historyPeriod,referenceOrder;
    async Task RenameLocal(Item item)
    {
        var name=new TextBox {Header="Name",Text=item.Title,MaxLength=150};
        if (!await Confirm("Rename",name,"Save") || string.IsNullOrWhiteSpace(name.Text)) return;
        var saved=db.Items.Find(item.Id) ?? throw new IOException("This item is no longer available.");
        saved.Title=name.Text.Trim();db.SaveChanges();
        if (current?.Id==item.Id) await Preview(saved);
        Go(page);
    }
    async Task DeleteLocal(Item item)
    {
        if(Documents.Usage(item.Id).Length>0) throw new IOException("This file is in use. Remove its project links before deleting it.");
        string message=item.Kind=="reference"?"The reference audio and its local checkpoints will be deleted. Existing renders will stay in your library.":
            "The local audio and its saved settings will be deleted. Your open draft will stay unchanged.";
        if(!await Confirm("Delete local copy?",item.Title+"\n\n"+message,"Delete",destructive:true)) return;
        DeleteConfirmed(item);
    }
    void DeleteConfirmed(Item item)
    {
        if(active!=null || renderingParagraphs || renderingDub) throw new IOException("Wait for the current job before deleting.");
        if(Documents.Usage(item.Id).Length>0) throw new IOException("This file is now in use.");
        if(db.Items.Find(item.Id) is not { } saved) return;
        if(item.PrivatePath!=null || saved.Kind!=item.Kind) throw new IOException("Reopen this recording before deleting.");
        if(saved.Kind is "speech" or "cloned speech")
        {
            bool cleaned=TakeRemoval.Delete(db,saved,()=>{
                if(current?.Id==saved.Id) ClearPlayer();
                else if(auditionReader?.FileName==saved.FileName) StopAudition();
            });
            Go(page);
            if(!cleaned) Say("History updated. Close any open copy and restart to finish local cleanup.",true);
            return;
        }
        if(current?.Id==item.Id) ClearPlayer();
        var checkpoint=new CheckpointHistory(item,db);
        File.Delete(item.FileName);
        if(item.Kind=="reference") checkpoint.DeleteFiles();
        TakeRemoval.RemoveSettings(db,item);
        db.Items.Remove(saved);
        if(profile==item.Id) {profile=null;SaveDraft();} else db.SaveChanges();
        Go(page);
    }
    Button TakeCommand(string title,Item item,Func<Task> action,string glyph)
    {
        var button=Quiet("",()=>Safe(action),glyph,title+" · "+item.Title);
        return button;
    }
    async Task PlayItem(Item item)
    {
        if(current?.Id!=item.Id || reader==null) await Preview(item);
        if(current?.Id==item.Id) ToggleAudio();
    }
    void GenerationHistory()
    {
        Add(Pair(Heading("History"),Quiet("Return to editor",()=>Go("Create speech"),"\uE72B")));
        var voices=Narrations.Select(i=>i.Voice).Distinct().OrderBy(x=>x).ToArray();
        if(voices.Length==0)
        {
            Add(Label("No generated speech yet",19,true),Label("Saved takes will appear here after your first render."),
                Btn("Create speech",()=>Go("Create speech"),"\uE8BD",true));return;
        }
        string Voice(string id)=>LocalVoice.Get(id)?.Title??names(id);
        var query=new TextBox {VerticalAlignment=VerticalAlignment.Top,PlaceholderText="Search title or script",Text=historyQuery};
        var dates=CompactChoice("Date",["All dates","Today","Last 7 days","Last 30 days"],historyPeriod);
        var filter=CompactChoice("Voice",["All voices",..voices.Select(Voice)],Array.IndexOf(voices,historyVoice)+1);
        var rows=Col();
        var summary=Label("",14,false,true);
        var selection=Accent("",15);
        AutomationProperties.SetLiveSetting(selection,Microsoft.UI.Xaml.Automation.Peers.AutomationLiveSetting.Polite);
        var visibleTitles=new Dictionary<string,(TextBlock Label,string Name)>();
        void Selected()
        {
            selection.Text=current is { Kind:"speech" or "cloned speech" } take?"Selected   ·   "+take.Title:"Choose a take";
            foreach(var (id,entry) in visibleTitles) entry.Label.Text=(current?.Id==id?"Selected   ·   ":"")+entry.Name;
        }
        Selected();
        selection.Loaded+=(_,_)=>{Selected();session.PropertyChanged+=Changed;};
        selection.Unloaded+=(_,_)=>session.PropertyChanged-=Changed;
        void Changed(object? sender,System.ComponentModel.PropertyChangedEventArgs e)=>Selected();
        var preferred=db.Get("preferred-take");
        int limit=15;
        void Show(bool reset)
        {
            if(reset) limit=15;
            rows.Children.Clear();visibleTitles.Clear();
            historyQuery=query.Text;historyPeriod=dates.SelectedIndex;
            historyVoice=filter.SelectedIndex>0?voices[filter.SelectedIndex-1]:"";
            var start=DateTime.Today.AddDays(historyPeriod switch {2=>-6,3=>-29,_=>0}).ToUniversalTime();
            var text=query.Text.Trim();
            var items=Narrations;
            if(historyPeriod>0) items=items.Where(i=>i.Created>=start);
            if(historyVoice!="") items=items.Where(i=>i.Voice==historyVoice);
            if(text.Length>0)
            {
                var key=text.ToLowerInvariant();
                items=items.Where(i=>i.Title.ToLower().Contains(key)||i.Script.ToLower().Contains(key));
            }
            var list=items.Take(limit+1).ToArray();
            summary.Text="No matching takes. Try a different voice, date or phrase.";
            summary.Visibility=DisplayIf(list.Length==0);
            foreach(var item in list.Take(limit))
            {
                var info=Label(item.Script,14,false,true);info.MaxLines=2;info.TextTrimming=TextTrimming.CharacterEllipsis;
                var title=Label((preferred==item.Id?"Preferred   ·   ":"")+item.Title,17,true);
                visibleTitles[item.Id]=(title,title.Text);
                title.MaxLines=2;title.TextTrimming=TextTrimming.CharacterEllipsis;
                var timing=Label("",13,false,true);
                var speed=db.Get("take-"+item.Id).Split(" · ")[0];
                ReadAudioLabel(timing,item,(speed.Length>0?"   ·   "+speed:"")+"   ·   "+Modified(item.Created));
                var left=Col(title,Accent(Voice(item.Voice)),timing,info);
                left.Spacing=4;
                var actions=Row(TakeCommand("Play or pause",item,()=>PlayItem(item),"\uE768"),
                    Btn("Select",()=>Safe(()=>Preview(item))),
                    TakeCommand("Restore script",item,()=>OpenDraft(item),"\uE8A7"),
                    TakeCommand("Export",item,async ()=>{
                        if(current?.Id!=item.Id || reader==null) await Preview(item);
                        if(current?.Id==item.Id) await ExportSelected();
                    },"\uE896"),
                    TakeCommand("Delete",item,()=>DeleteLocal(item),"\uE74D"));
                AutomationProperties.SetName(actions.Children[1],"Select "+item.Title);
                ToolTipService.SetToolTip(actions.Children[1],"Select "+item.Title+" for playback or export");
                rows.Children.Add(Split(left,actions,308,listRow:true));rows.Children.Add(Rule());
            }
            Selected();
            if(list.Length>limit) rows.Children.Add(Btn("Show more",()=>{limit+=15;Show(false);}));
        }
        var delay=new DispatcherTimer {Interval=TimeSpan.FromMilliseconds(160)};
        delay.Tick+=(_,_)=>{delay.Stop();if(page=="Generation history" && query.IsLoaded) Show(true);};
        query.Unloaded+=(_,_)=>delay.Stop();
        query.TextChanged+=(_,_)=>{delay.Stop();delay.Start();};
        dates.SelectionChanged+=(_,_)=>Show(true);
        filter.SelectionChanged+=(_,_)=>Show(true);
        AutomationProperties.SetName(query,"Search takes");
        Add(SearchBar(query,Columns(dates,filter,new GridLength(1,GridUnitType.Star)),432),
            Columns(selection,Row(Quiet("",()=>Safe(History),"\uE81C","Recent takes"),Quiet("",()=>Go("Asset library"),"\uE8B9","Audio files"),
            Btn("Compare takes",()=>Safe(Compare),"\uE8FD")),GridLength.Auto),summary,rows);
        Show(true);
    }
    async Task WithdrawReference(Item item)
    {
        if(!await Confirm("Withdraw permission?",item.Title+
            "\n\nStop playback and block new use of this reference on this PC. The recording, existing renders and checkpoints stay on disk. Review separate dataset permissions in Dataset manager.",
            "Withdraw permission",destructive:true)) return;
        DisableReference(item);
        Go(page);
    }
    void DisableReference(Item item)
    {
        if(active!=null || renderingParagraphs || renderingDub)
            throw new IOException("Cancel the active job before withdrawing permission.");
        if(db.Items.Find(item.Id) is not {Kind:"reference",Voice:"Consent confirmed"} saved)
            throw new IOException("This reference is no longer active.");
        saved.Voice="Permission withdrawn";
        try {db.SaveChanges();}
        catch {db.Entry(saved).Reload();throw;}
        if(current?.Id==item.Id) ClearPlayer();
        if(profile==item.Id) {profile=null;SaveDraft();}
        if(trainingProfile==item.Id) trainingProfile=null;
    }
    void Voices()
    {
        Add(Pair(Heading("My voices"),Btn(ClonePage,()=>Go(ClonePage),"\uE720",true)),
            Label("Keep recordings you own or have permission to use. References stay on this PC.",15,false,true));
        var refs=db.Items.AsNoTracking().Where(i=>i.Kind=="reference").OrderByDescending(i=>i.Created).ToArray();
        ProfileRows(false);
        Add(Label("Personal references",18,true),Row(Quiet("Recording guide",()=>Go("Voice Lab"),"\uE720"),Quiet("Import reference",()=>Safe(()=>Import(true)),"\uE8E5"),RecordButton(true),
            Quiet("Voice library",()=>Go("Voice library"),"\uE77B")),Rule());
        if(refs.Length==0)
        {
            Add(Accent("Your first reference"),Label("Start with a clear sample of one voice",20,true),
                Label("A reference is a short recording that guides the tone of a voice. Review a quiet passage before saving it.",16),
                Label("Record with your microphone or import a file with permission. You can organize and listen offline without a voice model.",15,false,true));
        }
        else
        {
            var query=new TextBox {Header="Search references",Text=referenceQuery,PlaceholderText="Voice name"};
            var order=Choice("Organize",["Most recent","Name A–Z","Favorites"],referenceOrder);
            var rows=Col();
            void Draw()
            {
                rows.Children.Clear();referenceQuery=query.Text;referenceOrder=order.SelectedIndex;
                foreach(var item in refs.Where(i=>i.Title.Contains(referenceQuery.Trim(),StringComparison.OrdinalIgnoreCase))
                    .OrderBy(i=>referenceOrder==1?i.Title:""))
                {
                    var key="ref-star-"+item.Id;
                    bool star=db.Get(key)=="yes";
                    if(referenceOrder==2&&!star) continue;
                    var file=new FileInfo(item.FileName);
                    string size=file.Exists?$"{file.Length/1048576d:0.00} MB on this PC":"Audio missing";
                    var label=Col(Label(item.Title,17,true),
                        Label($"{db.Get("reference-source-"+item.Id,"Source not recorded")}   ·   {item.Created:dd MMM yyyy}   ·   {size}",14,false,true),
                        Label(item.Voice=="Consent confirmed"?"Permission confirmed at import or recording":item.Voice=="Permission withdrawn"?"Permission withdrawn":"Permission status unavailable",13,false,true));
                    var playRef=TakeCommand("Play or pause",item,()=>PlayItem(item),"\uE768");
                    var use=Btn("Use in editor",()=>Open(item));
                    playRef.IsEnabled=use.IsEnabled=file.Exists && db.ReferenceAvailable(item.Id);
                    var actions=Row(playRef,use,Quiet("",()=>{db.Put(key,star?"":"yes");Draw();},star?"\uE735":"\uE734","Toggle favorite "+item.Title),
                        TakeCommand("Rename",item,()=>RenameLocal(item),"\uE70F"),
                        TakeCommand("Delete local reference",item,()=>DeleteLocal(item),"\uE74D"));
                    if(item.Voice=="Consent confirmed")
                        label.Children.Add(Quiet("Withdraw permission",()=>Safe(()=>WithdrawReference(item)),"\uE711","Withdraw permission for "+item.Title));
                    rows.Children.Add(Split(label,actions,358));rows.Children.Add(Rule());
                }
                if(rows.Children.Count==0) rows.Children.Add(Label("No matching references.",15,false,true));
            }
            query.TextChanged+=(_,_)=>Draw(); order.SelectionChanged+=(_,_)=>Draw();
            Draw(); Add(Pair(query,order,true),rows);
        }
        Add(Label("Voice transfer",17,true),Label("OpenVoice V2 uses up to 25 seconds of a clean reference to transfer tone without training.",14,false,true));
        if(!Has("tone")) Add(Btn("Review OpenVoice V2",()=>BrowseModels("tone")));
        Add(Row(Btn(TrainingPage,()=>Go(TrainingPage)),Btn(DashboardPage,()=>Go(DashboardPage))));
    }
}
