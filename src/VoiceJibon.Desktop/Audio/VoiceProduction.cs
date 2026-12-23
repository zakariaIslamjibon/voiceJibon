using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml;
using NAudio.Wave;
namespace VoiceJibon;

public sealed partial class MainWindow
{
    static readonly string[] dubModels=["en","swara","swara_m","bn","auto"];
    void DubControls(StackPanel panel,CaptionTrack track,Item source,int index)
    {
        string key=(englishTrack?"dub-model-en-":"dub-model-")+source.Id;
        int model=Array.IndexOf(dubModels,db.Get(key,englishTrack?"en":source.Voice));
        var target=Choice("Narrator",["Piper · English","Tiny Swara F · Bengali","Tiny Swara M · Bengali","MMS · Bengali, noncommercial","Auto · Noncommercial"],Math.Max(0,model));
        var help=Label("",13,false,true);
        var render=Btn("Render dub",()=>Safe(async ()=>{
            flushCaption?.Invoke();
            await RenderTrack(track,source,dubModels[target.SelectedIndex]);
        }),"\uE768",true);
        var line=Btn("Render line",()=>Safe(async ()=>{
            flushCaption?.Invoke();
            var c=track.Rows[index];
            ValidateDub([c],dubModels[target.SelectedIndex]);
            await Speak(c.Text,c.Reference,null,dubModels[target.SelectedIndex],$"Line {index+1} · {source.Title}");
            Say("Saved the new line to the asset library. Render dub builds the full track from current cues.");
        }));
        void Availability()
        {
            if(target.SelectedIndex<0) return;
            var name=dubModels[target.SelectedIndex];
            bool enabled=Workspaces.CanNarrate(name,track.Rows.Any(x=>x.Reference!=null),Noncommercial,Has);
            render.IsEnabled=line.IsEnabled=enabled;
            help.Text=enabled?"Long lines are accelerated to fit. Each render saves new audio.":"Check narrator packs, OpenVoice and terms in AI models.";
        }
        target.SelectionChanged+=(_,_)=>{
            if(target.SelectedIndex<0)return;
            Safe(()=>{db.Put(key,dubModels[target.SelectedIndex]);Availability();return Task.CompletedTask;});
        };
        Availability();
        panel.Children.Add(target);
        panel.Children.Add(help);
        panel.Children.Add(Row(render,line,Btn(VideoPage,()=>Go(VideoPage))));
        panel.Children.Add(Row(Btn("Original",()=>Safe(()=>PlayItem(source))),Btn("AI models",()=>Go("AI models"))));
    }
    void ValidateDub(Caption[] rows,string model)
    {
        CaptionFiles.Check(rows,true);
        if(!Workspaces.CanNarrate(model,rows.Any(x=>x.Reference!=null),Noncommercial,Has))
            throw new IOException("Review narrator packs and model terms first.");
        foreach(var c in rows)
        {
            if(c.Reference!=null && (db.Items.Find(c.Reference) is not {Kind:"reference",Voice:"Consent confirmed"} r || !File.Exists(r.FileName)))
                throw new IOException("A voice reference is missing. Select a replacement for the affected cue.");
            var language=SignatureSession.Detect(c.Text);
            if(language==ScriptLanguage.Other || LocalVoice.Get(model)?.Accepts(language)==false)
                throw new IOException("Check the language of each cue and choose a matching narrator.");
        }
    }
    async Task RenderTrack(CaptionTrack track,Item source,string model)
    {
        var rows=track.Rows;
        ValidateDub(rows,model);
        using var wav=new WaveFileReader(source.FileName);
        var length=wav.Length/wav.WaveFormat.BlockAlign;
        if(rows[^1].End>wav.TotalTime.TotalSeconds+.001) throw new IOException("The last cue extends beyond the recording.");
        await Dub(rows.Select(x=>x.Speech).ToArray(),rows.Select(x=>x.Reference).ToArray(),model,length);
    }
    void VoiceChangeDesk()
    {
        var clips=LocalAudio();
        var source=clips.FirstOrDefault(c=>c.Id==current?.Id);
        var voices=ConfirmedReferences().OrderBy(i=>i.Title).ToArray();
        Add(Pair(Heading(ChangePage),Row(Btn("Import audio",()=>Safe(()=>Import(false)),"\uE8E5"),RecordButton(false))));
        Add(Label("Keep the words and timing of a recording while applying the tone of an authorized personal reference.",15,false,true));
        if(clips.Length>0) Add(SourceChoice(clips,source));
        else Add(Label("Import audio or record a performance to begin."));
        if(!Has("tone")) Add(Pair(Label("OpenVoice V2 is required for local conversion."),Btn("AI models",()=>Go("AI models"))));
        if(voices.Length==0)
        {
            Add(Rule(),SectionHint("Choose a personal reference","Add a recording with the speaker’s permission. Private datasets stay separate from this workflow."),Row(Btn("Import reference",()=>Safe(()=>Import(true))),Btn("My voices",()=>Go("My voices"))));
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
            if(page!=ChangePage) return;
            result.Children.Clear();
            result.Children.Add(Rule());
            result.Children.Add(SectionHint("Compare recordings",source.Title+"   ·   "+selected.Title));
            result.Children.Add(Row(Btn("Original",()=>Safe(()=>PlayItem(source))),Btn("Converted",()=>Safe(()=>PlayItem(converted))),
                Btn("Open in Studio",()=>Safe(async ()=>{await Preview(converted);Go("Studio");}))));
        }),"\uE768",true);
        void Enable()=>convert.IsEnabled=Has("tone") && source!=null && voice.SelectedIndex>=0 && confirm.IsChecked==true;
        confirm.Click+=(_,_)=>Enable();
        voice.SelectionChanged+=(_,_)=>{confirm.IsChecked=false;Enable();};
        Enable();
        Add(voice,confirm,Row(convert,Btn("My voices",()=>Go("My voices"))),result);
    }
    async Task<Item> ChangeVoice(Item source,Item target)
    {
        if(source.Kind=="reference" || source.PrivatePath!=null || target.Kind!="reference" ||
            db.Items.Find(target.Id) is not {Kind:"reference",Voice:"Consent confirmed"} || !File.Exists(target.FileName) || !File.Exists(source.FileName))
            throw new IOException("Choose a library clip and an available authorized reference.");
        return await Speak("",target.Id,source);
    }
}
