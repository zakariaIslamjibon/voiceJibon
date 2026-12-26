using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using NAudio.Wave;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    bool CanBookmark()=>active==null && !renderingParagraphs && !renderingDub && !inModal &&
        pendingPreview==null && cuePlayback==null && auditionReader==null && reader!=null &&
        ReadingMarks.Eligible(current,analysis);

    async Task ListeningBookmarks()
    {
        if(!CanBookmark() || current is not { } take || reader is not { } audio || analysis is not { } scan)
            throw new IOException("Select a saved original reading first.");
        pendingReadingLookup?.Cancel();
        var marks=ReadingMarks.Read(db,take,scan);
        var target=session.ExportContext;
        void Check()
        {
            if(reader!=audio || current!=take || target!=session.ExportContext || pendingPreview!=null)
                throw new IOException("Select the original reading again.");
        }
        if(output?.PlaybackState==PlaybackState.Playing)
        {
            output.Pause();
            Sync();
        }
        var frame=audio.Position/audio.WaveFormat.BlockAlign;
        var name=new TextBox{Header="Bookmark name",MaxLength=80,PlaceholderText="Add a name for this position"};
        AutomationProperties.SetName(name,"Bookmark name");
        var list=Choice("Saved positions",[],-1);
        var notice=Label("Bookmarks stay with this recording on this PC.",13,false,true);
        AutomationProperties.SetLiveSetting(notice,Microsoft.UI.Xaml.Automation.Peers.AutomationLiveSetting.Polite);
        var position=Label("",15,true);
        var dialog=new ContentDialog{Title="Listening bookmarks",CloseButtonText="Close",
            XamlRoot=Root.XamlRoot,RequestedTheme=Root.RequestedTheme};
        ReadingMark? Selected()
        {
            var index=list.SelectedIndex;
            return index>=0 && index<marks.Points.Length ? marks.Points[index] : null;
        }
        void Seek(long value)
        {
            Check();
            output?.Stop();output?.Dispose();output=null;
            frame=Math.Clamp(value,0,marks.Frames-1);
            audio.Position=frame*audio.WaveFormat.BlockAlign;
            Sync();
            position.Text="Position   "+SignatureSession.PlaybackTime((double)frame/Track.Rate);
        }
        void Jump()
        {
            if(Selected() is not { } point)return;
            Seek(point.Frame);
            dialog.Hide();
        }
        var jump=Btn("Go to position",Jump);
        Button rename=null!,remove=null!,add=null!,back=null!,ahead=null!;
        rename=Btn("Rename",()=>{if(Selected() is { } point) Apply(marks.Edit(point.Frame,name.Text),point.Frame,"Bookmark renamed.");});
        remove=Btn("Remove",()=>{if(Selected() is { } point) Apply(marks.Edit(point.Frame,null),-1,"Bookmark removed.");});
        add=Btn("Add bookmark",()=>Apply(marks.SaveAt(frame,name.Text),frame,"Bookmark saved."),primary:true);
        back=Btn("Back 10 s",()=>{Seek(frame-10L*Track.Rate);Update();});
        ahead=Btn("Forward 10 s",()=>{Seek(frame+10L*Track.Rate);Update();});
        void Update()
        {
            var selected=Selected();
            var valid=!string.IsNullOrWhiteSpace(name.Text);
            jump.IsEnabled=remove.IsEnabled=selected!=null;
            rename.IsEnabled=selected!=null && valid && name.Text.Trim()!=selected.Name;
            add.IsEnabled=valid && marks.Points.Length<ReadingMarks.Capacity && frame<marks.Frames &&
                !marks.Points.Any(p=>p.Frame==frame);
            back.IsEnabled=frame>0;
            ahead.IsEnabled=frame+10L*Track.Rate<marks.Frames;
        }
        void Populate(long select)
        {
            list.ItemsSource=marks.Points.Select(p=>p.Display).ToArray();
            list.PlaceholderText=marks.Points.Length==0?"No bookmarks yet":"Select a bookmark";
            list.IsEnabled=marks.Points.Length>0;
            list.SelectedIndex=Array.FindIndex(marks.Points,p=>p.Frame==select);
            name.Text=Selected()?.Name??"";
            Update();
        }
        void Apply(ReadingMarks next,long select,string message)
        {
            Check();
            next.Store(db,marks);
            marks=next;
            Populate(select);
            notice.Text=message;
        }
        list.SelectionChanged+=(_,_)=>{name.Text=Selected()?.Name??"";Update();};
        name.TextChanged+=(_,_)=>Update();
        Populate(frame);
        position.Text="Position   "+SignatureSession.PlaybackTime((double)frame/Track.Rate);
        var title=Label(take.Title,16,true);
        title.MaxLines=1;
        title.TextTrimming=TextTrimming.CharacterEllipsis;
        ToolTipService.SetToolTip(title,take.Title);
        var controls=marks.Points.Length==0
            ? Col(title,position,Row(back,ahead),name,Row(add,rename),list,Row(jump,remove),notice)
            : Col(title,list,Row(jump,remove),position,Row(back,ahead),name,Row(add,rename),notice);
        dialog.Content=new ScrollViewer {MaxHeight=Math.Max(110,Math.Min(430,Root.ActualHeight-220)),
            VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Content=controls};
        await ShowDialog(dialog);
    }
}
