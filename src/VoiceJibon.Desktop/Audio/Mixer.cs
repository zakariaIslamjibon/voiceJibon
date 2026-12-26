using NAudio.Wave;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.Text.Json;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    string? timelineId;
    List<Track> tracks = [];
    double zoom = 1;
    readonly Stack<string> timelineUndo = new(), timelineRedo = new();
    Expander MixRecovery(MixHistory history,Production project,Func<string,double?> duration)
    {
        var recover=Btn("Recover as copy",()=>Safe(async ()=>
        {
            var previous=history.Previous;
            var rows=MixHistory.Read(previous,duration);
            var proposed=project.Name[..Math.Min(104,project.Name.Length)]+" · Recovered";
            var name=new TextBox{Header="New mix name",MaxLength=120,Text=proposed};
            if(!await Confirm("Recover earlier mix",Col(Label($"Saved tracks   ·   {rows.Length}"),name,
                Label("The active mix and original audio will be kept.",14,false,true)),"Create copy"))return;
            history.Recover(previous,name.Text,duration);Go("Timeline");
        }));
        var discard=Btn("Discard previous",()=>Safe(async ()=>
        {
            var previous=history.Previous;
            if(!await Confirm("Discard recovery copy?","This removes only the previous track list. The active mix and library audio stay on this PC.","Discard",destructive:true))return;
            history.Discard(previous);Go("Timeline");
        }));
        return FoldSet("Previous mix",Col(Label("Each edit keeps one previous track list on this PC. Its linked audio stays protected until you discard the copy or make another edit.",14,false,true),Row(recover,discard)));
    }

    void Timeline()
    {
        var store=new ProductionStore(db,"mix");
        var project=store.Active;
        var timelineKey=project.Key;
        if(timelineId!=timelineKey){timelineUndo.Clear();timelineRedo.Clear();timelineId=timelineKey;mixCursor=0;mixFocus=0;}
        var picker=ProductionPicker(store,"Mix");
        var library = db.Items.Where(i => i.Kind != "reference").AsEnumerable().Where(i=>i.PrivatePath == null).ToDictionary(i => i.Id);
        var history=new MixHistory(db,timelineKey);
        var snapshot=history.Current;
        var durations=new Dictionary<string,double>();
        double? DurationOf(string id)
        {
            if(!library.TryGetValue(id,out var media) || !File.Exists(media.FileName))return null;
            if(durations.TryGetValue(id,out var seconds))return seconds;
            try
            {
                using var file=new WaveFileReader(media.FileName);
                return durations[id]=file.TotalTime.TotalSeconds;
            }
            catch(Exception e) when(e is IOException or FormatException or InvalidOperationException or UnauthorizedAccessException)
            { return null; }
        }
        var recovery=MixRecovery(history,project,DurationOf);
        recovery.Visibility=history.Previous==""?Visibility.Collapsed:Visibility.Visible;
        try { tracks=MixHistory.Read(snapshot,DurationOf).ToList(); }
        catch(IOException e)
        {
            tracks=[];Add(picker,recovery);
            Add(SectionHint("Mix unavailable",e.Message+" The saved mix has been kept."),Btn("Audio files",()=>Go("Asset library")));
            return;
        }
        var list = Col();
        var headers=new StackPanel{Spacing=0,Margin=new Thickness(0,33,0,0)};
        var showInspector=new Expander{Header="Clip inspector",HorizontalAlignment=HorizontalAlignment.Stretch,
            HorizontalContentAlignment=HorizontalAlignment.Stretch,Content=list};
        void FocusLane()
        {
            for(int n=0;n<list.Children.Count;n++)
            {
                list.Children[n].Visibility=DisplayIf(n==mixFocus);
                if(headers.Children[n] is StackPanel controls && controls.Children[0] is Button title)
                    title.Style=Design(n==mixFocus?"Current":"Destination");
            }
            if(mixFocus>=0 && mixFocus<tracks.Count)
            {
                var title=Label("Clip inspector   ·   "+library[tracks[mixFocus].Id].Title,14,true);
                title.MaxLines=1;title.TextTrimming=TextTrimming.CharacterEllipsis;
                showInspector.Header=title;
                Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(showInspector,title.Text);
            }
        }
        var choices = library.Values.Where(i=>File.Exists(i.FileName)).OrderByDescending(i=>i.Created).ToList();
        if (choices.Count == 0)
        {
            Add(picker,Card(Col(Label("Start an arrangement", 18, true),
                Label("Import audio or create narration, then add clips here to set timing, volume and solo tracks."),
                Row(Btn("Import audio", () => Safe(() => Import(false)), "\uE8E5", true), Btn("Create speech", () => Go("Create speech"))))));
            return;
        }
        var labels=db.Preferences.Where(p=>p.Key.StartsWith("media-type/")).ToDictionary(p=>p.Key,p=>p.Value);
        string TypeOf(Item item)=>labels.GetValueOrDefault("media-type/"+item.Id,ClipType(item));
        var category=Choice("Media type",["All audio",..choices.Select(TypeOf).Distinct().Order()]);
        var choice=Choice("Add a clip",[]);
        var scale=new Slider{Minimum=1,Maximum=8,Value=zoom,StepFrequency=.5,Width=144};
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(scale,"Timeline zoom");
        var snap=new CheckBox{Content="Snap to 50 ms",IsChecked=mixSnap};
        snap.Click+=(_,_)=>mixSnap=snap.IsChecked==true;
        var map=new Canvas();
        var bed=new Border{Style=Design("Panel"),Padding=new(0),Child=map};
        var lanes=new ScrollViewer {HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,
            HorizontalScrollMode=ScrollMode.Enabled,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled,Content=bed};
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(lanes,"Timeline tracks. Select a track below to move, trim or split it.");
        var feedback=Label("Drag clips to move, side bars to trim and circles to fade.",13,false,true);
        var cursor=BeatMark(1,2);
        var position=Number("Edit cursor (s)",mixCursor,0,97000);
        ComboBox? chooseTrack=null;
        double seconds=1,pixels=1;
        void Seek(double time)
        {
            if(!double.IsFinite(time))return;
            mixCursor=Math.Clamp(time,0,seconds);
            if(position.Value!=mixCursor)position.Value=mixCursor;
            Canvas.SetLeft(cursor,Math.Max(0,Math.Min(map.Width-2,mixCursor*pixels)));
        }
        position.ValueChanged+=(_,_)=>{if(map.ActualWidth>0)Seek(position.Value);};
        bed.Tapped+=(_,e)=>{if(e.GetPosition(map).Y<=30)Seek(e.GetPosition(map).X/pixels);};
        void Select(int index)
        {
            if(index>=list.Children.Count || index<0)return;
            mixFocus=index;
            if(chooseTrack!=null)chooseTrack.SelectedIndex=index;
            feedback.Text=$"Track {index+1}   ·   {library[tracks[index].Id].Title}";
            FocusLane();
        }
        void EditLane(int index,Track next)
        {
            next.Duration(DurationOf(next.Id)??throw new IOException("Restore this recording first."));
            tracks[index]=next;Commit();Go("Timeline");
        }
        void Draw()
        {
            map.Children.Clear();
            if(tracks.Count==0||lanes.ActualWidth<=2)return;
            var sources=tracks.Select(t=>DurationOf(t.Id)).ToArray();
            if(sources.Any(d=>d==null)){feedback.Text="A recording is missing. Restore it from Audio files.";return;}
            mixFocus=Math.Clamp(mixFocus,0,tracks.Count-1);
            seconds=Math.Max(.1,tracks.Select((t,i)=>t.Offset+t.Duration(sources[i]!.Value)).Max()*1.05);
            map.Width=Math.Max(2,(lanes.ActualWidth-20)*zoom);
            map.Height=tracks.Count*88+32;
            pixels=map.Width/seconds;
            DrawRuler(map,seconds,map.Width);
            for(int i=0;i<tracks.Count;i++)
            {
                var index=i;
                var t=tracks[i];
                DrawTrackLane(map,library[t.Id],t,i,sources[i]!.Value,pixels,
                    next=>EditLane(index,next),Select,Seek,feedback);
            }
            cursor.Height=map.Height;
            PlaceEditor(map,cursor,0,0);Seek(mixCursor);
        }
        lanes.SizeChanged+=(_,e)=>{if(Math.Abs(e.PreviousSize.Width-e.NewSize.Width)>.5)Draw();};
        void SplitHere()
        {
            if(mixFocus>=tracks.Count||mixFocus<0)return;
            var t=tracks[mixFocus];
            // Quantize the absolute cursor once. Subtracting two fractional seconds
            // before rounding can shift the boundary by one frame at half-frame ties.
            var cut = Track.Frames(mixCursor) - Track.Frames(t.Offset);
            var (a,b)=t.Split(cut/(double)Track.Rate,DurationOf(t.Id)??throw new IOException("Restore this recording first."));
            tracks[mixFocus]=a;tracks.Insert(mixFocus+1,b);
            Commit();Go("Timeline");
        }
        void Nudge(double step)
        {
            if(mixFocus>=tracks.Count||mixFocus<0)return;
            var t=tracks[mixFocus];
            if(t.Locked)throw new IOException("Unlock the selected track first.");
            EditLane(mixFocus,t with{Offset=Math.Clamp(t.Offset+step,0,86400)});
        }
        void Commit()
        {
            var previous=snapshot;
            var updated=JsonSerializer.Serialize(tracks);
            if(updated==previous)return;
            try {history.Commit(previous,updated,DurationOf);}
            catch(IOException e){Go("Timeline");Report(e);return;}
            snapshot=updated;recovery.Visibility=Visibility.Visible;
            timelineUndo.Push(previous);timelineRedo.Clear();Draw();
        }
        void RestoreTimeline(Stack<string> from, Stack<string> to)
        {
            if (!from.TryPeek(out var restored)) return;
            if ((JsonSerializer.Deserialize<Track[]>(restored)??[]).Any(t=>!library.TryGetValue(t.Id,out var item) || !File.Exists(item.FileName)))
                throw new IOException("This edit needs audio that is no longer in the library.");
            history.Commit(snapshot,restored,DurationOf);from.Pop();to.Push(snapshot);Go("Timeline");
        }
        var add=Btn("Add track",()=>
        {
            if(choice.SelectedIndex<0 || choice.SelectedIndex>=choices.Count)throw new IOException("Choose an available recording first.");
            var id=choices[choice.SelectedIndex].Id;
            if(!File.Exists(library[id].FileName))throw new IOException("Restore the recording in Audio files.");
            tracks.Add(new(id));mixFocus=tracks.Count-1;Commit();Go("Timeline");
        });
        var assets=choices.ToArray();
        void SelectType()
        {
            var keep=choice.SelectedIndex>=0 && choice.SelectedIndex<choices.Count?choices[choice.SelectedIndex].Id:current?.Id;
            choices=assets.Where(i=>category.SelectedIndex<=0 || TypeOf(i)==category.SelectedItem as string).ToList();
            choice.ItemsSource=choices.Select(i=>i.Title).ToArray();
            choice.SelectedIndex=choices.Count>0?Math.Max(0,choices.FindIndex(i=>i.Id==keep)):-1;
            add.IsEnabled=choices.Count>0;
        }
        choice.SelectionChanged+=(_,_)=>{
            if(choice.SelectedIndex>=0 && choice.SelectedIndex<choices.Count)
            {
                var selected=choices[choice.SelectedIndex];
                ToolTipService.SetToolTip(choice,$"{selected.Title}   ·   {Modified(selected.Created)}");
            }
        };
        category.SelectionChanged+=(_,_)=>SelectType();
        SelectType();
        scale.ValueChanged += (_, e) => { zoom = e.NewValue; Draw(); };
        add.VerticalAlignment=VerticalAlignment.Bottom;
        var libraryPicker=Pair(category,Pair(choice,add),true);
        if(tracks.Count==0)Add(picker,libraryPicker);
        if(tracks.Count==0)
        {
            Add(Card(SectionHint("Add the first track","Choose narration, music or a sound effect above. You can move, trim and fade each recording separately.")),recovery);
            return;
        }
        chooseTrack=Choice("Selected track",tracks.Select((t,i)=>$"{i+1}   {library[t.Id].Title}").ToArray(),
            mixFocus=Math.Clamp(mixFocus,0,tracks.Count-1));
        chooseTrack.SelectionChanged+=(_,_)=>{
            if(chooseTrack.SelectedIndex<0)return;
            mixFocus=chooseTrack.SelectedIndex;
            FocusLane();Draw();
        };
        var adjust=Row(Quiet("",()=>Nudge(-.05),"\uE76B","Move 50 ms earlier"),
            Quiet("",()=>Nudge(.05),"\uE76C","Move 50 ms later"),Btn("Split here",SplitHere,"\uE8C6"));
        adjust.VerticalAlignment=VerticalAlignment.Bottom;
        var back=Btn("Undo",()=>RestoreTimeline(timelineUndo,timelineRedo),"\uE7A7");
        var forward=Btn("Redo",()=>RestoreTimeline(timelineRedo,timelineUndo),"\uE7A6");
        ToolTipService.SetToolTip(back,"Undo edit (Ctrl + Z)");
        ToolTipService.SetToolTip(forward,"Redo edit (Ctrl + Y)");
        ToolTipService.SetToolTip(adjust.Children[^1],"Split at the edit cursor (Ctrl + B)");
        void KeyEdit(object sender, Microsoft.UI.Xaml.Input.KeyRoutedEventArgs e)
        {
            if(e.Handled || page!="Timeline" || inModal || composing || e.KeyStatus.WasKeyDown)return;
            if(e.Key is not (Windows.System.VirtualKey.B or Windows.System.VirtualKey.Z or Windows.System.VirtualKey.Y))return;
            if(Microsoft.UI.Xaml.Input.FocusManager.GetFocusedElement(Root.XamlRoot) is not Button and not CheckBox and not Slider)return;
            static bool Pressed(Windows.System.VirtualKey key)=>Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(key)
                .HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down);
            if(!Pressed(Windows.System.VirtualKey.Control)||Pressed(Windows.System.VirtualKey.Shift)||
                Pressed(Windows.System.VirtualKey.Menu)||Pressed(Windows.System.VirtualKey.LeftWindows)||
                Pressed(Windows.System.VirtualKey.RightWindows))return;
            e.Handled=true;
            Safe(()=>{
                if(e.Key==Windows.System.VirtualKey.B)SplitHere();
                else if(e.Key==Windows.System.VirtualKey.Z)RestoreTimeline(timelineUndo,timelineRedo);
                else RestoreTimeline(timelineRedo,timelineUndo);
                return Task.CompletedTask;
            });
        }
        lanes.Loaded+=(_,_)=>Root.PreviewKeyDown+=KeyEdit;
        lanes.Unloaded+=(_,_)=>Root.PreviewKeyDown-=KeyEdit;
        var canvas=Columns(headers,lanes,new GridLength(1,GridUnitType.Star),10);
        canvas.ColumnDefinitions[0].Width=new GridLength(180);
        var view=new ScrollViewer{Content=canvas,HorizontalContentAlignment=HorizontalAlignment.Stretch,
            VerticalScrollBarVisibility=ScrollBarVisibility.Auto,MaxHeight=486};
        var transport=Pair(Row(Label("Zoom",14,true),scale,snap),Row(back,forward),stackBelow:610);
        var editTools=Pair(chooseTrack,Pair(position,adjust),true,780);
        Draw();
        for (int i = 0; i < tracks.Count; i++)
        {
            int j = i;
            var t = tracks[j];
            var move = Number("Start (s)", t.Offset, 0, 86400);
            var gain = Number("Gain (dB)", t.Db, -60, 12);
            var mute = new CheckBox { Content = "Mute", IsChecked = t.Muted };
            var solo = new CheckBox { Content = "Solo", IsChecked = t.Solo };
            bool reverting=false;
            void Change()
            {
                if (!double.IsFinite(move.Value + gain.Value)) return;
                if(reverting || !list.IsLoaded || j>=tracks.Count || tracks[j].Locked)return;
                var update=tracks[j] with { Offset = move.Value, Db = gain.Value, Muted = mute.IsChecked == true, Solo = solo.IsChecked == true };
                try {update.Duration(Seconds());}
                catch(IOException e)
                {
                    reverting=true;
                    try {move.Value=tracks[j].Offset;gain.Value=tracks[j].Db;}
                    finally {reverting=false;}
                    Report(e);return;
                }
                tracks[j]=update;Commit();
            }
            move.ValueChanged += (_, _) => Change(); gain.ValueChanged += (_, _) => Change();
            mute.Click += (_, _) => Change(); solo.Click += (_, _) => Change();
            var pin=new CheckBox{Content="Lock",IsChecked=t.Locked};
            pin.Click+=(_,_)=>{tracks[j]=tracks[j] with{Locked=pin.IsChecked==true};Commit();Go("Timeline");};
            move.IsEnabled=gain.IsEnabled=mute.IsEnabled=solo.IsEnabled=!t.Locked;
            var trim=Number("Trim start (s)",t.Trim,0,86400);
            var length=Number("Length (s, 0 to end)",t.Length,0,86400);
            var fade=Number("Fade in (s)",t.Fade,0,3600);
            var fadeOut=Number("Fade out (s)",t.FadeOut??t.Fade,0,3600);
            var apply=Btn("Apply range",()=>Safe(()=>{
                using var reader=new WaveFileReader(library[t.Id].FileName);
                var next=tracks[j] with{Trim=trim.Value,Length=length.Value,Fade=fade.Value,FadeOut=fadeOut.Value};
                next.Duration(reader.TotalTime.TotalSeconds);
                tracks[j]=next;Commit();Go("Timeline");return Task.CompletedTask;
            }));
            double Seconds()
            {
                using var file=new WaveFileReader(library[t.Id].FileName);
                return file.TotalTime.TotalSeconds;
            }
            var duration=t.Duration(Seconds());
            var splitAt=Number("Time from clip start (s)",Math.Round(duration/2,5),0,duration);
            var split=Btn("Split clip",()=>
            {
                var (left,right)=tracks[j].Split(splitAt.Value,Seconds());
                tracks[j]=left;tracks.Insert(j+1,right);
                Commit();Go("Timeline");
            });
            var join=Btn("Join next",()=>
            {
                if(j+1>=tracks.Count) return;
                tracks[j]=tracks[j].Join(tracks[j+1],Seconds());
                tracks.RemoveAt(j+1);
                Commit();Go("Timeline");
            });
            join.IsEnabled=j+1<tracks.Count && tracks[j+1].Id==t.Id && !tracks[j+1].Locked;
            var range=FoldSet("Range and fades",Col(Pair(trim,length,true),Pair(fade,fadeOut,true),Row(apply),
                Rule(),Label($"Saved clip   ·   {duration:0.#####} s",15,true),
                Label("Apply range changes before splitting. Join adjacent parts of the same source with matching settings.",14,false,true),
                Pair(splitAt,Row(split,join))));
            var first=Track.Frames(t.Trim);
            var opening=Number("Start adjustment (dB)",t.Ramp?.Adjustment(first)??0,-60,12);
            var closing=Number("End adjustment (dB)",t.Ramp?.Adjustment(first+Track.Frames(duration)-1)??0,-60,12);
            void Automate(double start,double end)
            {
                tracks[j]=tracks[j].Automate(start,end,Seconds());
                Commit();Go("Timeline");
            }
            var clear=Btn("Clear ramp",()=>Automate(0,0));
            clear.IsEnabled=t.Ramp!=null;
            var automation=FoldSet("Volume automation",Col(
                Label("Change the gain gradually across the saved range. Adjustments add to the track gain. Trimming keeps the curve at its original source times.",14,false,true),
                Pair(opening,closing,true),Row(Btn("Apply ramp",()=>Automate(opening.Value,closing.Value)),clear)));
            range.IsEnabled=automation.IsEnabled=!t.Locked;
            string type=TypeOf(library[t.Id]);
            var title=Btn($"{j+1}   {type}",()=>Select(j));
            title.HorizontalAlignment=HorizontalAlignment.Stretch;
            title.Height=32;title.Padding=new(6,0,6,0);
            var trackName=$"Track {j+1}   ·   {type}   ·   {library[t.Id].Title}";
            ToolTipService.SetToolTip(title,trackName);
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(title,trackName);
            foreach(var (button,text,tip) in new[]{(mute,"M","Mute"),(solo,"S","Solo"),(pin,"L","Lock")})
            {
                button.Content=text;button.MinWidth=0;button.Padding=new(2,0,2,0);
                ToolTipService.SetToolTip(button,tip);
                Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(button,$"{tip} track {j+1}");
            }
            var switches=Group(Orientation.Horizontal,[mute,solo,pin]);switches.Spacing=5;
            headers.Children.Add(new StackPanel{Height=88,Spacing=4,Children={title,switches}});
            list.Children.Add(Col(Pair(SectionTitle("Timing and gain"), Btn("Remove", () => Safe(async () => {
                if(tracks[j].Locked) throw new IOException("Unlock this track before removing it.");
                if(!await Confirm("Remove track?","Remove this track from the timeline. Its original audio stays in the library.","Remove",destructive:true)) return;
                tracks.RemoveAt(j); Commit(); Go("Timeline");
            }))), Pair(move,gain,true),range,automation));
        }
        FocusLane();
        var include=new CheckBox{Content="Include captions"};
        var render=Btn("Render mix", () => Safe(async () =>
        {
            if (active != null) throw new IOException("Wait for the current operation.");
            var use=MixCaptions.Audible(tracks);
            if (use.Length == 0) throw new IOException("Unmute a track first.");
            var item = new Item { Title = project.Name+" · Mix", Kind = "mix", Voice = "Mono" };
            var captions=include.IsChecked==true?MixCaptions.Prepare(db,item,use,library):[];
            using var ct = new CancellationTokenSource(); active = ct;
            Job.Visibility = Visibility.Visible; Stage.Text = "Mixing"; Progress.IsIndeterminate = true;
            try
            {
                await Task.Run(() => Mixer.Render(use.Select(t => t.Source(library[t.Id].FileName)).ToArray(), item.FileName, ct.Token));
                try
                {
                    ct.Token.ThrowIfCancellationRequested();
                    db.Items.Add(item);db.Preferences.AddRange(captions);db.SaveChanges();
                }
                catch
                {
                    db.Entry(item).State=Microsoft.EntityFrameworkCore.EntityState.Detached;
                    foreach(var pref in captions)db.Entry(pref).State=Microsoft.EntityFrameworkCore.EntityState.Detached;
                    File.Delete(item.FileName);throw;
                }
                await Preview(item);
                if(captions.Length>0 && page=="Timeline" && current?.Id==item.Id)OpenCaptions(SubtitlePage,item);
            }
            finally { active = null; Job.Visibility = Visibility.Collapsed; Progress.IsIndeterminate = false; }
        }), null, true);
        var controls=Col(picker,transport);
        var mixOptions=FoldSet("Mix and zoom   ·   "+project.Name,controls);
        var holder=Col(mixOptions);
        void ArrangeMix()
        {
            bool compact=Root.ActualHeight<520;
            if(compact && mixOptions.Content==null)
            {
                holder.Children.Clear();
                mixOptions.Content=controls;
                holder.Children.Add(mixOptions);
            }
            else if(!compact && mixOptions.Content!=null)
            {
                mixOptions.Content=null;
                holder.Children.Clear();
                holder.Children.Add(controls);
            }
        }
        void ResizeMix(object sender,SizeChangedEventArgs args)=>ArrangeMix();
        holder.Loaded+=(_,_)=>Root.SizeChanged+=ResizeMix;
        holder.Unloaded+=(_,_)=>Root.SizeChanged-=ResizeMix;
        ArrangeMix();
        Add(holder,view,Pair(Row(include,render),feedback,stackBelow:760),
            editTools,showInspector,FoldSet("Add audio to mix",libraryPicker),recovery);
    }
}
