using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Automation;
using NAudio.Wave;
namespace VoiceJibon;

public sealed partial class MainWindow
{
    async Task Batch()
    {
        var lines = vm.Draft.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (lines.Length == 0) throw new IOException("Enter one paragraph per line.");
        var reference = profile;
        var voice = vm.Voice;
        var project=Documents.Active;
        for (int n = 0; n < lines.Length; n++)
        {
            if (vm.Voice != voice) throw new IOException("Batch stopped after changing the narrator. Finished paragraphs are saved.");
            await Speak(lines[n], reference, projectId:project);
        }
        Say($"Saved {lines.Length} paragraphs in Projects.");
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
    async Task RecognizeTrack(Item source,CaptionTrack track,string language,bool translate)
    {
        if(source.PrivatePath!=null || source.Kind=="reference" || !File.Exists(source.FileName)) throw new IOException("Select an available library recording.");
        if(!Has(language=="bn" && !translate?"asr_bn":"asr")) throw new IOException("Install the required speech recognition pack in AI models.");
        var expected=track.Version;
        Cue[] result=[];
        await Run(translate?"Translating":"Transcribing",new{action="transcribe",source=source.Id,language,translate},j=>result=j.Cues??[]);
        if(db.Items.Find(source.Id)==null) throw new IOException("The source is no longer available.");
        var next=result.Select(c=>new Caption(Math.Round(c.Start,3),Math.Round(c.End,3),c.Text)).ToArray();
        CaptionFiles.Check(next);
        flushCaption?.Invoke();
        track.Save(next,expected);
        db.Put("spoken-language-"+source.Id,language);
    }
    async Task RecognizeBatch(Item[] clips,string language,bool translate)
    {
        var eligible=clips.Where(i=>db.Get(CaptionTrack.Key(i.Id,translate)) is "" or "[]").ToArray();
        if(eligible.Length==0) throw new IOException("All selected sources already have this track. Existing edits were preserved.");
        int count=0;
        foreach(var clip in eligible)
        {
            var track=new CaptionTrack(db,clip.Id,translate);
            if(track.Rows.Length!=0) continue;
            await RecognizeTrack(clip,track,language,translate);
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
        var detail=route==DubPage?"Assign voices and fit each line to its time range.":route==SubtitlePage?"Correct timing and wording before export.":"Transcribe local recordings or translate speech into English.";
        Add(Pair(Heading(route),Row(Btn("Import audio",()=>Safe(()=>Import(false)),"\uE8E5",clips.Length==0),RecordButton(false))));
        if(clips.Length==0)
        {
            Add(SectionHint(detail,"Import an audio or video file, record a clip or create speech to get started."),Btn("Create speech",()=>Go("Create speech")));
            return;
        }
        if(source?.Id!=captionSource)
        {
            captionSource=source?.Id;cueIndex=0;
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
        var lang=Choice("Spoken language",["Auto","English","Bengali"],Has("asr_bn") && (!Has("asr") || source?.Voice is "bn" or "swara" or "swara_m")?2:0);
        if(source!=null && Array.IndexOf(new[]{"auto","en","bn"},db.Get("spoken-language-"+source.Id)) is int saved && saved>=0) lang.SelectedIndex=saved;
        string Language()=>new[]{"auto","en","bn"}[Math.Max(0,lang.SelectedIndex)];
        var note=Label("",14,false,true);
        var track=transcript=source==null?null:new CaptionTrack(db,source.Id,englishTrack);
        var run=Btn(englishTrack?"Translate to English":"Transcribe",()=>Safe(async ()=>{
            if(source==null || track==null) return;
            flushCaption?.Invoke();
            if(track.Rows.Length>0 && !await Confirm("Replace this track?","This replaces the selected transcript and speaker assignments. The other language track stays unchanged.","Replace",destructive:true)) return;
            await RecognizeTrack(source,track,Language(),englishTrack);
            if(page==route && track==transcript){cueIndex=0;OpenCaptions(route,source);}
        }),"\uE768",true);
        var batch=Btn("Batch",()=>Safe(async ()=>{
            var list=new ListView{SelectionMode=ListViewSelectionMode.Multiple,MaxHeight=300};
            AutomationProperties.SetName(list,"Choose recordings");
            foreach(var clip in clips) list.Items.Add(new ListViewItem{Content=clip.Title,Tag=clip});
            if(!await Confirm("Choose recordings",Col(Label("Use the selected language and track. Existing transcripts are skipped. A failure or cancellation stops the queue and keeps finished tracks."),list),"Start batch")) return;
            var chosen=list.SelectedItems.Cast<ListViewItem>().Select(x=>(Item)x.Tag).ToArray();
            if(chosen.Length==0) throw new IOException("Select at least one recording.");
            await RecognizeBatch(chosen,Language(),englishTrack);
        }));
        var packs=Btn("AI models",()=>Go("AI models"));
        void State()
        {
            bool bengali=Language()=="bn" && !englishTrack;
            bool ready=Has(bengali?"asr_bn":"asr");
            note.Text=(ready?"":"Install ")+(bengali?"Bangla Zipformer":"Whisper Tiny")+
                (englishTrack?"   ·   Review the translation before use. Bengali speech can produce unrelated English text.":bengali?"   ·   Bengali captions":"   ·   Select Bengali for better Bengali recognition.");
            run.IsEnabled=ready && source!=null;batch.IsEnabled=ready;
            packs.Visibility=DisplayIf(!ready);
        }
        lang.SelectionChanged+=(_,_)=>State();State();
        var settings=Col(Pair(lang,Row(run,batch,packs)),note);
        bool empty=track==null || track.Rows.Length==0;
        if(route==SpeechText || empty) Add(settings);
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
        var export=Btn("Export captions",()=>Safe(async ()=>{
            flushCaption?.Invoke();
            var snapshot=track.Rows;
            CaptionFiles.Check(snapshot);
            var fmt=Choice("Format",["SubRip (.srt)","WebVTT (.vtt)","Plain text (.txt)","Timed JSON (.json)"]);
            var labels=new CheckBox{Content="Include speaker names in text"};
            fmt.SelectionChanged+=(_,_)=>labels.IsEnabled=fmt.SelectedIndex!=3;
            if(!await Confirm("Export captions",Col(Label($"{snapshot.Length} cues   ·   UTF-8   ·   All cues, including hidden matches"),fmt,labels,
                Label("JSON includes speaker labels. Local voice references stay on this PC.",14,false,true)),"Choose file"))return;
            var path=await SaveAs("captions",new[]{"srt","vtt","txt","json"}[fmt.SelectedIndex]);
            if(path==null) return;
            await CaptionFiles.Export(path,snapshot,labels.IsChecked==true);
            Say("Captions exported.");
        }),"\uE74E",route==SubtitlePage);
        Add(Rule(),Pair(actions,export));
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
    }
    StackPanel SectionHint(string title,string detail)=>Col(Label(title,18,true),Label(detail,14,false,true));
    double? stopCue;
    async Task AuditionCue(Item source,Caption cue)
    {
        if(current?.Id!=source.Id || reader==null) await Preview(source);
        if(current?.Id!=source.Id || reader==null) return;
        if(cue.Start>=reader.TotalTime.TotalSeconds || cue.End<=cue.Start) throw new IOException("Choose a time range inside the recording.");
        if(output?.PlaybackState==PlaybackState.Playing) ToggleAudio();
        reader.CurrentTime=TimeSpan.FromSeconds(cue.Start);
        Sync();ToggleAudio();
        stopCue=cue.End;
    }
    void DrawCue(StackPanel host,Item source,CaptionTrack track,Action draw)
    {
        if(track.Rows.Length==0) {OpenCaptions(page,source);return;}
        int at=cueIndex=Math.Clamp(cueIndex,0,track.Rows.Length-1);
        var original=track.Rows[at];
        var search=new TextBox{VerticalAlignment=VerticalAlignment.Top,PlaceholderText="Find words or a speaker",Header="Search transcript"};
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
        Caption Read()=>new(start.Value,end.Value,text.Text.ReplaceLineEndings("\n"),speaker.Text.Trim(),
            choose.SelectedIndex<0 ? original.Reference : choose.SelectedIndex==0 ? null : speakers[choose.SelectedIndex-1].Id);
        bool dirty=false;
        void Save()
        {
            saveEdit.Stop();
            if(!dirty)return;
            var changed=Read();
            if(!double.IsFinite(changed.Start)||!double.IsFinite(changed.End)) throw new IOException("Enter start and end times in seconds.");
            var next=track.Rows.ToArray();next[at]=changed;track.Save(next);
            dirty=false;state.Text="Saved locally";Filter();
            undoCue.IsEnabled=track.CanUndo;redoCue.IsEnabled=track.CanRedo;
        }
        bool changing=false;
        int[] ids=[];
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
        text.TextChanged+=(_,_)=>Changed();speaker.TextChanged+=(_,_)=>Changed();
        start.ValueChanged+=(_,_)=>Changed();end.ValueChanged+=(_,_)=>Changed();choose.SelectionChanged+=(_,_)=>Changed();
        undoCue.IsEnabled=track.CanUndo;redoCue.IsEnabled=track.CanRedo;Measure();
        void Filter()
        {
            changing=true;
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
        Filter();
        host.Children.Add(Pair(Col(pick,summary),search,true));
        Button Act(string title,Action action)=>Btn(title,()=>Safe(()=>{Save();action();return Task.CompletedTask;}));
        var prev=Act("Previous",()=>Change(at-1));prev.IsEnabled=at>0;
        var next=Act("Next",()=>Change(at+1));next.IsEnabled=at+1<track.Rows.Length;
        var listen=Btn("Play cue",()=>Safe(async ()=>{Save();await AuditionCue(source,track.Rows[at]);}),"\uE768");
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
        var left=Col(text,Pair(info,state),Row(prev,listen,next,undoCue,redoCue),Row(append,split,join,remove),bulk);
        var right=Col(Pair(start,end,true),speaker);
        if(page==DubPage)
        {
            right.Children.Add(choose);
            DubControls(right,track,source,at);
        }
        else right.Children.Add(script);
        host.Children.Add(Split(left,right,330));
    }
}
