using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.EntityFrameworkCore;
using NAudio.Wave;
namespace VoiceJibon;

public sealed partial class MainWindow
{
    const string ClonePage="Instant Voice Cloning";
    CloneSession clone=new();
    VoiceSet? nextSource;
    CancellationTokenSource? cloneGeneration;
    readonly string[] cloneSteps=["Create voice","Add voice samples","Review sample quality","Confirm voice permission","Create and preview"];
    Action? captureClone;
    CheckBox? cloneConsent;
    void OpenClone(VoiceSet source)
    {
        nextSource=sets.Store.Get(source.Id);
        Go(ClonePage);
    }
    void CloneDesk()
    {
        clone=new();
        var source=nextSource;nextSource=null;
        if(source!=null) {clone.Name=SetTitle(source);clone.Variety=source.Varieties;}
        ShowClone(1,source);
    }
    void ShowClone(int step,VoiceSet? source=null)
    {
        if(privateSelection!=null) ClearPlayer();
        ResetSetBody();captureClone=null;cloneConsent=null;
        if(source!=null)
        {
            if(clone.Source?.Revision!=source.Revision)
            {
                clone.Selected=source.Clips.Where(Conditioning.Eligible).Take(6).Select(x=>x.Id).ToHashSet();
                clone.Approved=null;
            }
            clone.Source=source;
        }
        var d=sets.Current=clone.Source;
        clone.Step=step;setView=step==2?3:-1;
        sets.Missing=d==null?[]:sets.MissingClips(d);
        if(step!=5) {cloneGeneration?.Cancel();clone.ResetPreview();}
        if(step<4) clone.Approved=null;
        var track=new ProgressBar{Minimum=0,Maximum=5,Value=step,Height=4};
        AutomationProperties.SetName(track,$"Step {step} of 5");
        Add(Pair(Heading(ClonePage),Accent($"Step {step} of 5")),track,
            Pair(SectionTitle(cloneSteps[step-1]),Quiet("My voices",()=>Go("My voices"),"\uE77B")));
        switch(step)
        {
            case 1: CloneInfo();break;
            case 2: CloneSamples(d!);break;
            case 3: CloneQuality(d!);break;
            case 4: ClonePermission(d!);break;
            case 5: ClonePreview(d!);break;
        }
        var back=Btn(step==1?"Cancel":"Back",()=>{
            if(step==1){Go("My voices");return;}
            captureClone?.Invoke();ShowClone(step-1);
        },"\uE72B");
        if(step<5) Add(Rule(),Pair(back,Btn("Continue",()=>Safe(AdvanceClone),"\uE72A",true)));
        else Add(Rule(),Pair(back,Label("No model weights are changed.",14,false,true)));
    }
    void CloneInfo()
    {
        var library=sets.Store.List().Where(d=>!d.Archived && d.Step==0 &&
            d.Rights.Allows(Conditioning.Use,sets.Store.Today) && d.Clips.Any(Conditioning.Eligible) &&
            sets.MissingClips(d).Length==0).ToList();
        if(clone.Source is { } previous && !library.Any(x=>x.Id==previous.Id)) library.Insert(0,previous);
        var source=Choice("Reference source",["New private recordings",..library.Select(x=>SetTitle(x)+"  ·  "+x.Clips.Length+" samples")],
            library.FindIndex(x=>x.Id==clone.Source?.Id)+1);
        var name=SetText("Voice name",clone.Name,hint:"Give this voice a name");
        var description=SetText("Description (optional)",clone.Description,true);
        var language=Choice("Preview language",["Bengali","English","Mixed"],clone.Voice switch {"en"=>1,"swara_mix"=>2,_=>0});
        var variety=SetText("Accent or speech variety (optional)",clone.Variety);
        var tags=SetText("Tags (optional)",clone.Tags);
        void Capture()
        {
            clone.Name=name.Text;clone.Description=description.Text;clone.Tags=tags.Text;clone.Variety=variety.Text;
            var voice=language.SelectedIndex switch {1=>"en",2=>"swara_mix",_=>clone.Voice=="swara_m"?"swara_m":"swara"};
            if(voice!=clone.Voice) {clone.Voice=voice;clone.Text=CloneSession.Scripts[voice=="en"?5:voice=="swara_mix"?3:0];}
        }
        captureClone=Capture;
        Add(Advisory("Reference-based preview","OpenVoice uses approved recordings to guide speech. This workflow saves a profile without training new model weights."));
        Add(Pair(name,language,true),FoldSet("Description, variety and tags",Col(description,Pair(variety,tags,true))),
            source);
        source.SelectionChanged+=(_,_)=>{
            if(!source.IsLoaded || source.SelectedIndex<0) return;
            Capture();clone.Source=null;clone.Selected.Clear();
            ShowClone(1,source.SelectedIndex==0?null:library[source.SelectedIndex-1]);
        };
        if(clone.Source is { } existing)
        {
            Add(Pair(Col(Label(SetTitle(existing),18,true),Label(Stats(existing),14,false,true)),Signal(existing.Rights.Status(sets.Store.Today))),
                Label(existing.Rights.Owner+"   ·   "+existing.Rights.Speaker+"   ·   "+Uses(existing.Rights)),
                Label("Choose only recordings from one speaker. Changes to this dataset affect profiles tied to its current revision.",14,false,true));
            if(!existing.Rights.Allows(Conditioning.Use,sets.Store.Today))
                Add(Quiet("Review permissions",()=>ReviewCloneRights(existing),"\uE8D7"));
        }
        else
        {
            Add(Label("Confirm the source before adding audio. Only use your own voice or a speaker who agreed to this use.",15,false,true));
            newSource=new VoiceSet{Name="Private samples"};
            PermissionFields(newSource);
        }
        Add(Label("The source list shows saved datasets with both required permissions and suitable samples. Review other collections in Dataset manager.",14,false,true));
        Add(Quiet("Open Dataset manager",()=>Go(DatasetPage),"\uE8B7"));
    }
    VoiceSet? newSource;
    Func<VoiceRights>? readCloneRights;
    void ReviewCloneRights(VoiceSet source)
    {
        Go(DatasetPage);
        var d=sets.Store.Get(source.Id);
        ShowSet(d,d.Step>0?d.Step:2);
    }
    void CloneSamples(VoiceSet d)
    {
        var refs=ConfirmedReferences();
        Add(Label(SetTitle(d)+"   ·   Use 2–25 seconds of clear speech per sample. Choose the same speaker throughout.",15,false,true));
        if(refs.Length>0)
        {
            var personal=Choice("Personal reference",refs.Select(i=>i.Title).ToArray());
            Add(FoldSet("Use an approved personal reference",Pair(personal,Btn("Add reference",()=>Safe(async ()=>{
                var item=refs[personal.SelectedIndex];
                if(!await Confirm("Confirm this source",item.Title+"\n\nI confirm this recording is covered by the selected dataset permission for the same speaker.","Add sample")) return;
                if(db.ReferenceAvailable(item.Id))
                    await AddPrivate([item.FileName]);
            })))));
        }
        Recordings(d);
    }
    void CloneQuality(VoiceSet d)
    {
        Add(Label("Choose 1–6 samples. Each must be 2–25 seconds. Listen for noise, unclear words and other speakers.",15,false,true));
        foreach(var clip in d.Clips)
        {
            var check=SetCheck(d,clip);
            bool eligible=Conditioning.Eligible(clip) && !sets.Missing.Contains(clip.Id);
            var box=new CheckBox{Content=clip.Name,IsEnabled=eligible,IsChecked=eligible && clone.Selected.Contains(clip.Id)};
            if(!eligible) clone.Selected.Remove(clip.Id);
            box.Click+=(_,_)=>{if(box.IsChecked==true) clone.Selected.Add(clip.Id);else clone.Selected.Remove(clip.Id);};
            var advice=clip.Seconds is <2 or >25?"Replace with 2–25 seconds of clear speech.":check.Advice;
            Add(Rule(),Pair(box,Signal(!eligible?"Needs attention":check.State)),Label(Measurements(clip)+"   ·   22,050 Hz mono",14),
                Label(advice,14,false,true));
        }
        Add(FoldSet("What the measurements mean",Label("Quiet time counts low-level 50 ms windows. Near-full samples can sound distorted. Record closer for a weak signal or lower the gain for clipping. Signal checks cannot verify identity, intelligibility or speaker consistency.")));
    }
    void ClonePermission(VoiceSet d)
    {
        var r=d.Rights;
        Add(Pair(Label(SetTitle(d),18,true),Signal(r.Status(sets.Store.Today))),
            Label($"{r.Owner}   ·   {r.Speaker}   ·   {clone.Selected.Count} selected"),
            Label($"Granted {r.Granted:yyyy-MM-dd}   ·   "+(r.Expires==null?"No expiration":$"Expires {r.Expires:yyyy-MM-dd}"),14,false,true),
            Rule(),Label("Required for this preview",17,true),
            Label("Speech synthesis reads new text. Reference conversion applies this speaker’s tone to the result."),
            Label("Approved uses   ·   "+Uses(r),14,false,true));
        cloneConsent=new CheckBox{Content=Label("I own this voice or have the speaker’s explicit permission to generate speech using these samples.")};
        cloneConsent.IsEnabled=r.Allows(Conditioning.Use,sets.Store.Today);
        if(!cloneConsent.IsEnabled) Add(Signal("Permission required"),Quiet("Review permissions",()=>ReviewCloneRights(d),"\uE8D7"));
        Add(cloneConsent,Label("This confirmation does not grant training, commercial use or sharing. Withdrawal cannot recall exported copies.",14,false,true));
    }
    async Task AdvanceClone()
    {
        if(privateMic || sets.Busy || cloneGeneration!=null) throw new IOException("Finish the current operation first.");
        captureClone?.Invoke();
        var d=clone.Source;
        if(clone.Step==1)
        {
            if(string.IsNullOrWhiteSpace(clone.Name)) throw new IOException("Enter a voice name.");
            if(d==null)
            {
                var rights=readCloneRights!();
                if(!rights.Allows(Conditioning.Use,sets.Store.Today)) throw new IOException("Confirm storage, speech synthesis and reference conversion with the speaker’s permission.");
                var draft=sets.Store.Create(clone.Name.Trim()+" · Samples");
                draft=sets.Store.Save(draft with {Language=clone.Voice switch {"en"=>"English","swara_mix"=>"Mixed",_=>"Bengali"},Varieties=clone.Variety,Step=3},"Private voice samples");
                d=sets.Store.UpdateRights(draft,rights);
            }
            sets.Store.CheckAccess(d);
            ShowClone(2,d);
            return;
        }
        if(d==null) return;
        if(clone.Step==2)
        {
            if(d.Clips.Length==0) throw new IOException("Add a recording before reviewing samples.");
            var issues=await Task.Run(()=>sets.Store.Inspect(d));
            if(page!=ClonePage || clone.Source?.Revision!=d.Revision || clone.Step!=2) return;
            sets.MarkDamage(d,issues);
            if(issues.Length>0) throw new IOException("Repair or remove damaged recordings before continuing.");
            ShowClone(3);return;
        }
        Conditioning.Validate(d,clone.Card());
        if(clone.Step==3) {ShowClone(4);return;}
        if(cloneConsent?.IsChecked!=true || !d.Rights.Allows(Conditioning.Use,sets.Store.Today))
            throw new IOException("Review both permissions and confirm the speaker’s agreement.");
        if(d.Step!=0) {d=sets.Store.Save(d with {Step=0},"Voice samples saved");clone.Source=d;}
        var permit=await Task.Run(()=>sets.Store.Authorize(d.Id,Conditioning.Use));
        if(page!=ClonePage || clone.Step!=4 || clone.Source?.Revision!=permit.Revision || cloneConsent?.IsChecked!=true) return;
        clone.Approved=permit;
        ShowClone(5);
    }
    bool SupportsPreview(string voice)=>CloneSession.Compatible(voice,Has);
    void ClonePreview(VoiceSet d)
    {
        var model=Choice("Local source voice",CloneSession.Names,Array.IndexOf(CloneSession.Models,clone.Voice));
        var ready=SupportsPreview(clone.Voice);
        Add(Pair(model,Col(Label("OpenVoice V2   ·   Reference conditioning",16,true),
            Signal(ready?"Ready":"Model required")),true));
        if(!ready)
            Add(Pair(Label("Install OpenVoice V2 and the selected source pack to create a local preview.",15),
                Btn("AI models",()=>Go("AI models"))));
        var script=SetText("Preview text",clone.Text,true);
        script.MaxLength=500;script.FontSize=19;script.MinHeight=105;
        var example=Choice("Example",["Morning","Introduction","Meeting","Mixed language","Divisions","English"],-1);
        example.PlaceholderText="Choose a sample";example.Header=null;
        example.SelectionChanged+=(_,_)=>{if(example.SelectedIndex>=0) script.Text=CloneSession.Scripts[example.SelectedIndex];};
        var render=Btn(clone.Preview==null?"Generate preview":"Regenerate",()=>Safe(GenerateClone),"\uE768",clone.Preview==null);
        render.IsEnabled=ready;
        var compare=Col();
        var listen=Btn("Play reference",()=>{},"\uE768");
        var originals=d.Clips.Where(x=>clone.Selected.Contains(x.Id)).ToArray();
        var original=Choice("Compare with",originals.Select(x=>x.Name).ToArray(),0);
        original.Header=null;
        listen.CommandParameter=(new Slider(),(Action<double>)(_=>{}));
        listen.Click+=(_,_)=>Safe(()=>PrivatePlayback(d,originals[original.SelectedIndex],listen));
        original.SelectionChanged+=(_,_)=>StopPrivate();
        Add(script,Pair(example,render),compare);
        if(clone.Preview!=null)
        {
            compare.Children.Add(Rule());
            compare.Children.Add(Pair(Col(Label(clone.Name,18,true),Label("Listen for pronunciation, pacing and tone. Save only if the result works for you.",14,false,true)),
                Btn("Save voice",()=>Safe(SaveClone),"\uE74E",true)));
            compare.Children.Add(Row(original,listen,Btn("Play preview",()=>Safe(async ()=>{
                if(clone.Candidate==null || clone.Preview==null) return;
                StopPrivate();
                if(privateSelection?.Card!=clone.Candidate) await SelectPrivate(clone.Candidate,clone.Preview,null,"Voice preview");
                ToggleAudio();
            }),"\uE768")));
        }
        Add(FoldSet("Requirements and privacy",Label("OpenVoice V2 uses the average tone features of your selected samples. Tiny Swara reads Bengali and Piper reads English. Mixed reads both in language segments. Use approved material and check model terms. A saved profile links this dataset revision and protects the preview with your Windows account. No weights are trained.")));
        script.TextChanged+=(_,_)=>{
            if(!script.IsLoaded || script.Text==clone.Text) return;
            cloneGeneration?.Cancel();
            clone.Text=script.Text;clone.ResetPreview();compare.Children.Clear();StopPrivate();
            if(privateSelection!=null) ClearPlayer();
            render.Content="Generate preview";render.Style=Design("Action");
        };
        model.SelectionChanged+=(_,_)=>{
            if(model.SelectedIndex<0 || clone.Voice==CloneSession.Models[model.SelectedIndex]) return;
            cloneGeneration?.Cancel();
            clone.Voice=CloneSession.Models[model.SelectedIndex];
            clone.ResetPreview();ShowClone(5);
        };
    }
    async Task GenerateClone()
    {
        var card=clone.Card();
        if(clone.Approved!=card.Permit) throw new IOException("Review this revision and confirm permission again.");
        var text=clone.Text;
        var data=await ConditionAudio(card,null,text,card.Voice,1,180);
        if(page!=ClonePage || clone.Step!=5 || clone.Text!=text || clone.Voice!=card.Voice || clone.Approved!=card.Permit) return;
        clone.Preview=data;clone.Candidate=card;
        ShowClone(5);
        await SelectPrivate(card,data,null,"Voice preview");
    }
    async Task SaveClone()
    {
        if(clone.Candidate is not { } card || clone.Preview is not { } bytes || card.Permit!=clone.Approved || active!=null || cloneGeneration!=null)
            throw new IOException("Finish and review a current preview before saving.");
        await Task.Run(()=>sets.Store.SaveVoice(card,bytes));
        if(page==ClonePage) {Go("My voices");Say("Voice saved for this Windows account.");}
    }
    async Task<byte[]> ConditionAudio(VoiceCard card,string? savedId,string script,string voice,double speed,int gap,int? paragraphMs=null)
    {
        if(script.Length>5000) throw new IOException("Use up to 5,000 characters for a private take. Render a shorter selection.");
        if(!SupportsPreview(voice)) throw new IOException("Install OpenVoice V2 and a compatible local source voice.");
        if(cloneGeneration!=null || active!=null) throw new IOException("Wait for the current task or cancel it first.");
        if(string.IsNullOrWhiteSpace(script)) throw new IOException("Enter preview text.");
        var lang=SignatureSession.Detect(script);
        if(lang==ScriptLanguage.Other || voice!="swara_mix" && LocalVoice.Get(voice)?.Accepts(lang)!=true)
            throw new IOException("Choose a matching source voice or select Mixed.");
        StopPrivate();
        if(privateSelection!=null) ClearPlayer();
        using var request=new CancellationTokenSource();
        cloneGeneration=request;
        using var stage=new AudioStage();
        bool revoked=false;
        try
        {
            sets.Store.CheckPermit(card.Permit,savedId);
            var payload=await Task.Run(()=>Conditioning.Prepare(sets.Store,card,stage,script,voice,speed,gap,request.Token,paragraphMs));
            request.Token.ThrowIfCancellationRequested();
            sets.Store.CheckPermit(card.Permit,savedId);
            await Run("Conditioning voice",payload,update:_=>{
                if(active?.IsCancellationRequested==true) request.Cancel();
                try {sets.Store.CheckPermit(card.Permit,savedId);}
                catch {revoked=true;request.Cancel();}
                if(request.IsCancellationRequested) active?.Cancel();
            });
            request.Token.ThrowIfCancellationRequested();
            var bytes=await Task.Run(()=>{
                var scan=Media.Scan(stage.Output,request.Token);
                if(scan.Rms<.00001 || new FileInfo(stage.Output).Length>64_000_000)
                    throw new IOException("No usable audio or text too long. Try a shorter script.");
                var result=File.ReadAllBytes(stage.Output);
                request.Token.ThrowIfCancellationRequested();
                sets.Store.AcceptVoice(card,savedId);
                return result;
            });
            request.Token.ThrowIfCancellationRequested();
            return bytes;
        }
        catch(OperationCanceledException) when(revoked)
        {throw new IOException("Permission or source changed. The result was discarded.");}
        finally {cloneGeneration=null;}
    }

