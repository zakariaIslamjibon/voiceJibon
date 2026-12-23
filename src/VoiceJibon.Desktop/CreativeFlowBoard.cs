using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using Windows.ApplicationModel.DataTransfer;
using Windows.Foundation;
using Windows.System;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    readonly List<Point> nodeLocations=[];
    readonly List<string> flowRunIds=[];
    int selectedFlowNode=1;
    string lastOrder="";

    // The graph is a view of the same ordered operations that AudioFlow validates.
    // Positions are transient. Moving a box never silently changes processing order.
    FrameworkElement FlowBoard(Action update,Func<string?> dragging)
    {
        const int width=174, pitch=220;
        var sequence=AudioFlow.Steps(flowEffects);
        var identity=string.Join("|",flowEffects);
        void Arrange()
        {
            nodeLocations.Clear();
            for(int i=0;i<sequence.Length;i++) nodeLocations.Add(new(14+i*pitch,52));
            lastOrder=identity;
        }
        if(lastOrder!=identity || nodeLocations.Count!=sequence.Length)Arrange();
        selectedFlowNode=Math.Clamp(selectedFlowNode,0,sequence.Length-1);
        var canvas=new Canvas();
        var links=new Microsoft.UI.Xaml.Shapes.Path { Style=Design("Wave"), StrokeThickness=2, IsHitTestVisible=false };
        canvas.Children.Add(links);
        var viewport=new ScrollViewer {Content=canvas,ZoomMode=ZoomMode.Enabled,MinZoomFactor=.35f,MaxZoomFactor=2,
            Height=218,HorizontalScrollMode=ScrollMode.Enabled,VerticalScrollMode=ScrollMode.Enabled,
            HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        AutomationProperties.SetName(viewport,"Audio flow canvas");
        var nodes=new List<Border>();
        var titles=new List<Button>();
        var group=new CheckBox{Content="Move together"};
        var properties=Col();
        var hint=Label("Drag the grip to move a node. Connect Out to In to reorder effects.",13,false,true);
        AutomationProperties.SetLiveSetting(hint,Microsoft.UI.Xaml.Automation.Peers.AutomationLiveSetting.Polite);
        int output=-1;

        void Redraw()
        {
            var graph=new PathGeometry();
            canvas.Width=nodeLocations.Max(p=>p.X)+width+50;
            canvas.Height=nodeLocations.Max(p=>p.Y)+156;
            for(int i=0;i<sequence.Length;i++)
            {
                Point p=nodeLocations[i];
                Canvas.SetLeft(nodes[i],p.X);
                Canvas.SetTop(nodes[i],p.Y);
                if(i==0)continue;
                Point from=nodeLocations[i-1];
                var start=new Point(from.X+width,from.Y+70);
                var end=new Point(p.X,p.Y+70);
                var link=new PathFigure{StartPoint=start};
                var bend=Math.Max(20,Math.Abs(end.X-start.X)*.45);
                link.Segments.Add(new BezierSegment{Point1=new(start.X+bend,start.Y),
                    Point2=new(end.X-bend,end.Y),Point3=end});
                graph.Figures.Add(link);
                var tip=new PathFigure{StartPoint=new(end.X-7,end.Y-5)};
                tip.Segments.Add(new LineSegment{Point=end});
                tip.Segments.Add(new LineSegment{Point=new(end.X-7,end.Y+5)});
                graph.Figures.Add(tip);
            }
            links.Data=graph;
        }
        void Fit(bool overview=false)
        {
            if(viewport.ActualWidth<=0)return;
            float zoom=(float)Math.Clamp(Math.Min(viewport.ActualWidth/canvas.Width,viewport.ActualHeight/canvas.Height),overview ? .35 : .78,1);
            viewport.ChangeView(0,0,zoom,true);
        }
        void Select(int i)
        {
            selectedFlowNode=i;
            for(int j=0;j<nodes.Count;j++)
            {
                titles[j].Style=Design(i==j?"Current":"Destination");
                titles[j].Padding=new(4);
                if(i==j)
                    nodes[j].SetBinding(Border.BorderBrushProperty,new Binding{Source=hint,Path=new PropertyPath("Foreground")});
                else nodes[j].ClearValue(Border.BorderBrushProperty);
                AutomationProperties.SetItemStatus(titles[j],i==j?"Selected":"");
                Canvas.SetZIndex(nodes[j],i==j?2:1);
            }
            properties.Children.Clear();
            if(i==0 || i==sequence.Length-1)
            {
                properties.Children.Add(Label(i==0 ? "Input uses the selected recording. Private references are excluded." :
                    "Output goes to Asset library as a new WAV. The source file remains unchanged."));
                return;
            }
            int position=i-1;
            var choose=Choice($"Effect {i}  ·  Audio to audio",AudioFlow.Options,Array.IndexOf(AudioFlow.Options,sequence[i].Name));
            choose.SelectionChanged+=(_,_)=>{
                if(choose.SelectedItem is string picked && flowEffects[position]!=picked)
                {
                    flowEffects[position]=picked;
                    update();
                }
            };
            void Shift(int step)
            {
                int to=position+step;
                if(to<0||to>=flowEffects.Count)return;
                (flowEffects[to],flowEffects[position])=(flowEffects[position],flowEffects[to]);
                selectedFlowNode+=step;
                update();
            }
            var earlier=Btn("Earlier",()=>Shift(-1));
            var later=Btn("Later",()=>Shift(1));
            earlier.IsEnabled=position>0;
            later.IsEnabled=position+1<flowEffects.Count;
            properties.Children.Add(Pair(choose,Row(earlier,later,Btn("Remove node",()=>{flowEffects.RemoveAt(position);update();}))));
        }

        void Connect(int i)
        {
            int start=output;
            output=-1;
            if(start<0){hint.Text="Select an Out port first.";return;}
            if(start>=i || sequence[start].Output!=sequence[i].Input)
            {hint.Text="Only forward audio connections are allowed. Cycles and branches are unavailable.";return;}
            if(start+1==i){hint.Text="These ports are already connected.";return;}
            if(i==sequence.Length-1){hint.Text="Keep the output at the end. Remove unwanted steps individually.";return;}
            var effect=flowEffects[i-1];
            flowEffects.RemoveAt(i-1);
            flowEffects.Insert(start,effect);
            selectedFlowNode=start+1;
            update();
        }
        void Move(int index,double dx,double dy)
        {
            var targets=group.IsChecked==true ? Enumerable.Range(0,nodes.Count).ToArray() : [index];
            dx=Math.Max(dx,6-targets.Min(j=>nodeLocations[j].X));
            dy=Math.Max(dy,6-targets.Min(j=>nodeLocations[j].Y));
            foreach(int j in targets)
            {
                var p=nodeLocations[j];
                nodeLocations[j]=new(p.X+dx,p.Y+dy);
            }
            Redraw();
        }

        for(int n=0;n<sequence.Length;n++)
        {
            int index=n;
            var step=sequence[n];
            var title=Btn(step.Name,()=>Select(index));
            AutomationProperties.SetName(title,$"Node {n+1}, {step.Name}. Select or use arrow keys to move.");
            title.Content=new TextBlock{Text=step.Name,TextWrapping=TextWrapping.Wrap,
                FontWeight=Microsoft.UI.Text.FontWeights.SemiBold};
            title.KeyDown+=(_,e)=>{
                (int x,int y)=e.Key switch { VirtualKey.Left=>(-12,0),VirtualKey.Right=>(12,0),VirtualKey.Up=>(0,-12),
                    VirtualKey.Down=>(0,12),_=>(0,0) };
                if(x==0 && y==0)return;
                e.Handled=true;Move(index,x,y);
                nodes[index].StartBringIntoView();
            };
            titles.Add(title);
            var handle=new Border {Style=Design("Workbench"),Padding=new(5),Child=new FontIcon {Glyph="\uE700",FontSize=14}};
            ToolTipService.SetToolTip(handle,"Move "+step.Name);
            var header=Columns(title,handle,GridLength.Auto,4);
            var input=Btn("In",()=>Connect(index));
            var port=Btn("Out",()=>
            {
                output=output==index?-1:index;
                hint.Text=output<0 ? "Connection cancelled." : $"From {step.Name}   ·   Choose a later audio input.";
            });
            input.Visibility=DisplayIf(index>0);
            port.Visibility=DisplayIf(index<sequence.Length-1);
            input.Padding=port.Padding=new(6,3,6,3);
            AutomationProperties.SetName(input,"Connect audio to "+step.Name);
            AutomationProperties.SetName(port,"Connect audio from "+step.Name);
            var type=Accent(index==0?"Input":index==sequence.Length-1?"WAV":"Audio",12);
            type.HorizontalAlignment=HorizontalAlignment.Center;
            var tags=Columns(input,Columns(type,port,GridLength.Auto,2),new(1,GridUnitType.Star),2);
            tags.ColumnDefinitions[0].Width=GridLength.Auto;
            var content=Col(header,tags);
            content.Spacing=Token("SpaceSmall");
            var card=Card(content);
            card.Width=width;
            card.Padding=new(8);
            card.AllowDrop=true;
            card.DragOver+=(_,e)=>
            {
                if(dragging()==null || flowEffects.Count>=AudioFlow.Limit)return;
                e.AcceptedOperation=DataPackageOperation.Copy;
                e.DragUIOverride.Caption=index==sequence.Length-1?"Insert before output":"Insert after "+step.Name;
                e.Handled=true;
            };
            card.Drop+=(_,e)=>
            {
                if(dragging() is not string name||!AudioFlow.Options.Contains(name)||flowEffects.Count>=AudioFlow.Limit)return;
                e.Handled=true;
                int target=Math.Min(index,flowEffects.Count);
                flowEffects.Insert(target,name);
                selectedFlowNode=target+1;
                update();
            };
            canvas.Children.Add(card);
            nodes.Add(card);
            uint? captured=null;
            Point last=default;
            handle.PointerPressed+=(_,e)=>{
                var p=e.GetCurrentPoint(canvas);
                if(!p.Properties.IsLeftButtonPressed || captured!=null || !handle.CapturePointer(e.Pointer))return;
                Select(index);
                last=p.Position;
                captured=e.Pointer.PointerId;
                e.Handled=true;
            };
            handle.PointerMoved+=(_,e)=>{
                if(captured!=e.Pointer.PointerId)return;
                var p=e.GetCurrentPoint(canvas).Position;
                Move(index,p.X-last.X,p.Y-last.Y);
                last=p;
                e.Handled=true;
            };
            handle.PointerReleased+=(_,e)=>{
                if(captured==e.Pointer.PointerId){captured=null;handle.ReleasePointerCapture(e.Pointer);e.Handled=true;}
            };
            handle.PointerCaptureLost+=(_,_)=>captured=null;
        }
        Redraw();Select(selectedFlowNode);
        viewport.Loaded+=(_,_)=>Fit();
        var backdrop=new Border {Style=Design("Workbench"),Child=viewport,Padding=new(4)};
        void Zoom(float delta)=>viewport.ChangeView(null,null,Math.Clamp(viewport.ZoomFactor+delta,.35f,2f),true);
        var toolbar=Pair(group,Row(Quiet("",()=>Zoom(-.15f),"\uE71F","Zoom out"),
            Quiet("",()=>Zoom(.15f),"\uE8A3","Zoom in"),Btn("Fit",()=>Fit(true)),Btn("Arrange",()=>{Arrange();Redraw();Fit();})));
        var layout=new Grid {RowSpacing=Token("SpaceSmall")};
        layout.RowDefinitions.Add(new(){Height=GridLength.Auto});
        layout.RowDefinitions.Add(new(){Height=GridLength.Auto});
        layout.Children.Add(toolbar);
        layout.Children.Add(backdrop);
        Grid.SetRow(backdrop,1);
        layout.SizeChanged+=(_,e)=>
        {
            bool narrow=e.NewSize.Width<720;
            Grid.SetRow(toolbar,narrow?1:0);
            Grid.SetRow(backdrop,narrow?0:1);
            viewport.Height=narrow?166:218;
            if(e.PreviousSize.Width!=e.NewSize.Width)Fit();
        };
        return Col(layout,hint,properties);
    }
}
