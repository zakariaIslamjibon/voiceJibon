using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    static readonly (uint From,uint To)[] covers=[
        (0x135B5C,0x24A193),(0x4C4587,0x9B85DA),(0x8B3F35,0xEB9871),
        (0x254571,0x5B94CC),(0x87435F,0xDE8FA0),(0x404874,0x2C9699),
        (0x67502C,0xB99D57)
    ];

    static LinearGradientBrush CoverColor(int index)
    {
        var colors=covers[index%covers.Length];
        static Color Rgb(uint value)=>Color.FromArgb(255,(byte)(value>>16),(byte)(value>>8),(byte)value);
        return new LinearGradientBrush {StartPoint=new(0,0),EndPoint=new(1,1),
            GradientStops={new GradientStop{Color=Rgb(colors.From)},new GradientStop{Color=Rgb(colors.To),Offset=1}}};
    }

    // Decorative linework is separate from the measured playback waveform.
    static Border Cover(int index,string glyph)
    {
        var canvas=new Canvas{Width=300,Height=88};
        var white=new SolidColorBrush(Microsoft.UI.Colors.White);
        for(int j=0;j<19;j++)
        {
            var line=new Microsoft.UI.Xaml.Shapes.Polyline{Stroke=white,StrokeThickness=1.15,Opacity=.22+.024*j};
            for(int x=0;x<=300;x+=3)
            {
                double t=x/300d;
                double y=46+Math.Sin(8*t+index*1.4+j*.095)*(12+15*t)+
                    Math.Cos(13*t+index*.6-j*.056)*8+(j-9)*1.65;
                line.Points.Add(new(x,Math.Clamp(y,1,87)));
            }
            canvas.Children.Add(line);
        }
        var layer=new Grid{Height=86};
        layer.Children.Add(new Viewbox{Stretch=Stretch.Fill,Child=canvas,IsHitTestVisible=false});
        layer.Children.Add(new Border {Width=40,Height=40,Margin=new(16,0,0,0),CornerRadius=new(20),
            Background=new SolidColorBrush(Color.FromArgb(146,10,24,38)),HorizontalAlignment=HorizontalAlignment.Left,
            Child=new FontIcon{Glyph=glyph,FontSize=19,Foreground=white}});
        return new Border {CornerRadius=new(11),Background=CoverColor(index),Child=layer,IsHitTestVisible=false};
    }

    Button FeatureLink(int index,string glyph,string title,string detail,Action command)
    {
        var button=Btn(title,command);
        button.HorizontalAlignment=HorizontalAlignment.Stretch;
        button.HorizontalContentAlignment=HorizontalAlignment.Stretch;
        button.VerticalContentAlignment=VerticalAlignment.Top;
        button.Padding=new(6,6,6,14);
        button.CornerRadius=new(15);
        var caption=Col(Columns(Label(title,16,true),new FontIcon{Glyph="\uE72A",FontSize=13},GridLength.Auto,6),
            Label(detail,13,false,true));
        caption.Margin=new(9,0,9,0);
        caption.Spacing=4;
        button.Content=Col(Cover(index,glyph),caption);
        AutomationProperties.SetHelpText(button,detail);
        return button;
    }

    static Grid FlowTiles(int maximum,double minimum,params FrameworkElement[] cells)
    {
        var panel=new Grid{RowSpacing=12,ColumnSpacing=14};
        foreach(var c in cells)panel.Children.Add(c);
        void Arrange(double width)
        {
            int columns=Math.Clamp((int)((width+14)/(minimum+14)),1,maximum);
            if(columns==panel.ColumnDefinitions.Count)return;
            panel.ColumnDefinitions.Clear();
            panel.RowDefinitions.Clear();
            for(int i=0;i<columns;i++)panel.ColumnDefinitions.Add(new());
            for(int i=0;i<cells.Length;i++)
            {
                if(i%columns==0)panel.RowDefinitions.Add(new(){Height=GridLength.Auto});
                Grid.SetRow(cells[i],i/columns);
                Grid.SetColumn(cells[i],i%columns);
            }
        }
        Arrange(0);
        panel.SizeChanged+=(_,e)=>Arrange(e.NewSize.Width);
        return panel;
    }

    ActionPanel Sections(string[] titles,int selected,Action<int> change)
    {
        var panel=Row();
        void Select(int index)
        {
            for(int i=0;i<panel.Children.Count;i++)
            {
                var b=(Button)panel.Children[i];
                b.Style=Design(i==index?"SelectedTab":"QuietCommand");
                AutomationProperties.SetItemStatus(b,i==index?"Selected":"");
            }
        }
        for(int i=0;i<titles.Length;i++)
        {
            int index=i;
            var tab=Btn(titles[i],()=>{Select(index); change(index);});
            tab.Padding=new(12,6,12,6);
            panel.Children.Add(tab);
        }
        Select(selected);
        return panel;
    }

    void HomeTools()
    {
        Add(Pair(SectionTitle("Start a project"),Quiet("Browse templates",()=>Go("Templates"),"\uE8A5")),
            FlowTiles(4,204,
                FeatureLink(0,"\uE8BD","Text to Speech","Read a script in Bengali or English",()=>Go("Create speech")),
                FeatureLink(1,"\uE77B","Find a voice","Listen to local voice samples",()=>Go("Voice library")),
                FeatureLink(2,"\uE720","Transcribe audio","Turn a recording into captions",()=>Go(SpeechText)),
                FeatureLink(3,"\uE9E9","Mix audio","Arrange narration and music",()=>Go("Timeline"))));
    }
}
