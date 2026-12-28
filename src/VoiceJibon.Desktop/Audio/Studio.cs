using Microsoft.EntityFrameworkCore;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using NAudio.Wave;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;
namespace VoiceJibon;

public sealed partial class MainWindow
{
    WaveInEvent? mic;
    void InitAudio()
    {
        clock.Tick += (_, _) => Sync();
        save.Tick += (_, _) => { save.Stop(); SaveDraft(); };
        Closed += (_, _) =>
        {
            measuring?.Cancel();
            cloneGeneration?.Cancel();
            if(page is DatasetPage or ClonePage) LeaveDatasets();
            try { flushCaption?.Invoke(); } catch(Exception ex) {Report(ex);}
            if (ready) SaveDraft();
            save.Stop(); active?.Cancel(); mic?.StopRecording(); ClearPlayer();
        };
        Root.AllowDrop = true;
        Root.DragOver += (_, e) => { if (e.DataView.Contains(StandardDataFormats.StorageItems)) e.AcceptedOperation = DataPackageOperation.Copy; };
        Root.Drop += (_, e) => Safe(async () =>
        {
            if(page is DatasetPage or ClonePage)
            {
                var target=sets.Current;
                var items=await e.DataView.GetStorageItemsAsync();
                if(target!=null && target==sets.Current && SetCanImport)
                    await AddPrivate(items.OfType<StorageFile>().Select(x=>x.Path).ToArray());
                else Say("Open Recordings in a dataset with current permission before dropping files.",true);
                return;
            }
            if ((await e.DataView.GetStorageItemsAsync()).FirstOrDefault() is StorageFile f && page is not (DatasetPage or ClonePage))
                await Import(false, f.Path,music:page=="Music generation");
        });
    }
    int inputDevice;
    volatile bool recordingPaused;
    double recordedSeconds;
    Action<double,double>? recordingUpdate;
    StackPanel RecordingDesk()
    {
        string[] devices;
        try { devices=Enumerable.Range(0,WaveInEvent.DeviceCount).Select(i=>WaveInEvent.GetCapabilities(i).ProductName).ToArray(); }
        catch { devices=[]; }
        bool connected=devices.Length>0;
        inputDevice=Math.Clamp(inputDevice,0,Math.Max(0,devices.Length-1));
        var select=Choice("Microphone",connected?devices:["No microphone found"],inputDevice);
        select.IsEnabled=connected && mic==null;
        select.SelectionChanged+=(_,_)=>inputDevice=Math.Max(0,select.SelectedIndex);
        var record=RecordButton(true);
        record.IsEnabled=connected || mic!=null;
        var pauseCapture=Btn(recordingPaused?"Resume":"Pause",()=>{ recordingPaused=!recordingPaused; });
        pauseCapture.Click+=(_,_)=>
        {
            pauseCapture.Content=recordingPaused?"Resume":"Pause";
            recordingUpdate?.Invoke(recordedSeconds,0);
        };
        pauseCapture.IsEnabled=mic!=null;
        var elapsed=Accent("00:00",18);
        var level=new ProgressBar {Maximum=1,Minimum=0,Height=8};
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(level,"Peak input level");
        var feedback=Label(connected?"Start recording to check your input.":"Connect a microphone and reopen Recording, or import a reference.",14,false,true);
        var trace=new StackPanel { Orientation=Orientation.Horizontal,Spacing=2,Height=48,HorizontalAlignment=HorizontalAlignment.Center };
        for(int j=0;j<48;j++) trace.Children.Add(new Border {Style=Design("PositionMarker"),Width=3,Height=2,Opacity=.55,VerticalAlignment=VerticalAlignment.Center});
        recordingUpdate=(seconds,peak)=>
        {
            recordedSeconds=seconds;
            bool live=mic!=null;
            select.IsEnabled=connected&&!live;
            pauseCapture.IsEnabled=live;
            record.Content=live?"Stop recording":"Record";
            if(!live) pauseCapture.Content="Pause";
            elapsed.Text=Time(seconds);
            level.Value=peak;
            if(live&&!recordingPaused)
            {
                for(int j=1;j<trace.Children.Count;j++) ((Border)trace.Children[j-1]).Height=((Border)trace.Children[j]).Height;
                ((Border)trace.Children[^1]).Height=2+44*peak;
            }
            feedback.Text=!live?"Recording stopped. Review your reference." : recordingPaused?"Paused" :
                peak>=.98?"Near clipping. Lower the input level." : seconds<2?"Record at least two seconds of clear speech." :
                peak<.01?"Very low input. Check your microphone.":"Recording on this device";
        };
        if (mic!=null) recordingUpdate(recordedSeconds,0);
        return Col(Label("Personal recording",19,true),select,
            Card(Col(Columns(Label("Input level",14,true),elapsed,GridLength.Auto),trace,level,feedback)),
            Row(record,pauseCapture,Quiet("Import",()=>Safe(()=>Import(true)),"\uE8E5","Import voice reference")),
            Label("Recording rights",16,true),
            Label("Use your voice or get explicit permission. Record in a quiet room for at least two seconds. Lower the input if it clips.",14,false,true));
    }
    Button RecordButton(bool reference,VoiceSet? destination=null)
    {
        Button b = null!;
        b = Btn(mic == null ? "Record" : "Stop recording", () => Safe(async () =>
        {
            if (mic != null) { mic.StopRecording(); return; }
            if(destination!=null)
            {
                if(!SetCanImport || sets.Current?.Revision!=destination.Revision) return;
                sets.Store.CheckAccess(destination);
                StopPrivate();
                if(output?.PlaybackState==PlaybackState.Playing) ToggleAudio();
            }
            else if (reference && !await Consent()) return;
            if (WaveInEvent.DeviceCount == 0) throw new IOException("No microphone found. Connect one or import audio.");
            var stage=destination==null?null:new AudioStage();
            var path = stage?.Capture??Path.Combine(App.Root, Guid.NewGuid().ToString("N") + ".wav");
            var input = new WaveInEvent { DeviceNumber = page=="Voice Lab" ? inputDevice : 0, WaveFormat = new WaveFormat(44100, 1) };
            WaveFileWriter writer;
            try {writer=new WaveFileWriter(path,input.WaveFormat);}
            catch {input.Dispose();stage?.Dispose();throw;}
            mic = input;
            privateMic=destination!=null;
            recordingPaused=false;
            recordedSeconds=0;
            long bytes=0;
            input.DataAvailable += (_, e) =>
            {
                if (recordingPaused) return;
                writer.Write(e.Buffer,0,e.BytesRecorded);
                bytes+=e.BytesRecorded;
                if(recordingUpdate==null) { recordedSeconds=bytes/88200d; return; }
                double peak=0;
                for(int j=0;j+1<e.BytesRecorded;j+=2)
                    peak=Math.Max(peak,Math.Abs(BitConverter.ToInt16(e.Buffer,j)/32768d));
                double seconds=bytes/88200d;
                DispatcherQueue.TryEnqueue(()=>{ if(mic==input) recordingUpdate?.Invoke(seconds,peak); });
            };
            input.RecordingStopped += (_, e) => DispatcherQueue.TryEnqueue(() => Safe(async () =>
            {
                writer.Dispose(); input.Dispose(); mic = null; recordingPaused=false; recordingUpdate?.Invoke(bytes/88200d,0); b.Content = "Record"; Note.IsOpen = false;
                try
                {
                    if (e.Exception != null) throw new IOException("Check microphone access and try recording again.");
                    if(destination!=null)
                    {
                        if(privateMic && (page is DatasetPage or ClonePage) && sets.Current?.Revision==destination.Revision)
                            await AddPrivate([path],microphone:true);
                    }
                    else await Import(reference, path, true);
                }
                finally { privateMic=false; File.Delete(path); stage?.Dispose(); }
            }));
            try { input.StartRecording(); recordingUpdate?.Invoke(0,0); b.Content = "Stop recording"; Say(destination==null?"Recording locally. Stop from Recording, My voices or Tools.":"Recording privately. Stop to add this take. Leaving will discard it."); }
            catch { mic = null; privateMic=false; writer.Dispose(); input.Dispose(); File.Delete(path);stage?.Dispose(); throw new IOException("Check microphone access and retry."); }
        }), "\uE720");
        return b;
    }
    Task<bool> Consent() => Confirm("Voice permission", "I own this voice or have explicit permission to clone it. The reference will be stored locally for future generation.", "I confirm");
    async Task Import(bool reference, string? path = null, bool recorded = false, bool effect = false, bool music = false)
    {
        if (reference && !recorded && !await Consent()) return;
        path ??= await Pick(".wav", ".mp3", ".flac", ".ogg", ".m4a", ".aac", ".aiff", ".mp4", ".webm", ".mkv");
        if (path == null) return;
        if(Path.GetFullPath(path).StartsWith(AudioStage.Root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
            throw new IOException("Private dataset recordings cannot be added to the asset library.");
        var item = new Item { Title = recorded ? "Recording " + DateTime.Now.ToString("HH:mm") : Path.GetFileNameWithoutExtension(path), Kind = reference ? "reference" : "import", Voice = reference ? "Consent confirmed" : "Mono" };
        var keep = false;
        try
        {
            await ProcessAudio(path, item.FileName, reference ? "atrim=end=30,highpass=f=65,silenceremove=start_periods=1:start_threshold=-45dB" : "");
            var scan = await Task.Run(() => Media.Scan(item.FileName));
            if (reference)
            {
                if (scan.seconds < 2 || scan.peaks.Max() < .01) throw new IOException("Record at least two seconds of clear speech.");
                var name = new TextBox { Header = "Voice name", Text = item.Title };
                if (!await Confirm("Save voice reference", Col(name, Label(scan.details), Label("Cancel to discard this attempt and record again. Review the saved audio in My recordings.", 13, false, true)), "Save") || name.Text.Trim().Length == 0) return;
                item.Title = name.Text.Trim();
            }
            db.Items.Add(item);
              if (reference) db.Put("reference-source-"+item.Id,recorded ? "Microphone" : "Imported file");
              else if(music) db.Put("media-type/"+item.Id,"Music");
              else if(effect) {db.Put("media-type/"+item.Id,SoundPage);effectSearch="";effectId=item.Id;}
              else if(recorded) db.Put("media-type/"+item.Id,"Recorded audio");
              else db.SaveChanges();
              keep = true;
        }
        finally { if (!keep) File.Delete(item.FileName); }
        if (!reference && page == "Flows") flowSource = item.Id;
        await Preview(item); Go(music ? "Music generation" : reference ? "My voices" : page is "Asset library" or SoundPage or SpeechText or SubtitlePage or DubPage or ChangePage or "Flows" or "Voice isolator" or "Timeline" ? page : "Studio");
    }
    NumberBox Number(string text, double value, double min, double max) => new() { Header = text, Minimum = min, Maximum = max, Value = value, SmallChange = .1, SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact };
    readonly Stack<Item> undo = new(), redo = new();
    async Task SaveSelection(Item source,double start,double end,string expected,Func<bool> valid,string? word=null,
        Item? take=null,bool blend=false,int emphasis=0)
    {
        if(active!=null) throw new IOException("Wait for the current task or cancel it first.");
        if(source.PrivatePath!=null || source.Kind=="reference" || db.Items.Find(source.Id)==null ||
            expected.Length!=64 || db.Get(AudioRecovery.Key(source))!=expected)
            throw new IOException("Select the matching library recording before editing.");
        var route=page;
        var revision=viewRevision;
        var selected=current?.Id;
        bool accent=emphasis!=0;
        var project=take==null && !accent?"":Documents.Active;
        var passage=take==null?null:new PassageInsert(take.FileName,db.Get(AudioRecovery.Key(take)),blend);
        bool MatchingTake()=>accent ? take==null && Documents.Active==project &&
            AudioCrop.CanEmphasize(Documents.Read(project),source) :
            take==null || Documents.Active==project && db.Items.Find(take.Id)!=null &&
            db.Get(AudioRecovery.Key(take))==passage!.Hash && PassageInsert.Eligible(Documents.Read(project),source,take);
        if(!MatchingTake() || !valid()) throw new IOException("Select the recording and passage in the same project.");
        var action=accent?$"Emphasis +{emphasis} dB":take==null?"Crop":"Replace passage";
        var result=accent ? new Item{Title="Emphasis · "+source.Title,Voice=source.Voice,Script=source.Script} :
            new Item{Title=(take==null?"Crop · ":"Revision · ")+(word??source.Title),Kind="edit",Voice="Mono"};
        using var ct=new CancellationTokenSource();
        active=ct;
        Stage.Text=accent?"Emphasizing selection":take==null?"Saving selected audio":"Replacing passage";
        Progress.IsIndeterminate=true;
        Job.Visibility=Visibility.Visible;
        try
        {
            await TrackWork(action,async entry=>{
                entry.Update(false,null);
                using var guard=File.Open(source.FileName,FileMode.Open,FileAccess.Read,FileShare.Read);
                using var held=passage==null?null:File.Open(passage.Path,FileMode.Open,FileAccess.Read,FileShare.Read);
                var data=await Task.Run(()=>AudioCrop.Write(source.FileName,result.FileName,expected,start,end,ct.Token,passage,emphasis),ct.Token);
                try
                {
                    ct.Token.ThrowIfCancellationRequested();
                    if(page!=route || viewRevision!=revision || current?.Id!=selected || !valid() || !MatchingTake() || db.Items.Find(source.Id)==null ||
                        db.Get(AudioRecovery.Key(source))!=expected)
                        throw new IOException("The selection changed. Select the range again.");
                    var settings=accent ? db.Get("take-"+source.Id)+" · " : "";
                    Documents.SaveSpeech(result,settings+$"{action} · {start:0.000} to {end:0.000} s",project,pcm:data.PcmHash);
                }
                catch { File.Delete(result.FileName);throw; }
                return true;
            });
            undo.Push(source);
            redo.Clear();
            await Preview(result);
            if(page==route && current?.Id==result.Id) Go("Studio");
        }
        finally { active=null;Progress.IsIndeterminate=false;Job.Visibility=Visibility.Collapsed; }
    }
    async Task Restore(Stack<Item> from, Stack<Item> to)
    {
        while(from.TryPeek(out var i))
        {
            if(!File.Exists(i.FileName)) { from.Pop();continue; }
            var previous=current;
            var revision=viewRevision;
            await Preview(i);
            if(current?.Id!=i.Id || !from.TryPeek(out var next) || next!=i) return;
            from.Pop();
            if(previous!=null) to.Push(previous);
            if(viewRevision==revision) Go(page);
            return;
        }
        Say("No more edits.");
    }
    void Studio()
    {
        var item = current;
        var library=LocalAudio().Where(x=>x.PrivatePath==null&&File.Exists(x.FileName)).ToArray();
        var source=SourceChoice(library,item);
        source.Header="Media pool";
        source.IsEnabled=library.Length>0;
        var back=Btn("Undo", () => Safe(() => Restore(undo, redo)), "\uE7A7");
        var forward=Btn("Redo", () => Safe(() => Restore(redo, undo)), "\uE7A6");
        back.IsEnabled=undo.Count>0;forward.IsEnabled=redo.Count>0;
        var toolbar=Row(Btn("Import audio", () => Safe(() => Import(false)), "\uE8E5",item==null),back,forward);
        toolbar.VerticalAlignment=VerticalAlignment.Bottom;
        Add(Pair(source,toolbar));
        if (item == null || reader == null || item.Kind == "reference")
        {
            Add(Label("Drop audio here or open a project. Each edit saves a new version.", 15, false, true)); if (db.Items.Any(x => x.Kind != "reference")) RecentAudio(); return;
        }
        var duration = Math.Round(reader.TotalTime.TotalSeconds, 3);
        var start = Number("Start (s)", 0, 0, duration); var end = Number("End (s)", duration, 0, duration);
        var volume = Number("Gain (dB)", 0, -40, 18); var fade = Number("Fade in / out (s)", 0, 0, duration / 2);
        var mode = Choice("Treatment", ["None", "Normalize loudness", "Reduce noise", "Remove silence", "Speech enhancement"]);
        var pitch = Number("Pitch (semitones)", 0, -12, 12);
        var tempo = Number("Speed", 1, .5, 2);
        var preset = Choice("Effect", Effects.Names);
        var summary = Col(Label(analysis?.details ?? "", 14, false, true));
        void SeekTo(double seconds)
        {
            if (current != item || reader == null) return;
            reader.CurrentTime = TimeSpan.FromSeconds(seconds);
            Sync();
        }
        if (analysis is { } scan)
        {
            var links = Row();
            if (scan.LongestPause > 0)
                links.Children.Add(Btn("Go to longest pause", () => SeekTo(scan.PauseStart)));
            if (scan.FirstNearFull is double first)
                links.Children.Add(Btn("Go to first peak", () => SeekTo(first)));
            if (links.Children.Count > 0) summary.Children.Add(links);
        }
        var main=Col(SectionTitle(item.Title));
        if(analysis is { } waveform) main.Children.Add(SignalEditor(item,waveform,start,end));
        main.Children.Add(Pair(start,end,true));
        if(item.PrivatePath==null && analysis is {SampleRate:Track.Rate} cropSource)
        {
            main.Children.Add(Btn("Crop selection",()=>Safe(async ()=>{
                double a=start.Value,b=end.Value;
                await SaveSelection(item,a,b,cropSource.PcmHash,()=>current?.Id==item.Id && start.Value==a && end.Value==b);
            }),"\uE7A8"));
            if(AudioCrop.CanEmphasize(Documents.Read(Documents.Active),item))
            {
                var strength=Choice("Emphasis",["Subtle (+2 dB)","Clear (+4 dB)","Strong (+6 dB)"],1);
                var apply=Btn("Emphasize selection",()=>Safe(async ()=>{
                    double a=start.Value,b=end.Value;
                    int index=strength.SelectedIndex;
                    if(index<0) return;
                    await SaveSelection(item,a,b,cropSource.PcmHash,()=>current?.Id==item.Id &&
                        start.Value==a && end.Value==b && strength.SelectedIndex==index,emphasis:2*(index+1));
                }));
                void RangeChanged()
                {
                    apply.IsEnabled=end.Value-start.Value>=.01999 && (start.Value>0 || end.Value<duration);
                }
                start.ValueChanged+=(_,_)=>RangeChanged();
                end.ValueChanged+=(_,_)=>RangeChanged();
                RangeChanged();
                apply.VerticalAlignment=VerticalAlignment.Bottom;
                main.Children.Add(Pair(strength,apply));
                main.Children.Add(Label("Boost only the selected speech. Peaks are protected and the original take is kept.",13,false,true));
            }
            PassagePanel(main,item,library,start,end,cropSource,preferredPassage);
        }
        main.Children.Add(Inspector("Signal details",summary));
        var effects=Col(SectionTitle("Effects"),Pair(volume,fade,true),mode,preset,Inspector("Pitch and speed",Pair(pitch,tempo,true)));
        async Task Edit(string filter, string? second = null)
        {
            var result = new Item { Title = "Edit · " + item.Title, Kind = "edit", Voice = "Mono" };
            await ProcessAudio(item.FileName, result.FileName, filter, second);
            db.Items.Add(result); db.SaveChanges();
            undo.Push(item); redo.Clear(); await Preview(result); Go("Studio");
        }
        effects.Children.Add(Btn("Render edit", () => Safe(async () =>
        {
            if (current!=item) throw new IOException("Select this recording in the media pool before rendering.");
            var length = end.Value - start.Value;
            if (!(length > 0 && fade.Value <= length / 2 && double.IsFinite(volume.Value))) throw new IOException("Check the trim range, gain and fade duration.");
            var filter = $"atrim=start={Media.Sec(start.Value)}:end={Media.Sec(end.Value)},asetpts=PTS-STARTPTS,volume={Media.Sec(volume.Value)}dB";
            if (fade.Value > 0) filter += $",afade=t=in:d={Media.Sec(fade.Value)},afade=t=out:st={Media.Sec(length - fade.Value)}:d={Media.Sec(fade.Value)}";
            filter += Effects.Apply(preset.SelectedIndex, pitch.Value, tempo.Value);
            filter += mode.SelectedIndex switch { 1 => ",loudnorm=I=-16:TP=-1.5:LRA=11", 2 => ",afftdn", 3 => ",silenceremove=start_periods=1:start_threshold=-42dB:stop_periods=-1:stop_duration=0.5:stop_threshold=-42dB", 4 => ",highpass=f=80,afftdn,dynaudnorm", _ => "" };
            await Edit(filter);
        }), null, true));
        effects.Children.Add(Label("Rendering saves a new recording. Export the selected take from the player.",13,false,true));
        Add(ProductionPanels(main,Card(effects)));
        var clips = library.Where(i=>i.Id!=item.Id).ToArray();
        if (clips.Length > 0)
        {
            var track = Choice("Second track", clips.Select(i => i.Title).ToArray());
            var delay = Number("Offset (s)", 0, 0, 86400);
            Add(Inspector("Mix or append another recording",Col(Pair(track, delay, true), Row(Btn("Mix tracks", () => Safe(() => Edit($"[1:a]adelay={Media.Sec(delay.Value * 1000)}[b];[0:a][b]amix=inputs=2:duration=longest", clips[track.SelectedIndex].FileName))),
                Btn("Append", () => Safe(() => Edit("[0:a][1:a]concat=n=2:v=0:a=1", clips[track.SelectedIndex].FileName)))))));
        }
        var refs = ConfirmedReferences();
        if (refs.Length > 0)
        {
            var target = Choice("Target voice", refs.Select(i => i.Title).ToArray());
            Add(Inspector("Convert with a voice reference",Pair(target, Btn("Convert voice", () => Safe(() => Speak("", refs[target.SelectedIndex].Id, item))))));
        }
    }
}