    sealed record PrivateSelection(VoiceCard Card,string? SavedId,AudioStage Stage);
    PrivateSelection? privateSelection;
    readonly DispatcherTimer guardVoice=new(){Interval=TimeSpan.FromMilliseconds(400)};
    void GuardVoice(object? sender,object e)
    {
        try {CheckPrivate();}
        catch
        {
            ClearPlayer();clone.ResetPreview();StopPrivate();
            Say("This voice is no longer available. Review the current permission and revision.",true);
        }
    }
    void CheckPrivate()
    {
        if(privateSelection is { } take) sets.Store.CheckPermit(take.Card.Permit,take.SavedId);
    }
    async Task<Item> SelectPrivate(VoiceCard card,byte[] data,string? savedId,string title,string script="")
    {
        sets.Store.CheckPermit(card.Permit,savedId);
        StopPrivate();ClearPlayer();
        var location=page;
        var stage=new AudioStage();
        var item=new Item{PrivatePath=stage.Output,Kind="private voice",Title=title,Voice=card.Voice,Script=script};
        try
        {
            await File.WriteAllBytesAsync(stage.Output,data);
            sets.Store.CheckPermit(card.Permit,savedId);
            if(page!=location) throw new OperationCanceledException();
            await Preview(item);
            if(page!=location || current!=item) throw new OperationCanceledException();
            sets.Store.CheckPermit(card.Permit,savedId);
            privateSelection=new(card,savedId,stage);
            guardVoice.Tick-=GuardVoice;guardVoice.Tick+=GuardVoice;guardVoice.Start();
            return item;
        }
        catch {if(current==item) ClearPlayer();stage.Dispose();throw;}
    }
    void CheckPrivateExport(Item item)
    {
        if(item.Kind=="reference") throw new IOException("Voice references cannot be exported. Select a generated take.");
        if(item.PrivatePath==null) return;
        if(item.Script=="" || current!=item || privateSelection is not {SavedId:not null} take)
            throw new IOException("Save the voice and generate speech in the editor before export.");
        CheckPrivate();
        var set=sets.Store.Get(take.Card.Dataset);
        if(set.Revision!=take.Card.Revision || !set.Rights.Allows(Conditioning.Use|VoiceUse.Redistribution,sets.Store.Today))
            throw new IOException("This profile does not allow redistribution. Review voice rights before creating an external copy.");
    }
    const string ProfilePrefix="conditioned:";
    static bool Personal(string? key)=>key?.StartsWith(ProfilePrefix,StringComparison.Ordinal)==true;
    SavedVoice VoiceEntry(string key)=>sets.Store.Profiles().SingleOrDefault(x=>ProfilePrefix+x.Card.Id==key)
        ??throw new IOException("The profile is unavailable. Choose another voice.");
    void UseProfile(VoiceCard card)
    {
        sets.Store.CheckPermit(card.Permit,card.Id);
        profile=ProfilePrefix+card.Id;
        vm.Voice=card.Voice;
        options=options with {Profile=profile,Language=card.Voice=="en"?"English (US)":card.Language};
        QueueDraft();Go("Create speech");
    }
    async Task<Item> SpeakProfile(string key,string text,string voice,string spoken,int? paragraphMs)
    {
        if(string.IsNullOrWhiteSpace(spoken)) throw new IOException("Review the pronunciation rules before generating.");
        var card=VoiceEntry(key).Card;
        var route=page;
        var bytes=await ConditionAudio(card,card.Id,spoken,voice,vm.Speed,pause,paragraphMs);
        if(route!=page || profile!=key) throw new OperationCanceledException();
        return await SelectPrivate(card with {Voice=voice},bytes,card.Id,card.Name+" · Private take",text);
    }
    async Task<bool> EditPrivateVoice(SavedVoice entry)
    {
        var card=entry.Card;
        var name=SetText("Voice name",card.Name);
        var description=SetText("Description",card.Description,true);
        var variety=SetText("Speech variety",card.Variety);
        var tags=SetText("Tags",card.Tags,false,"Separate tags with commas");
        if(!await Confirm("Edit voice",Col(name,description,variety,tags,
            Label("Labels help you find this voice. They do not change its sound or permissions.",13,false,true)),"Save"))
            return false;
        sets.Store.EditVoice(entry,name.Text,description.Text,card.Favorite,variety.Text,tags.Text);
        return true;
    }
    void ProfileRows(bool compactList)
    {
        SavedVoice[] voices;
        try {voices=sets.Store.Profiles();}
        catch {Add(Signal("Protected profiles unavailable. Check your Windows account."));return;}
        if(voices.Length==0) return;
        Add(Label("Reference-conditioned voices",18,true));
        var search=new TextBox{PlaceholderText="Search private voices",MaxLength=300,
            IsSpellCheckEnabled=false,IsTextPredictionEnabled=false};
        AutomationProperties.SetName(search,"Search private voices");
        var tags=Choice("Filter by tag",["All tags"]);
        var favorites=new CheckBox{Content="Favorites only"};
        var summary=Label("",13,false,true);
        AutomationProperties.SetName(summary,"Private voice results");
        var rows=Col();
        var entries=new List<(VoiceCard Card,StackPanel Row)>();
        bool updating=false;
        void Filter()
        {
            if(updating) return;
            var selected=tags.SelectedIndex>0?tags.SelectedItem as string:null;
            int count=0;
            foreach(var (card,row) in entries)
            {
                bool show=card.Matches(search.Text,favorites.IsChecked==true,selected);
                row.Visibility=DisplayIf(show);
                if(show) count++;
            }
            summary.Text=count==0?"No matching private voices.":$"{count} of {entries.Count} private voices";
        }
        var clear=Quiet("Clear filters",()=>{
            search.Text="";favorites.IsChecked=false;tags.SelectedIndex=0;Filter();
        },"\uE894");
        Add(search,Pair(tags,Row(favorites,clear),true),summary,rows);
        search.TextChanged+=(_,_)=>Filter();
        tags.SelectionChanged+=(_,_)=>Filter();
        favorites.Checked+=(_,_)=>Filter();
        favorites.Unchecked+=(_,_)=>Filter();
        void Refresh(bool reload=true)
        {
            if(reload) voices=sets.Store.Profiles();
            var selected=tags.SelectedIndex>0?tags.SelectedItem as string:null;
            var names=voices.SelectMany(x=>x.Card.TagList()).Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(x=>x,StringComparer.OrdinalIgnoreCase).ToArray();
            updating=true;
            tags.ItemsSource=new[]{"All tags"}.Concat(names).ToArray();
            tags.SelectedIndex=Array.FindIndex(names,x=>string.Equals(x,selected,StringComparison.OrdinalIgnoreCase))+1;
            updating=false;
            rows.Children.Clear();
            entries.Clear();
            foreach(var entry in voices.OrderByDescending(v=>v.Card.Favorite))
            {
                var a=entry.Card;
                var source=sets.Store.Get(a.Dataset);
                var status=source.Rights.Status(sets.Store.Today);
                if(status=="Current" && (source.Archived || source.Revision!=a.Revision || !source.Rights.Allows(Conditioning.Use,sets.Store.Today)))
                    status=source.Archived?"Archived":"Review revision";
                if(status=="Current" && sets.MissingClips(source).Length>0) status="Recovery needed";
                var title=Label((a.Favorite?"★   ":"")+a.Name,18,true);title.MaxLines=2;
                var info=Col(title,Label($"OpenVoice V2   ·   {a.Engine}   ·   {a.Language}   ·   {a.Samples.Length} sample{(a.Samples.Length==1?"":"s")}",14,false,true));
                info.Spacing=5;
                if(!compactList)
                {
                    info.Children.Add(Label($"{SetTitle(source)}   ·   {a.Created.ToLocalTime():d}   ·   {SizeLabel(entry.Bytes)} protected",14,false,true));
                    var metadata=string.Join("   ·   ",new[]{a.Description,a.Variety.Length==0?"":"Variety label · "+a.Variety,a.Tags}.Where(x=>x.Length>0));
                    if(metadata!="") info.Children.Add(Label(metadata,14));
                }
                info.Children.Add(Signal(status));
                var use=Btn("Use in speech",()=>UseProfile(a));
                var play=Btn("Play",()=>Safe(async ()=>{
                    var route=page;
                    var bytes=await Task.Run(()=>sets.Store.LoadPreview(a));
                    if(page!=route) return;
                    await SelectPrivate(a,bytes,a.Id,a.Name+" · Preview");ToggleAudio();
                }),"\uE768");
                play.IsEnabled=use.IsEnabled=status=="Current";
                var actions=Row(play,use);
                var host=Split(info,actions,330,true);
                actions.Children.Add(MoreActions(host,a.Name,
                    (a.Favorite?"Unfavorite":"Favorite",()=>{sets.Store.EditVoice(entry,a.Name,a.Description,!a.Favorite);Refresh();}),
                    ("Edit voice",()=>Safe(async ()=>{if(await EditPrivateVoice(entry)) Refresh();})),
                    ("Review source",()=>ReviewCloneRights(source)),
                    ("Delete voice",()=>Safe(async ()=>{
                        if(!await Confirm("Delete voice?",a.Name+"\n\nRemove this protected profile and preview. The source dataset and external exports will remain.","Delete",destructive:true)) return;
                        sets.Store.DeleteVoice(entry);
                        if(profile==ProfilePrefix+a.Id) {profile=null;SaveDraft();}
                        Go(page);
                    }))));
                var row=Col(Rule(),host);
                rows.Children.Add(row);
                entries.Add((a,row));
            }
            Filter();
        }
        Refresh(false);
        Add(Rule());
    }
}
