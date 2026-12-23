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
            if(file==null || page!=VideoPage)return;
            if(Path.GetFullPath(file).StartsWith(AudioStage.Root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
                throw new IOException("Choose a video outside private recording storage.");
            localVideo=file;Go(page);
        }));
        var path=localVideo;
        Windows.Media.Playback.MediaPlaybackSession? playback=null;
        Action rebuild=()=>{};
        var monitor=PictureMonitor(path,onReady:session=>{playback=session;if(session!=null)rebuild();});
        var media=Row(pick,Btn("Asset library",()=>Go("Asset library")));
        if(path!=null)
        {
            media.Children.Add(Btn("Extract audio",()=>Safe(async ()=>{
                if(await Confirm("Extract original audio?","A local copy of the soundtrack will stay in Asset library. Use only recordings you have permission to process.","Extract"))
                    await Import(false,path);
            })));
            media.Children.Add(Btn("Clear video",()=>{localVideo=null;Go(page);}));
        }
        var clips=LocalAudio().Where(i=>i.PrivatePath==null && File.Exists(i.FileName)).ToArray();
        var selected=clips.FirstOrDefault(i=>i.Id==current?.Id);
        var choice=SourceChoice(clips,selected);
        choice.Header="Replacement audio";
        var type=Choice("Output",["MP4 · AAC","MKV · PCM"],videoFormat);
        type.SelectionChanged+=(_,_)=>{if(type.SelectedIndex>=0)videoFormat=type.SelectedIndex;};
        var options=Col(SectionTitle("Soundtrack"),choice);
        if(selected!=null && session.ExportContext is { } take)
            options.Children.Add(Label($"Replacement   ·   {SignatureSession.PlaybackTime(take.Seconds)}   ·   Use the player to listen.",13,false,true));
        else options.Children.Add(Label("Choose a recording or create a dub to replace the original audio.",14,false,true));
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
            options.Children.Add(FoldSet("Include subtitles",Col(origin,Row(original,english),
                Label("Choose saved tracks to include as selectable text. Timings start at zero with the video. Temporary subtitle files are removed after export.",14,false,true))));
        else options.Children.Add(Label("Save captions in Subtitle editor to include selectable tracks.",14,false,true));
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
        // A grant applies only to the exact set of tracks under review.
        void ResetPermission()=>grant.IsChecked=false;
        origin.SelectionChanged+=(_,_)=>ResetPermission();
        original.Checked+=(_,_)=>ResetPermission();original.Unchecked+=(_,_)=>ResetPermission();
        english.Checked+=(_,_)=>ResetPermission();english.Unchecked+=(_,_)=>ResetPermission();
        grant.Checked+=(_,_)=>save.IsEnabled=grant.IsEnabled;
        grant.Unchecked+=(_,_)=>save.IsEnabled=false;
        options.Children.Add(Rule());
        options.Children.Add(type);
        options.Children.Add(Label("The first picture stream stays intact. Audio is trimmed or padded to fit. Additional streams and chapters are dropped.",13,false,true));
        options.Children.Add(grant);
        options.Children.Add(Row(save,Quiet("View tasks",()=>Go("Background tasks"),"\uE9F5")));
        var tracksPanel=Col();
        void RefreshTracks()
        {
            tracksPanel.Children.Clear();
            tracksPanel.Children.Add(Pair(SectionTitle("Output tracks"),Quiet("Edit audio mix",()=>Go("Timeline"),"\uE9D9")));
            if(playback is { } player && player.NaturalDuration.TotalSeconds>0)
            {
                var source=origin.SelectedIndex>=0 ? candidates[origin.SelectedIndex] : null;
                tracksPanel.Children.Add(VideoTimeline(player,selected,source,original.IsChecked==true,english.IsChecked==true));
            }
            void Lane(string name,string title,string glyph)
            {
                var header=Row(new FontIcon{Glyph=glyph,FontSize=16},Label(name,14,true));
                var strip=Label(title,14);
                strip.MaxLines=2;strip.TextTrimming=TextTrimming.CharacterEllipsis;
                var row=Columns(header,new Border{Style=Design("Workbench"),Padding=new(12,8,12,8),Child=strip},new GridLength(1,GridUnitType.Star));
                row.ColumnDefinitions[0].Width=new GridLength(112);
                tracksPanel.Children.Add(row);
            }
            Lane("Video",path==null?"No picture yet":Path.GetFileName(path),"\uE714");
            Lane("Audio",selected?.Title??"Choose replacement audio","\uE8D6");
            if(origin.SelectedIndex>=0)
            {
                var key=candidates[origin.SelectedIndex].Id;
                if(original.IsChecked==true)Lane("Captions",$"Original   ·   {new CaptionTrack(db,key).Rows.Length} cues","\uE8D2");
                if(english.IsChecked==true)Lane("English",$"Translation   ·   {new CaptionTrack(db,key,true).Rows.Length} cues","\uE8D2");
            }
            tracksPanel.Children.Add(Label("Use Timeline to combine voice, music and effects into one soundtrack. Video trimming and multilayer editing are unavailable.",13,false,true));
        }
        rebuild=RefreshTracks;
        origin.SelectionChanged+=(_,_)=>RefreshTracks();
        original.Checked+=(_,_)=>RefreshTracks();original.Unchecked+=(_,_)=>RefreshTracks();
        english.Checked+=(_,_)=>RefreshTracks();english.Unchecked+=(_,_)=>RefreshTracks();
        RefreshTracks();
        Add(media,ProductionPanels(Col(monitor,tracksPanel),Card(options)));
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
