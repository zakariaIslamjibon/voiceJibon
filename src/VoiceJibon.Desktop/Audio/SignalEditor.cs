using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using NAudio.Wave;
using Windows.Foundation;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    static void PlaceEditor(Canvas host, FrameworkElement element, double x, double y)
    {
        Canvas.SetLeft(element,x);
        Canvas.SetTop(element,y);
        host.Children.Add(element);
    }

    Border BeatMark(double height, double width=1) => new()
    {
        Style=Design("PositionMarker"), Height=height, Width=width, IsHitTestVisible=false
    };

    void DrawRuler(Canvas canvas,double seconds,double width)
    {
        // A right-aligned last timestamp needs room for the preceding label too.
        double labelWidth=seconds>=6000 ? 88 : 76;
        int divisions=Math.Clamp((int)(width/(labelWidth+20)),1,80);
        for(int tick=0;tick<=divisions;tick++)
        {
            var point=tick*width/divisions;
            var label=Label(SignatureSession.PlaybackTime(seconds*tick/divisions),12,false,true);
            label.IsHitTestVisible=false;
            if(tick==divisions) {label.Width=labelWidth;label.TextAlignment=TextAlignment.Right;}
            if(tick==0 || tick==divisions && width>=2*labelWidth ||
                tick<divisions && point+2*labelWidth<width)
                PlaceEditor(canvas,label,tick==divisions?point-labelWidth:point,0);
            var mark=BeatMark(8);mark.Opacity=.55;
            PlaceEditor(canvas,mark,Math.Max(0,point-1),20);
            if(tick==divisions)continue;
            for(int n=1;n<5;n++)
            {
                var sub=BeatMark(4);sub.Opacity=.25;
                PlaceEditor(canvas,sub,point+width*n/(divisions*5),24);
            }
        }
    }

    // Magnitudes come from local PCM. Keep the time axis linear even for silence.
    Microsoft.UI.Xaml.Shapes.Path SignalBars(float[] samples,double height,double width)
    {
        var bars=new PathGeometry();
        var spacing=width/samples.Length;
        for(int i=0;i<samples.Length;i++)
        {
            double h=Math.Max(.5,Math.Sqrt(Math.Clamp(samples[i],0,1))*(height-2)/2);
            double x=spacing*(i+.5);
            var segment=new PathFigure { StartPoint=new(x,height/2-h) };
            segment.Segments.Add(new LineSegment{Point=new(x,height/2+h)});
            bars.Figures.Add(segment);
        }
        return new Microsoft.UI.Xaml.Shapes.Path
        {
            Data=bars,Style=Design("Wave"),StrokeThickness=Math.Clamp(spacing*.65,.45,5),
            Width=width,Height=height,IsHitTestVisible=false
        };
    }

    // Mirror the position of the single shared player without creating another audio device.
    void BindCursor(FrameworkElement host,Action follow)
    {
        var sync=new DispatcherTimer{Interval=clock.Interval};
        sync.Tick+=(_,_)=>follow();
        host.Loaded+=(_,_)=>{follow();sync.Start();};
        host.Unloaded+=(_,_)=>sync.Stop();
    }

    double signalZoom=1;
    FrameworkElement SignalEditor(Item item,Media.ScanResult scan,NumberBox start, NumberBox end,
        bool captions=false)
    {
        double duration=scan.seconds;
        double height=captions?88:168;
        var chart=new Canvas{Height=height+32,Background=new SolidColorBrush(Microsoft.UI.Colors.Transparent)};
        var bed=new Border{Style=Design("Workbench"),Padding=new(0),Child=chart};
        var scroll=new ScrollViewer {Content=bed, HorizontalScrollMode=ScrollMode.Enabled,
            HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollMode=ScrollMode.Disabled,
            VerticalScrollBarVisibility=ScrollBarVisibility.Disabled};
        var zoomBox=new Slider{Minimum=1,Maximum=8,Value=captions?1:signalZoom,StepFrequency=.5,Width=132};
        AutomationProperties.SetName(zoomBox,"Waveform zoom");
        var range=new Border{Style=Design("TimeSelection"),Height=height,IsHitTestVisible=false};
        var left=BeatMark(height,2);var right=BeatMark(height,2);var cursor=BeatMark(height+32,2);
        double width=1;
        double Pixel(double seconds)=>double.IsFinite(seconds)?Math.Clamp(seconds/duration,0,1)*width:0;
        void Update()
        {
            var a=Pixel(start.Value);var b=Pixel(end.Value);
            range.Width=Math.Max(0,b-a);
            Canvas.SetLeft(range,a);
            Canvas.SetLeft(left,Math.Min(a,width-2));
            Canvas.SetLeft(right,Math.Min(b,width-2));
            left.Visibility=right.Visibility=DisplayIf(b>a);
        }
        void Cursor()
        {
            bool available=current?.Id==item.Id && reader!=null;
            cursor.Visibility=DisplayIf(available);
            if(available) Canvas.SetLeft(cursor,Math.Max(0,Math.Min(width-2,Pixel(reader!.CurrentTime.TotalSeconds))));
        }
        void Draw()
        {
            if(scroll.ActualWidth<=1 || duration<=0)return;
            width=chart.Width=Math.Max(2,(scroll.ActualWidth-1)*zoomBox.Value);
            chart.Children.Clear();
            DrawRuler(chart,duration,width);
            PlaceEditor(chart,range,0,32);
            PlaceEditor(chart,SignalBars(scan.peaks,height,width),0,32);
            PlaceEditor(chart,left,0,32);PlaceEditor(chart,right,0,32);
            PlaceEditor(chart,cursor,0,0);
            Update();Cursor();
        }
        zoomBox.ValueChanged+=(_,_)=>{if(!captions)signalZoom=zoomBox.Value;Draw();};
        scroll.SizeChanged+=(_,_)=>Draw();
        start.ValueChanged+=(_,_)=>Update();end.ValueChanged+=(_,_)=>Update();
        BindCursor(scroll,Cursor);
        double anchor=0;
        uint? captured=null;
        double Seconds(Point p)=>Math.Clamp(p.X/width,0,1)*duration;
        void Drag(double seconds)
        {
            var a=Math.Min(anchor,seconds);var b=Math.Max(anchor,seconds);
            range.Width=Pixel(b)-Pixel(a);
            Canvas.SetLeft(range,Pixel(a));Canvas.SetLeft(left,Pixel(a));Canvas.SetLeft(right,Pixel(b));
        }
        bed.PointerPressed+=(_,e)=>{
            var p=e.GetCurrentPoint(chart);
            if(captured!=null||!p.Properties.IsLeftButtonPressed||!bed.CapturePointer(e.Pointer))return;
            captured=e.Pointer.PointerId;anchor=Seconds(p.Position);e.Handled=true;
        };
        bed.PointerMoved+=(_,e)=>{
            if(captured==e.Pointer.PointerId) Drag(Seconds(e.GetCurrentPoint(chart).Position));
        };
        bed.PointerReleased+=(_,e)=>{
            if(captured!=e.Pointer.PointerId)return;
            captured=null;bed.ReleasePointerCapture(e.Pointer);
            double finish=Seconds(e.GetCurrentPoint(chart).Position);
            if(Math.Abs(Pixel(anchor)-Pixel(finish))>3 && Math.Abs(anchor-finish)>=.001)
            {
                start.Value=Math.Round(Math.Min(anchor,finish),3);
                end.Value=Math.Round(Math.Max(anchor,finish),3);
            }
            else if(current?.Id==item.Id && reader!=null)
            {
                stopCue=null;
                reader.CurrentTime=TimeSpan.FromSeconds(anchor);Sync();Cursor();
            }
            Update();e.Handled=true;
        };
        bed.PointerCaptureLost+=(_,_)=>{captured=null;Update();};
        void Mark(bool first)
        {
            if(current?.Id!=item.Id||reader==null)throw new IOException("Select the source audio first.");
            (first?start:end).Value=Math.Round(reader.CurrentTime.TotalSeconds,3);
        }
        var tools=Row(Quiet("Mark in",()=>Mark(true),"\uE892"),Quiet("Mark out",()=>Mark(false),"\uE893"));
        if(!captions)
        {
            tools.Children.Add(Btn("Select all",()=>{start.Value=0;end.Value=end.Maximum;}));
            tools.Children.Add(Btn("Play selection",()=>Safe(async ()=>{
                if(!double.IsFinite(start.Value+end.Value)||end.Value<=start.Value)throw new IOException("Choose a valid time range.");
                await AuditionCue(item,new Caption(start.Value,end.Value,""));
            }),"\uE768"));
        }
        var hint=captions?"Drag across the waveform to retime this cue.":"Click to seek or drag to select a range.";
        AutomationProperties.SetName(bed,"Source waveform. "+hint);
        return Col(Pair(Label(hint,13,false,true),Row(Label("Zoom",13,true),zoomBox)),scroll,tools);
    }
}
