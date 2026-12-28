using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.EntityFrameworkCore;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    Action? refreshSpeechTools,refreshTakeSelection;

    async Task ChooseNarrator()
    {
        if(active!=null || profile!=null || composing) return;
        var language=LibraryScriptLanguage();
        var choices=LocalVoice.Catalog.Where(x=>x.Installed(Has) && (x.Id is not ("bn" or "auto") || Noncommercial))
            .OrderByDescending(x=>x.Accepts(language)).ThenByDescending(x=>db.Get("star-"+x.Id)=="yes")
            .ThenByDescending(x=>x.Id==vm.Voice).ToArray();
        if(choices.Length==0){Go("AI models");return;}
        var query=SearchField("Search installed voices","");
        var filter=CompactChoice("Narrator filter",["All voices","For this script","Favorites","Bengali","English","Mixed"],0);
        var rows=Col();
        var dialog=new ContentDialog{Title="Choose a voice",CloseButtonText="Cancel",XamlRoot=Root.XamlRoot,RequestedTheme=Root.RequestedTheme};
        LocalVoice? selected=null;
        var revision=viewRevision;
        var saved=Narrations.Where(x=>x.Kind=="speech").Select(x=>x.Voice).Distinct().ToHashSet();
        void Show()
        {
            rows.Children.Clear();
            foreach(var v in choices)
            {
                if(!(v.Title+" "+v.Language+" "+v.Model).Contains(query.Text.Trim(),StringComparison.OrdinalIgnoreCase))continue;
                if(filter.SelectedIndex switch {1=>!v.Accepts(language),2=>db.Get("star-"+v.Id)!="yes",
                    3=>!v.Accepts(ScriptLanguage.Bengali),4=>!v.Accepts(ScriptLanguage.English),5=>v.Language!="Mixed",_=>false})continue;
                var use=Btn("Choose "+v.Title,()=>{selected=v;dialog.Hide();});
                use.Style=Design("QuietCommand");
                use.HorizontalAlignment=HorizontalAlignment.Stretch;
                use.HorizontalContentAlignment=HorizontalAlignment.Stretch;
                var info=Col(Label(v.Title,15,true),Label(v.Language+(v.Id==vm.Voice?"  ·  Selected":
                    language!=ScriptLanguage.Empty && v.Accepts(language)?"  ·  Matches script":""),13,false,true));
                info.Spacing=2;
                var face=VoiceMark(v);
                var entry=Columns(face,info,new(1,GridUnitType.Star),12);
                entry.ColumnDefinitions[0].Width=GridLength.Auto;
                use.Content=entry;
                var playSample=Quiet("",()=>Safe(()=>Audition(v.Id)),"\uE768","Preview "+v.Title);
                playSample.IsEnabled=saved.Contains(v.Id) || Demo(v.Id)!=null;
                rows.Children.Add(Columns(use,playSample,GridLength.Auto,6));
            }
            if(rows.Children.Count==0)rows.Children.Add(Label("No matching voices. Try a different filter.",14,false,true));
        }
        query.TextChanged+=(_,_)=>Show();
        filter.SelectionChanged+=(_,_)=>Show();
        Show();
        dialog.Content=Col(query,filter,new ScrollViewer {Content=rows,MaxHeight=Math.Clamp(Root.ActualHeight-340,100,370),
            HorizontalContentAlignment=HorizontalAlignment.Stretch});
        try {await ShowDialog(dialog);}
        finally {StopAudition();}
        if(selected!=null && revision==viewRevision && profile==null && active==null)UseOriginalVoice(selected);
    }

    // The editor shows original takes belonging to this project only. The full
    // cross-project history and the protected preview surface stay separate.
    (StackPanel Tabs,StackPanel Versions,Action Refresh) SpeechTools(StackPanel controls)
    {
        var search=SearchField("Search project takes","");
        var voices=CompactChoice("History voice",["All voices"],0);
        var dates=CompactChoice("History date",["Any time","Today","7 days","30 days"],0);
        var list=Col();
        var history=Col(search,voices,dates,
            new ScrollViewer{Content=list,MaxHeight=342,HorizontalContentAlignment=HorizontalAlignment.Stretch},
            Quiet("Full history",()=>Go("Generation history"),"\uE72A"));
        history.Visibility=Visibility.Collapsed;
        list.Spacing=5;
        var versions=Col();
        versions.Visibility=Visibility.Collapsed;
        versions.Spacing=4;
        string? last=null;
        Item[] items=[];
        string[] ids=[];
        bool binding=false;
        var handles=new List<(Item Take,Button Select,TextBlock Indicator)>();
        int revision=viewRevision;
        void Selected()
        {
            foreach(var (take,button,indicator) in handles)
            {
                bool choose=current?.Id==take.Id;
                indicator.Text=choose?"Selected":"";
                button.Style=Design(choose?"SelectedTab":"Command");
                button.HorizontalContentAlignment=HorizontalAlignment.Stretch;
                button.HorizontalAlignment=HorizontalAlignment.Stretch;
                AutomationProperties.SetItemStatus(button,choose?"Selected":"");
            }
        }
        Button TakeButton(Item take,string? version=null)
        {
            var voice=LocalVoice.Get(take.Voice)?.Title??take.Voice;
            var title=Label(version==null?take.Script.ReplaceLineEndings(" "):version+"  ·  "+voice,14,true);
            title.MaxLines=1;
            title.TextTrimming=TextTrimming.CharacterEllipsis;
            var indicator=Accent("",12);
            var info=Label((version==null?voice+"   ·   ":"")+take.Created.ToLocalTime().ToString("dd MMM  HH:mm:ss"),12,false,true);
            info.MaxLines=1;
            info.TextTrimming=TextTrimming.CharacterEllipsis;
            var body=Col(Columns(title,indicator,GridLength.Auto,4),info);
            if(version!=null)
            {
                var meter=new Grid {Height=21};
                body.Children.Insert(1,meter);
                var expected=db.Get(AudioRecovery.Key(take));
                CancellationTokenSource? reading=null;
                meter.Unloaded+=(_,_)=>reading?.Cancel();
                meter.Loaded+=async (_,_)=>{
                    if(meter.Children.Count!=0 || revision!=viewRevision || profile!=null)return;
                    using var stop=new CancellationTokenSource();
                    reading=stop;
                    try
                    {
                        var path=take.FileName;
                        if(!File.Exists(path) || new FileInfo(path).Length>16*1024*1024)
                        {meter.Visibility=Visibility.Collapsed;return;}
                        var scan=current?.Id==take.Id && analysis!=null ? analysis :
                            await Task.Run(()=>Media.Scan(path,stop.Token),stop.Token);
                        if(stop.IsCancellationRequested || revision!=viewRevision || profile!=null)return;
                        if(expected.Length>0 && expected!=scan.PcmHash){meter.Visibility=Visibility.Collapsed;return;}
                        var peaks=scan.peaks.Chunk(2).Select(x=>x.Max()).ToArray();
                        meter.Children.Add(new Viewbox{Child=SignalBars(peaks,21,280),Stretch=Stretch.Fill,IsHitTestVisible=false});
                        info.Text=SignatureSession.PlaybackTime(scan.seconds)+"    ·    "+take.Created.ToLocalTime().ToString("dd MMM  HH:mm:ss");
                    }
                    catch(OperationCanceledException) when(stop.IsCancellationRequested) {}
                    catch(Exception ex) when(ex is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or FormatException or OverflowException or NotSupportedException)
                    {meter.Visibility=Visibility.Collapsed;}
                    finally {if(reading==stop)reading=null;}
                };
            }
            body.Spacing=2;
            var play=Btn(version==null?"Play project take "+take.Id:"Play "+version,()=>Safe(async ()=>{
                if(revision!=viewRevision || profile!=null || active!=null ||
                    Documents.Read(Documents.Active)?.Takes.Contains(take.Id)!=true || db.Items.Find(take.Id)==null)
                    throw new IOException("Reopen the original project before selecting a take.");
                StopAudition();
                await PlayItem(take);
                Selected();
            }));
            var icon=new FontIcon{Glyph="\uE768",FontSize=14};
            var cell=Columns(icon,body,new(1,GridUnitType.Star),10);
            cell.ColumnDefinitions[0].Width=GridLength.Auto;
            play.Content=cell;
            play.Padding=new(11,9,11,9);
            play.IsEnabled=File.Exists(take.FileName);
            ToolTipService.SetToolTip(play,play.IsEnabled?"Select for export and play or pause  ·  "+voice:"Recording missing");
            AutomationProperties.SetHelpText(play,voice+" · "+info.Text);
            handles.Add((take,play,indicator));
            return play;
        }
        void DrawList()
        {
            if(binding)return;
            handles.RemoveAll(h=>h.Select.Parent==list);
            list.Children.Clear();
            if(profile!=null)
            {
                list.Children.Add(Label("Preview private takes in the active session.",14,false,true));
                return;
            }
            var day=DateTime.Today;
            var after=dates.SelectedIndex switch {1=>day,2=>day.AddDays(-6),3=>day.AddDays(-29),_=>DateTime.MinValue};
            var id=voices.SelectedIndex-1;
            var filter=search.Text.Trim();
            var matched=items.Where(x=>(id<0 || id<ids.Length && x.Voice==ids[id]) && x.Created.ToLocalTime()>=after &&
                (x.Title.Contains(filter,StringComparison.OrdinalIgnoreCase)||x.Script.Contains(filter,StringComparison.OrdinalIgnoreCase))).ToArray();
            foreach(var take in matched.Take(50))list.Children.Add(TakeButton(take));
            if(matched.Length==0)list.Children.Add(Label(items.Length==0?"Generate speech to start this project’s history.":"No matching takes.",14,false,true));
            else if(matched.Length>50)list.Children.Add(Label("Showing 50 matches. Narrow your search.",13,false,true));
            Selected();
        }
        search.TextChanged+=(_,_)=>DrawList();
        dates.SelectionChanged+=(_,_)=>DrawList();
        voices.SelectionChanged+=(_,_)=>DrawList();
        void Refresh()
        {
            if(revision!=viewRevision)return;
            var project=profile==null ? Documents.Read(Documents.Active) : null;
            var key=project?.Id+"|"+project?.Takes.Length+"|"+project?.Takes.LastOrDefault()+"|"+profile;
            if(key==last){Selected();return;}
            last=key;
            handles.Clear();
            versions.Children.Clear();
            var keys=project?.Takes.TakeLast(100).ToArray()??[];
            items=keys.Length==0?[]:Narrations.Where(t=>t.Kind=="speech" && keys.Contains(t.Id)).ToArray();
            binding=true;
            ids=items.Select(i=>i.Voice).Distinct().ToArray();
            voices.ItemsSource=new[]{"All voices"}.Concat(ids.Select(i=>LocalVoice.Get(i)?.Title??i)).ToArray();
            voices.SelectedIndex=0;
            binding=false;
            if(project!=null)
            {
                var saved=TakePair.Load(db,project);
                var recent=items.Where(x=>x.Script.ReplaceLineEndings()==project.Script.ReplaceLineEndings()).Take(2).Reverse().ToArray();
                if(saved!=null && db.Items.Find(saved.A) is { } a && db.Items.Find(saved.B) is { } b)
                    recent=[a,b];
                if(recent.Length==2)
                    versions.Children.Add(Pair(TakeButton(recent[0],"Take A"),TakeButton(recent[1],"Take B"),true,460));
            }
            if(history.Visibility==Visibility.Visible)DrawList();
            Selected();
        }
        var tabs=Sections(["Settings","History"],0,index=>{
            controls.Visibility=DisplayIf(index==0);
            history.Visibility=DisplayIf(index==1);
            if(index==1){Refresh();DrawList();}
        });
        var section=Col(tabs,controls,history);
        section.Spacing=10;
        refreshTakeSelection=Selected;
        return (section,versions,Refresh);
    }
}
