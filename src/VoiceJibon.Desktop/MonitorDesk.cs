using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Media.Core;
using Windows.Media.Playback;
using Windows.Storage;
using Windows.Storage.FileProperties;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    double productionPanelWidth=352;
    Grid ProductionPanels(FrameworkElement surface, FrameworkElement properties)
    {
        var panels=new Grid();
        panels.ColumnDefinitions.Add(new());
        panels.ColumnDefinitions.Add(new(){Width=GridLength.Auto});
        panels.ColumnDefinitions.Add(new(){Width=new GridLength(productionPanelWidth)});
        panels.RowDefinitions.Add(new(){Height=GridLength.Auto});
        panels.RowDefinitions.Add(new(){Height=GridLength.Auto});
        var handle=new Border {Style=Design("Workbench"),Width=16,Padding=new(0),Margin=new(6,0,6,0),
            Child=new FontIcon{Glyph="\uE76F",FontSize=12}};
        var divider=new Button {Style=Design("SubtleButtonStyle"),Content=handle,Padding=new(0),
            VerticalAlignment=VerticalAlignment.Stretch,VerticalContentAlignment=VerticalAlignment.Stretch,MinWidth=0};
        AutomationProperties.SetName(divider,"Resize inspector. Use Left or Right to change its width.");
        ToolTipService.SetToolTip(divider,"Drag to resize or use the arrow keys");
        var icon=new FontIcon {Glyph="\uE76C",FontSize=12};
        var toggle=new Button {Content=icon,Style=Design("SubtleButtonStyle"),MinWidth=0,Width=26,
            Height=32,Padding=new(0),VerticalAlignment=VerticalAlignment.Top};
        var grip=new Grid();
        grip.RowDefinitions.Add(new(){Height=GridLength.Auto});
        grip.RowDefinitions.Add(new());
        Grid.SetRow(divider,1);
        grip.Children.Add(toggle);grip.Children.Add(divider);
        Grid.SetColumn(grip,1);Grid.SetColumn(properties,2);
        bool hidden=false;
        void RefreshToggle()
        {
            string text=hidden?"Show inspector":"Hide inspector";
            icon.Glyph=hidden?"\uE76B":"\uE76C";
            AutomationProperties.SetName(toggle,text);
            ToolTipService.SetToolTip(toggle,text);
        }
        RefreshToggle();
        panels.Children.Add(surface);panels.Children.Add(grip);panels.Children.Add(properties);
        void Layout()
        {
            var stacked=panels.ActualWidth<760;
            grip.Visibility=DisplayIf(!stacked);
            divider.Visibility=DisplayIf(!hidden);
            properties.Visibility=DisplayIf(stacked || !hidden);
            panels.RowSpacing=stacked?Token("ColumnGap"):0;
            Grid.SetColumn(properties,stacked?0:2);
            Grid.SetRow(properties,stacked?1:0);
            panels.ColumnDefinitions[2].Width=new(stacked || hidden?0:Math.Min(productionPanelWidth,panels.ActualWidth-426));
        }
        toggle.Click+=(_,_)=>{hidden=!hidden;RefreshToggle();Layout();};
        void SizePanel(double size)
        {
            productionPanelWidth=Math.Clamp(size,306,Math.Clamp(panels.ActualWidth-426,306,560));
            Layout();
        }
        uint? pointer=null;
        double origin=0,initial=0;
        handle.PointerPressed+=(_,e)=>{
            var p=e.GetCurrentPoint(panels);
            if(!p.Properties.IsLeftButtonPressed || !handle.CapturePointer(e.Pointer))return;
            pointer=e.Pointer.PointerId;origin=p.Position.X;initial=properties.ActualWidth;e.Handled=true;
        };
        handle.PointerMoved+=(_,e)=>{
            if(pointer==e.Pointer.PointerId)SizePanel(initial+origin-e.GetCurrentPoint(panels).Position.X);
        };
        handle.PointerReleased+=(_,e)=>{if(pointer==e.Pointer.PointerId){pointer=null;handle.ReleasePointerCapture(e.Pointer);e.Handled=true;}};
        handle.PointerCaptureLost+=(_,_)=>pointer=null;
        divider.PreviewKeyDown+=(_,e)=>{
            if(e.Key is Windows.System.VirtualKey.Left or Windows.System.VirtualKey.Right)
            {
                SizePanel(properties.ActualWidth+(e.Key==Windows.System.VirtualKey.Left?16:-16));
                e.Handled=true;
            }
        };
        panels.SizeChanged+=(_,_)=>Layout();
        return panels;
    }

    // Preview always plays the original picture and its own sound. A replacement stays in the shared player.
    FrameworkElement PictureMonitor(string? file,bool compact=false,Action<MediaPlaybackSession?>? onReady=null)
    {
        var stage=new Grid();
        var info=Label(file==null?"Choose a local MP4, MOV, MKV or WebM file.":"Opening local video…",13,false,true);
        var aspect=Choice("Monitor height",["Compact","Fit","Large"],compact?0:1);
        aspect.Header=null;aspect.Width=132;
        var bed=new Border{Style=Design("Workbench"),Padding=new(0),Child=stage};
        void Scale()
        {
            double height=Root.ActualHeight<550?200:Math.Clamp(bed.ActualWidth*9/16,210,440);
            stage.Height=aspect.SelectedIndex switch {0=>176,2=>Math.Max(300,height*1.25),_=>height};
        }
        bed.SizeChanged+=(_,_)=>Scale();aspect.SelectionChanged+=(_,_)=>Scale();Scale();
        var title=Label(file==null?"Picture monitor":Path.GetFileName(file),16,true);
        title.MaxLines=1;title.TextTrimming=TextTrimming.CharacterEllipsis;
        if(file==null)
        {
            var empty=Col(new FontIcon{Glyph="\uE714",FontSize=42},Label("No video selected",16,true));
            empty.HorizontalAlignment=HorizontalAlignment.Center;empty.VerticalAlignment=VerticalAlignment.Center;
            stage.Children.Add(empty);
        }
        else
        {
            var display=new MediaPlayerElement{AreTransportControlsEnabled=true,AutoPlay=false};
            AutomationProperties.SetName(display,"Original video preview");
            stage.Children.Add(display);
            MediaPlayer? transport=null;
            MediaSource? source=null;
            int revision=0;
            void Fail()
            {
                info.Text="Windows cannot preview this video. Check the file or try a supported codec.";
                display.PosterSource=null;
            }
            stage.Loaded+=async (_,_)=>{
                int attempt=++revision;
                bool Current()=>attempt==revision&&stage.IsLoaded;
                try
                {
                    var original=await StorageFile.GetFileFromPathAsync(file);
                    if(!Current())return;
                    source=MediaSource.CreateFromStorageFile(original);
                    transport=new MediaPlayer{AutoPlay=false};
                    transport.MediaFailed+=(_,_)=>DispatcherQueue.TryEnqueue(()=>{if(Current())Fail();});
                    transport.MediaOpened+=(_,_)=>DispatcherQueue.TryEnqueue(()=>{
                        if(!Current()||transport==null)return;
                        var player=transport.PlaybackSession;
                        onReady?.Invoke(player);
                        info.Text=$"{player.NaturalVideoWidth} × {player.NaturalVideoHeight}   ·   {SignatureSession.PlaybackTime(player.NaturalDuration.TotalSeconds)}   ·   Original soundtrack";
                    });
                    transport.PlaybackSession.PlaybackStateChanged+=(_,_)=>DispatcherQueue.TryEnqueue(()=>{
                        if(!Current()||transport?.PlaybackSession.PlaybackState!=MediaPlaybackState.Playing)return;
                        display.PosterSource=null;
                        if(output?.PlaybackState==NAudio.Wave.PlaybackState.Playing) ToggleAudio();
                    });
                    display.SetMediaPlayer(transport);
                    transport.Source=source;
                    try
                    {
                        using var thumbnail=await original.GetThumbnailAsync(ThumbnailMode.VideosView,768,ThumbnailOptions.UseCurrentScale);
                        if(!Current()||thumbnail?.Type!=ThumbnailType.Image)return;
                        var image=new BitmapImage();await image.SetSourceAsync(thumbnail);
                        if(Current()&&transport?.PlaybackSession.PlaybackState!=MediaPlaybackState.Playing)display.PosterSource=image;
                    }
                    catch(Exception){ /* Windows does not provide thumbnails for all codecs. */ }
                }
                catch(Exception){if(Current())Fail();}
            };
            stage.Unloaded+=(_,_)=>{
                revision++;
                onReady?.Invoke(null);
                if(transport==null)return;
                display.SetMediaPlayer(null);
                transport.Dispose();transport=null;
                source?.Dispose();source=null;
            };
        }
        return Col(Columns(title,aspect,GridLength.Auto),bed,info);
    }
}
