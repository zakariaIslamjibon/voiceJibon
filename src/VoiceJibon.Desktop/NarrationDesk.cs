using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Automation;
namespace VoiceJibon;

public sealed partial class MainWindow
{
    FrameworkElement ProductionPicker(ProductionStore store,string kind)
    {
        var projects=store.All();
        var currentProject=store.Active;
        var pick=Choice(kind,projects.Select(p=>p.Name).ToArray(),Array.IndexOf(projects,currentProject));
        pick.SelectionChanged+=(_,_)=>{
            if(!pick.IsLoaded || pick.SelectedIndex<0 || pick.SelectedIndex>=projects.Length)return;
            Safe(()=>{
                store.Open(projects[pick.SelectedIndex].Key);
                Go(page);
                return Task.CompletedTask;
            });
        };
        async Task Change(string action)
        {
            var name=new TextBox{Header=kind+" name",MaxLength=120,Text=action switch{
                "Rename"=>currentProject.Name,"Duplicate"=>currentProject.Name+" · Copy",_=>""}};
            if(!await Confirm(action+" "+kind.ToLowerInvariant(),name,action=="New"?"Create":action))return;
            if(action=="Rename")store.Rename(name.Text);
            else store.Create(name.Text,action=="Duplicate");
            Go(page);
        }
        var actions=Row(Btn("New",()=>Safe(()=>Change("New")),"\uE710"),
            Btn("Rename",()=>Safe(()=>Change("Rename"))),Btn("Duplicate",()=>Safe(()=>Change("Duplicate"))));
        if(kind is "Episode" or "Book")
        {
            var category=kind=="Book"?"book":"podcast";
            var label=kind.ToLowerInvariant();
            actions.Children.Add(MoreActions(actions,currentProject.Name,
                ("Back up "+label,()=>Safe(async ()=>{
                    if(active!=null) throw new IOException("Finish the current task first.");
                    var copy=ScriptBackup.CaptureProduction(db,currentProject,category);
                    await SaveBackup(copy,currentProject.Name,label);
                })),
                ("Restore "+label,()=>Safe(()=>RestoreProduction(category)))));
        }
        actions.VerticalAlignment=VerticalAlignment.Bottom;
        return Pair(pick,actions);
    }
    bool HasTake(Chapter row)=>row.Clip is { } id && db.Items.Find(id) is {Kind:not "reference"} i && File.Exists(i.FileName);
    async Task<Chapter[]> RenderSections(ProductionStore store,Production project,Chapter[] chapters,bool podcast,int? only=null)
    {
        if(chapters.Length==0) throw new IOException("Add a section first.");
        if(store.Active.Key!=project.Key) throw new IOException("Reopen the project before rendering.");
        if(active!=null) throw new IOException("Wait for the current job or cancel it first.");
        var indexes=new List<int>();
        string? verifiedBook=null;
        if(only is int section)
        {
            if(section<0 || section>=chapters.Length) throw new IOException("Select a section to render.");
            indexes.Add(section);
        }
        else
        {
            using var verify=new CancellationTokenSource();
            active=verify;
            Stage.Text=podcast?"Checking saved turns":"Checking saved chapters";
            Progress.IsIndeterminate=true;
            Job.Visibility=Visibility.Visible;
            try
            {
                for(int i=0;i<chapters.Length;i++)
                    if(await chapters[i].NeedsRender(db,i,verify.Token)) indexes.Add(i);
                // A recovered book can already have a complete, identical master.
                // Verify all chapters first, then its own PCM and ordered clip list.
                if(!podcast && indexes.Count==0 &&
                    ProductionAudio.Find(db,project.Key,chapters,false) is { } book && book.Title==project.Name)
                {
                    Stage.Text="Checking saved audiobook";
                    if(await AudioRecovery.MatchesWave(book.FileName,db.Get(AudioRecovery.Key(book)),verify.Token))
                        verifiedBook=book.Id;
                }
                verify.Token.ThrowIfCancellationRequested();
            }
            finally
            {
                active=null;
                Progress.IsIndeterminate=false;
                Job.Visibility=Visibility.Collapsed;
            }
        }
        var rules=db.Get("dict");
        foreach(var i in indexes)
        {
            var c=chapters[i];
            if(c.Locked) throw new IOException($"Unlock section {i+1} before regenerating it.");
            if(string.IsNullOrWhiteSpace(c.Text) || string.IsNullOrWhiteSpace(c.Title)) throw new IOException($"Enter a name and script for section {i+1}.");
            c.CheckLanguage(i,rules);
            if (LocalVoice.IsPair(c.Voice) && !Workspaces.CanNarrate(c.Voice,c.Profile!=null,Noncommercial,Has))
                throw new IOException($"For section {i+1}, choose Source model and install Tiny Swara and Piper in AI models.");
            if(!Workspaces.CanNarrate(c.Voice,c.Profile!=null,Noncommercial,Has))
                throw new IOException($"Check the voice, installed packs and terms for section {i+1}.");
            if(c.Profile!=null && !db.ReferenceAvailable(c.Profile))
                throw new IOException($"Choose an available voice reference for section {i+1}.");
        }
        foreach(var i in indexes)
        {
            if(store.Active.Key!=project.Key || !store.Read(project.Key).SequenceEqual(chapters))throw new IOException("The project changed. Finished audio is in the library.");
            var c=chapters[i];
            await Speak(c.Text,c.Profile,null,c.Voice,c.Title,saveSection:(take,settings,pcm)=>
                chapters=store.SaveSection(project.Key,chapters,i,take,settings,pcm));
        }
        if(only==null)
        {
            if(store.Active.Key!=project.Key || !store.Read(project.Key).SequenceEqual(chapters))
                throw new IOException("The project changed. Reopen it before assembling audio.");
            if(verifiedBook!=null)
            {
                if(store.Active!=project || ProductionAudio.Find(db,project.Key,chapters,false)?.Id!=verifiedBook)
                    throw new IOException("The audiobook changed. Reopen it before continuing.");
                await OpenProductionAudio(store,project.Key,chapters,false);
                if(current?.Id==verifiedBook) Say("This audiobook is up to date. Reopened the saved recording.");
                return chapters;
            }
            var files=chapters.Select(c=>new Segment(db.Items.Find(c.Clip!)!.FileName,
                PauseAfterMs:podcast?c.PauseAfterMs:0)).ToArray();
            await Combine(files,project.Name,podcast?"podcast":"audiobook",(store,project.Key,chapters));
        }
        return chapters;
    }
    async Task OpenProductionAudio(ProductionStore store,string key,Chapter[] rows,bool podcast)
    {
        if(active!=null) throw new IOException("Wait for the current job.");
        var mix=ProductionAudio.Find(db,key,rows,podcast) ??
            throw new IOException("Render the complete project to update its saved recording.");
        var route=page;
        using var guard=File.Open(mix.FileName,FileMode.Open,FileAccess.Read,FileShare.Read);
        await PreviewChecked(mix,scan=>
        {
            if(page!=route || store.Active.Key!=key || ProductionAudio.Find(db,key,store.Read(key),podcast)?.Id!=mix.Id)
                throw new IOException("The production changed. Reopen the current recording.");
            if(scan.SampleRate!=Track.Rate || scan.PcmHash!=db.Get(AudioRecovery.Key(mix)))
                throw new IOException("The saved audio changed. Render the project again to make a new copy.");
        });
    }

