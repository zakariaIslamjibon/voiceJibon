using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml;
using NAudio.Wave;
namespace VoiceJibon;

public sealed partial class MainWindow
{
    static readonly string[] dubModels=["en","swara","swara_m","bn","auto","bilingual","bilingual_m"];
    static readonly string[] narratorLabels=["Piper · English","Tiny Swara F · Bengali","Tiny Swara M · Bengali",
        "MMS · Bengali, noncommercial","Auto · Noncommercial","Tiny Swara F + Piper · Mixed","Tiny Swara M + Piper · Mixed"];
    Action DubControls(StackPanel panel,CaptionTrack track,Item source,int index,StackPanel script,Button original)
    {
        string key=(englishTrack?"dub-model-en-":"dub-model-")+source.Id;
        int model=Array.IndexOf(dubModels,db.Get(key,englishTrack?"en":source.Voice));
        var target=Choice("Narrator",narratorLabels,Math.Max(0,model));
        var help=Label("",13,false,true);
        var compare=Btn("Play dubbed cue",()=>Safe(async ()=>{
            flushCaption?.Invoke();
            await CompareDubCue(track,index,dubModels[target.SelectedIndex]);
        }),"\uE768");
        ToolTipService.SetToolTip(compare,"Render the current transcript to compare the same time range");
        script.Children.Insert(3,Row(original,compare));
        Action? refresh=null;
        var render=Btn("Render dub",()=>Safe(async ()=>{
            flushCaption?.Invoke();
            await RenderTrack(track,source,dubModels[target.SelectedIndex]);
            refresh?.Invoke();
        }),"\uE768",true);
        var line=Btn("Render line",()=>Safe(async ()=>{
            flushCaption?.Invoke();
            var saved=await RenderDubLine(track,source,index,dubModels[target.SelectedIndex]);
            refresh?.Invoke();
            Say(saved.Reference==null ? "New line saved. Render dub will use this take while the text and voice settings match."
                : "Reference line saved. Full dubs always regenerate reference voices.");
        }));
        void Availability()
        {
            if(target.SelectedIndex<0) return;
            var name=dubModels[target.SelectedIndex];
            compare.IsEnabled=DubComparison.Find(db,track,name)!=null;
            var usesReference=track.Rows.Any(x=>x.Reference!=null);
            render.IsEnabled=Workspaces.CanNarrate(name,usesReference,Noncommercial,Has);
            line.IsEnabled=Workspaces.CanNarrate(name,track.Rows[index].Reference!=null,Noncommercial,Has);
            help.Text=LocalVoice.IsPair(name) && usesReference
                ? "Choose Source model for each mixed cue. Full mixed dubs require all cues to use Source model."
                : render.IsEnabled ? "Render dub reuses matching original voices. Render line replaces one take. Long lines speed up to fit."
                : LocalVoice.IsPair(name) ? "Install Tiny Swara and Piper in AI models."
                : "Check narrator packs, OpenVoice and terms in AI models.";
        }
        target.SelectionChanged+=(_,_)=>{
            if(target.SelectedIndex<0)return;
            Safe(()=>{db.Put(key,dubModels[target.SelectedIndex]);Availability();return Task.CompletedTask;});
        };
        refresh=Availability;
        Availability();
        panel.Children.Add(target);
        panel.Children.Add(help);
        panel.Children.Add(Row(render,line));
        panel.Children.Add(Row(Btn("Play original",()=>Safe(()=>PlayItem(source))),Btn("AI models",()=>Go("AI models"))));
        return Availability;
    }
    async Task CompareDubCue(CaptionTrack track,int index,string model)
    {
        var take=DubComparison.Find(db,track,model) ??
            throw new IOException("Render this transcript before comparing the dubbed cue.");
        using var guard=File.Open(take.FileName,FileMode.Open,FileAccess.Read,FileShare.Read);
        var scan=await Task.Run(()=>Media.Scan(take.FileName));
        if(scan.SampleRate!=Track.Rate || scan.PcmHash!=db.Get(AudioRecovery.Key(take)) ||
            DubComparison.Find(db,track,model)?.Id!=take.Id)
            throw new IOException("The dub changed. Render the current transcript again.");
        await AuditionCue(take,track.Rows[index]);
    }
    void ValidateDub(Caption[] rows,string model)
    {
        CaptionFiles.Check(rows,true);
        if(LocalVoice.IsPair(model) && rows.Any(x=>x.Reference!=null))
            throw new IOException("Mixed narration requires Source model for every cue.");
        if(!Workspaces.CanNarrate(model,rows.Any(x=>x.Reference!=null),Noncommercial,Has))
            throw new IOException("Review narrator packs and model terms first.");
        foreach(var c in rows)
        {
            if(c.Reference!=null && !db.ReferenceAvailable(c.Reference))
                throw new IOException("A voice reference is missing. Select a replacement for the affected cue.");
            var language=SignatureSession.Detect(Pronounced(c.Text));
            if(language is ScriptLanguage.Other or ScriptLanguage.Empty || LocalVoice.Get(model)?.Accepts(language)!=true)
                throw new IOException("Check the language of each cue and choose a matching narrator.");
        }
    }
    bool renderingDub;
    async Task<Caption> RenderDubLine(CaptionTrack track,Item source,int index,string model)
    {
        if(renderingDub || active!=null) throw new IOException("Wait for the current render to finish.");
        var cue=track.Rows[index];
        ValidateDub([cue],model);
        var version=track.Version;
        var key=DubLine.Key(track.TrackKey,index);
        var request=DubLine.RequestFor(key,cue,Pronounced(cue.Text),model,vm.Speed,pause);
        renderingDub=true;
        try
        {
            var take=await Speak(cue.Text,cue.Reference,null,model,$"Line {index+1} · {source.Title}");
            if(!track.Current(version)) throw new IOException("The transcript changed. The new line is in Audio files.");
            db.PutTogether((key,DubLine.Save(request,take,db.Get(AudioRecovery.Key(take)))),
                (DubComparison.Key(track.TrackKey),""));
            return cue;
        }
        finally { renderingDub=false; }
    }
    async Task RenderTrack(CaptionTrack track,Item source,string model)
    {
        if(renderingDub || active!=null) throw new IOException("Wait for the current render to finish.");
        var rows=track.Rows;
        ValidateDub(rows,model);
        using var wav=new WaveFileReader(source.FileName);
        var length=wav.Length/wav.WaveFormat.BlockAlign;
        if(rows[^1].End>wav.TotalTime.TotalSeconds+.001) throw new IOException("The last cue extends beyond the recording.");
        if(wav.WaveFormat.SampleRate!=Track.Rate) throw new IOException("Use imported audio at 22,050 Hz.");
        renderingDub=true;
        try { await Dub(track,model,length); }
        finally { renderingDub=false; }
    }
    void VoiceChangeDesk()
    {
        var clips=LocalAudio();
        var source=clips.FirstOrDefault(c=>c.Id==current?.Id);
        var voices=ConfirmedReferences().OrderBy(i=>i.Title).ToArray();
        Add(Pair(Heading("Voice Changer"),Row(Btn("Import audio",()=>Safe(()=>Import(false)),"\uE8E5"),RecordButton(false))));
        var original=Col(SectionTitle("Original"),Label("Choose audio to convert. The original stays in your library.",14,false,true));
        var target=Col(SectionTitle("Target voice"));
        if(clips.Length>0) original.Children.Add(SourceChoice(clips,source));
        else original.Children.Add(Label("Import audio or record a performance to begin."));
        var audition=Row();
        if(source!=null && analysis!=null)
        {
            audition.Children.Add(Quiet("Play original",()=>Safe(()=>PlayItem(source)),"\uE768"));
            audition.Children.Add(Accent(SignatureSession.PlaybackTime(analysis.seconds)));
            original.Children.Add(audition);
        }
        if(!Has("tone"))target.Children.Add(Pair(Label("Conversion requires OpenVoice V2."),Btn("AI models",()=>Go("AI models"))));
        if(voices.Length==0)
        {
            target.Children.Add(Label("Add a reference with the speaker’s permission. Private datasets stay separate."));
            target.Children.Add(Row(Btn("Import reference",()=>Safe(()=>Import(true)),"\uE8E5",true),Btn("My voices",()=>Go("My voices"))));
            Add(Pair(original,target,true,690));
            return;
        }
        var voice=Choice("Personal reference",voices.Select(x=>x.Title).ToArray(),-1);
        voice.PlaceholderText="Choose a voice";
        var confirm=new CheckBox{Content="I have permission to convert this recording and use the selected voice."};
        var result=Col();
        var convert=Btn("Convert voice",()=>Safe(async ()=>{
            if(source==null || voice.SelectedIndex<0 || confirm.IsChecked!=true) return;
            var selected=voices[voice.SelectedIndex];
            var converted=await ChangeVoice(source,selected);
            if(page!=ChangePage || !result.IsLoaded) return;
            audition.Visibility=Visibility.Collapsed;
            result.Children.Clear();
            result.Children.Add(Rule());
            result.Children.Add(SectionHint("Compare recordings",source.Title+"   ·   "+selected.Title));
            result.Children.Add(Row(Btn("Play original",()=>Safe(()=>PlayItem(source))),Btn("Play converted",()=>Safe(()=>PlayItem(converted))),
                Btn("Open in Audio Studio",()=>Safe(async ()=>{await Preview(converted);Go("Timeline");}))));
        }),"\uE768",true);
        var reason=Label("",14,false,true);
        void Enable()
        {
            reason.Text=source==null?"Select an original recording.":voice.SelectedIndex<0?"Choose an authorized reference.":
                confirm.IsChecked!=true?"Confirm conversion permission.":!Has("tone")?"OpenVoice V2 is unavailable.":"Permission confirmed for this conversion.";
            convert.IsEnabled=Has("tone") && source!=null && voice.SelectedIndex>=0 && confirm.IsChecked==true;
        }
        confirm.Checked+=(_,_)=>Enable();
        confirm.Unchecked+=(_,_)=>Enable();
        voice.SelectionChanged+=(_,_)=>{
            confirm.IsChecked=false;
            result.Children.Clear();
            audition.Visibility=Visibility.Visible;
            Enable();
        };
        Enable();
        target.Children.Add(Col(voice,confirm,reason,Row(convert,Btn("My voices",()=>Go("My voices")))));
        Add(Pair(original,target,true,690),result);
    }
    async Task<Item> ChangeVoice(Item source,Item target)
    {
        if(source.Kind=="reference" || source.PrivatePath!=null || target.Kind!="reference" ||
            !db.ReferenceAvailable(target.Id) || !File.Exists(source.FileName))
            throw new IOException("Choose a library clip and an available authorized reference.");
        return await Speak("",target.Id,source);
    }
}
