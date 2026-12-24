#if VOICEJIBON_UI_TEST && VOICEJIBON_DESIGN_REVIEW
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using NAudio.Wave;
using System.Diagnostics;
namespace VoiceJibon;

public sealed partial class MainWindow
{
    async Task VerifyMediaDesk(string folder,Action<string> mark,Action<string> visit,Func<string,FrameworkElement?,Task> capture)
    {
        void Check(bool ok,string name)
        {
            mark(name+" "+ok);
            if(!ok)throw new IOException(name);
        }
        static IEnumerable<T> FindControls<T>(DependencyObject root) where T:FrameworkElement
        {
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)
            {
                var child=VisualTreeHelper.GetChild(root,i);
                if(child is T hit)yield return hit;
                foreach(var node in FindControls<T>(child))yield return node;
            }
        }
        async Task Shot(string name)
        {
            await capture(name,null);
            var left=Body.TransformToVisual(Root).TransformPoint(new Windows.Foundation.Point()).X;
            Check(Scroll.ScrollableWidth<=1 && left>=-1 && left+Body.ActualWidth<=Root.ActualWidth+1,name+" bounds");
        }
        muted=true;AppWindow.Resize(new(1330,930));await Task.Delay(520);
        if(Environment.GetEnvironmentVariable("VJ_MEDIA_CHECK")=="flows")
        {
            Button Control(string name) => FindControls<Button>(Body).First(b => AutomationProperties.GetName(b) == name);
            async Task ClickFlow(string name)
            {
                var b = Control(name);
                Check(b.IsEnabled, name + " available");
                ((IInvokeProvider)new ButtonAutomationPeer(b).GetPattern(PatternInterface.Invoke)).Invoke();
                await Task.Delay(430);
                for (int n = 0; n < 90 && active != null; n++) await Task.Delay(100);
                await Task.Delay(260);
            }
            visit("Flows");
            await Shot("EmptyFlow");
            Check(!Control("Run flow").IsEnabled, "Missing input blocked");
            var fixturePath = Path.Combine(folder, "সকাল.wav");
            await Task.Run(() => new SoundPatch(3, 4, 60).Render(fixturePath, default));
            await Import(false, fixturePath);
            await Task.Delay(450);
            var input = current!;
            var originalHash = Media.Scan(input.FileName).PcmHash;
            Check(page == "Flows" && flowSource == input.Id, "Imported selected recording");
            await ClickFlow("Down effect 1, Low cut");
            Check(flowEffects[0] == "Compressor", "Reordered");
            await ClickFlow("Save steps");
            await ClickFlow("Remove effect 1, Compressor");
            Check(flowEffects.Count == 2, "Removed step");
            await ClickFlow("Load saved");
            Check(flowEffects.Count == 3 && flowEffects[0] == "Compressor", "Saved steps restored");
            await ClickFlow("Sequence planner");
            await ClickFlow("Audio flow");
            await Shot("AudioFlow");
            var pending = RunFlow(input.Id);
            active!.Cancel();
            try { await pending; throw new IOException("Expected cancellation."); }
            catch (OperationCanceledException) { }
            Check(db.Items.Count() == 1 && active == null, "Cancel without output");
            await Task.Delay(460);
            await ClickFlow("Run flow");
            var firstFlow = current!;
            Check(firstFlow.Id == flowResult && flowSource == input.Id && firstFlow.Id != input.Id, "New output and unchanged selection");
            var hash = Media.Scan(firstFlow.FileName).PcmHash;
            Check(hash != originalHash, "Output differs");
            await Shot("FlowResult");
            await ClickFlow("Run flow");
            Check(current!.Id != firstFlow.Id && Media.Scan(current.FileName).PcmHash == hash &&
                Media.Scan(input.FileName).PcmHash == originalHash && db.Items.Count() == 3, "Replay matches without replacing source");
            await ExportTake(current, session.ExportContext!, Path.Combine(folder, "flow.wav"));
            Check(Media.Scan(Path.Combine(folder, "flow.wav")).PcmHash == hash, "Selected export identical");
            await ClickFlow("Render to here effect 1, Compressor");
            Check(current!.Id==flowResult && current.Id!=firstFlow.Id && flowSource==input.Id &&
                Media.Scan(current.FileName).PcmHash!=hash && flowEffects.Count==3 &&
                Media.Scan(input.FileName).PcmHash==originalHash && db.Items.Count()==4,"Intermediate copy preserves chain and source");
            Scroll.ChangeView(null,Scroll.ScrollableHeight,null,true);
            await Shot("IntermediateCopy");
            Scroll.ChangeView(null,0,null,true);
            Root.RequestedTheme = ElementTheme.Dark;
            AppWindow.Resize(new(640,490));
            await Task.Delay(580);
            await Shot("CompactFlow");
            Scroll.ChangeView(null, Scroll.ScrollableHeight, null, true);
            await Shot("CompactResult");
            mark("Finished flow checks");
            return;
        }
        if(Environment.GetEnvironmentVariable("VJ_MEDIA_CHECK")=="video")
        {
            var fixtures=Path.Combine(AppContext.BaseDirectory,"fixtures");
            var picture=Path.Combine(fixtures,"নদী.mp4");
            visit(VideoPage);await Shot("VideoEmpty");
            await Import(false,Path.Combine(fixtures,"dub.wav"));
            var dubbedTake=current!;
            var take=session.ExportContext!;
            localVideo=picture;
            visit(VideoPage);
            for(int n=0;n<30 && !picturePlayers.Any(p=>p.PlaybackSession.NaturalDuration.TotalSeconds>0);n++)
                await Task.Delay(100);
            await Task.Delay(540);
            await Shot("Video");
            var output=Path.Combine(folder,"নদী.mkv");
            bool blocked=false;
            try {await ExportVideo(picture,dubbedTake,take,output,false);}
            catch(IOException){blocked=true;}
            Check(blocked && !File.Exists(output),"Video permission required");
            await ExportVideo(picture,dubbedTake,take,output,true);
            Check(File.Exists(output),"Selected MKV soundtrack");
            await ExportVideo(picture,dubbedTake,take,Path.Combine(folder,"preview.mp4"),true);
            var originalText=new CaptionTrack(db,dubbedTake.Id);
            var translation=new CaptionTrack(db,dubbedTake.Id,true);
            originalText.Save([new(.125,2.35,"আমার নাম জাকির।"),new(2.4,5.1,"বাংলাদেশে থাকি।")]);
            translation.Save([new(.125,2.35,"My name is Zakir."),new(2.4,5.1,"I live in Bangladesh.")]);
            visit(VideoPage);await Task.Delay(420);
            var fold=FindControls<Expander>(Body).First(x=>x.Header as string=="Include subtitles");
            fold.IsExpanded=true;await Task.Delay(470);
            foreach(var box in FindControls<CheckBox>(Body).Where(b=>b.Content as string is "Original" or "English translation"))
                if(box.IsEnabled)box.IsChecked=true;
            Check(FindControls<CheckBox>(Body).Count(b=>b.IsChecked==true)==2,"Both subtitle choices available");
            await Shot("VideoSubtitles");
            await Task.Delay(600);
            var seekPicture=FindControls<Slider>(Body).FirstOrDefault(x=>AutomationProperties.GetName(x)=="Seek original video in seconds");
            mark($"Picture seeking available {seekPicture?.IsEnabled==true}");
            if(seekPicture?.IsEnabled==true)
            {
                double seekTarget=seekPicture.Maximum*.4;
                seekPicture.Value=seekTarget;
                await Task.Delay(500);
                Check(Math.Abs(seekPicture.Value-seekTarget)<.15,"Picture cursor seek");
            }
            Scroll.ChangeView(null,Scroll.ScrollableHeight,null,true);
            await Shot("PictureTiming");
            if(picturePlayers.SingleOrDefault() is { } picturePlayer)
            {
                picturePlayer.IsMuted=true;
                ToggleAudio();
                picturePlayer.Play();
                await Task.Delay(520);
                Check(picturePlayer.PlaybackSession.PlaybackState==Windows.Media.Playback.MediaPlaybackState.Playing &&
                    this.output?.PlaybackState==PlaybackState.Paused,"Picture pauses selected audio");
                ToggleAudio();
                await Task.Delay(430);
                Check(picturePlayer.PlaybackSession.PlaybackState==Windows.Media.Playback.MediaPlaybackState.Paused &&
                    this.output?.PlaybackState==PlaybackState.Playing && session.ExportContext==take,"Audio pauses picture and keeps export target");
                ToggleAudio();
            }
            Scroll.ChangeView(null,0,null,true);
            VideoSubtitles[] both=[new(false,originalText.Rows),new(true,translation.Rows)];
            foreach(var ext in new[]{".mkv",".mp4"})
                await ExportVideo(picture,dubbedTake,take,Path.Combine(folder,"bilingual"+ext),true,both);
            mark("Two bilingual exports written");
            var old=new FileInfo(output).Length;
            blocked=false;
            try {await ExportVideo(picture,dubbedTake,take,output,true);}
            catch(IOException){blocked=true;}
            Check(blocked && old==new FileInfo(output).Length,"Existing export preserved");
            await Import(false,picture);
            var originalTrack=current!;
            Check(Media.Scan(originalTrack.FileName).PcmHash!=Media.Scan(dubbedTake.FileName).PcmHash,"Extracted original differs");
            blocked=false;
            var stale=Path.Combine(folder,"stale.mp4");
            try {await ExportVideo(picture,dubbedTake,take,stale,true);}
            catch(IOException){blocked=true;}
            Check(blocked && !File.Exists(stale),"Changed selection blocked");
            await Preview(dubbedTake);
            Root.RequestedTheme=ElementTheme.Dark;AppWindow.Resize(new(640,490));await Task.Delay(530);
            visit(VideoPage);await Shot("SmallVideo");
            Scroll.ChangeView(null,Scroll.ScrollableHeight,null,true);await Shot("SmallVideoOutput");
            mark("Finished video checks");
            return;
        }
        if(Environment.GetEnvironmentVariable("VJ_MEDIA_CHECK")=="developer")
        {
            visit(DeveloperPage);
            for(int n=0;n<120 && liveContract==null;n++)await Task.Delay(100);
            Check(liveContract!=null && liveContract.Operations.Any(x=>x.StartsWith("POST   /v1/jobs")),"Worker contract loaded");
            await DeveloperFiles.Save(Path.Combine(folder,"schema.json"),liveContract!.Json);
            await Shot("Developer");
            var filter=FindControls<TextBox>(Body).First(t=>t.Header as string=="Filter operations");
            filter.Text="health";await Task.Delay(220);
            Check(FindControls<TextBlock>(Body).Any(t=>t.Text.Contains("/v1/health")) &&
                !FindControls<TextBlock>(Body).Any(t=>t.Text.Contains("/v1/jobs")),"Filter live operations");
            visit("Integrations");await Task.Delay(350);
            var input=FindControls<TextBox>(Body).First(t=>t.Header as string=="Script");
            input.Text="আজকের সকালটা অনেক সুন্দর।";
            FindControls<NumberBox>(Body).First(n=>n.Header as string=="Pause (ms)").Value=230;
            await Shot("Integrations");
            Check(handoff.Text==input.Text && handoff.Pause==230 && handoff.Voice=="swara_m","Bengali request values");
            await DeveloperFiles.Save(Path.Combine(folder,"request.json"),handoff.Json());
            Root.RequestedTheme=ElementTheme.Dark;AppWindow.Resize(new(640,490));await Task.Delay(540);
            visit(DeveloperPage);
            for(int n=0;n<120 && liveContract==null;n++)await Task.Delay(100);
            Check(liveContract!=null,"Contract refreshed");
            await Shot("SmallDeveloper");
            visit("Integrations");await Task.Delay(390);
            Check(FindControls<TextBox>(Body).Any(t=>t.Header as string=="Script" && t.Text==handoff.Text),"Request draft restored");
            await Shot("SmallRequest");
            Scroll.ChangeView(null,Scroll.ScrollableHeight,null,true);await Shot("SmallCommand");
            mark("Finished developer checks");
            return;
        }
        if(Environment.GetEnvironmentVariable("VJ_MEDIA_CHECK")=="effects")
        {
            async Task Click(string name)
            {
                var b=FindControls<Button>(Body).First(x=>x.IsEnabled && AutomationProperties.GetName(x)==name);
                ((IInvokeProvider)new ButtonAutomationPeer(b).GetPattern(PatternInterface.Invoke)).Invoke();
                await Task.Delay(580);
                for(int j=0;j<60 && active!=null;j++) await Task.Delay(100);
                await Task.Delay(320);
            }
            visit(SoundPage);await Shot("EffectsEmpty");
            FindControls<CheckBox>(Body).First(x=>x.Content as string=="Blend loop boundary").IsChecked=true;
            await Click("Create sound");
            Check(current?.Kind=="effect" && patch.Loop && db.Get("sound-patch/"+current.Id)!="","Created procedural loop and stored settings");
            var original=current!;
            var firstScan=Media.Scan(original.FileName);
            Check(Math.Abs(firstScan.seconds-4)<.00005 && firstScan.Rms>.005,"Exact four second loop");
            await Shot("EffectsLibrary");
            await Click("Play or pause");
            Check(reader!.CurrentTime.TotalSeconds>.1,"Playback advanced");
            ToggleAudio();
            var output=Path.Combine(folder,"rain.wav");
            await ExportTake(original,session.ExportContext!,output);
            Check(Media.Scan(output).PcmHash==firstScan.PcmHash,"Exported PCM identical");
            await Import(false,output,effect:true);
            Check(current?.Kind=="import" && MediaType(current)==SoundPage && effectId==current.Id,"Imported as an effect");
            await RenderSound(new(3,1.75,85));
            Check(current?.Kind=="effect" && current.Id!=original.Id,"Second saved effect");
            var music=current!;
            await ExportTake(current!,session.ExportContext!,Path.Combine(folder,"chime.wav"));
            Check(Media.Scan(Path.Combine(folder,"chime.wav")).PcmHash==Media.Scan(current!.FileName).PcmHash,"Chime export PCM identical");
            visit("Home");visit(SoundPage);await Task.Delay(450);
            var filter=FindControls<TextBox>(Body).First(x=>x.Header as string=="Search effects");
            filter.Text="Soft rain";await Task.Delay(460);
            Check(effectId==original.Id,"Filtered library");
            await Click("Reuse settings");Check(patch.Loop && patch.Seed==42 && current?.Id==original.Id,"Reused loop controls");
            Root.RequestedTheme=ElementTheme.Dark;AppWindow.Resize(new(640,490));await Task.Delay(540);
            await Shot("SmallEffects");
            Scroll.ChangeView(null,Scroll.ScrollableHeight,null,true);await Shot("SmallEffectsLibrary");
            await Click("Open in Timeline");
            Check(page=="Timeline" && current?.Id==original.Id,"Selected original for Timeline");
            visit(SoundPage);await Task.Delay(430);await Click("Edit");
            Check(page=="Studio" && current?.Id==original.Id,"Selected original for editing");
            // Use a generated pitched chime as the test asset for a music tag.
            db.Put("media-type/"+music.Id,"Music");
            Root.RequestedTheme=ElementTheme.Light;AppWindow.Resize(new(1330,930));await Task.Delay(480);
            visit("Timeline");await Task.Delay(360);
            async Task SelectType(string type,string name)
            {
                var categories=FindControls<ComboBox>(Body).Single(c=>c.Header as string=="Media type");
                categories.SelectedItem=type;
                await Task.Delay(260);
                var clips=FindControls<ComboBox>(Body).Single(c=>c.Header as string=="Add a clip");
                var options=((string[])clips.ItemsSource);
                Check(options.All(text=>type=="Music"?text.StartsWith("Glass chime"):!text.StartsWith("Glass chime")),"Filtered "+type);
                clips.SelectedIndex=Array.FindIndex(options,x=>x.StartsWith(name));
                Check(clips.SelectedIndex>=0,"Chose "+name);
                await Click("Add track");
            }
            await SelectType(SoundPage,"Soft rain");
            await SelectType("Music","Glass chime");
            Check(tracks.Count==2 && tracks[0].Id==original.Id && tracks[1].Id==music.Id,"Typed tracks selected");
            FindControls<NumberBox>(Body).First(n=>n.Header as string=="Gain (dB)").Value=-12;
            FindControls<NumberBox>(Body).Last(n=>n.Header as string=="Start (s)").Value=.46;
            await Shot("TypedTracks");
            visit("Studio");visit("Timeline");await Task.Delay(440);
            Check(tracks[0].Db==-12 && tracks[1].Offset==.46,"Saved track adjustments");
            await Click("Render mix");
            for(int n=0;n<60 && active!=null;n++)await Task.Delay(100);
            var result=current!;
            Check(result.Kind=="mix" && Media.Scan(result.FileName).PcmHash!=firstScan.PcmHash,"Combined two typed tracks");
            var mixPath=Path.Combine(folder,"arrangement.wav");
            await ExportTake(result,session.ExportContext!,mixPath);
            Check(Media.Scan(result.FileName).PcmHash==Media.Scan(mixPath).PcmHash,"Selected arrangement export");
            Root.RequestedTheme=ElementTheme.Dark;AppWindow.Resize(new(640,490));await Task.Delay(510);
            visit("Timeline");await Shot("CompactTrackPicker");
            mark("Finished effects checks");
            return;
        }
        if(Environment.GetEnvironmentVariable("VJ_MEDIA_CHECK")=="timeline")
        {
            await Import(false,Path.Combine(AppContext.BaseDirectory,"fixtures","নদী.wav"));
            var audio=current!;
            var before=Media.Scan(audio.FileName);
            var store=new ProductionStore(db,"mix");
            store.Create("River dialogue");
            var project=store.Active.Key;
            var original=new Track(audio.Id,.173,-4,Trim:.127,Length:2.263,Fade:.08,FadeOut:.18);
            db.Put(project,System.Text.Json.JsonSerializer.Serialize(new[]{original}));
            visit("Timeline");await Task.Delay(420);
            async Task Expand()
            {
                var section=FindControls<Expander>(Body).First(x=>x.Header as string=="Range and fades");
                section.IsExpanded=true;
                await Task.Delay(430);
                section.StartBringIntoView();
                await Task.Delay(380);
            }
            async Task Press(string name)
            {
                var button=FindControls<Button>(Body).First(b=>AutomationProperties.GetName(b)==name && b.IsEnabled);
                var peer=new ButtonAutomationPeer(button);
                ((IInvokeProvider)peer.GetPattern(PatternInterface.Invoke)).Invoke();
                await Task.Delay(420);
            }
            async Task<string> Render(string name)
            {
                var path=Path.Combine(folder,name+".wav");
                var sources=tracks.Select(t=>t.Source(audio.FileName)).ToArray();
                await Task.Run(()=>Mixer.Render(sources,path,default));
                return Media.Scan(path).PcmHash;
            }
            await Expand();
            var startFade=FindControls<NumberBox>(Body).First(b=>b.Header as string=="Fade in (s)");
            var endFade=FindControls<NumberBox>(Body).First(b=>b.Header as string=="Fade out (s)");
            startFade.Value=.175;endFade.Value=.31;
            await Press("Apply range");
            Check(tracks[0].Fade==.175 && tracks[0].FadeOut==.31,"Independent fade controls saved");
            original=tracks[0];
            var baseline=await Render("dry");
            var automate=FindControls<Expander>(Body).First(x=>x.Header as string=="Volume automation");
            automate.IsExpanded=true;await Task.Delay(440);
            var ending=FindControls<NumberBox>(Body).First(b=>b.Header as string=="End adjustment (dB)");
            ending.Value=-16;
            automate.StartBringIntoView();await Task.Delay(380);
            await Shot("Ramp");
            await Press("Apply ramp");
            var expected=await Render("whole");
            Check(expected!=baseline && tracks[0].Ramp?.EndDb==-16,"Applied gain change");
            await Press("Undo");Check(tracks[0]==original && baseline==await Render("undo"),"Undo automation");
            await Press("Redo");Check(expected==await Render("redo"),"Redo automation");
            original=tracks[0];
            await Expand();
            FindControls<NumberBox>(Body).First(b=>b.Header as string=="Time from clip start (s)").Value=.72883;
            await Shot("Split");
            await Press("Split clip");
            Check(tracks.Count==2 && tracks[0].Length==Track.Frames(.72883)/22050d &&
                ProductionStore.Uses(db,audio.Id).Contains("River dialogue"),"Native split retains the source");
            Check(expected==await Render("parts"),"Split PCM identical");
            await Shot("Parts");
            await Press("Undo");Check(tracks.Count==1 && tracks[0]==original,"Undo split");
            await Press("Redo");Check(tracks.Count==2,"Redo split");
            visit("Studio");visit("Timeline");await Task.Delay(440);
            Check(tracks.Count==2 && expected==await Render("saved"),"Saved mix reopened");
            Root.RequestedTheme=ElementTheme.Dark;AppWindow.Resize(new(640,490));await Task.Delay(520);
            await Expand();
            var join=FindControls<Button>(Body).First(b=>AutomationProperties.GetName(b)=="Join next" && b.IsEnabled);
            join.StartBringIntoView();await Task.Delay(340);
            await Shot("SmallJoin");
            await Press("Join next");
            Check(tracks.Count==1 && expected==await Render("joined"),"Joined PCM identical");
            await Press("Undo");Check(tracks.Count==2,"Undo join");
            await Press("Redo");Check(tracks.Count==1,"Redo join");
            var reset=FindControls<Expander>(Body).First(x=>x.Header as string=="Volume automation");
            reset.IsExpanded=true;await Task.Delay(440);
            var clear=FindControls<Button>(Body).First(b=>AutomationProperties.GetName(b)=="Clear ramp" && b.IsEnabled);
            clear.StartBringIntoView();await Task.Delay(380);
            await Shot("SmallRamp");
            await Press("Clear ramp");
            Check(tracks[0].Ramp==null && baseline==await Render("cleared"),"Restored original gain");
            Check(before.PcmHash==Media.Scan(audio.FileName).PcmHash,"Source PCM unchanged");
            var bn=new CaptionTrack(db,audio.Id);
            bn.Save([new(.1,1.3,"নদীর পাশে বসে","তানভীর"),new(1.8,3,"শেষ")]);
            new CaptionTrack(db,audio.Id,true).Save([new(.1,1.3,"Along the river")]);
            var version=bn.Version;
            await Press("Undo");
            await Press("Undo");
            Check(tracks.Count==2,"Recovered split for caption transfer");
            var include=FindControls<CheckBox>(Body).First(c=>c.Content as string=="Include captions");
            include.IsChecked=true;
            Scroll.ChangeView(null,Scroll.ScrollableHeight,null,true);await Task.Delay(360);
            await Shot("CaptionMix");
            await Press("Render mix");
            for(int n=0;n<60 && page=="Timeline";n++)await Task.Delay(100);
            Check(current?.Kind=="mix" && page==SubtitlePage,"Rendered mix opened in editor");
            var cues=new CaptionTrack(db,current!.Id).Rows;
            Check(cues.Length==2 && cues[0].Text==bn.Rows[0].Text && cues[0].Speaker==bn.Rows[0].Speaker &&
                Math.Abs(cues[0].Start-.173)<.00005 && Math.Abs(cues[1].End-2.436)<.0001,"Clipped and shifted original captions");
            Check(new CaptionTrack(db,current.Id,true).Rows.Single().Text=="Along the river" &&
                new CaptionTrack(db,audio.Id).Version==version,"English copy and source retained");
            Check(Media.Scan(current.FileName).PcmHash==expected,"Captioned mix audio unchanged");
            await CaptionFiles.Export(Path.Combine(folder,"mix.srt"),cues);
            Root.RequestedTheme=ElementTheme.Light;AppWindow.Resize(new(1330,930));await Task.Delay(540);
            await Shot("MixEditor");
            visit("Timeline");await Task.Delay(500);
            var earlier=new MixHistory(db,project);
            var prior=earlier.Previous;
            Check(prior!="" && prior!=earlier.Current,"Independent previous mix stored");
            db.Put(project,"[invalid synthetic fixture");
            visit("Timeline");await Task.Delay(430);
            var section=FindControls<Expander>(Body).First(x=>x.Header as string=="Previous mix");
            section.IsExpanded=true;await Task.Delay(440);
            await Shot("Recovery");
            reviewDialog=null;
            await Press("Recover as copy");await Task.Delay(360);
            if(reviewDialog is not {} recoveryDialog)throw new IOException("Recovery dialog missing.");
            FrameworkElement recoveryTarget=recoveryDialog;
            for(var node=recoveryDialog.Content as FrameworkElement;node!=null;node=VisualTreeHelper.GetParent(node) as FrameworkElement)
            {
                if(node.ActualWidth>0 && node.ActualWidth<Root.ActualWidth-10)recoveryTarget=node;
                if(node.Name=="BackgroundElement")break;
            }
            await capture("RecoverAsCopy",recoveryTarget);
            var primary=FindControls<Button>(recoveryTarget).First(b=>b.Content as string=="Create copy");
            ((IInvokeProvider)new ButtonAutomationPeer(primary).GetPattern(PatternInterface.Invoke)).Invoke();
            for(int j=0;j<50 && store.Active.Key==project;j++)await Task.Delay(100);
            Check(store.Active.Key!=project && db.Get(store.Active.Key)==prior && earlier.Current=="[invalid synthetic fixture","Recovered as separate mix");
            await Shot("Recovered");
            Check(await Render("recovered")==expected,"Recovered audio PCM");
            mark("Finished timeline checks");
            return;
        }
        visit(SpeechText);await Shot("Empty");
        if(!Has("swara") || !Has("tone") || !Has("asr_bn") || !Has("asr"))
        {
            mark("Finished missing packs");return;
        }
        var fixture=Path.Combine(AppContext.BaseDirectory,"fixtures");
        await Import(false,Path.Combine(fixture,"নদী.wav"));
        var source=current!;
        await Import(false,Path.Combine(fixture,"সকাল.wav"));
        var other=current!;
        var watch=Stopwatch.StartNew();
        await RecognizeBatch([other,source],"bn",false);
        mark("Two Bengali transcripts ms "+watch.ElapsedMilliseconds);
        var first=new CaptionTrack(db,source.Id);
        Check(first.Rows.Length>0 && first.Rows[0].Text.Any(c=>c>='\u0980' && c<='\u09ff'),"Zipformer Bengali");
        Check(new CaptionTrack(db,other.Id).Rows.Length>0,"Second transcript");
        await Preview(source);visit(SpeechText);
        await Shot("Recognized");
        var translated=new CaptionTrack(db,source.Id,true);
        await RecognizeTrack(source,translated,"bn",true);
        Check(translated.Rows.Length>0 && new CaptionTrack(db,source.Id).Version==first.Version,"Whisper English track separate");
        var duration=reader!.TotalTime.TotalSeconds;
        first.Save([new(.125,2.35,"আমার নাম জাকির।","তানভীর"),new(2.4,Math.Round(duration-.01,3),"বাংলাদেশে থাকি।","তানভীর")]);
        visit(SubtitlePage);await Task.Delay(430);
        var text=FindControls<TextBox>(Body).Single(x=>(x.Header as string)?.StartsWith("Cue ")==true);
        Check(text.Focus(FocusState.Keyboard),"Keyboard cue focus");
        text.Text="নদীর পাশে বসে\nRiver & sky";
        await Task.Delay(810);
        var edited=new CaptionTrack(db,source.Id);
        Check(edited.Rows[0].Text=="নদীর পাশে বসে\nRiver & sky","Multiline autosave");
        await Shot("Editor");
        foreach(var ext in new[]{".srt",".vtt",".txt",".json"})
        {
            var file=Path.Combine(folder,"সম্পাদনা"+ext);
            await CaptionFiles.Export(file,edited.Rows);
            if(ext!=".txt")
            {
                var read=CaptionFiles.Read(file);
                Check(read.Length==2 && read[0].Text==edited.Rows[0].Text && read[1].Start==2.4,"Round trip "+ext);
            }
        }
        await AuditionCue(source,edited.Rows[0]);
        await Task.Delay(385);
        Check(reader!.CurrentTime.TotalSeconds>.125,"Cue playback advanced");
        ToggleAudio();
        Root.RequestedTheme=ElementTheme.Dark;AppWindow.Resize(new(640,490));await Task.Delay(490);
        visit(SubtitlePage);await Shot("SmallEditor");
        Scroll.ChangeView(null,Scroll.ScrollableHeight,null,true);await Shot("SmallControls");
        Root.RequestedTheme=ElementTheme.Light;AppWindow.Resize(new(1330,930));await Task.Delay(480);
        edited.Save([new(.125,2.35,"আমার নাম জাকির।","তানভীর"),edited.Rows[1]]);
        db.Put("dub-model-"+source.Id,"swara");
        visit(DubPage);await Shot("Dubbing");
        watch.Restart();
        await RenderTrack(transcript!,source,"swara");
        mark("Dub ms "+watch.ElapsedMilliseconds);
        var dubbed=current!;
        var scan=Media.Scan(dubbed.FileName);
        Check(dubbed.Kind=="dub" && Math.Abs(scan.seconds-duration)<.00005 && scan.Rms>.002,"Timed two-line dub");
        await Shot("Dubbed");
        OpenCaptions(SubtitlePage,source);
        Check(current?.Id==dubbed.Id && captionSource==source.Id && transcript?.Rows.Length==2,"Source cues retained while dub selected");
        await Shot("OriginalCues");
        var target=new Item{Kind="reference",Title="Synthetic Bengali test",Voice="Consent confirmed"};
        await Media.Render(Path.Combine(fixture,"reference.wav"),target.FileName,default);
        db.Items.Add(target);db.SaveChanges();
        await Preview(source);visit(ChangePage);await Shot("ChangeVoice");
        var changed=await ChangeVoice(source,target);
        var conversion=Media.Scan(changed.FileName);
        Check(conversion.Rms>.002 && conversion.PcmHash!=Media.Scan(source.FileName).PcmHash,"OpenVoice source conversion");
        await Shot("Converted");
        visit("Studio");await Shot("Studio");
        var books=new ProductionStore(db,"book");
        books.Create("নদীর গল্প");
        var book=books.Active;
        Chapter[] chapters=[new("ভোর","আজকের সকালটা অনেক সুন্দর।","swara"),new("নদী","নদীর পাশে বসে পাখির ডাক শুনছি।","swara_m")];
        books.Save(book.Key,[],chapters);
        visit("Audiobooks");await Shot("Book");
        var start=await RenderSections(books,book,chapters,false,0);
        var firstId=start[0].Clip;
        var complete=await RenderSections(books,book,start,false);
        Check(firstId==complete[0].Clip && complete[1].Clip!=null && current?.Kind=="audiobook","Rendered missing chapter and reused first");
        visit("Audiobooks");await Shot("CompleteBook");
        var shows=new ProductionStore(db,"podcast");
        shows.Create("River stories");
        var episode=shows.Active;
        var turns=Chapter.Import("Script","Host: Welcome to our studio.\nঅতিথি: আমি বাংলাদেশে বসবাস করি।",true);
        shows.Save(episode.Key,[],turns);
        visit("Podcasts");await Shot("Episode");
        var dialog=await RenderSections(shows,episode,turns,true);
        Check(current?.Kind=="podcast" && dialog.All(HasTake) && Media.Scan(current.FileName).Rms>.001,"Bilingual episode assembled");
        var mixes=new ProductionStore(db,"mix");
        mixes.Create("Dialogue mix");
        Track[] arrangement=[new(firstId!,0,-5,false,false,true,0,1,.1),new(other.Id,.8,-7)];
        db.Put(mixes.Active.Key,System.Text.Json.JsonSerializer.Serialize(arrangement));
        visit("Timeline");await Shot("Timeline");
        var mixed=Path.Combine(folder,"mix.wav");
        await Task.Run(()=>Mixer.Render(arrangement.Select(t=>t.Source(new Item{Id=t.Id}.FileName)).ToArray(),mixed,default));
        Check(Media.Scan(mixed).Rms>.002 && tracks[0].Locked && tracks[1].Offset==.8,"Rendered locked and trimmed timeline");
        Root.RequestedTheme=ElementTheme.Dark;AppWindow.Resize(new(640,490));await Task.Delay(480);
        foreach(string route in new[]{WorkspacePage,UsagePage,AboutPage,"Settings","Podcasts","Audiobooks","Studio","Timeline",SpeechText,DubPage,ChangePage})
        {
            visit(route);await Shot("Compact"+route.Replace(" ",""));
        }
        Root.RequestedTheme=ElementTheme.Light;AppWindow.Resize(new(1330,930));await Task.Delay(480);
        foreach(string route in new[]{WorkspacePage,UsagePage,AboutPage,"Settings"})
        {
            visit(route);await Shot(route.Replace(" ",""));
        }
        var report=LocalUsage.Measure(db.Items.ToArray(),default);
        Check(report.Count==db.Items.Count(i=>i.Kind!="reference") && report.Missing==0 && report.Duration>0,"Local counts exclude references");
        await report.Export(Path.Combine(folder,"summary.json"));
        var training=new List<Item>();
        foreach(var n in new[]{1,3,5})
        {
            var asset=new Item{Kind="reference",Voice="Consent confirmed",Title=$"Synthetic speech {n}"};
            await Media.Render(Path.Combine(fixture,$"base{n}.wav"),asset.FileName,default);
            db.Items.Add(asset);db.SaveChanges();
            training.Add(asset);
        }
        trainingProfile=training[0].Id;
        visit(TrainingPage);await Shot("Training");
        var history=new CheckpointHistory(training[0],db);
        history.BeforeChange();
        watch.Restart();
        var keys=new[]{training[0].Id,training[2].Id,training[1].Id};
        await Run("Training",new{action="train",profile=training[0].Id,dataset=keys,consent=true,epochs=1,rate=.0001,resume=false});
        var saved=history.Read();
        mark("Synthetic Bengali training ms "+watch.ElapsedMilliseconds);
        Check(saved.Metrics.Length==1 && saved.Takes.SequenceEqual(keys),"Saved held-out decoder report");
        visit(DashboardPage);await Shot("Dashboard");
        await CompareCheckpoint(training[0],"আজকের সকালটা অনেক সুন্দর।","swara_m");
        var pair=db.Get("training-pair-"+training[0].Id).Split('|').Select(x=>db.Items.Find(x)!).ToArray();
        Check(pair.Length==2 && pair.All(x=>Media.Scan(x.FileName).Rms>.001) &&
            db.Get("trained-"+training[0].Id)=="no","Comparison saved without changing playback preference");
        visit(DashboardPage);await Shot("Comparison");
        Root.RequestedTheme=ElementTheme.Dark;AppWindow.Resize(new(640,490));await Task.Delay(480);
        visit(DashboardPage);await Shot("SmallTrainingResults");
        visit(TrainingPage);await Shot("SmallTraining");
        mark("Finished media checks");
    }
}
#endif
