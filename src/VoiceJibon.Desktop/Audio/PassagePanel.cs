using Microsoft.UI.Xaml.Controls;
using NAudio.Wave;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    void PassagePanel(StackPanel panel,Item item,Item[] library,NumberBox start,NumberBox end,Media.ScanResult scan,
        string? preferred=null)
    {
        if(item.Kind!="speech" || Documents.Read(Documents.Active) is not { } project ||
            !project.Takes.Contains(item.Id) || project.Options.Profile!=null) return;
        var full=item.Script==project.Script;
        var choices=library.Where(other=>full?PassageInsert.Eligible(project,item,other):
            PassageInsert.Eligible(project,other,item)).ToArray();
        if(choices.Length==0) return;
        static string Describe(Item take,int index)
        {
            var text=take.Script;
            if(text.Length>72) text=text[..(char.IsHighSurrogate(text[71])?71:72)]+"…";
            return $"{index+1}   ·   {take.Created.ToLocalTime():G}   ·   {text.ReplaceLineEndings(" ")}";
        }
        var picker=Choice(full?"Passage take":"Full reading",
            choices.Select(Describe).ToArray(),
            Math.Max(0,Array.FindIndex(choices,c=>c.Id==preferred)));
        if(!full)
        {
            panel.Children.Add(Col(picker,Btn("Open full reading",()=>Safe(async ()=>{
                if(current?.Id!=item.Id || Documents.Active!=project.Id || active!=null || picker.SelectedIndex<0)
                    throw new IOException("Select a full reading in the current project.");
                var source=choices[picker.SelectedIndex];
                await Preview(source);
                if(current?.Id==source.Id && page=="Studio" && Documents.Active==project.Id)
                {
                    preferredPassage=item.Id;
                    try { Go("Studio"); }
                    finally { preferredPassage=null; }
                }
            }))));
            return;
        }

        var blend=new CheckBox{Content="Blend edges (5 ms)",IsChecked=true};
        var timing=Label("",13,false,true);
        var save=Btn("Replace passage",()=>Safe(async ()=>{
            var a=start.Value;
            var b=end.Value;
            int choice=picker.SelectedIndex;
            if(choice<0 || Documents.Active!=project.Id) throw new IOException("Choose a passage in this project.");
            bool soften=blend.IsChecked==true;
            await SaveSelection(item,a,b,scan.PcmHash,()=>current?.Id==item.Id && start.Value==a &&
                end.Value==b && picker.SelectedIndex==choice && blend.IsChecked==soften,take:choices[choice],blend:soften);
        }));
        long length=0;
        void Update()
        {
            save.IsEnabled=false;
            if(length==0) { timing.Text="This take is unavailable. Check the saved recording.";return; }
            long total=Track.Frames(scan.seconds);
            string info=$"Take {length/(double)Track.Rate:0.000} s";
            try
            {
                var (a,b)=AudioCrop.Bounds(total,start.Value,end.Value);
                var gap=b-a-length;
                if(b-a<total && gap>=0)
                {
                    timing.Text=info+(gap==0?" · Exact fit":$" · Add {gap/(double)Track.Rate:0.000} s of silence after the take");
                    save.IsEnabled=true;
                    return;
                }
                if(gap<0) { timing.Text=info+" · Extend the selection to fit the take.";return; }
            }
            catch(IOException) { }
            timing.Text=info+" · Select the passage using Start and End above.";
        }
        void Measure()
        {
            length=0;
            if(picker.SelectedIndex>=0)
            {
                var take=choices[picker.SelectedIndex];
                try
                {
                    using var reader=new WaveFileReader(take.FileName);
                    if(AudioCrop.Compatible(reader) && db.Get(AudioRecovery.Key(take)).Length==64)
                        length=reader.Length/2;
                }
                catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or FormatException or
                    InvalidDataException or ArgumentException or OverflowException or NotSupportedException) { }
            }
            Update();
        }
        picker.SelectionChanged+=(_,_)=>Measure();
        start.ValueChanged+=(_,_)=>Update();
        end.ValueChanged+=(_,_)=>Update();
        Measure();
        panel.Children.Add(Inspector("Replace a passage",Col(picker,timing,blend,save,
            Label("Saves a new version. The rest of the recording stays in time.",13,false,true)),preferred!=null));
    }

    string? preferredPassage;
}
