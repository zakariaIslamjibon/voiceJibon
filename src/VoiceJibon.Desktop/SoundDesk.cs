using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    const string SoundPage="Sound effects";
    SoundPatch patch=new();
    string effectSearch="",effectId="";

    async Task RenderSound(SoundPatch settings)
    {
        settings.Validate();
        if(active!=null)throw new IOException("Wait for the current job.");
        using var stop=new CancellationTokenSource();
        active=stop;
        Job.Visibility=Visibility.Visible;
        Stage.Text="Creating sound";
        Progress.IsIndeterminate=true;
        var item=new Item{Title=SoundPatch.Names[settings.Preset]+" · "+settings.Seed,Kind="effect",Voice="Procedural"};
        try
        {
            await Task.Run(()=>settings.Render(item.FileName,stop.Token));
            var data=new Preference("sound-patch/"+item.Id,JsonSerializer.Serialize(settings));
            try
            {
                stop.Token.ThrowIfCancellationRequested();
                db.Items.Add(item);db.Preferences.Add(data);db.SaveChanges();
            }
            catch
            {
                db.Entry(item).State=EntityState.Detached;
                db.Entry(data).State=EntityState.Detached;
                File.Delete(item.FileName);
                throw;
            }
            patch=settings;effectSearch="";effectId=item.Id;
            if(page==SoundPage)
            {
                await Preview(item);
                if(page==SoundPage)Go(SoundPage);
            }
        }
        finally {active=null;Job.Visibility=Visibility.Collapsed;Progress.IsIndeterminate=false;}
    }

    void SoundDesk()
    {
        Add(Pair(Heading(SoundPage),Row(Btn("Import effect",()=>Safe(()=>Import(false,effect:true))),Btn("Timeline",()=>Go("Timeline")))));
        var preset=Choice("Sound",SoundPatch.Names,patch.Preset);
        var length=Number("Duration (s)",patch.Duration,.25,30);
        var seed=Number("Variation",patch.Seed,1,999999);
        seed.SmallChange=1;
        var loop=new CheckBox{Content="Blend loop boundary",IsChecked=patch.Loop,IsEnabled=patch.Preset<3};
        preset.SelectionChanged+=(_,_)=>{loop.IsEnabled=preset.SelectedIndex<3;if(!loop.IsEnabled)loop.IsChecked=false;};
        var random=Btn("New variation",()=>seed.Value=Random.Shared.Next(1,1000000));
        var render=Btn("Create sound",()=>Safe(async ()=>
        {
            if(!double.IsFinite(seed.Value) || seed.Value!=Math.Truncate(seed.Value))
                throw new IOException("Enter a whole variation number from 1 to 999999.");
            await RenderSound(new(preset.SelectedIndex,length.Value,(int)seed.Value,loop.IsChecked==true));
        }),"\uE710",true);
        Add(SectionHint("Sound generator","Create a new local WAV with filters, noise and tones. Choose rain, wind or shore wash to blend the loop boundary."),
            Pair(preset,length,true),Pair(Pair(seed,random),loop),Row(render,Btn("Sound brief",()=>Go("Sound effects brief"))),
            Inspector("Prompt and sound direction",Col(
                Notes("Sound effects brief","Describe the sound","Environment, motion and texture",true),
                Label("Local synthesis uses the preset and variation above. Text-to-sound generation requires a separate model. "+SessionNote,muted:true))),Rule());
        var tags=db.Preferences.AsNoTracking().Where(x=>x.Key.StartsWith("media-type/")).ToDictionary(x=>x.Key,x=>x.Value);
        var library=db.Items.Where(x=>x.Kind!="reference").OrderByDescending(x=>x.Created).ToArray()
            .Where(i=>i.PrivatePath==null && tags.GetValueOrDefault("media-type/"+i.Id,ClipType(i))==SoundPage).ToArray();
        Add(Pair(Label("Effects library",19,true),Btn("Asset library",()=>Go("Asset library"))));
        if(library.Length==0)
        {
            Add(Label("Create or import your first effect. Audio tagged as Sound effects in Asset library also appears here.",14,false,true));
            return;
        }
        var filter=new TextBox{Header="Search effects",Text=effectSearch,PlaceholderText="Filter by name",MaxLength=100};
        var panel=Col();
        void Show()
        {
            panel.Children.Clear();
            var rows=library.Where(x=>x.Title.Contains(effectSearch.Trim(),StringComparison.OrdinalIgnoreCase)).ToArray();
            if(rows.Length==0){panel.Children.Add(Label("No matching effects."));return;}
            int pick=Array.FindIndex(rows,i=>i.Id==effectId);
            var choose=Choice("Saved audio",rows.Select(i=>$"{i.Title}   ·   {Modified(i.Created)}").ToArray(),Math.Max(0,pick));
            var controls=Col();
            void Update()
            {
                if(choose.SelectedIndex<0)return;
                var item=rows[choose.SelectedIndex];effectId=item.Id;
                controls.Children.Clear();
                if(!File.Exists(item.FileName)){controls.Children.Add(Label("Open Asset library to recover the missing file."));return;}
                if(db.Get("sound-patch/"+item.Id) is {Length:>0} json)
                {
                    var saved=JsonSerializer.Deserialize<SoundPatch>(json)!;
                    saved.Validate();
                    controls.Children.Add(Pair(Label($"{SoundPatch.Names[saved.Preset]}   ·   {saved.Duration:0.###} s   ·   Variation {saved.Seed}"+(saved.Loop?"   ·   Loop":""),14),
                        Btn("Reuse settings",()=>Safe(async ()=>{await UseAsset(item);if(page==SoundPage && current?.Id==item.Id){patch=saved;Go(SoundPage);}}))));
                }
                controls.Children.Add(Row(Star("star-audio/"+item.Id,item.Title,Update),Btn("Play or pause",()=>Safe(()=>PlayItem(item))),
                    Btn("Edit",()=>Safe(async ()=>{await UseAsset(item);if(current?.Id==item.Id)Go("Studio");})),
                    Btn("Open in Timeline",()=>Safe(async ()=>{await UseAsset(item);if(current?.Id==item.Id)Go("Timeline");})),
                    Btn("Export",()=>Safe(()=>ExportAsset(item))),Btn("Rename",()=>Safe(()=>RenameLocal(item)))));
            }
            choose.SelectionChanged+=(_,_)=>{
                Update();
                if(choose.IsLoaded && choose.SelectedIndex>=0)
                {
                    var selected=rows[choose.SelectedIndex];
                    if(File.Exists(selected.FileName))Safe(()=>UseAsset(selected));
                }
            };
            Update();
            panel.Children.Add(choose);panel.Children.Add(controls);
        }
        filter.TextChanged+=(_,_)=>{effectSearch=filter.Text;Show();};
        Show();Add(filter,panel);
    }
}
