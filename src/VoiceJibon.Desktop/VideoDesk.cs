using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Storage.Pickers;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    const string VideoPage="Video Studio";
    string? localVideo;
    int videoFormat;

    void VideoDesk()
    {
        Add(Pair(Heading(VideoPage),Row(Btn("AI dubbing",()=>Go(DubPage)),Btn("Audio Studio",()=>Go("Studio")))));
        var pick=Btn("Choose video",()=>Safe(async ()=>{
            var file=await Pick(".mp4",".mkv",".mov",".webm");
            if(file!=null && page==VideoPage){localVideo=file;Go(page);}
        }));
        var path=localVideo;
        Add(SectionHint("Replace soundtrack","Keep the first video stream and replace all sound with a saved recording. The original file stays untouched."),
            Pair(Col(Label("Local video",14,true),Label(path==null?"Choose an MP4, MOV, MKV or WebM file.":Path.GetFileName(path),15)),pick));
        if(path!=null)
        {
            Add(Row(Btn("Extract audio",()=>Safe(async ()=>{
                if(await Confirm("Extract original audio?","A local copy of the soundtrack will stay in Asset library. Use only recordings you have permission to process.","Extract"))
                    await Import(false,path);
            })),Btn("Clear video",()=>{localVideo=null;Go(page);})));
        }
        var clips=LocalAudio().Where(i=>i.PrivatePath==null && File.Exists(i.FileName)).ToArray();
        var selected=clips.FirstOrDefault(i=>i.Id==current?.Id);
        var choice=SourceChoice(clips,selected);
        choice.Header="Replacement audio";
        var type=Choice("Output",["MP4 · AAC","MKV · PCM"],videoFormat);
        type.SelectionChanged+=(_,_)=>{if(type.SelectedIndex>=0)videoFormat=type.SelectedIndex;};
        Add(Rule(),Pair(choice,type,true));
        if(selected!=null && session.ExportContext is { } take)
            Add(Pair(Label($"{selected.Title}   ·   {Time(take.Seconds)}",15,true),Btn("Play or pause",()=>Safe(()=>PlayItem(selected)))));
        else Add(Label("Create a dub or choose a saved clip from the library.",14,false,true));
        var persisted=db.Preferences.Where(p=>p.Key.StartsWith("captions-") || p.Key.StartsWith("english-captions-"))
            .Select(p=>p.Key).ToHashSet();
        var candidates=clips.Where(c=>persisted.Contains(CaptionTrack.Key(c.Id,false)) || persisted.Contains(CaptionTrack.Key(c.Id,true))).ToArray();
        var index=Array.FindIndex(candidates,c=>c.Id==selected?.Id);
        var origin=Choice("Caption source",candidates.Select(c=>$"{c.Title}   ·   {Modified(c.Created)}").ToArray(),index);
        origin.PlaceholderText="Select a recording with captions";
        var original=new CheckBox{Content="Original"};
        var english=new CheckBox{Content="English translation"};
        void Options()
        {
            original.IsChecked=english.IsChecked=false;
            var source=origin.SelectedIndex<0?null:candidates[origin.SelectedIndex];
            original.IsEnabled=source!=null && new CaptionTrack(db,source.Id).Rows.Length>0;
            english.IsEnabled=source!=null && new CaptionTrack(db,source.Id,true).Rows.Length>0;
        }
        origin.SelectionChanged+=(_,_)=>Options();Options();
        if(candidates.Length>0)
            Add(FoldSet("Include subtitles",Col(origin,Row(original,english),
                Label("Choose saved tracks to include as selectable text. Timings start at zero with the video. Temporary subtitle files are removed after export.",14,false,true))));
        else Add(Label("Save captions in Subtitle editor to include selectable tracks.",14,false,true));
        var grant=new CheckBox{Content=Label("I have permission to combine and export the selected media and text.",14)};
        var save=Btn("Export video",()=>Safe(async ()=>{
            if(selected==null || path==null || session.ExportContext is not {} context)return;
            var captions=new List<VideoSubtitles>();
            if(origin.SelectedIndex>=0)
            {
                var key=candidates[origin.SelectedIndex].Id;
                if(original.IsChecked==true)captions.Add(new(false,new CaptionTrack(db,key).Rows));
                if(english.IsChecked==true)captions.Add(new(true,new CaptionTrack(db,key,true).Rows));
            }
            var picker=new FolderPicker();
            WinRT.Interop.InitializeWithWindow.Initialize(picker,WinRT.Interop.WindowNative.GetWindowHandle(this));
            picker.FileTypeFilter.Add("*");
            var folder=await picker.PickSingleFolderAsync();
            if(folder==null)return;
            var name=TakeContext.ExportStem(Path.GetFileNameWithoutExtension(path))+" - voiceJibon"+(videoFormat==0?".mp4":".mkv");
            var file=Path.Combine(folder.Path,name);
            await ExportVideo(path,selected,context,file,grant.IsChecked==true,captions.ToArray());
            Say("Saved "+name);
        }),"\uE74E",true);
        save.IsEnabled=false;
        grant.IsEnabled=selected!=null && path!=null;
        grant.Checked+=(_,_)=>save.IsEnabled=true;
        grant.Unchecked+=(_,_)=>save.IsEnabled=false;
        Add(SectionHint("Export a new file","Choose a destination folder. Short audio is padded with silence and longer audio is cut at the end of the picture. Additional streams and chapters are dropped. Use MKV when the source video is incompatible with MP4."),
            grant,Row(save,Btn("Asset library",()=>Go("Asset library"))));
    }

    async Task ExportVideo(string source,Item item,TakeContext take,string destination,bool authorized,params VideoSubtitles[] captions)
    {
        if(!authorized)throw new IOException("Confirm permission to export both recordings.");
        if(active!=null)throw new IOException("Wait for the current job.");
        void Guard()
        {
            if(current?.Id!=item.Id || take!=session.ExportContext || take.Id!=item.Id || item.Kind=="reference" ||
               item.PrivatePath!=null || take.Source!=item.FileName || localVideo!=source)
                throw new IOException("The selected video or audio changed. Select both again.");
        }
        Guard();
        using var token=new CancellationTokenSource(TimeSpan.FromMinutes(30));active=token;
        Job.Visibility=Visibility.Visible;Stage.Text="Writing video";Progress.IsIndeterminate=true;
        try
        {
            await TrackWork("Export video",async task=>{
                task.Update(false,null);
                await VideoExport.ReplaceAudio(source,item.FileName,destination,token.Token,Guard,captions);
                return true;
            });
        }
        finally {active=null;Job.Visibility=Visibility.Collapsed;Progress.IsIndeterminate=false;}
    }
}
