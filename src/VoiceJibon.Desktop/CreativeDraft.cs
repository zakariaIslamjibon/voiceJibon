using Microsoft.EntityFrameworkCore;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using System.Text.Json;
using Windows.ApplicationModel.DataTransfer;
using Windows.Media.Core;
using Windows.Storage;
using Windows.Storage.Pickers;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    // Session-only settings intentionally reuse the original Quickstart note keys.
    // References, local paths and media bytes never enter the exported brief.
    sealed record CreativeVersion(DateTime Time, Dictionary<string,string> Fields);
    readonly Dictionary<string,List<CreativeVersion>> creativeHistory = [];
    readonly Dictionary<string,StorageFile> creativeFiles = new();
    readonly Dictionary<string,string> creativeRecordings = new();

    sealed class CreativeDraft(MainWindow window, string key)
    {
        readonly Dictionary<string, Func<string>> fields = new();
        readonly Dictionary<string,string> sharedKeys = new();
        public TextBox Write(string label, string hint, bool longForm=false, string? sourceKey=null)
        {
            if(sourceKey!=null)sharedKeys[label]=sourceKey;
            var editor = window.Notes(sourceKey ?? key, label, hint, longForm);
            fields[label] = () => editor.Text;
            return editor;
        }

        public ComboBox Pick(string label, params string[] items)
        {
            var choice = window.PreferenceChoice(key, label, items);
            fields[label] = () => choice.SelectedItem as string ?? "";
            return choice;
        }

        public NumberBox Number(string title, int start, int minimum, int maximum)
        {
            var last = window.plans.Get(key,title);
            var field = new NumberBox { Header=title, Minimum=minimum, Maximum=maximum,
                Value=int.TryParse(last,out var n) ? Math.Clamp(n,minimum,maximum) : start,
                SpinButtonPlacementMode=NumberBoxSpinButtonPlacementMode.Compact };
            AutomationProperties.SetName(field,title);
            string Read() => double.IsFinite(field.Value) ? ((int)field.Value).ToString() : "";
            fields[title] = Read;
            field.ValueChanged += (_,_) =>
            {
                if (!double.IsFinite(field.Value)) field.Value=start;
                if (field.Value!=Math.Truncate(field.Value)) field.Value=Math.Truncate(field.Value);
                window.plans.Set(key,title,Read());
            };
            return field;
        }

        public void Header(string title)
        {
            var currentRoute=window.page;
            if (!window.creativeHistory.TryGetValue(key,out var history))
                window.creativeHistory[key] = history = new();
            Dictionary<string,string> Snapshot()=>fields.ToDictionary(k=>k.Key,v=>v.Value());
            var restore = new MenuFlyout();
            var versions = window.Quiet("Versions",()=>{},"\uE81C");
            versions.Flyout = restore;
            void Refresh()
            {
                restore.Items.Clear();
                if(history.Count==0)restore.Items.Add(new MenuFlyoutItem{Text="No versions in this session",IsEnabled=false});
                foreach(var (entry,index) in history.Select((v,i)=>(v,i)).Reverse())
                {
                    var item=new MenuFlyoutItem { Text=$"Restore version {index+1}   ·   {entry.Time:HH:mm:ss}" };
                    item.Click+=(_,_)=>window.Safe(async ()=>
                    {
                        if (!await window.Confirm("Restore this version?", "Replace current text and settings. Media references stay in place.", "Restore", destructive:true)) return;
                        if(window.page!=currentRoute)return;
                        foreach(var pair in entry.Fields) window.plans.Set(sharedKeys.GetValueOrDefault(pair.Key,key),pair.Key,pair.Value);
                        window.Go(currentRoute);
                    });
                    restore.Items.Add(item);
                }
            }
            Refresh();
            var save=window.Btn("Keep version",()=>
            {
                if(history.Count>=20){window.Say("This session has 20 versions. Export a brief to keep a copy.",true);return;}
                history.Add(new(DateTime.Now,Snapshot()));
                Refresh();
                window.Say($"Version {history.Count} kept until you close the app. Only text and settings are included.");
            });
            var export=window.Btn("Export brief",()=>window.Safe(async ()=>
            {
                var payload=JsonSerializer.Serialize(new { Workspace=title, Fields=Snapshot() },new JsonSerializerOptions{WriteIndented=true});
                var file=await window.SaveAs("voiceJibon-"+title,"json");
                if(file==null)return;
                await DeveloperFiles.Save(file,payload);
                window.Say("Brief saved. Only text and settings were exported.");
            }),"\uE74E",key!="Music");
            ToolTipService.SetToolTip(export,"Save readable JSON text and settings without media files");
            var heading=window.Heading(title);
            var actions=Row(save,versions,export);
            ToolTipService.SetToolTip(save,"Keep text and settings until you close this window");
            window.Add(window.Pair(heading,actions,stackBelow:Token("HeaderBreakpoint")));
        }

        public UIElement Boundary(string action,string reason)
        {
            var disabled=window.Btn(action,()=>{});
            disabled.IsEnabled=false;
            AutomationProperties.SetHelpText(disabled,reason);
            var note=Col(window.Label(reason,14,true),window.Label(SessionNote,13,false,true));
            note.Spacing=Token("SpaceTiny");
            return window.Pair(note,disabled);
        }
    }

    FrameworkElement CreativeAudio(string id,string label)
    {
        var clips=db.Items.AsNoTracking().Where(i=>i.Kind!="reference").OrderByDescending(i=>i.Created).AsEnumerable()
            .Where(i=>i.PrivatePath==null && Guid.TryParseExact(i.Id,"N",out _) && File.Exists(i.FileName)).ToArray();
        int which=Array.FindIndex(clips,c=>c.Id==creativeRecordings.GetValueOrDefault(id));
        var list=Choice(label,["No recording",..clips.Select(c=>$"{c.Title}   ·   {Modified(c.Created)}")],which+1);
        var play=Quiet("",()=>Safe(async ()=>
        {
            if(list.SelectedIndex>0)await PlayItem(clips[list.SelectedIndex-1]);
        }),"\uE768","Play or pause "+label.ToLowerInvariant());
        play.IsEnabled=which>=0;
        list.SelectionChanged+=(_,_)=>{
            play.IsEnabled=list.SelectedIndex>0;
            if(list.SelectedIndex>0)creativeRecordings[id]=clips[list.SelectedIndex-1].Id;
            else creativeRecordings.Remove(id);
        };
        play.VerticalAlignment=VerticalAlignment.Bottom;
        return Columns(list,play,GridLength.Auto);
    }

    FrameworkElement CreativeReference(string key, string label, params string[] extensions)
    {
        var area=new Grid { Height=224, AllowDrop=true };
        var preview=new Border {Style=Design("Workbench"),Child=area};
        var detail=Label("",13,false,true);
        var owner=page;
        int generation=0;
        var clear=Quiet("",()=>{creativeFiles.Remove(key);Go(owner);}, "\uE711","Remove "+label.ToLowerInvariant());
        clear.IsEnabled=creativeFiles.ContainsKey(key);
        bool CanUse(StorageFile file)=>extensions.Contains(file.FileType,StringComparer.OrdinalIgnoreCase);
        bool StillHere(int version)=>generation==version && page==owner && area.IsLoaded;

        void Empty()
        {
            var icon=new FontIcon {Glyph="\uE8B9",FontSize=28};
            var prompt=Label("Drop "+label.ToLowerInvariant()+" here",16,true);
            prompt.TextAlignment=TextAlignment.Center;
            var types=Label(string.Join("   ",extensions).Replace(".","").ToUpperInvariant(),13,false,true);
            types.TextAlignment=TextAlignment.Center;
            var stack=Col(icon,prompt,types);
            stack.VerticalAlignment=VerticalAlignment.Center;
            area.Children.Add(stack);
            detail.Text="Reference only. The file stays on this PC.";
        }

        async Task Attach(StorageFile file)
        {
            if(!CanUse(file)){Say("Choose a supported reference file.",true);return;}
            if(string.IsNullOrWhiteSpace(file.Path) || Path.GetFullPath(file.Path).StartsWith(
                AudioStage.Root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
            {
                Say("Choose a local file outside private recording storage.",true);
                return;
            }
            if(page!=owner || !area.IsLoaded)return;
            int version=++generation;
            try
            {
                FrameworkElement content;
                if(file.FileType.ToLowerInvariant() is ".png" or ".jpg" or ".jpeg" or ".bmp")
                {
                    var source=new BitmapImage {DecodePixelHeight=640};
                    using var stream=await file.OpenReadAsync();
                    await source.SetSourceAsync(stream);
                    content=new Image {Source=source,Stretch=Stretch.Uniform};
                }
                else if(file.FileType.ToLowerInvariant() is ".mp4" or ".mov" or ".mkv" or ".webm")
                {
                    var player=new MediaPlayerElement {AreTransportControlsEnabled=true,AutoPlay=false};
                    var transport=new Windows.Media.Playback.MediaPlayer {AutoPlay=false};
                    var source=MediaSource.CreateFromStorageFile(file);
                    transport.MediaFailed+=(_,_)=>DispatcherQueue.TryEnqueue(()=>
                    {
                        if(StillHere(version)) detail.Text="Preview unavailable. Try a supported local MP4 file.";
                    });
                    player.SetMediaPlayer(transport);
                    FollowPicture(transport);
                    player.Unloaded+=(_,_)=>{picturePlayers.Remove(transport);transport.Pause();player.SetMediaPlayer(null);transport.Dispose();source.Dispose();};
                    transport.Source=source;
                    content=player;
                }
                else
                {
                    var size=(await file.GetBasicPropertiesAsync()).Size;
                    content=Col(SectionTitle(file.Name),Label($"{size:N0} bytes   ·   Attached for planning only"));
                    content.VerticalAlignment=VerticalAlignment.Center;
                }
                if(!StillHere(version))return;
                creativeFiles[key]=file;
                clear.IsEnabled=true;
                AutomationProperties.SetName(content,label+" · "+file.Name);
                area.Children.Clear();
                area.Children.Add(content);
                detail.Text="Reference   ·   "+file.Name;
            }
            catch (Exception)
            {
                if (StillHere(version)) Say("This reference could not be opened. Check access and choose another file.",true);
            }
        }

        Empty();
        area.Loaded+=(_,_)=>{if(creativeFiles.TryGetValue(key,out var file))Safe(()=>Attach(file));};
        area.Unloaded+=(_,_)=>generation++;
        area.DragOver+=(_,e)=>{if(e.DataView.Contains(StandardDataFormats.StorageItems))
        {e.AcceptedOperation=DataPackageOperation.Copy;e.Handled=true;}};
        area.Drop+=async (_,e)=>
        {
            if(!e.DataView.Contains(StandardDataFormats.StorageItems))return;
            e.Handled=true;
            var deferral=e.GetDeferral();
            try
            {
                var files=await e.DataView.GetStorageItemsAsync();
                if(files.Count==1 && files[0] is StorageFile file)await Attach(file);
                else Say("Drop one reference file at a time.",true);
            }
            catch(Exception ex){Report(ex);}
            finally {deferral.Complete();}
        };
        var choose=Btn("Browse",()=>Safe(async ()=>{
            var picker=new FileOpenPicker();
            WinRT.Interop.InitializeWithWindow.Initialize(picker,WinRT.Interop.WindowNative.GetWindowHandle(this));
            foreach(var ext in extensions)picker.FileTypeFilter.Add(ext);
            if(await picker.PickSingleFileAsync() is { } file)await Attach(file);
        }),"\uE8E5");
        AutomationProperties.SetName(choose,"Choose "+label.ToLowerInvariant());
        return Col(Pair(SectionTitle(label),Row(choose,clear)),preview,detail);
    }
}