    async Task PlaySection(ProductionStore store,string key,Chapter[] rows,int index)
    {
        var route=page;
        var row=rows[index];
        var file=SectionFile.Resolve(db,row,index);
        var item=db.Items.Find(row.Clip!)!;
        using var guard=File.Open(file.Source,FileMode.Open,FileAccess.Read,FileShare.Read);
        void Check(Media.ScanResult data)
        {
            if(page!=route || store.Active.Key!=key || !store.Read(key).SequenceEqual(rows))
                throw new IOException("The project changed. Select the current section.");
            file.Verify(data,index);
        }
        if(current?.Id==item.Id && reader!=null && analysis!=null) Check(analysis);
        else await PreviewChecked(item,Check);
        if(current?.Id==item.Id) ToggleAudio();
    }

    async Task SetSectionLock(ProductionStore store,string key,Chapter[] rows,int index,bool protect)
    {
        var route=page;
        var row=rows[index];
        if(protect && await row.NeedsRender(db,index,default))
            throw new IOException("Render this section before locking it. Its recording is missing or changed.");
        if(page!=route || store.Active.Key!=key)
            throw new IOException("The project changed. Reopen it before updating the lock.");
        var next=rows.ToArray();
        next[index]=row with{Locked=protect};
        store.Save(key,rows,next);
    }

