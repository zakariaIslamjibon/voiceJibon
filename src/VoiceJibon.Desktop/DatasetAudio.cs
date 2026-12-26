using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using NAudio.Wave;
using Windows.Storage.Pickers;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    WaveFileReader? privateReader;
    WaveOutEvent? privateOutput;
    DispatcherTimer? privateClock;
    bool checkingPrivate;
    (string State,string Advice) SetCheck(VoiceSet d,VoiceClip clip)
    {
        if(sets.Missing.Contains(clip.Id)) return ("Replace recording","Private audio is missing or damaged. Locate the original or replace it.");
        return clip.Check(d.Requirements);
    }
    async Task InspectRecordings(VoiceSet d)
    {
        using var check=new CancellationTokenSource();
        var waiting=Label("Verifying private recordings…");
        Add(waiting);
        privateWork=check;
        try
        {
            var issues=await Task.Run(()=>sets.Store.Inspect(d,check.Token));
            if(check.IsCancellationRequested || !Body.Children.Contains(waiting)) return;
            sets.MarkDamage(d,issues);
            privateWork=null;
            ShowSet(d,4,true);
        }
        catch(OperationCanceledException) when(check.IsCancellationRequested) { }
        catch(Exception)
        {
            if(!Body.Children.Contains(waiting)) return;
            waiting.Text="Could not verify recordings. Check permission and storage.";
            Add(Btn("Review recordings",()=>ShowSet(sets.Store.Get(d.Id),3)));
        }
        finally {if(privateWork==check) privateWork=null;}
    }
    void SetQuality(VoiceSet d)
    {
        var profile=Choice("Check against",["General audio","OpenVoice multi-take"],d.Policy=="General audio"?0:1);
        profile.SelectionChanged+=(_,_)=>{
            if(profile.SelectedItem is not string name || name==d.Policy) return;
            try {ShowSet(sets.Store.Save(d with {Policy=name},"Quality profile"),4);}
            catch(Exception error){Report(error);}
        };
        var checks=d.Clips.Select(x=>SetCheck(d,x)).ToArray();
        Add(Pair(Col(Accent($"{checks.Count(x=>x.State=="Ready")} of {checks.Length} ready",19),
            Label("Signal checks only. Listen for noise, clarity and other speakers.",14,false,true)),profile));
        if(d.Policy!="General audio") Add(Label((checks.Length is <3 or >12?"Needs attention. Adjust the recording count. ":"")+"OpenVoice multi-take uses 3 to 12 recordings of 5 to 120 seconds each. Reserve a separate validation take. This check does not run a model.",14));
        int j=0;
        foreach(var clip in d.Clips)
        {
            var check=checks[j++];
            Add(Rule(),Pair(Col(Label(clip.Name,17,true),Label(check.Advice,14,false,true)),Signal(check.State)),
                Label(Measurements(clip),14));
        }
        Add(FoldSet("How these checks work",Label("Private copies use 22,050 Hz mono 16-bit PCM. Quiet time counts 50 ms windows with RMS at or below 0.005. Near-full samples exceed 99.5% of full scale. Listen for noise, overlapping voices and pronunciation. Speech coverage and speaker identity are not measured.")),
            Quiet("Review recordings",()=>{if(d.Step>0) AdvanceSet(-1);else ShowSet(d,3);},"\uE8D6"));
    }
    static string Measurements(VoiceClip c)
    {
        var level=c.Rms==0?"Silent":$"{20*Math.Log10(c.Rms):F1} dBFS RMS";
        return $"{c.Seconds:F2} s   ·   {level}   ·   {c.Quiet:P1} quiet   ·   {c.Clipped:N0} near full";
    }
    void Recordings(VoiceSet d)
    {
        bool allowed=d.Rights.Status(sets.Store.Today)=="Current" && !d.Archived;
        if(!allowed)
        {
            Add(Label("Permission is required for import, playback and editing. Review Voice rights to continue."),
                Btn("Voice rights",()=>ShowSet(d,2)));
            return;
        }
        var import=Btn("Import audio",()=>Safe(()=>PickPrivate(d)),"\uE8E5",d.Step==0 && page!=ClonePage);
        var record=RecordButton(false,d);
        record.IsEnabled=mic==null;
        var summary=Label(Stats(d),15,true);
        recordingUpdate=(seconds,peak)=>summary.Text=mic==null?Stats(d):"Recording   ·   "+Time(seconds)+(peak>.98?"   ·   Lower input level":"");
        Add(Pair(summary,Row(import,record)),
            Label("Drop files here or choose several at once. Your original files stay unchanged.",14,false,true));
        if(d.Clips.Length==0)
            Add(Label("Add your first recording",19,true),Label("Use a quiet room and one speaker. Choose WAV, MP3, FLAC, OGG, M4A, AAC or AIFF.",15,false,true));
        foreach(var clip in d.Clips)
        {
            var check=SetCheck(d,clip);
            var title=Label(clip.Name,17,true);title.MaxLines=2;title.TextTrimming=TextTrimming.CharacterEllipsis;
            ToolTipService.SetToolTip(title,clip.Name);
            var info=Col(title,Label($"{clip.Seconds:F2} s   ·   {clip.Format}   ·   {SizeLabel(clip.Bytes)}",14,false,true));
            info.Spacing=4;
            bool missing=sets.Missing.Contains(clip.Id);
            var commands=Row();
            var host=Split(info,commands,307,listRow:true);
            var play=Btn(missing?"Locate file":"Play",()=>{},missing?"\uE8B7":"\uE768");
            AutomationProperties.SetName(play,(missing?"Locate file for ":"Play or pause ")+clip.Name);
            play.Click+=(_,_)=>Safe(()=>missing?PickPrivate(d,clip,true):PrivatePlayback(d,clip,play));
            commands.Children.Add(play);
            commands.Children.Add(Btn("Edit",()=>Safe(()=>EditClip(d,clip)),"\uE70F"));
            commands.Children.Add(MoreActions(host,clip.Name,
                ("Rename or edit transcript",()=>Safe(()=>EditClip(d,clip))),
                ("Recover original",()=>Safe(()=>PickPrivate(d,clip,true))),
                ("Replace recording",()=>Safe(()=>PickPrivate(d,clip))),
                ("Remove from dataset",()=>Safe(()=>RemovePrivate(d,clip)))));
            Add(Rule(),host);
            if(missing) Add(Accent(check.Advice));
            else
            {
                var trace=new Grid{Height=40,ColumnSpacing=1};
                AutomationProperties.SetName(trace,"Waveform of "+clip.Name);
                for(int n=0;n<clip.Peaks.Length;n++)
                {
                    trace.ColumnDefinitions.Add(new());
                    var bar=new Border{Style=Design("PositionMarker"),VerticalAlignment=VerticalAlignment.Center,
                        Height=Math.Max(2,Math.Sqrt(clip.Peaks[n])*40),Opacity=.92};
                    Grid.SetColumn(bar,n);trace.Children.Add(bar);
                }
                var position=new Slider{Minimum=0,Maximum=clip.Seconds,StepFrequency=.1,SmallChange=.5,LargeChange=2};
                var elapsed=Label("00:00.00 / "+SignatureSession.PlaybackTime(clip.Seconds),13,false,true);
                AutomationProperties.SetName(position,"Seek "+clip.Name);
                bool tracking=false;
                void TimeAt(double value)
                {
                    elapsed.Text=SignatureSession.PlaybackTime(value)+" / "+SignatureSession.PlaybackTime(clip.Seconds);
                    tracking=true;position.Value=value;tracking=false;
                }
                position.ValueChanged+=(_,e)=>{
                    if(tracking) return;
                    elapsed.Text=SignatureSession.PlaybackTime(e.NewValue)+" / "+SignatureSession.PlaybackTime(clip.Seconds);
                    if(play.Tag!=null && privateReader!=null) privateReader.CurrentTime=TimeSpan.FromSeconds(e.NewValue);
                };
                trace.Tapped+=(_,e)=>position.Value=clip.Seconds*Math.Clamp(e.GetPosition(trace).X/Math.Max(1,trace.ActualWidth),0,1);
                play.CommandParameter=(position,(Action<double>)TimeAt);
                Add(trace,Pair(position,elapsed));
            }
            if(clip.Transcript.Length>0)
            {
                var text=Label(clip.Transcript,18);text.MaxLines=3;text.TextTrimming=TextTrimming.CharacterEllipsis;
                Add(text);
            }
            Add(Pair(Label(check.State+"   ·   "+Measurements(clip),13,false,true),
                Quiet("Transcript",()=>Safe(()=>EditClip(d,clip)),"\uE70F")));
        }
    }
    async Task EditClip(VoiceSet d,VoiceClip clip)
    {
        StopPrivate();
        var name=SetText("Recording name",clip.Name);
        var transcript=SetText("Transcript",clip.Transcript,true,"Enter the words exactly as spoken");
        transcript.FontSize=20;transcript.Height=138;
        if(!await Confirm("Edit recording",Col(name,transcript,Label(clip.Format+"   ·   "+SizeLabel(clip.Bytes),14,false,true)),"Save")) return;
        if(string.IsNullOrWhiteSpace(name.Text)) throw new IOException("Enter a recording name.");
        sets.Store.CheckAccess(d);
        var copy=clip with {Name=name.Text.Trim(),Transcript=transcript.Text};
        ShowSet(sets.Store.Save(d with {Clips=d.Clips.Select(x=>x.Id==clip.Id?copy:x).ToArray()},"Recording details"),3);
    }
    async Task RemovePrivate(VoiceSet d,VoiceClip clip)
    {
        StopPrivate();
        var links=sets.Store.Dependencies(d);
        if(await Confirm("Remove recording?",clip.Name+"\n\nRemove from this revision. Earlier versions, shared recordings and source files will remain.\n"+
            $"{links.OtherSets.Length} related datasets.","Remove",destructive:true))
            ShowSet(sets.Store.RemoveClip(d,clip.Id),3);
    }
    async Task PickPrivate(VoiceSet d,VoiceClip? clip=null,bool recover=false)
    {
        if(!SetCanImport || mic!=null) return;
        StopPrivate();
        var picker=new FileOpenPicker();
        WinRT.Interop.InitializeWithWindow.Initialize(picker,WinRT.Interop.WindowNative.GetWindowHandle(this));
        foreach(var type in PrivateAudio.Types) picker.FileTypeFilter.Add(type);
        string[] paths=[];
        if(clip==null) paths=(await picker.PickMultipleFilesAsync()).Select(x=>x.Path).ToArray();
        else if(await picker.PickSingleFileAsync() is { } picked) paths=[picked.Path];
        if(paths.Length==0 || sets.Current?.Revision!=d.Revision) return;
        if(clip!=null && !recover && !await Confirm("Replace recording?",
            "The current transcript will be cleared. Earlier revisions keep the original recording and text.","Replace",destructive:true)) return;
        await AddPrivate(paths,clip?.Id,recover);
    }
    async Task AddPrivate(string[] paths,string? replace=null,bool restore=false,bool microphone=false)
    {
        if(!SetCanImport || paths.Length==0 || sets.Current is not { } d) return;
        if(mic!=null) throw new IOException("Stop recording before importing.");
        StopPrivate();
        using var cancel=new CancellationTokenSource();
        privateWork=cancel; sets.Busy=true;
        var status=Pair(Label("Checking local audio…",16,true),Btn("Cancel import",()=>cancel.Cancel()));
        Body.Children.Insert(0,status);
        Scroll.ChangeView(null,0,null,true);
        VoiceSet? result=null;
        try
        {
            result=await Task.Run(()=>sets.Add(d,paths,replace,restore,microphone,cancel.Token));
        }
        finally
        {
            sets.Busy=false;privateWork=null;
            if(Body.Children.Contains(status)) Body.Children.Remove(status);
        }
        if((page is DatasetPage or ClonePage) && sets.Current?.Revision==d.Revision)
        {
            if(restore && replace!=null) sets.MarkDamage(result,sets.Missing.Where(x=>x!=replace).ToArray());
            ShowSet(result,3);
            Say(restore?"Recording recovered.":replace!=null?"Recording replaced.":"Private recordings added.");
        }
    }
    Action? resetPrivate;
    void StopPrivate()
    {
        privateClock?.Stop();privateClock=null;
        privateOutput?.Stop();privateOutput?.Dispose();privateOutput=null;
        privateReader?.Dispose();privateReader=null;
        resetPrivate?.Invoke();resetPrivate=null;
    }
    async Task PrivatePlayback(VoiceSet d,VoiceClip clip,Button button)
    {
        if(sets.Busy || mic!=null) return;
        bool reference=page==ClonePage;
        void PlaybackLabel(bool playing)
        {
            var label=(playing?"Pause":"Play")+(reference?" reference":"");
            button.Content=label;
            AutomationProperties.SetName(button,reference?label:label+" "+clip.Name);
        }
        if(privateOutput!=null && button.Tag!=null)
        {
            sets.Store.CheckAccess(d);
            if(privateOutput.PlaybackState==PlaybackState.Playing)
            {privateOutput.Pause();PlaybackLabel(false);}
            else {PausePictures();privateOutput.Play();PlaybackLabel(true);}
            return;
        }
        StopPrivate();
        if(output?.PlaybackState==PlaybackState.Playing) ToggleAudio();
        using var cancel=new CancellationTokenSource();
        privateWork=cancel;sets.Busy=true;
        try
        {
            var wave=await Task.Run(()=>sets.Store.Open(d,clip.Id,cancel.Token));
            if(cancel.IsCancellationRequested || !button.IsLoaded) {wave.Dispose();return;}
            privateReader=wave;
            sets.Store.CheckAccess(d);
            privateOutput=new WaveOutEvent();
            privateOutput.Init(wave);
            privateOutput.Volume=(float)(muted?0:volume);
            var controls=((Slider Slider,Action<double> Update))button.CommandParameter;
            wave.CurrentTime=TimeSpan.FromSeconds(controls.Slider.Value);
            if(output?.PlaybackState==PlaybackState.Playing) ToggleAudio();
            PausePictures();privateOutput.Play();
            button.Tag=clip.Id;PlaybackLabel(true);
            resetPrivate=()=>{button.Tag=null;PlaybackLabel(false);controls.Update(0);};
            privateClock=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(350)};
            privateClock.Tick+=(_,_)=>{
                if(checkingPrivate) return;
                checkingPrivate=true;
                try
                {
                    if(privateOutput?.PlaybackState==PlaybackState.Stopped) StopPrivate();
                    else {sets.Store.CheckAccess(d);controls.Update(wave.CurrentTime.TotalSeconds);}
                }
                catch {StopPrivate();Say("Playback stopped. Reopen this dataset and check permission.",true);}
                finally {checkingPrivate=false;}
            };
            privateClock.Start();
        }
        catch(OperationCanceledException){StopPrivate();throw;}
        catch(Exception)
        {
            StopPrivate();
            throw new IOException("Check playback device and permission. For damaged audio choose Recover original from the recording menu.");
        }
        finally {sets.Busy=false;privateWork=null;}
    }
}
