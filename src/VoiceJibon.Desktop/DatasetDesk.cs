using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    const string DatasetPage="Dataset manager";
    readonly DatasetSession sets=new();
    readonly DispatcherTimer draftDelay=new(){Interval=TimeSpan.FromMilliseconds(600)};
    Action? saveSetFields;
    bool dirtySet,privateMic;
    CancellationTokenSource? privateWork;
    int setView;
    bool SetCanImport=>sets.Current is { } d && !sets.Busy && setView==3 && !d.Archived &&
        d.Rights.Status(sets.Store.Today)=="Current";
    static readonly string[] Steps=["Dataset information","Voice rights","Recordings","Recording quality","Review and save"];
    static readonly (VoiceUse Use,string Name)[] Purposes=[
        (VoiceUse.Synthesis,"Speech synthesis"),(VoiceUse.Conversion,"Reference-based voice conversion"),
        (VoiceUse.Adaptation,"Model adaptation"),(VoiceUse.Commercial,"Commercial use"),
        (VoiceUse.Redistribution,"Redistribution"),(VoiceUse.Sharing,"Dataset sharing")];
    static string SizeLabel(long bytes)=>bytes<1048576?$"{bytes/1024d:N1}\u00a0KB":$"{bytes/1048576d:N1}\u00a0MB";
    static string SetTitle(VoiceSet d)=>string.IsNullOrWhiteSpace(d.Name)?"Untitled dataset":d.Name;
    static string Stats(VoiceSet d)=>$"{d.Clips.Length} recording{(d.Clips.Length==1?"":"s")} · {SignatureSession.PlaybackTime(d.Seconds)} · {SizeLabel(d.Storage)}";
    static string Uses(VoiceRights r)=>r.Purposes==0?"Local review only":string.Join(", ",Purposes.Where(x=>r.Purposes.HasFlag(x.Use)).Select(x=>x.Name));
    TextBlock Signal(string status)
    {
        bool ready=status is "Ready" or "Current";
        bool blocked=status is "Expired" or "Withdrawn" or "Replace recording" or "Recovery needed";
        string icon=ready?"\u2713":blocked?"\u2298":status is "Draft" or "Archived"?"\u25CB":"\u26A0";
        var text=Label(icon+"  "+status,14,true);
        text.Style=Design(ready?"AccentText":blocked?"BlockedText":status is "Draft" or "Archived"?"QuietText":"AttentionText");
        AutomationProperties.SetName(text,status);
        return text;
    }
    void TrackSetDraft()
    {
        if(saveSetFields==null || sets.Current?.Step==0) return;
        dirtySet=true;draftDelay.Stop();draftDelay.Start();
    }
    void FlushSet()
    {
        draftDelay.Stop();
        if(dirtySet) saveSetFields?.Invoke();
        dirtySet=false;
    }
    void StopSetControls()
    {
        StopPrivate();
        if(privateMic && mic!=null) {privateMic=false;mic.StopRecording();}
        privateWork?.Cancel();
        draftDelay.Stop();dirtySet=false;saveSetFields=null;
    }
    void LeaveDatasets()
    {
        try { FlushSet(); } catch(Exception ex) {Report(ex);}
        StopSetControls();
        sets.Current=null;
    }
    void DatasetDesk()
    {
        draftDelay.Tick-=SaveSetTick;draftDelay.Tick+=SaveSetTick;
        DatasetList();
    }
    void SaveSetTick(object? sender,object e)
    {
        draftDelay.Stop();
        try {FlushSet();} catch(Exception error){Report(error);}
    }
    void ResetSetBody()
    {
        StopSetControls();Body.Children.Clear();
        Scroll.ChangeView(null,0,null,true);
    }
    void DatasetList()
    {
        ResetSetBody();
        sets.Current=null;setView=-1;
        var title=Heading(DatasetPage);
        var create=Btn("New dataset",()=>ShowSet(sets.Store.Create()),"\uE710",true);
        Add(Pair(title,create));
        var loading=Label("Loading private datasets…",14,false,true);
        Add(loading);
        Safe(async ()=>{
            (VoiceSet[] Rows,HashSet<Guid> Unavailable) data;
            try {data=await Task.Run(()=>sets.Load());}
            catch
            {
                if(Body.Children.Contains(loading))
                {
                    loading.Text="Could not read the dataset library. Check storage and try again.";
                    Add(Btn("Try again",DatasetList));
                }
                return;
            }
            if(page!=DatasetPage || !Body.Children.Contains(loading)) return;
            Body.Children.Remove(loading);
            sets.Library=data.Rows;sets.Unavailable=data.Unavailable;
            DatasetRows();
        });

    }
    void DatasetRows()
    {
        var input=SearchField("Search names, speakers or transcripts",sets.Query);
        var filter=CompactChoice("Show datasets",["Active","Drafts","Archived","Check permission","All datasets","Ready","Needs attention","Expired","Withdrawn"],sets.Filter);
        var sort=CompactChoice("Sort datasets",["Last modified","Name A–Z","Duration","Recording count","Storage"],sets.Sort);
        Add(SearchBar(input,Columns(filter,sort,new GridLength(1,GridUnitType.Star),10),364));
        var rows=Col();rows.Spacing=8;
        Add(rows);
        void Draw()
        {
            sets.Query=input.Text; sets.Filter=filter.SelectedIndex;sets.Sort=sort.SelectedIndex;
            rows.Children.Clear();
            var records=sets.Results().ToArray();
            if(sets.Library.Length==0)
            {
                var welcome=Col(SectionTitle("Build your first voice dataset"),
                    Label("Start with a name and permission. Add recordings, check their quality and keep the transcript with each take.",16),
                    Label("Audio stays private on this PC. You can save a draft at any step.",14,false,true),
                    Quiet("Recording guide",()=>Go("Voice Lab"),"\uE9D9"));
                var guide=Col(SectionTitle("Before you record"),
                    Label("Use one speaker per collection. Check the permitted uses, retention period and any restrictions on sharing.",14,false,true),
                    Label("Geographic origin and speech variety are separate fields.",14,false,true));
                rows.Children.Add(Rule()); rows.Children.Add(Split(welcome,guide,336));return;
            }
            rows.Children.Add(Pair(Accent($"{records.Length} dataset{(records.Length==1?"":"s")}   ·   {records.Sum(x=>x.Clips.Length)} recordings   ·   {SignatureSession.PlaybackTime(records.Sum(x=>x.Seconds))}"),Label("Private on this PC",14,false,true)));
            if(records.Length==0) rows.Children.Add(Pair(Label("No matching datasets."),Btn("Clear filters",()=>{
                input.Text=""; filter.SelectedIndex=4;
            })));
            foreach(var item in records)
            {
                var d=item;
                var title=Label(SetTitle(d),18,true);title.MaxLines=2;title.TextTrimming=TextTrimming.CharacterEllipsis;
                var copy=Col(title,Label($"{d.Language}   ·   {Stats(d)}",14,false,true),
                    Label($"Permission   ·   {d.Rights.Status(sets.Store.Today)}     /     {Modified(d.Modified)}",13,false,true));
                copy.Spacing=5;
                var buttons=Row();
                var status=Signal(sets.Unavailable.Contains(d.Id)?"Recovery needed":d.Readiness(sets.Store.Today));
                var host=Split(copy,Columns(status,buttons,GridLength.Auto,8),334,listRow:true);
                var open=Btn(d.Step>0 && !d.Archived && d.Rights.Withdrawn==null?"Resume":"Open",()=>ShowSet(sets.Store.Get(d.Id)));
                AutomationProperties.SetName(open,open.Content+" "+SetTitle(d));
                buttons.Children.Add(open);
                buttons.Children.Add(SetMenu(host,d));
                rows.Children.Add(Rule());rows.Children.Add(host);
            }
        }
        input.TextChanged+=(_,_)=>Draw();filter.SelectionChanged+=(_,_)=>Draw();sort.SelectionChanged+=(_,_)=>Draw();
        Draw();
    }
    Button SetMenu(FrameworkElement host,VoiceSet d)
    {
        var menu=new List<(string,Action)>();
        menu.Add(("Rename",()=>Safe(async ()=>{
            var name=SetText("Dataset name",d.Name);
            if(await Confirm("Rename dataset",name,"Rename") && !string.IsNullOrWhiteSpace(name.Text))
            {sets.Store.Save(d with {Name=name.Text.Trim()},"Renamed");DatasetList();}
        })));
        menu.Add(("Duplicate",()=>{var copy=sets.Store.Duplicate(d);ShowSet(copy);Say("Copy created. Permission changes apply to both datasets.");}));
        menu.Add((d.Archived?"Restore":"Archive",()=>{sets.Store.Archive(d);DatasetList();Say(d.Archived?"Restored to Active.":"Moved to Archived.");}));
        menu.Add(("Revision history",()=>Safe(()=>SetHistory(d))));
        menu.Add(("View dependencies",()=>Safe(()=>InspectSet(d))));
        menu.Add(("Delete dataset",()=>Safe(()=>DeleteSet(d))));
        return MoreActions(host,SetTitle(d),menu.ToArray());
    }
    static string DependenciesText(DatasetDependency info)=>
        $"{info.Revisions} revision{(info.Revisions==1?"":"s")}   ·   {info.Shared} shared recording{(info.Shared==1?"":"s")}\n\n"+
        $"Linked voice profiles   ·   {info.Profiles}\n"+
        $"Private audio to remove   ·   {SizeLabel(info.Removable)}\nShared audio retained   ·   {SizeLabel(info.Retained)}\n\n"+
        (info.OtherSets.Length==0?"No other datasets depend on this source.":"Related datasets   ·   "+string.Join(", ",info.OtherSets))+
        "\nOriginal files and existing projects stay unchanged.";
    async Task InspectSet(VoiceSet d)=>await Confirm("Dataset dependencies",DependenciesText(sets.Store.Dependencies(d)),"Done","Close");
    async Task DeleteSet(VoiceSet d)
    {
        var dependencies=sets.Store.Dependencies(d);
        if(dependencies.Profiles>0)
        {
            await Confirm("Linked voice profiles",DependenciesText(dependencies)+"\nRemove linked profiles in My voices first.","Done","Close");
            return;
        }
        if(!await Confirm("Delete dataset?",SetTitle(d)+"\n\nThis permanently removes all its revisions and unshared recordings.\n\n"+
            DependenciesText(dependencies),"Delete",destructive:true)) return;
        StopSetControls();sets.Store.Delete(d,dependencies);DatasetList();
    }
    async Task SetHistory(VoiceSet d)
    {
        var list=Col();
        foreach(var record in sets.Store.History(d.Id))
        {
            var snapshot=record.Value;
            var rights=snapshot.Rights;
            var content=Col(Label(SetTitle(snapshot),16,true),Label(snapshot.Description),Label(Stats(snapshot)),
                Label($"Permission   ·   {rights.Status(sets.Store.Today)}   ·   {rights.Owner}\n{rights.Speaker}   ·   {rights.Source}\n{Uses(rights)}"),
                Label(rights.Evidence),Label(snapshot.Policy),
                Label($"Granted {rights.Granted:yyyy-MM-dd}    Expires {rights.Expires:yyyy-MM-dd}    Withdrawn {rights.Withdrawn:u}"),
                Label($"{snapshot.Language}   ·   {snapshot.Varieties}\n{string.Join(", ",snapshot.Locations)}\n{snapshot.Background}\n{snapshot.Pronunciation}\n{snapshot.Environment}\n{snapshot.Review}"),
                Label("Revision   "+snapshot.Revision,12,false,true));
            foreach(var clip in snapshot.Clips) content.Children.Add(Label($"{clip.Name}\n{clip.Transcript}\n{clip.Format}   ·   {Measurements(clip)}\nRecording   {clip.Id}"));
            list.Children.Add(FoldSet(record.Reason+"   ·   "+snapshot.Modified.ToLocalTime().ToString("g"),content));
        }
        await ShowDialog(new(){Title="Revision history",Content=new ScrollViewer{Content=list,MaxHeight=385},
            CloseButtonText="Close",XamlRoot=Root.XamlRoot,RequestedTheme=Root.RequestedTheme});
    }
    static Expander FoldSet(string name,UIElement child)=>new(){Header=name,Content=child,
        HorizontalAlignment=HorizontalAlignment.Stretch,HorizontalContentAlignment=HorizontalAlignment.Stretch};
    TextBox SetText(string label,string content,bool multi=false,string hint="")
    {
        var text=new TextBox{Header=label,Text=content,PlaceholderText=hint,MaxLength=multi?30000:300,
            IsSpellCheckEnabled=false,IsTextPredictionEnabled=false,AcceptsReturn=multi,TextWrapping=multi?TextWrapping.Wrap:TextWrapping.NoWrap,
            MinHeight=multi?90:32,MaxHeight=multi?206:double.PositiveInfinity,FontSize=16,FontFamily=new FontFamily("Segoe UI Variable, Nirmala UI")};
        AutomationProperties.SetName(text,label);
        text.TextChanged+=(_,_)=>TrackSetDraft();
        return text;
    }
    void ShowSet(VoiceSet d,int? view=null,bool inspected=false)
    {
        if(page==ClonePage)
        {
            if(d.Rights.Withdrawn!=null) {Go(DatasetPage);ShowSet(d,0);return;}
            ShowClone(view==2?4:2,d);
            return;
        }
        ResetSetBody();sets.Current=d;
        setView=view??(d.Archived || d.Rights.Withdrawn!=null?0:d.Step);
        sets.Missing=sets.MissingClips(d);
        bool wizard=d.Step>0 && !d.Archived && d.Rights.Withdrawn==null;
        var top=Quiet("Datasets",()=>{FlushSet();DatasetList();},"\uE72B");
        var label=Label(SetTitle(d),16,true);label.MaxLines=1;label.TextTrimming=TextTrimming.CharacterEllipsis;
        Add(Columns(top,label,new GridLength(1,GridUnitType.Star),12));
        ((Grid)Body.Children[0]).ColumnDefinitions[0].Width=GridLength.Auto;
        if(wizard)
        {
            var track=new ProgressBar{Minimum=0,Maximum=5,Value=setView,Height=4};
            AutomationProperties.SetName(track,$"Step {setView} of 5");
            Add(Pair(Heading(Steps[setView-1]),Accent($"Step {setView} of 5")),track);
        }
        else if(setView>0)
            Add(Pair(Heading(Steps[setView-1]),Quiet("Dataset details",()=>ShowSet(sets.Store.Get(d.Id),0),"\uE72B")));
        switch(setView)
        {
            case 0: SetDetails(d);return;
            case 1: Information(d,label);break;
            case 2: PermissionFields(d);if(d.Rights.Withdrawn!=null) return;break;
            case 3: Recordings(d);break;
            case 4:
                if(!inspected && d.Rights.Status(sets.Store.Today)=="Current")
                {
                    Safe(()=>InspectRecordings(d));
                    return;
                }
                SetQuality(d);break;
            case 5: SummarySet(d);break;
        }
        if(wizard)
        {
            var back=Btn("Back",()=>AdvanceSet(-1));back.IsEnabled=setView>1;
            var forward=Btn(setView==5?"Save dataset":"Continue",()=>AdvanceSet(1),"\uE72A",true);
            var save=Quiet("Save draft",()=>{FlushSet();DatasetList();Say("Draft saved on this PC.");},"\uE74E");
            var cancel=Quiet("Cancel",()=>{FlushSet();Safe(()=>DeleteSet(sets.Current!));},"\uE711");
            Add(Rule(),Pair(Row(save,cancel),Row(back,forward)));
        }
        else if(setView is 1 or 2)
            Add(Rule(),Pair(Label("Changes are recorded in revision history.",14,false,true),
                Btn("Save changes",()=>{
                    saveSetFields?.Invoke();ShowSet(sets.Current!,0);
                },"\uE74E",true)));
    }
    void AdvanceSet(int direction)
    {
        if(sets.Busy || privateMic) throw new IOException("Finish recording or cancel the current import first.");
        FlushSet();
        var d=sets.Current!;
        if(direction>0)
        {
            if(string.IsNullOrWhiteSpace(d.Name)) throw new IOException("Enter a dataset name.");
            if(setView==2 && d.Rights.Status(sets.Store.Today)!="Current")
                throw new IOException("Check ownership, speaker, source, permission date and confirmation. Other speakers and licensed datasets need a record reference.");
            if(setView>=2) sets.Store.CheckAccess(d);
            if(setView>=3 && d.Clips.Length==0) throw new IOException("Add an authorized recording to continue.");
            if(setView>=3 && sets.Missing.Length>0) throw new IOException("Recover or remove missing recordings first.");
        }
        int next=setView+direction;
        ShowSet(sets.Store.Save(d with {Step=next==6?0:next},next==6?"Dataset saved":"Draft saved"));
    }
    void SetDetails(VoiceSet d)
    {
        var tools=Row();
        var heading=Pair(Heading("Dataset details"),tools);
        tools.Children.Add(Quiet("History",()=>Safe(()=>SetHistory(d)),"\uE81C"));
        tools.Children.Add(SetMenu(heading,d));
        Add(heading,Pair(Signal(sets.Missing.Length>0?"Recovery needed":d.Readiness(sets.Store.Today)),Label(Stats(d),15,true)),
            Label(d.Description.Length>0?d.Description:"No description",15,false,true));
        void Section(string title,string body,string verb,int view)
        {
            var a=Btn(verb,()=>ShowSet(d,view));a.IsEnabled=!d.Archived;
            Add(Rule(),Pair(Col(Label(title,17,true),Label(body,14,false,true)),a));
        }
        var compatible=d.Clips.Count(Conditioning.Eligible);
        var create=Btn("Instant Voice Cloning",()=>OpenClone(d),null,true);
        create.IsEnabled=!d.Archived && d.Step==0 && d.Rights.Allows(Conditioning.Use,sets.Store.Today) && compatible>0 && sets.Missing.Length==0;
        Add(Pair(Col(Label($"OpenVoice V2   ·   {compatible} of {d.Clips.Length} suitable by signal and duration",16,true),
            Label(!create.IsEnabled?"Check permission for synthesis and conversion, then review the samples.":
            Has("tone")?"Reference conditioning is available on this PC.":"Install OpenVoice V2 before previewing.",14,false,true)),create));
        Section("Dataset information",d.Language+"   ·   "+d.Review+(d.Varieties==""?"":"   ·   "+d.Varieties),"Edit details",1);
        Section("Voice rights",d.Rights.Status(sets.Store.Today)+"   ·   "+Uses(d.Rights),"Review rights",2);
        Section("Recordings",sets.Missing.Length==0?"Preview, edit transcripts or replace a private copy.":"Missing recordings need recovery.","Manage recordings",3);
        if(d.Rights.Status(sets.Store.Today)=="Current")
            Section("Recording quality",d.Policy+"   ·   Signal checks and manual review","Check quality",4);
        if(d.Archived) Add(Btn("Restore dataset",()=>ShowSet(sets.Store.Archive(d)),"\uE777",true));
        else Add(Quiet("View dependencies",()=>Safe(()=>InspectSet(d)),"\uE8A7"));
    }
    ComboBox SetChoice(string header,string[] values,string value)
    {
        var box=Choice(header,values,Array.IndexOf(values,value));
        box.SelectionChanged+=(_,_)=>TrackSetDraft();
        return box;
    }
    void Information(VoiceSet d,TextBlock caption)
    {
        var name=SetText("Dataset name",d.Name,hint:"Give this collection a name");
        name.TextChanged+=(_,_)=>caption.Text=string.IsNullOrWhiteSpace(name.Text)?"Untitled dataset":name.Text;
        var description=SetText("Description (optional)",d.Description,true,"What connects these recordings?");
        var language=SetChoice("Language",["Bengali","English","Mixed","Other"],d.Language);
        var varieties=SetText("Speech varieties (optional)",d.Varieties,hint:"Separate varieties with commas");
        var background=SetText("Speaker-provided linguistic background",d.Background,true);
        var pronunciation=SetText("Pronunciation notes",d.Pronunciation,true);
        var environment=SetText("Recording environment",d.Environment);
        var review=SetChoice("Native-speaker review",["Not reviewed","Pending","Reviewed by a native speaker","Needs another review"],d.Review);
        var places=d.Locations.ToList();
        var division=Choice("Division",Workspaces.Divisions,Array.IndexOf(Workspaces.Divisions,"Sylhet"));
        var district=Choice("District",Workspaces.Districts["Sylhet"]);
        division.SelectionChanged+=(_,_)=>{
            if(division.SelectedItem is string region){district.ItemsSource=Workspaces.Districts[region];district.SelectedIndex=0;}
        };
        var selected=Col();
        void Places()
        {
            selected.Children.Clear();
            foreach(string place in places)
                selected.Children.Add(Pair(Label(place),Quiet("Remove",()=>{places.Remove(place);Places();TrackSetDraft();},"\uE711","Remove "+place)));
        }
        Places();
        var add=Btn("Add location",()=>{
            if(division.SelectedItem==null || district.SelectedItem==null) return;
            string key=division.SelectedItem+" / "+district.SelectedItem;
            if(!places.Contains(key)) {places.Add(key);Places();TrackSetDraft();}
        },"\uE710");
        Add(Pair(name,language,true),description,
            FoldSet("Language, locations and recording notes",Col(
                Label("Sylheti research is a priority. A location never certifies a speech variety.",14,false,true),
                varieties,Pair(division,district,true),add,selected,background,pronunciation,Pair(environment,review,true))),
            Label("Only add recordings you have permission to store and review. Files stay on this PC.",14,false,true));
        saveSetFields=()=>{
            var live=sets.Current!;
            var value=live with {Name=name.Text,Description=description.Text,Language=(string)language.SelectedItem,
                Varieties=varieties.Text,Locations=places.ToArray(),Background=background.Text,Pronunciation=pronunciation.Text,
                Environment=environment.Text,Review=(string)review.SelectedItem};
            sets.Current=sets.Store.Save(value,"Dataset information");
        };
    }
    void PermissionFields(VoiceSet d)
    {
        var r=d.Rights;
        var state=Accent(r.Status(sets.Store.Today),16);
        var shared=d==newSource?Array.Empty<string>():sets.Store.Dependencies(d).OtherSets;
        if(shared.Length>0) Add(Label("Permission changes also apply to "+string.Join(", ",shared)+".",14,false,true));
        if(r.Withdrawn!=null)
        {
            Add(state,Label($"Withdrawn on {r.Withdrawn.Value.ToLocalTime():d}. New use and playback are blocked. Create a new dataset with fresh permission."),
                Btn("View permission history",()=>Safe(()=>SetHistory(d))));
            return;
        }
        var owner=SetChoice("Ownership",["My own voice","Authorized speaker","Licensed dataset"],r.Owner);
        owner.PlaceholderText="Choose the source of permission";
        var source=SetText("Recording source",r.Source,hint:"Studio, session or provider");
        var speaker=SetText("Speaker identifier",r.Speaker,hint:"Use a private alias");
        var proof=SetText("Permission reference",r.Evidence,hint:"Record or license reference");
        CalendarDatePicker PickDate(string title,DateOnly? when)
        {
            var box=new CalendarDatePicker{Header=title,HorizontalAlignment=HorizontalAlignment.Stretch,
                PlaceholderText=title.StartsWith("Expires")?"No expiration":"Choose date"};
            if(when!=null) box.Date=new DateTimeOffset(when.Value.ToDateTime(new(12,0)));
            return box;
        }
        var issued=PickDate("Permission date",r.Granted);
        var expires=PickDate("Expires (optional)",r.Expires);
        DateOnly? Date(CalendarDatePicker picker)=>picker.Date is { } day ? DateOnly.FromDateTime(day.Date):null;
        var confirm=new CheckBox{Content="I have permission to store and review these recordings locally.",IsChecked=r.Confirmed};
        var flags=Purposes.Select(x=>new CheckBox{Content=x.Name,IsChecked=r.Purposes.HasFlag(x.Use)}).ToArray();
        var options=Col();
        options.Spacing=0;
        for(int i=0;i<flags.Length;i+=2) options.Children.Add(Pair(flags[i],flags[i+1],true));
        void Revise()
        {
            confirm.IsChecked=false;state.Text="Confirm changes";TrackSetDraft();
        }
        foreach(var box in new[]{source,speaker,proof}) box.TextChanged+=(_,_)=>{if(box.IsLoaded) Revise();};
        owner.SelectionChanged+=(_,_)=>{if(owner.IsLoaded) Revise();};
        issued.DateChanged+=(_,_)=>{if(issued.IsLoaded) Revise();};expires.DateChanged+=(_,_)=>{if(expires.IsLoaded) Revise();};
        foreach(var flag in flags) flag.Click+=(_,_)=>Revise();
        confirm.Checked+=(_,_)=>state.Text=Read().Status(sets.Store.Today);
        confirm.Unchecked+=(_,_)=>state.Text="Confirm changes";
        confirm.Click+=(_,_)=>TrackSetDraft();
        VoiceRights Read()=>new(){Owner=owner.SelectedItem as string??"",Source=source.Text,Speaker=speaker.Text,Evidence=proof.Text,
            Granted=Date(issued),Expires=Date(expires),Confirmed=confirm.IsChecked==true,
            Purposes=Purposes.Where((x,i)=>flags[i].IsChecked==true).Aggregate(VoiceUse.None,(all,x)=>all|x.Use)};
        Add(Pair(Label("Choose each allowed use separately. Leave everything else off.",15,false,true),state),
            Pair(owner,speaker,true),Pair(source,proof,true),Pair(issued,expires,true),
            Label("Approved purposes",17,true),options,
            FoldSet("What does each permission allow?",Col(
                Label("Local storage keeps a private copy for playback and review. It does not allow generation."),
                Label("Synthesis reads new text. Reference conversion applies a speaker’s tone. Instant Voice Cloning needs both."),
                Label("Adaptation changes model weights. This workspace never trains a model."),
                Label("Commercial use covers paid work. Redistribution lets you share outputs. Dataset sharing concerns the source material itself."))),confirm);
        if(d==newSource) {readCloneRights=Read;return;}
        if(d.Step==0 || r.Confirmed)
            Add(Row(Quiet("Permission history",()=>Safe(()=>SetHistory(sets.Current!)),"\uE81C"),
                Quiet("Withdraw permission",()=>Safe(()=>WithdrawSet(sets.Current!)),"\uE711")));
        saveSetFields=()=>{
            var rights=Read();
            if(d.Step==0 && rights.Status(sets.Store.Today)=="Incomplete")
                throw new IOException("Complete the source, speaker, permission record, date and confirmation.");
            sets.Current=sets.Store.UpdateRights(sets.Current!,rights);
            state.Text=rights.Status(sets.Store.Today);
        };
    }
    async Task WithdrawSet(VoiceSet d)
    {
        var related=sets.Store.Dependencies(d).OtherSets;
        if(!await Confirm("Withdraw permission?",SetTitle(d)+"\n\nThis permanently blocks new use, playback and pending results for this permission. Local copies stay until deleted."+
            (related.Length>0?"\n\nAlso applies to "+string.Join(", ",related):"")+"\nExternal copies cannot be recalled.","Withdraw",destructive:true)) return;
        StopSetControls();
        ShowSet(sets.Store.UpdateRights(d,d.Rights,true),0);
    }
    void SummarySet(VoiceSet d)
    {
        var r=d.Rights;
        var issues=d.Clips.Count(x=>x.Check(d.Requirements).State!="Ready");
        Add(Accent(SetTitle(d),20),Label(Stats(d),16),Rule(),
            Pair(Label("Permission",16,true),Label(r.Status(sets.Store.Today)+"   ·   "+r.Owner)),
            Label(Uses(r)),Label($"{d.Language}   ·   {d.Review}",14,false,true),
            Label($"{issues} recording{(issues==1?"":"s")} to review   ·   {d.Policy}",16,true),
            Label("Saving keeps this revision private. No training, conversion or sharing starts.",15,false,true));
    }
}