    void NarrationDesk(bool podcast)
    {
        var kind=podcast?"Episode":"Book";
        var unit=podcast?"Turn":"Chapter";
        var route=page;
        var store=new ProductionStore(db,podcast?"podcast":"book");
        var project=store.Active;
        var key=project.Key;
        var chapters=store.Read(key);
        var position="section/"+key;
        int.TryParse(db.Get(position),out var at);
        at=Math.Clamp(at,0,Math.Max(0,chapters.Length-1));
        bool editing=false;
        var inputs=new ContentControl{HorizontalContentAlignment=HorizontalAlignment.Stretch};
        void Open(int index){db.Put(position,index.ToString());Go(route);}
        void Change(Chapter[] next,int index)
        {
            store.Save(key,chapters,next);
            chapters=next;Open(index);
        }
        async Task RenderNow(int? index)
        {
            if(editing || active!=null) throw new IOException("Wait for the current task or cancel it first.");
            editing=true;
            inputs.IsEnabled=false;
            try { chapters=await RenderSections(store,project,chapters,podcast,index); }
            finally
            {
                inputs.IsEnabled=true;
                if(page==route && store.Active.Key==key) Go(page);
            }
        }
        var render=Btn(podcast?"Render episode":"Render book",()=>Safe(()=>RenderNow(null)),"\uE768",true);
        render.IsEnabled=chapters.Length>0;
        Add(Pair(Heading(route),render));
        Add(ProductionPicker(store,kind));
        var completed=chapters.Select(HasTake).ToArray();
        var ready=completed.Count(value=>value);
        var progress=new ProgressBar{Maximum=Math.Max(1,chapters.Length),Value=ready};
        AutomationProperties.SetName(progress,podcast?"Rendered turns":"Rendered chapters");
        var status=Label($"{ready} of {chapters.Length} rendered   ·   Saved on this PC",14,false,true);
        var add=Btn("Add "+unit.ToLowerInvariant(),()=>Safe(()=>{
            Change([..chapters,new Chapter($"{unit} {chapters.Length+1}","")],chapters.Length);
            return Task.CompletedTask;
        }),"\uE710",chapters.Length==0);
        var import=Btn("Import document",()=>Safe(async ()=>{
            var path=await Pick(".txt",".docx",".epub");
            if(path==null)return;
            var list=await Task.Run(()=>Chapter.Import(Path.GetFileNameWithoutExtension(path),DocumentReader.Read(path),podcast));
            if(page!=route || store.Active.Key!=key)return;
            if(podcast && !await Confirm("Append dialogue?", $"Add {list.Length} turns from the document? Check speaker names and assign each voice before rendering.","Append"))return;
            Change([..chapters,..list],chapters.Length);
        }),"\uE8E5");
        Add(Pair(Row(add,import),Col(status,progress)));
        if(chapters.Length==0)
        {
            Add(SectionHint(podcast?"Start a conversation":"Start your first chapter",
                podcast?"Write one turn per line in TXT, DOCX or EPUB. Use a speaker name followed by a colon and a space to identify each turn.":"Import a TXT, DOCX or EPUB file as a chapter, or enter a passage here."));
            return;
        }
        var master=Btn(podcast?"Open saved episode":"Open saved book",
            ()=>Safe(()=>OpenProductionAudio(store,key,chapters,podcast)),"\uE8E5");
        var signal=Label("",14,false,true);
        var separate=Btn(podcast?"Export turns":"Export chapters",
            ()=>Safe(()=>ExportSections(store,project,chapters,podcast)),"\uE74E");
        ToolTipService.SetToolTip(separate,"Save each recording as a numbered WAV file in a new folder.");
        var summary=Pair(Row(master,separate),signal);
        void SavedAudio()
        {
            var mix=ProductionAudio.Find(db,key,chapters,podcast);
            master.Visibility=DisplayIf(mix!=null);
            summary.Visibility=DisplayIf(mix!=null || completed.All(value=>value));
            separate.IsEnabled=completed.All(value=>value);
            signal.Text=mix==null?"":db.Get("take-"+mix.Id);
        }
        SavedAudio();
        Add(summary);
        var refs=ConfirmedReferences();
        var entry=chapters[at];
        var title=new TextBox{Header=podcast?"Speaker name":"Chapter name",Text=entry.Title};
        var text=new TextBox{Header=podcast?"Dialogue":"Manuscript",Text=entry.Text,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,
            FontFamily=(Microsoft.UI.Xaml.Media.FontFamily)Application.Current.Resources["InterfaceFont"],FontSize=19,
            MinHeight=podcast?156:254,MaxHeight=520,PlaceholderText=podcast?"Write this speaker’s line…":"Start this chapter…"};
        var count=Label("",13,false,true);
        var sequence=Col();
        void Outline()
        {
            sequence.Children.Clear();
            var first=Math.Clamp(at-2,0,Math.Max(0,chapters.Length-5));
            for(int j=first;j<Math.Min(first+5,chapters.Length);j++)
            {
                var idx=j;
                var c=chapters[idx];
                var state=c.Locked?"Locked":completed[idx]?"Rendered":"Draft";
                var jump=Btn($"{unit} {idx+1}   ·   {c.Title}   ·   {state}",()=>Open(idx));
                jump.Style=Design(idx==at?"Current":"Destination");
                jump.HorizontalContentAlignment=HorizontalAlignment.Stretch;
                var heading=Label($"{idx+1:00}   {c.Title}",15,true);
                heading.MaxLines=1;heading.TextTrimming=TextTrimming.CharacterEllipsis;
                var body=Col(heading);
                body.Spacing=4;
                if(podcast)
                {
                    var line=Label(c.Text.ReplaceLineEndings(" "),14,false,true);
                    line.MaxLines=2;line.TextTrimming=TextTrimming.CharacterEllipsis;
                    body.Children.Add(line);
                }
                jump.Content=Columns(body,Label(state,13,false,true),GridLength.Auto);
                sequence.Children.Add(jump);
            }
        }
        Outline();
        void Count()
        {
            count.Text=$"{System.Globalization.StringInfo.ParseCombiningCharacters(text.Text).Length:N0} characters   ·   {unit} {at+1} of {chapters.Length}";
        }
        Count();
        var select=Choice(unit,chapters.Select((c,i)=>$"{i+1}   {c.Title}"+(c.Locked?"   ·   Locked":"")).ToArray(),at);
        var narrators=dubModels;
        var lang=Choice("Narrator",narratorLabels,Array.IndexOf(narrators,entry.Voice));
        var voice=Choice("Voice reference",["Source model",..refs.Select(x=>x.Title)],entry.Profile==null?0:Array.FindIndex(refs,i=>i.Id==entry.Profile)+1);
        if(entry.Profile!=null && voice.SelectedIndex==0){voice.SelectedIndex=-1;voice.PlaceholderText="Choose a replacement";}
        var playTake=Btn("Play",()=>Safe(()=>PlaySection(store,key,chapters,at)),"\uE768");
        playTake.IsEnabled=HasTake(entry);
        var renderOne=Btn("Render "+unit.ToLowerInvariant(),()=>Safe(()=>RenderNow(at)));
        var locked=new CheckBox{Content="Lock this "+unit.ToLowerInvariant(),IsChecked=entry.Locked};
        var turnGap=new Slider {Minimum=0, Maximum=2000, StepFrequency=50, Value=entry.PauseAfterMs};
        AutomationProperties.SetName(turnGap,"Pause after turn (ms)");
        void Enable()
        {
            var unlocked=locked.IsChecked!=true;
            turnGap.IsEnabled=unlocked;
            title.IsReadOnly=text.IsReadOnly=!unlocked;voice.IsEnabled=lang.IsEnabled=renderOne.IsEnabled=unlocked;
        }
        Enable();
        void Save()
        {
            if(editing || !text.IsLoaded || chapters[at].Locked || page!=route || store.Active.Key!=key || lang.SelectedIndex<0)return;
            var c=chapters[at];
            var changed=c.Edit(title.Text,text.Text,narrators[lang.SelectedIndex],voice.SelectedIndex<0?c.Profile:voice.SelectedIndex==0?null:refs[voice.SelectedIndex-1].Id);
            if(podcast && at<chapters.Length-1) changed=changed with {PauseAfterMs=(int)turnGap.Value};
            if(c==changed)return;
            var next=chapters.ToArray();next[at]=changed;
            store.Save(key,chapters,next);chapters=next;
            bool titleChanged=c.Title!=changed.Title;
            var hasTake=HasTake(changed);
            bool changedStatus=completed[at]!=hasTake;
            completed[at]=playTake.IsEnabled=hasTake;
            var finished=completed.Count(value=>value);
            progress.Value=finished;
            status.Text=$"{finished} of {chapters.Length} rendered   ·   Saved on this PC";
            if(titleChanged||changedStatus)Outline();
            if(c.Clip!=changed.Clip || c.PauseAfterMs!=changed.PauseAfterMs) SavedAudio();
            Count();
        }
        void Update()=>Safe(()=>{Save();return Task.CompletedTask;});
        title.TextChanging+=(_,_)=>Update();text.TextChanging+=(_,_)=>Update();
        text.LostFocus+=(_,_)=>{if(podcast&&text.IsLoaded)Outline();};
        lang.SelectionChanged+=(_,_)=>Update();voice.SelectionChanged+=(_,_)=>Update();
        select.SelectionChanged+=(_,_)=>{if(select.IsLoaded && select.SelectedIndex>=0)Open(select.SelectedIndex);};
        locked.Click+=(_,_)=>Safe(async ()=>{
            locked.IsEnabled=false;
            try
            {
                await SetSectionLock(store,key,chapters,at,locked.IsChecked==true);
                Open(at);
            }
            catch
            {
                locked.IsChecked=chapters[at].Locked;
                throw;
            }
            finally { locked.IsEnabled=true; }
        });
        Button Move(int delta,string name)
        {
            var move=Btn(name,()=>Safe(()=>{
                var next=chapters.ToArray();
                (next[at],next[at+delta])=(next[at+delta],next[at]);Change(next,at+delta);return Task.CompletedTask;
            }));
            move.IsEnabled=at+delta>=0 && at+delta<chapters.Length;return move;
        }
        var remove=Btn("Remove",()=>Safe(async ()=>{
            if(await Confirm($"Remove {unit.ToLowerInvariant()}?",chapters[at].Title+"\n\nThe saved take stays in the library.","Remove",destructive:true))
                Change([..chapters[..at],..chapters[(at+1)..]],Math.Max(0,at-1));
        }));
        remove.IsEnabled=!entry.Locked;
        var mixedHint=Label("Tiny Swara reads Bengali. Piper reads English. Use Source model for this pair.",14,false,true);
        void ShowPair() => mixedHint.Visibility=DisplayIf(lang.SelectedIndex>=0 && LocalVoice.IsPair(narrators[lang.SelectedIndex]));
        lang.SelectionChanged+=(_,_)=>ShowPair();
        ShowPair();
        var right=Col(SectionTitle(podcast?"Speaker":"Narrator"),lang,voice,mixedHint,locked,Row(renderOne,playTake));
        if(podcast)
        {
            if(at<chapters.Length-1)
            {
                var value=Accent($"{turnGap.Value:0} ms");
                turnGap.ValueChanged+=(_,e)=>{value.Text=$"{e.NewValue:0} ms";Update();};
                var timing=Col(Columns(Label("Pause after turn",14,true),value,GridLength.Auto),turnGap);
                timing.Spacing=0;
                right.Children.Add(timing);
                right.Children.Add(Label("Render the episode to hear this pause. Individual turns stay unchanged.",13,false,true));
            }
            right.Children.Add(Btn("Apply to this speaker",()=>Safe(async ()=>{
                Save();
                var next=Chapter.AssignSpeaker(chapters,at,db.Get("dict"));
                var count=next.Where((row,n)=>row!=chapters[n]).Count();
                if(count==0){Say("All unlocked turns for this speaker already match.");return;}
                if(await Confirm("Apply narrator?", $"Update {count} unlocked turns for this speaker? Previous audio stays in the library.","Apply"))Change(next,at);
            })));
        }
        right.Children.Add(Label("Rendering the full project reuses completed sections. Each new take is saved in the asset library.",14,false,true));
        var group=Col();group.Spacing=Body.Spacing;
        while(Body.Children.Count>0)
        {
            var child=Body.Children[0];Body.Children.RemoveAt(0);group.Children.Add(child);
        }
        var jump=Col(SectionTitle(podcast?"Turn order":"Contents"),select,sequence);
        jump.Children.Add(Row(Move(-1,"Move up"),Move(1,"Move down"),remove));
        var manuscript=Col(title,text,count);
        right.Children.Add(Row(Quiet("Pronunciation",()=>Go("Settings"),"\uE8D2"),Quiet("View tasks",()=>Go("Background tasks"),"\uE9F5")));
        var reference=Row(Quiet("Audio files",()=>Go("Asset library"),"\uE8B7"));
        if(podcast)
        {
            reference.Children.Add(Quiet("Open Audio Studio",()=>Go("Timeline"),"\uE8D6"));
            reference.Children.Add(Quiet("Mix music",()=>Go("Timeline"),"\uE9D9"));
        }
        manuscript.Children.Add(Inspector(podcast?"Speaker assignment":"Chapter narration",right,true));
        manuscript.Children.Add(reference);
        group.Children.Add(ProductionPanels(manuscript,jump));
        if(!podcast)
        {
            string keyName="manuscript-credits/"+key;
            var credit=new TextBox{Header="Author and production credits",Text=db.Get(keyName),AcceptsReturn=true,
                MaxLength=2000,TextWrapping=TextWrapping.Wrap,MinHeight=76};
            var saveCredits=Btn("Save credits",()=>{
                if(store.Active.Key!=key)throw new IOException("Reopen the book first.");
                db.Put(keyName,credit.Text);
                Say("Credits saved in this book on this PC.");
            });
            group.Children.Add(Inspector("Book details",Col(credit,Label("These notes stay on this PC and are excluded from rendered audio.",13,false,true),saveCredits)));
        }
        inputs.Content=group;Add(inputs);
    }
}
