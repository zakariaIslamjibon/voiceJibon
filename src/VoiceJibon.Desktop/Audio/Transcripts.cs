using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Automation;
using NAudio.Wave;
using Microsoft.EntityFrameworkCore;
namespace VoiceJibon;

public sealed partial class MainWindow
{
    bool renderingParagraphs;
    async Task Batch()
    {
        if(renderingParagraphs || active!=null) throw new IOException("Wait for the current job or cancel it first.");
        var draft=vm.Draft;
        var lines=draft.Split(['\r','\n'],StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries);
        if(lines.Length==0) throw new IOException("Enter one paragraph per line.");
        SaveDraft();
        var project=Personal(profile)?Documents.Active:Documents.EnsureForRender();
        var reference=profile;
        var voice=vm.Voice;
        var speed=DraftOptions.SpeedFor(voice,vm.Speed);
        var pitch=options.PitchFor(voice,reference);
        var gap=pause;
        var paragraphGap=options.ParagraphPause;
        var shared=db.Get("dict");
        var rules=options.RulesKey(shared);
        var key=ParagraphProgress.Key(project);
        var progress=reference==null
            ? ParagraphProgress.Open(db.Get(key),draft,lines,voice,speed,gap,options.ParagraphRulesKey(draft,shared),id=>db.Items.Find(id),pitch,paragraphGap)
            : null;
        var reused=0;
        renderingParagraphs=true;
        try
        {
            if(progress!=null && progress.Takes.Any(id=>id!=null))
            {
                using var verify=new CancellationTokenSource();
                active=verify;
                Stage.Text="Checking saved paragraphs";
                Progress.IsIndeterminate=true;
                Job.Visibility=Visibility.Visible;
                try
                {
                    reused=await progress.Verify(db,verify.Token);
                    verify.Token.ThrowIfCancellationRequested();
                }
                finally
                {
                    Job.Visibility=Visibility.Collapsed;
                    Progress.IsIndeterminate=false;
                    active=null;
                }
            }
            // Recover the pending file before an earlier damaged take can replace its marker.
            var pending=progress==null ? null : PendingParagraph.Find(db,project,progress);
            var order=Enumerable.Range(0,lines.Length);
            if(pending!=null)order=order.Where(index=>index!=pending.Index).Prepend(pending.Index);
            foreach(var n in order)
            {
                if(progress?.Takes[n]!=null) continue;
                if(vm.Voice!=voice || DraftOptions.SpeedFor(voice,vm.Speed)!=speed || options.PitchFor(voice,reference)!=pitch || profile!=reference || gap!=pause || paragraphGap!=options.ParagraphPause || options.RulesKey(db.Get("dict"))!=rules ||
                    Documents.Active!=project || vm.Draft!=draft)
                    throw new IOException("Batch stopped after a script or setting changed. Finished paragraphs are saved.");
                await Speak(lines[n],reference,projectId:project,pitch:pitch,paragraph:progress==null ? null : (progress,n));
            }
            if(pending!=null && progress!.Takes[pending.Index]==pending.Take)reused++;
            if(progress!=null && db.Get(key)!="") db.Put(key,"");
            Say(reused==0 ? $"Saved {lines.Length} paragraphs in Projects." :
                $"Batch complete. Reused {reused} of {lines.Length} paragraphs.");
        }
        finally { renderingParagraphs=false; }
    }
    const string SpeechText="Speech to text", SubtitlePage="Subtitle editor", DubPage="AI dubbing", ChangePage="Voice changer";
    Action? flushCaption;
    CaptionTrack? transcript;
    string? captionSource;
    string? preserveCaptionSource;
    void OpenCaptions(string route,Item source)
    {
        preserveCaptionSource=source.Id;
        Go(route);
    }
    bool englishTrack;
    int cueIndex;
    string captionQuery="";
    Item[] LocalAudio()=>db.Items.Where(i=>i.Kind!="reference").OrderByDescending(i=>i.Created).ToArray();
    ComboBox SourceChoice(Item[] clips,Item? item)
    {
        var route=page;
        var input=Choice("Source audio",clips.Select(i=>$"{i.Title}   ·   {i.Created.ToLocalTime():g}").ToArray(),Array.FindIndex(clips,i=>i.Id==item?.Id));
        input.PlaceholderText="Choose a local recording";
        input.SelectionChanged+=(_,_)=>{
            if(input.SelectedIndex<0 || !input.IsLoaded) return;
            var next=clips[input.SelectedIndex];
            Safe(async ()=>{
                flushCaption?.Invoke();
                await Preview(next);
                if(page==route && current==next) Go(route);
            });
        };
        return input;
    }
    async Task RecognizeTrack(Item source,CaptionTrack track,string language,bool translate,string[]? hints=null)
    {
        if(source.PrivatePath!=null || source.Kind=="reference" || !File.Exists(source.FileName)) throw new IOException("Select an available library recording.");
        if(!Has(language=="bn" && !translate?"asr_bn":"asr")) throw new IOException("Install the required speech recognition pack in AI models.");
        var expected=track.Version;
        using var guard=language=="bn" && !translate?
            File.Open(source.FileName,FileMode.Open,FileAccess.Read,FileShare.Read):null;
        Cue[] result=[];
        await Run(translate?"Translating":"Transcribing",new{action="transcribe",source=source.Id,language,translate,bengali_hints=hints??Array.Empty<string>()},j=>result=j.Cues??[]);
        if(db.Items.Find(source.Id)==null) throw new IOException("The source is no longer available.");
        string? identity=null;
        if(guard!=null && result.Any(c=>c.WordStarts!=null))
        {
            var scan=await Task.Run(()=>Media.Scan(source.FileName));
            if(scan.SampleRate!=Track.Rate || db.Get(AudioRecovery.Key(source)) is {Length:>0} prior && prior!=scan.PcmHash)
                throw new IOException("The source recording changed. Restore or import it again.");
            identity=scan.PcmHash;
        }
        var next=result.Select(c=>Caption.Recognized(c,identity)).ToArray();
        CaptionFiles.Check(next);
        flushCaption?.Invoke();
        var settings=new List<(string,string)>{("spoken-language-"+source.Id,language)};
        if(language=="bn" && !translate && hints!=null)
            settings.Add((CaptionTrack.HintKey(source.Id),string.Join(" ",hints)));
        track.Save(next,expected,settings.ToArray());
    }
    async Task RecognizeBatch(Item[] clips,string language,bool translate,string[]? hints=null)
    {
        var eligible=clips.Where(i=>db.Get(CaptionTrack.Key(i.Id,translate)) is "" or "[]").ToArray();
        if(eligible.Length==0) throw new IOException("All selected sources already have this track. Existing edits were preserved.");
        int count=0;
        foreach(var clip in eligible)
        {
            var track=new CaptionTrack(db,clip.Id,translate);
            if(track.Rows.Length!=0) continue;
            await RecognizeTrack(clip,track,language,translate,hints);
            count++;
        }
        if(page==SpeechText) Go(SpeechText);
        Say($"Saved {count} tracks. Skipped {clips.Length-count} existing tracks.");
    }
    void CaptionDesk()
    {
        var route=page;
        var clips=LocalAudio();
        var source=clips.FirstOrDefault(x=>x.Id==(preserveCaptionSource??current?.Id));
        preserveCaptionSource=null;
        var detail=route==DubPage?"Assign voices and fit each line to its time range.":route==SubtitlePage?"Correct timing and wording before export.":"Transcribe local audio. English translations may be inaccurate. Keep the original transcript.";
        var destinations=new[]{SpeechText,SubtitlePage,DubPage};
        var modes=Sections(["Transcripts","Subtitles","Dubbing"],Array.IndexOf(destinations,route),n=>{
            if(route==destinations[n])return;
            if(source==null)Go(destinations[n]);
            else OpenCaptions(destinations[n],source);
        });
        var importTools=Row(Btn("Import audio",()=>Safe(()=>Import(false)),"\uE8E5",clips.Length==0),RecordButton(false));
        Add(Pair(Heading(route==SpeechText?"Speech to Text":route),modes));
        if(clips.Length==0)
        {
            var start=Col(Cover(2,"\uE720"),SectionTitle("Drop a recording here"),Label(detail,14,false,true),importTools);
            Add(Card(start));
            if(route==SubtitlePage)
                Add(Col(SectionTitle("Timed cues"),
                    Label("After import, add the first cue or load existing SubRip, WebVTT or timed JSON subtitles."),
                    Btn("Speech to Text",()=>Go(SpeechText))));
            else if(route==DubPage)
                Add(Pair(Card(SectionHint("Original","Start with the source audio and review the timing of its transcript.")),
                    Card(SectionHint("Dub","Select the language track and assign a narrator for each speaker.")),true),
                    Row(Btn("Voice library",()=>Go("Voice library")),Btn("Subtitle editor",()=>Go(SubtitlePage))));
            else Add(SectionHint("Transcription options","Use Bengali for Bangla Zipformer or Auto for Whisper. Review English translations against the original."),
                Row(Btn("AI models",()=>Go("AI models")),Btn("Create speech",()=>Go("Create speech"))));
            return;
        }
        if(source?.Id!=captionSource)
        {
            captionSource=source?.Id;cueIndex=0;captionQuery="";
            englishTrack=source!=null && db.Get("caption-language-"+source.Id)=="en";
        }
        var picker=SourceChoice(clips,source);
        var variant=Choice("Transcript",["Original","English translation"],englishTrack?1:0);
        variant.IsEnabled=source!=null;
        variant.SelectionChanged+=(_,_)=>{
            if(!variant.IsLoaded || source==null || variant.SelectedIndex<0) return;
            Safe(()=>{
                flushCaption?.Invoke();englishTrack=variant.SelectedIndex==1;cueIndex=0;
                db.Put("caption-language-"+source.Id,englishTrack?"en":"original");OpenCaptions(route,source);return Task.CompletedTask;
            });
        };
        Add(Pair(picker,variant,true));
        var search=SearchField("Search recordings by title","");
        var savedOnly=new CheckBox{Content="With transcripts"};
        var matches=Col();
        var browser=Inspector("Browse recordings",Col(Pair(search,savedOnly),matches));
        HashSet<string>? indexed=null;
        void FindSources()
        {
            matches.Children.Clear();
            var keys=indexed??=db.Preferences.AsNoTracking().Where(x=>(x.Key.StartsWith("captions-") ||
                x.Key.StartsWith("english-captions-")) && x.Value!="" && x.Value!="[]").Select(x=>x.Key).ToHashSet();
            bool HasTrack(Item item)=>keys.Contains(CaptionTrack.Key(item.Id,false)) || keys.Contains(CaptionTrack.Key(item.Id,true));
            var found=clips.Where(i=>i.PrivatePath==null && i.Title.Contains(search.Text.Trim(),StringComparison.OrdinalIgnoreCase) &&
                (savedOnly.IsChecked!=true || HasTrack(i))).Take(13).ToArray();
            foreach(var clip in found.Take(12))
            {
                var open=Btn("Open",()=>Safe(async ()=>{
                    flushCaption?.Invoke();
                    await Preview(clip);
                    if(page==route && current?.Id==clip.Id)OpenCaptions(route,clip);
                }));
                open.IsEnabled=File.Exists(clip.FileName);
                AutomationProperties.SetName(open,"Open recording "+clip.Title);
                matches.Children.Add(Pair(SectionHint(clip.Title,Modified(clip.Created)+(HasTrack(clip)?"   ·   Transcript":"")),open));
            }
            if(found.Length==0)matches.Children.Add(Label("No matching recordings.",14,false,true));
            if(found.Length>12)matches.Children.Add(Label("Showing the first 12 matches. Refine your search.",13,false,true));
        }
        search.TextChanged+=(_,_)=>FindSources();
        savedOnly.Checked+=(_,_)=>FindSources();
        savedOnly.Unchecked+=(_,_)=>FindSources();
        browser.Expanding+=(_,_)=>{indexed=null;FindSources();};
        Add(Pair(browser,importTools));
        if(englishTrack) Add(Label("English translation is separate from the original. Review wording and timing before export.",14,false,true));
        var lang=Choice("Spoken language",["Auto","English","Bengali"],Has("asr_bn") && (!Has("asr") || source?.Voice is "bn" or "swara" or "swara_m")?2:0);
        if(source!=null && Array.IndexOf(new[]{"auto","en","bn"},db.Get("spoken-language-"+source.Id)) is int saved && saved>=0) lang.SelectedIndex=saved;
        string Language()=>new[]{"auto","en","bn"}[Math.Max(0,lang.SelectedIndex)];
        var note=Label("",14,false,true);
        var terms=new TextBox{Header="Bengali word hints",PlaceholderText="Optional names or unusual words, separated by spaces",
            Text=source==null?"":db.Get(CaptionTrack.HintKey(source.Id)),MaxLength=1200,TextWrapping=TextWrapping.Wrap,MaxHeight=112};
        AutomationProperties.SetName(terms,"Bengali word hints");
        var hintPanel=Col(terms,Label("Up to 24 words. Saved locally with each transcribed recording. Check wording and estimated times.",13,false,true));
        string[]? Hints()=>Language()=="bn" && !englishTrack ? CaptionTrack.Hints(terms.Text) : null;
        var track=transcript=source==null?null:new CaptionTrack(db,source.Id,englishTrack);
        var run=Btn(englishTrack?"Translate to English":"Transcribe",()=>Safe(async ()=>{
            if(source==null || track==null) return;
            flushCaption?.Invoke();
            var selectedHints=Hints();
            if(track.Rows.Length>0 && !await Confirm("Replace this track?","This replaces the selected transcript and speaker assignments. The other language track stays unchanged.","Replace",destructive:true)) return;
            await RecognizeTrack(source,track,Language(),englishTrack,selectedHints);
            if(page==route && track==transcript){cueIndex=0;OpenCaptions(route,source);}
        }),"\uE768",true);
        var batch=Btn("Batch",()=>Safe(async ()=>{
            var selectedHints=Hints();
            var list=new ListView{SelectionMode=ListViewSelectionMode.Multiple,MaxHeight=300};
            AutomationProperties.SetName(list,"Choose recordings");
            foreach(var clip in clips) list.Items.Add(new ListViewItem{Content=clip.Title,Tag=clip});
            if(!await Confirm("Choose recordings",Col(Label("The selected language, track and word hints apply to every new transcript. Existing transcripts are skipped. A failure or cancellation stops the queue and keeps finished tracks."),list),"Start batch")) return;
            var chosen=list.SelectedItems.Cast<ListViewItem>().Select(x=>(Item)x.Tag).ToArray();
            if(chosen.Length==0) throw new IOException("Select at least one recording.");
            await RecognizeBatch(chosen,Language(),englishTrack,selectedHints);
        }));
        var packs=Btn("AI models",()=>Go("AI models"));
        var hintOptions=FoldSet("Word hints",hintPanel);
        void State()
        {
            bool bengali=Language()=="bn" && !englishTrack;
            hintOptions.Visibility=DisplayIf(bengali);
            bool ready=Has(bengali?"asr_bn":"asr");
            note.Text=(ready?"":"Install ")+(bengali?"Bangla Zipformer":"Whisper Tiny")+
                (englishTrack?"   ·   Review the translation before use. Bengali speech can produce unrelated English text.":bengali?"   ·   Bengali captions":"   ·   Select Bengali for better Bengali recognition.");
            run.IsEnabled=ready && source!=null;batch.IsEnabled=ready;
            packs.Visibility=DisplayIf(!ready);
        }
        lang.SelectionChanged+=(_,_)=>State();State();
        var settings=Col(Pair(lang,Row(run,batch,packs)),hintOptions,note);
        bool empty=track==null || track.Rows.Length==0;
        if(empty) Add(Card(settings));
        else Add(FoldSet("Transcription settings",settings));
        if(track==null || source==null)
        {
            Add(Label("Choose a recording above, or select several in Batch.",15,false,true));return;
        }
        var import=Btn("Import subtitles",()=>Safe(async ()=>{
            var path=await Pick(".srt",".vtt",".json");
            if(path==null) return;
            var next=await Task.Run(()=>CaptionFiles.Read(path));
            if(page!=route || transcript!=track) return;
            flushCaption?.Invoke();
            if(track.Rows.Length>0 && !await Confirm("Replace this track?", $"Replace its cues with {next.Length} imported cues? The source audio stays unchanged.","Replace",destructive:true)) return;
            track.Save(next);cueIndex=0;OpenCaptions(route,source);
        }));
        if(empty)
        {
            Add(Rule(),Label("No captions on this track",18,true),Label("Transcribe the recording, import plain UTF-8 subtitles or start with a blank cue.",14,false,true),
                Row(import,Btn("Add first cue",()=>Safe(()=>{
                    using var wav=new WaveFileReader(source.FileName);
                    var duration=wav.TotalTime.TotalSeconds;
                    track.Save([new(0,Math.Round(Math.Min(3,duration),3),"")]);OpenCaptions(SubtitlePage,source);return Task.CompletedTask;
                }))));
            return;
        }
        var actions=Row();
        if(route!=SubtitlePage) actions.Children.Add(Btn("Subtitle editor",()=>OpenCaptions(SubtitlePage,source),"\uE70F"));
        if(route!=DubPage) actions.Children.Add(Btn("AI dubbing",()=>OpenCaptions(DubPage,source)));
        if(route!=SpeechText) actions.Children.Add(Btn("Speech to text",()=>OpenCaptions(SpeechText,source)));
        actions.Children.Add(import);
        var export=Btn("Export text or captions",()=>Safe(async ()=>{
            flushCaption?.Invoke();
            var snapshot=track.Rows;
            CaptionFiles.Check(snapshot);
            string[] formats=["SubRip (.srt)","WebVTT (.vtt)","Plain text (.txt)","Timed JSON (.json)","Word document (.docx)","Web page (.html)"];
            bool canPrint=TranscriptPdf.Available;
            var fmt=Choice("Format",canPrint?[..formats,"PDF document (.pdf)"]:formats);
            var labels=new CheckBox{Content="Include speaker names in text"};
            fmt.SelectionChanged+=(_,_)=>labels.IsEnabled=fmt.SelectedIndex!=3;
            if(!await Confirm("Export captions",Col(Label($"{snapshot.Length} cues   ·   Includes cues hidden by search"),fmt,labels,
                Label(canPrint?"PDF uses the local Windows print queue. Limit 250 pages.":"Enable the local Microsoft Print to PDF printer for PDF export.",13,false,true),
                Label("JSON includes speaker labels. Local voice references stay on this PC.",14,false,true)),"Choose file"))return;
            var path=await SaveAs("captions",new[]{"srt","vtt","txt","json","docx","html","pdf"}[fmt.SelectedIndex]);
            if(path==null) return;
            await CaptionFiles.Export(path,snapshot,labels.IsChecked==true);
            Say("Captions exported.");
        }),"\uE74E",route==SubtitlePage);
        if(route==SpeechText)Add(Pair(SectionTitle("Transcript"),export));
        else if(route==DubPage)Add(Pair(SectionTitle("Dialogue"),export));
        else Add(Pair(SectionTitle("Caption track"),export));
        var editor=Col();
        Add(editor);
        void Draw()
        {
            if(page!=route || transcript!=track) return;
            flushCaption=null;
            editor.Children.Clear();
            DrawCue(editor,source,track,Draw);
        }
        Draw();
        Add(Rule(),actions);
    }
    StackPanel SectionHint(string title,string detail)=>Col(Label(title,18,true),Label(detail,14,false,true));
    CuePlayback? cuePlayback;
    void ReleaseCue()
    {
        cuePlayback?.Release();
        cuePlayback=null;
    }
    async Task AuditionCue(Item source,Caption cue)
    {
        if(current?.Id!=source.Id || reader==null) await Preview(source);
        if(current?.Id!=source.Id || reader==null) return;
        CheckPrivate();
        StopAudition();StopPrivate();
        if(source.PrivatePath!=null || source.Kind=="reference") throw new IOException("Select a library recording.");
        output?.Stop();
        output?.Dispose();
        output=null;
        cuePlayback=null;
        clock.Stop();
        PlayIcon(false);
        cuePlayback=new CuePlayback(reader,cue.Start,cue.End);
        Sync();
        try
        {
            output=new();
            output.Init(cuePlayback);
            PausePictures();
            output.Play();
            PlayIcon(true);
            clock.Start();
        }
        catch
        {
            output?.Dispose();
            output=null;
            cuePlayback=null;
            throw new IOException("Select an available audio output device.");
        }
    }
    void DrawCue(StackPanel host,Item source,CaptionTrack track,Action draw)
    {
        if(track.Rows.Length==0) {OpenCaptions(page,source);return;}
        int at=cueIndex=Math.Clamp(cueIndex,0,track.Rows.Length-1);
        var original=track.Rows[at];
        var search=new TextBox{VerticalAlignment=VerticalAlignment.Top,PlaceholderText="Find words or a speaker",Header="Search transcript",Text=captionQuery};
        var pick=Choice("Timed cues",[]);
        var summary=Label("",13,false,true);
        var text=new TextBox{Header=$"Cue {at+1} of {track.Rows.Length}",AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,MinHeight=106,MaxHeight=235,Text=original.Text,FontSize=18};
        var start=Number("Start (seconds)",original.Start,0,359999.999);
        var end=Number("End (seconds)",original.End,0,359999.999);
        var speaker=new TextBox{Header="Speaker label",Text=original.Speaker??"",MaxLength=100,PlaceholderText="Optional"};
        var speakers=ConfirmedReferences().OrderBy(i=>i.Title).ToArray();
        int voiceIndex=original.Reference==null?0:Array.FindIndex(speakers,i=>i.Id==original.Reference)+1;
        var choose=Choice("Voice reference",["Source model",..speakers.Select(x=>x.Title)],voiceIndex);
        bool missing=original.Reference!=null && voiceIndex==0;
        if(missing){choose.SelectedIndex=-1;choose.PlaceholderText="Choose a replacement";}
        var info=Label("",13,false,true);
        var state=Accent("Saved locally");
        var undoCue=Btn("Undo",()=>Safe(()=>{flushCaption?.Invoke();track.Undo();draw();return Task.CompletedTask;}),"\uE7A7");
        var redoCue=Btn("Redo",()=>Safe(()=>{flushCaption?.Invoke();track.Undo(true);draw();return Task.CompletedTask;}),"\uE7A6");
        var saveEdit=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(550)};
        Caption Read()=>track.Rows[at] with
        {
            Start=start.Value,End=end.Value,Text=text.Text.ReplaceLineEndings("\n"),Speaker=speaker.Text.Trim(),
            Reference=choose.SelectedIndex<0 ? original.Reference : choose.SelectedIndex==0 ? null : speakers[choose.SelectedIndex-1].Id
        };
        StackPanel? positions=null;
        Action? refreshDub=null;
        bool dirty=false;
        void Save()
        {
            saveEdit.Stop();
            if(!dirty)return;
            var changed=Read();
            if(!double.IsFinite(changed.Start)||!double.IsFinite(changed.End)) throw new IOException("Enter start and end times in seconds.");
            var next=track.Rows.ToArray();next[at]=changed;track.Save(next);
            if(positions!=null) positions.Visibility=DisplayIf(track.Rows[at].Observed!=null);
            dirty=false;state.Text="Saved locally";Filter();refreshDub?.Invoke();
            undoCue.IsEnabled=track.CanUndo;redoCue.IsEnabled=track.CanRedo;
        }
        bool changing=false;
        int[] ids=[];
        AutomationProperties.SetName(search,"Search transcript");
        var segments=new ListView{MaxHeight=245,IsItemClickEnabled=true,SelectionMode=ListViewSelectionMode.Single};
        AutomationProperties.SetName(segments,"Timed transcript passages");
        var visible=new List<int>();
        var counter=Label("",13,false,true);
        var activeTime=Accent("Playback stopped",13);
        void NavigateList()
        {
            int currentAt=Math.Max(0,Array.IndexOf(ids,at));
            int from=Math.Max(0,Math.Min(currentAt-5,ids.Length-16));
            visible=ids.Skip(from).Take(16).ToList();
            segments.Items.Clear();
            foreach(int n in visible)
            {
                var cue=track.Rows[n];
                var words=Label(cue.Text.ReplaceLineEndings(" "),15,n==at);
                words.MaxLines=2;words.TextTrimming=TextTrimming.CharacterEllipsis;
                var timeLabel=Label(SignatureSession.PlaybackTime(cue.Start)+"  –  "+SignatureSession.PlaybackTime(cue.End)+"    "+cue.Speaker,13,true,true);
                var row=Col(timeLabel,words);row.Spacing=Token("SpaceSmall")/2;
                segments.Items.Add(new ListViewItem{Content=row,Tag=n,HorizontalContentAlignment=HorizontalAlignment.Stretch});
            }
            segments.SelectedIndex=visible.IndexOf(at);
            if(segments.SelectedIndex>=0)segments.ScrollIntoView(segments.SelectedItem);
            counter.Text=visible.Count==0?"No matches":$"Showing matches {from+1}–{from+visible.Count} of {ids.Length}";
        }
        flushCaption=Save;
        saveEdit.Tick+=(_,_)=>{saveEdit.Stop();if(flushCaption==Save) Safe(()=>{Save();return Task.CompletedTask;});};
        void Measure()
        {
            var c=Read();
            var lines=c.Text.Split('\n');
            var length=lines.Max(l=>new System.Globalization.StringInfo(l).LengthInTextElements);
            info.Text=string.IsNullOrWhiteSpace(c.Text)?"Enter text before export.":!(c.End>c.Start)?"End must follow start.":
                (at>0 && c.Start<track.Rows[at-1].End || at+1<track.Rows.Length && c.End>track.Rows[at+1].Start)?"Timing overlaps another cue.":
                $"{c.End-c.Start:0.000} s   ·   {lines.Length} {(lines.Length==1?"line":"lines")}   ·   Longest line {length} characters";
        }
        void Changed()
        {
            if(flushCaption!=Save)return;
            dirty=true;state.Text="Saving…";Measure();saveEdit.Stop();saveEdit.Start();
        }
        // The navigation flush may run before the deferred TextChanged event.
        text.TextChanging+=(_,_)=>Changed();speaker.TextChanging+=(_,_)=>Changed();
        start.ValueChanged+=(_,_)=>Changed();end.ValueChanged+=(_,_)=>Changed();choose.SelectionChanged+=(_,_)=>Changed();
        undoCue.IsEnabled=track.CanUndo;redoCue.IsEnabled=track.CanRedo;Measure();
        void Filter()
        {
            changing=true;
            captionQuery=search.Text;
            var q=search.Text.Trim();
            ids=Enumerable.Range(0,track.Rows.Length).Where(i=>track.Rows[i].Text.Contains(q,StringComparison.OrdinalIgnoreCase) ||
                (track.Rows[i].Speaker??"").Contains(q,StringComparison.OrdinalIgnoreCase)).ToArray();
            pick.ItemsSource=ids.Select(i=>{
                var c=track.Rows[i];
                return $"{i+1}   ·   {CaptionFiles.Stamp(c.Start,true)}   ·   "+c.Text.ReplaceLineEndings(" ");
            }).ToArray();
            pick.SelectedIndex=Array.IndexOf(ids,at);
            pick.PlaceholderText=ids.Length==0?"No matches":"Choose a match";
            summary.Text=$"{ids.Length} of {track.Rows.Length} cues";
            if(page is SpeechText or SubtitlePage)NavigateList();
            changing=false;
        }
        void Change(int index)
        {
            Save();cueIndex=index;draw();
        }
        search.TextChanged+=(_,_)=>Safe(()=>{Save();Filter();return Task.CompletedTask;});
        pick.SelectionChanged+=(_,_)=>{
            int n=pick.SelectedIndex;
            if(!changing && n>=0 && n<ids.Length && ids[n]!=at) Safe(()=>{Change(ids[n]);return Task.CompletedTask;});
        };
        segments.ItemClick+=(_,e)=>{
            if(e.ClickedItem is ListViewItem{Tag:int n})Safe(()=>{
                Save();
                if(current?.Id==source.Id && reader!=null)
                {
                    ReleaseCue();
                    reader.CurrentTime=TimeSpan.FromSeconds(Math.Clamp(track.Rows[n].Start,0,reader.TotalTime.TotalSeconds));Sync();
                }
                Change(n);return Task.CompletedTask;
            });
        };
        Filter();
        if(page!=SpeechText)host.Children.Add(Pair(Col(pick,summary),search,true));
        Button Act(string title,Action action)=>Btn(title,()=>Safe(()=>{Save();action();return Task.CompletedTask;}));
        var prev=Act("Previous",()=>Change(at-1));prev.IsEnabled=at>0;
        var next=Act("Next",()=>Change(at+1));next.IsEnabled=at+1<track.Rows.Length;
        var listen=Btn(page==DubPage?"Play original cue":"Play cue",()=>Safe(async ()=>{Save();await AuditionCue(source,track.Rows[at]);}),"\uE768");
        var append=Act("Add cue",()=>{
            var t=track.Rows[at].End;
            var limit=at+1<track.Rows.Length?track.Rows[at+1].Start:t+3;
            if(limit<=t) throw new IOException("Make room between cues or split the current line.");
            track.Save([..track.Rows[..(at+1)],new(t,Math.Min(t+3,limit),""),..track.Rows[(at+1)..]]);
            Change(at+1);
        });
        var split=Act("Split at cursor",()=>{
            int offset=text.Text[..Math.Min(text.SelectionStart,text.Text.Length)].ReplaceLineEndings("\n").Length;
            track.Split(at,offset);draw();
        });
        var join=Act("Merge next",()=>{track.Merge(at);draw();});
        join.IsEnabled=at+1<track.Rows.Length;
        var remove=Btn("Remove",()=>Safe(async ()=>{
            Save();
            if(await Confirm($"Remove cue {at+1}?","The source recording will stay in your library.","Remove",destructive:true))
            {
                track.Save([..track.Rows[..at],..track.Rows[(at+1)..]]);draw();
            }
        }));
        var shift=Number("Offset all cues (seconds)",0,-3600,3600);
        var replace=new TextBox{Header="Replace search text with"};
        var bulk=FoldSet("Adjust all cues",Col(Pair(shift,Act("Shift timing",()=>{track.Shift(shift.Value);draw();})),
            Pair(replace,Btn("Replace all",()=>Safe(async ()=>{
                Save();var query=search.Text.Trim();
                if(query.Length==0) throw new IOException("Enter words in Search transcript first.");
                var matches=track.Rows.Count(c=>c.Text.Contains(query,StringComparison.OrdinalIgnoreCase));
                if(matches==0) throw new IOException("No matching text.");
                if(await Confirm($"Update {matches} cues?","This changes matching words in this track. Speaker names are preserved.","Replace",destructive:true))
                {
                    track.Save(track.Rows.Select(c=>c with{Text=c.Text.Replace(query,replace.Text,StringComparison.OrdinalIgnoreCase)}).ToArray());draw();
                }
            })))));
        var script=Btn("Use as script",()=>Safe(async ()=>{
            Save();
            if(vm.Draft.Length>0 && !await Confirm("Replace draft?","Saved audio projects are kept.","Use transcript",destructive:true))return;
            vm.Draft=string.Join("\n",track.Rows.Select(c=>c.Text));QueueDraft();Go("Create speech");
        }));
        var left=Col(text,Pair(info,state),page==DubPage ? Row(prev,next,undoCue,redoCue) : Row(prev,listen,next,undoCue,redoCue));
        if(page!=DubPage && original.Observed is { } starts)
        {
            var words=original.Words;
            var pickWord=Choice("Word position",starts.Select((time,i)=>$"{CaptionFiles.Stamp(time,true)}   ·   {words[i]}").ToArray(),0);
            var listenWord=Btn("Play word",()=>Safe(async ()=>{
                Save();
                var row=track.Rows[at];
                var range=row.WordRange(pickWord.SelectedIndex);
                using var guard=File.Open(source.FileName,FileMode.Open,FileAccess.Read,FileShare.Read);
                if(current?.Id!=source.Id || reader==null)
                    await PreviewChecked(source,data=>{
                        if(data.PcmHash!=row.Positions!.Source)
                            throw new IOException("The recording changed. Transcribe the new audio before using word positions.");
                    });
                if(current?.Id!=source.Id || analysis?.PcmHash!=row.Positions!.Source ||
                    track.Rows.ElementAtOrDefault(at)!=row || flushCaption!=Save || !track.Current(track.Version))
                    throw new IOException("The source or transcript changed. Select this word again.");
                await AuditionCue(source,range);
            }),"\uE768");
            listenWord.VerticalAlignment=VerticalAlignment.Bottom;
            var clipWord=Btn("Save word clip",()=>Safe(async ()=>{
                Save();
                var row=track.Rows[at];
                int index=pickWord.SelectedIndex;
                var range=row.WordRange(index);
                await SaveSelection(source,range.Start,range.End,row.Positions!.Source,
                    ()=>flushCaption==Save && !dirty && track.Current(track.Version) &&
                        track.Rows.ElementAtOrDefault(at)==row && index==pickWord.SelectedIndex,range.Text);
            }));
            positions=Col(pickWord,Row(listenWord,clipWord),
                Label("Estimated starts from Bangla Zipformer. Playback ends at the next word or cue boundary.",13,false,true));
            left.Children.Add(positions);
        }
        if(page==SubtitlePage)left.Children.Add(Row(append,split,join,remove));
        else left.Children.Add(Inspector("Cue structure",Row(append,split,join,remove)));
        left.Children.Add(bulk);
        var right=page==SpeechText?Col():Col(Pair(start,end,true),speaker);
        if(page==DubPage)
        {
            var other=new CaptionTrack(db,source.Id,!englishTrack).Rows;
            var match=other.Where(c=>c.Start<original.End && c.End>original.Start)
                .OrderByDescending(c=>Math.Min(c.End,original.End)-Math.Max(c.Start,original.Start)).FirstOrDefault();
            var otherText=Label(match?.Text??"No matching timing. Choose the other transcript above to add or import this passage.",16,false,match==null);
            otherText.IsTextSelectionEnabled=true;
            left.Children.Insert(0,Advisory("Editing "+(englishTrack?"English translation":"original text"),
                "Only the selected transcript will be rendered. Check each line against the source."));
            left.Children.Insert(1,Col(Accent(englishTrack?"Original":"English translation"),otherText));
            right.Children.Insert(0,SectionTitle("Voice and timing"));
            right.Children.Add(choose);
            var assign=Btn("Apply voice to speaker",()=>Safe(async ()=>{
                Save();
                var cue=track.Rows[at];
                if(string.IsNullOrWhiteSpace(cue.Speaker)) throw new IOException("Enter a speaker label first.");
                if(choose.SelectedIndex<0) throw new IOException("Choose a voice reference or Source model.");
                var expected=track.Version;
                int changes=track.Rows.Count(c=>c.Speaker==cue.Speaker && c.Reference!=cue.Reference);
                if(changes==0){Say("All cues for this speaker already use this voice.");return;}
                string name=choose.SelectedIndex==0?"Source model":speakers[choose.SelectedIndex-1].Title;
                var prompt=$"Use {name} for {cue.Speaker}? This changes {changes} other "+
                    (changes==1?"cue":"cues")+" on this track, including matches hidden by search. You can undo this change.";
                if(!await Confirm("Apply voice to speaker?",prompt,"Apply voice"))return;
                if(track!=transcript || flushCaption!=Save || dirty || renderingDub || active!=null)
                    throw new IOException("The editor changed. Review the speaker and try again.");
                track.AssignSpeaker(cue.Speaker,cue.Reference,expected,id=>ConfirmedReferences().Any(r=>r.Id==id));
                draw();
                Say("Voice applied to matching cues.");
            }));
            assign.IsEnabled=!string.IsNullOrWhiteSpace(speaker.Text) && choose.SelectedIndex>=0;
            speaker.TextChanging+=(_,_)=>assign.IsEnabled=!string.IsNullOrWhiteSpace(speaker.Text) && choose.SelectedIndex>=0;
            choose.SelectionChanged+=(_,_)=>assign.IsEnabled=!string.IsNullOrWhiteSpace(speaker.Text) && choose.SelectedIndex>=0;
            right.Children.Add(assign);
            refreshDub=DubControls(right,track,source,at,left,listen);
        }
        else if(page==SubtitlePage)
        {
            if(current?.Id==source.Id && analysis is { } waveform)
                left.Children.Insert(0,SignalEditor(source,waveform,start,end,true));
            right.Children.Insert(0,SectionTitle("Cue properties"));
            right.Children.Add(script);
            right.Children.Add(Btn("Dub audio",()=>OpenCaptions(DubPage,source)));
            right.Children.Add(Rule());
            right.Children.Add(SectionTitle("Timed passages"));
            right.Children.Add(segments);
            right.Children.Add(counter);
        }
        else
        {
            text.MinHeight=148;
            left.Children.Insert(1,Pair(speaker,script));
            left.Children.Add(Inspector("Timing",Pair(start,end,true)));
            void UpdateClock()
            {
                if(current?.Id!=source.Id||reader==null){activeTime.Text="Select the source to follow playback.";return;}
                var seconds=reader.CurrentTime.TotalSeconds;
                int currentCue=Array.FindIndex(track.Rows,c=>c.Start<=seconds && c.End>seconds);
                activeTime.Text=SignatureSession.PlaybackTime(seconds)+(currentCue<0?"":$"   ·   Cue {currentCue+1}");
            }
            BindCursor(activeTime,UpdateClock);
            var follow=Btn("Go to playback",()=>{
                if(current?.Id!=source.Id||reader==null)throw new IOException("Play this recording first.");
                var seconds=reader.CurrentTime.TotalSeconds;
                int n=Array.FindIndex(track.Rows,c=>c.Start<=seconds && c.End>seconds);
                if(n<0)Say("No cue at this position.");else Change(n);
            });
            var browser=Col(search,Pair(activeTime,follow),segments,counter,pick);
            host.Children.Add(ProductionPanels(left,browser));
            return;
        }
        host.Children.Add(ProductionPanels(left,Card(right)));
    }
}
