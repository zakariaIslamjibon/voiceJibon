using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using NAudio.Wave;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    int mixFocus;
    double mixCursor;
    bool mixSnap=true;
    enum GestureMode { Move, TrimStart, TrimEnd, FadeIn, FadeOut }

    // Keep manipulations virtual until the pointer is released. Validate through the renderer.
    static Track MoveHandle(Track t, GestureMode handle, double delta, double source)
    {
        if(t.Locked) return t;
        double length=t.Duration(source), fadeOut=t.FadeOut??t.Fade;
        double minimum=Math.Min(length,Math.Max(.0011,t.Fade+fadeOut));
        double left=Math.Clamp(delta,Math.Max(-t.Trim,-t.Offset),length-minimum);
        return handle switch
        {
            GestureMode.TrimStart=>t with {Trim=Math.Max(0,t.Trim+left),Offset=Math.Max(0,t.Offset+left),Length=length-left},
            GestureMode.TrimEnd=>t with {Length=Math.Clamp(length+delta,minimum,source-t.Trim)},
            GestureMode.FadeIn=>t with {Fade=Math.Clamp(t.Fade+delta,0,Math.Max(0,length-fadeOut)),FadeOut=fadeOut},
            GestureMode.FadeOut=>t with {FadeOut=Math.Clamp(fadeOut-delta,0,Math.Max(0,length-t.Fade))},
            _=>t with {Offset=Math.Clamp(t.Offset+delta,0,86400)}
        };
    }

    // Read short PCM windows at evenly spaced times. Avoid decoding an entire book for thumbnails.
    static float[] ClipPreview(string path,Track clip,double duration)
    {
        using var f=new WaveFileReader(path);
        if(f.WaveFormat.Channels!=1||f.WaveFormat.BitsPerSample!=16||f.WaveFormat.SampleRate!=Track.Rate)return [];
        var start=Track.Frames(clip.Trim);var count=Track.Frames(duration);
        var trace=new float[144];
        var buf=new byte[2048];
        for(int k=0;k<trace.Length;k++)
        {
            long from=start+k*count/trace.Length;
            long to=start+(k+1)*count/trace.Length;
            f.Position=from*2;
            int n=f.Read(buf,0,(int)Math.Min(buf.Length,Math.Max(2,2*(to-from))));
            for(int i=0;i+1<n;i+=2)trace[k]=Math.Max(trace[k],Math.Abs(BitConverter.ToInt16(buf,i)/32768f));
        }
        return trace;
    }

    void DrawTrackLane(Canvas map,Item item,Track clip,int index,double source,double pixels,
        Action<Track> edit,Action<int> select,Action<double> seek,TextBlock feedback)
    {
        double duration=clip.Duration(source);
        var span=Math.Max(2,duration*pixels);
        double left=clip.Offset*pixels,top=32+index*88;
        var guide=BeatMark(1,map.Width);guide.Opacity=.18;
        PlaceEditor(map,guide,0,top+82);
        var card=new Canvas{Height=76,Width=span};
        var crop=new RectangleGeometry{Rect=new(0,0,span,76)};
        var lane=new Border{Style=Design("Workbench"),Padding=new(0),CornerRadius=new(4),
            Child=card,Clip=crop,Width=span,Height=76};
        var title=Label($"{index+1}   {item.Title}   ·   {clip.Db:+0.#;-0.#;0} dB"+
            (clip.Locked?"   ·   Locked":"")+(clip.Muted?"   ·   Muted":clip.Solo?"   ·   Solo":""),13,true);
        title.MaxLines=1;title.TextTrimming=TextTrimming.CharacterEllipsis;title.Width=Math.Max(0,span-24);
        ToolTipService.SetToolTip(lane,title.Text);
        AutomationProperties.SetName(lane,title.Text);
        PlaceEditor(card,title,12,5);
        if(index==mixFocus) PlaceEditor(card,BeatMark(2,span),0,0);
        if(clip.Muted||(!clip.Solo&&tracks.Any(t=>t.Solo)))lane.Opacity=.52;
        PlaceEditor(map,lane,left,top);
        var samples=new ContentControl{IsTabStop=false,IsHitTestVisible=false};
        PlaceEditor(card,samples,0,28);
        string path=item.FileName;
        samples.Loaded+=async (_,_)=>{
            if(samples.Content!=null)return;
            try
            {
                var peaks=await Task.Run(()=>ClipPreview(path,clip,duration));
                if(samples.IsLoaded&&peaks.Length>0)
                    samples.Content=SignalBars(peaks,42,span);
            }
            catch(Exception error) when(error is IOException or FormatException or UnauthorizedAccessException or InvalidOperationException)
            {
                if(samples.IsLoaded)samples.Content=Label("Preview unavailable",12,false,true);
            }
        };
        var envelope=new PathFigure{StartPoint=new(0,70)};
        var graph=new PathGeometry();graph.Figures.Add(envelope);
        var first=Track.Frames(clip.Trim);
        double Level(double seconds)=>30+Math.Clamp(-(clip.Ramp?.Adjustment(first+Track.Frames(seconds))??0)*.6,-7,36);
        var fadeOut=clip.FadeOut??clip.Fade;
        envelope.Segments.Add(new LineSegment{Point=new(clip.Fade*pixels,Level(clip.Fade))});
        envelope.Segments.Add(new LineSegment{Point=new((duration-fadeOut)*pixels,Level(duration-fadeOut))});
        envelope.Segments.Add(new LineSegment{Point=new(span,70)});
        PlaceEditor(card,new Microsoft.UI.Xaml.Shapes.Path{Style=Design("Wave"),Data=graph,StrokeThickness=1.5,IsHitTestVisible=false},0,0);

        void Drag(Border target,GestureMode mode,string tip)
        {
            ToolTipService.SetToolTip(target,tip);
            uint? activePointer=null;
            double anchor=0;
            Track pending=clip;
            void Reset()
            {
                activePointer=null;
                Canvas.SetLeft(lane,left);lane.Width=span;crop.Rect=new(0,0,span,76);
                if(target!=lane)Canvas.SetLeft(target,mode switch
                {
                    GestureMode.FadeIn=>Math.Clamp(clip.Fade*pixels-6,0,span-12),
                    GestureMode.FadeOut=>Math.Clamp((duration-fadeOut)*pixels-6,0,span-12),
                    GestureMode.TrimEnd=>span-10,_=>0
                });
            }
            target.PointerPressed+=(_,e)=>{
                var point=e.GetCurrentPoint(map);
                if(!point.Properties.IsLeftButtonPressed||activePointer!=null||!target.CapturePointer(e.Pointer))return;
                pending=clip;activePointer=e.Pointer.PointerId;anchor=point.Position.X;e.Handled=true;
            };
            target.PointerMoved+=(_,e)=>{
                if(activePointer!=e.Pointer.PointerId||clip.Locked)return;
                double delta=(e.GetCurrentPoint(map).Position.X-anchor)/pixels;
                if(mixSnap)delta=Math.Round(delta*20)/20;
                pending=MoveHandle(clip,mode,delta,source);
                double previewDuration= pending.Length>0 ? pending.Length:source-pending.Trim;
                var size=Math.Max(2,previewDuration*pixels);
                Canvas.SetLeft(lane,pending.Offset*pixels);
                lane.Width=size;crop.Rect=new(0,0,size,76);
                if(mode==GestureMode.TrimEnd)Canvas.SetLeft(target,Math.Max(0,size-10));
                if(mode==GestureMode.FadeIn||mode==GestureMode.FadeOut)
                {
                    var x=(mode==GestureMode.FadeIn?pending.Fade:previewDuration-(pending.FadeOut??pending.Fade))*pixels;
                    Canvas.SetLeft(target,Math.Clamp(x-6,0,size-12));
                }
                feedback.Text=$"Start {pending.Offset:0.000} s   ·   Length {previewDuration:0.000} s   ·   In {pending.Fade:0.000} s   ·   Out {pending.FadeOut??pending.Fade:0.000} s";
                e.Handled=true;
            };
            target.PointerCaptureLost+=(_,_)=>Reset();
            target.PointerReleased+=(_,e)=>{
                if(activePointer!=e.Pointer.PointerId)return;
                var point=e.GetCurrentPoint(map);
                var changed=pending;
                bool moved=Math.Abs(point.Position.X-anchor)>3;
                Reset();target.ReleasePointerCapture(e.Pointer);e.Handled=true;
                Safe(()=>{
                    if(!map.IsLoaded || index>=tracks.Count || tracks[index]!=clip)return Task.CompletedTask;
                    mixFocus=index;
                    if(moved && changed!=clip)edit(changed);
                    else {seek(point.Position.X/pixels);select(index);}
                    return Task.CompletedTask;
                });
            };
        }
        Drag(lane,GestureMode.Move,clip.Locked?"Select locked track":"Drag to move. Click to place the edit cursor.");
        if(!clip.Locked && span>=48)
        {
            void Handle(double x,GestureMode mode,string tip,bool fade)
            {
                var handle=BeatMark(fade?12:36,fade?12:10);handle.IsHitTestVisible=true;
                handle.CornerRadius=new(fade?6:2);handle.Opacity=.82;
                PlaceEditor(card,handle,x,fade?6:34);Drag(handle,mode,tip);
            }
            Handle(0,GestureMode.TrimStart,"Trim start",false);
            Handle(span-10,GestureMode.TrimEnd,"Trim end",false);
            Handle(Math.Clamp(clip.Fade*pixels-6,0,span-12),GestureMode.FadeIn,"Fade in",true);
            Handle(Math.Clamp((duration-fadeOut)*pixels-6,0,span-12),GestureMode.FadeOut,"Fade out",true);
        }
        var menu=new MenuFlyout();
        void Command(string name,Action act,bool enabled=true)
        {
            var command=new MenuFlyoutItem{Text=name,IsEnabled=enabled};
            command.Click+=(_,_)=>Safe(()=>{
                if(map.IsLoaded&&index<tracks.Count&&tracks[index]==clip){mixFocus=index;act();}
                return Task.CompletedTask;
            });
            menu.Items.Add(command);
        }
        Command("Show track controls",()=>select(index));
        Command("Listen to source",()=>Safe(()=>PlayItem(item)));
        Command(clip.Muted?"Unmute":"Mute",()=>edit(clip with {Muted=!clip.Muted}),!clip.Locked);
        Command(clip.Solo?"Clear solo":"Solo",()=>edit(clip with {Solo=!clip.Solo}),!clip.Locked);
        Command(clip.Locked?"Unlock":"Lock",()=>edit(clip with {Locked=!clip.Locked}));
        lane.ContextFlyout=menu;
    }
}
