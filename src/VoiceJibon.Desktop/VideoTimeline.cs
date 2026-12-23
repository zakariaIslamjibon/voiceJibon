using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Automation;
using Windows.Media.Playback;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    // Display output timing against the actual picture duration. Seeking addresses only the monitor.
    FrameworkElement VideoTimeline(MediaPlaybackSession playback, Item? audio, Item? text, bool original, bool english)
    {
        double duration = playback.NaturalDuration.TotalSeconds;
        var map = new Canvas { Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Transparent), Height = 78 + (original ? 28 : 0) + (english ? 28 : 0) };
        var cursor = BeatMark(map.Height, 2);
        var seek = new Slider { Minimum = 0, Maximum = duration, StepFrequency = .01, IsEnabled = playback.CanSeek };
        AutomationProperties.SetName(seek, "Seek original video in seconds");
        var info = Label("Picture time", 13, true);
        var host = new Border { Style=Design("Workbench"),Padding=new(12,8,12,8), Child=map };
        bool updating = false;
        void Position(double t)
        {
            t = Math.Clamp(t,0,duration);
            updating = true;
            seek.Value=t;
            updating = false;
            info.Text=$"Picture time   ·   {SignatureSession.PlaybackTime(t)}   /   {SignatureSession.PlaybackTime(duration)}";
            Canvas.SetLeft(cursor,Math.Max(0,(map.ActualWidth-2)*t/duration));
        }
        void Jump(double t)
        {
            if (!seek.IsLoaded || !playback.CanSeek) return;
            playback.Position=TimeSpan.FromSeconds(Math.Clamp(t,0,duration));
            Position(t);
        }
        seek.ValueChanged+=(_,e)=>{ if (!updating) Jump(e.NewValue); };
        map.Tapped+=(_,e)=>{ if(map.ActualWidth>0)Jump(e.GetPosition(map).X/map.ActualWidth*duration); };
        void Draw()
        {
            double width=map.ActualWidth;
            if(width<2)return;
            map.Children.Clear();
            DrawRuler(map,duration,width);
            if(audio!=null && current?.Id==audio.Id && analysis is {peaks.Length:>0} signal)
            {
                double span=Math.Min(1,signal.seconds/duration);
                int keep=Math.Clamp((int)Math.Ceiling(signal.peaks.Length*duration/signal.seconds),1,signal.peaks.Length);
                PlaceEditor(map,SignalBars(signal.peaks[..keep],36,width*span),0,33);
            }
            else PlaceEditor(map,Label("No replacement audio",13,false,true),0,42);
            int top=78;
            void Captions(bool translated)
            {
                if(text==null)return;
                var cues=new CaptionTrack(db,text.Id,translated).Rows;
                foreach(var cue in cues.Take(500))
                {
                    double start=width*Math.Clamp(cue.Start/duration,0,1);
                    double end=width*Math.Clamp(cue.End/duration,0,1);
                    if(end-start<1)continue;
                    var block=new Border { Width=end-start,Height=24,Style=Design("Panel"),Padding=new(4,0,4,0) };
                    var words=Label(cue.Text.ReplaceLineEndings(" "),13);
                    words.TextTrimming=TextTrimming.CharacterEllipsis;words.MaxLines=1;
                    block.Child=words;
                    ToolTipService.SetToolTip(block,cue.Text);
                    PlaceEditor(map,block,start,top);
                }
                top+=28;
            }
            if(original)Captions(false);
            if(english)Captions(true);
            PlaceEditor(map,cursor,0,0);
            Position(playback.Position.TotalSeconds);
        }
        map.SizeChanged+=(_,_)=>Draw();
        BindCursor(map,()=>{
            if (!map.IsLoaded) return;
            try { Position(playback.Position.TotalSeconds); }
            catch (ObjectDisposedException) { /* The monitor was unloaded before this tick. */ }
        });
        var controls=Row(Quiet("",()=>Jump(playback.Position.TotalSeconds-1),"\uE892","Previous second"),
            Quiet("",()=>Jump(playback.Position.TotalSeconds+1),"\uE893","Next second"));
        var panel=Col(host,seek,Columns(info,controls,GridLength.Auto));
        panel.Spacing=Token("SpaceTiny");
        if(text!=null && (original&&new CaptionTrack(db,text.Id).Rows.Length>500 ||
            english&&new CaptionTrack(db,text.Id,true).Rows.Length>500))
            panel.Children.Add(Label("The overview shows the first 500 cues per track. Export includes all cues.",13,false,true));
        return panel;
    }
}
