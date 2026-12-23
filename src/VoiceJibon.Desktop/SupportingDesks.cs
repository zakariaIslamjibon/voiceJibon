using Microsoft.EntityFrameworkCore;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Automation;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    void ContrastDesk()
    {
        var activeContrast = new Windows.UI.ViewManagement.AccessibilitySettings().HighContrast;
        var sample = Notes(page,"Sample text","Type a name in any language");
        var readback = Label("Your Voice. Your Freedom.", 21);
        readback.IsTextSelectionEnabled = true;
        var size = Choice("Text size in this sample",["Standard","125%","150%","175%","200%"]);
        size.SelectionChanged += (_,_) => readback.FontSize = 21 * (1 + .25 * size.SelectedIndex);
        void Update() => readback.Text = sample.Text.Length > 0 ? sample.Text : "Your Voice. Your Freedom.";
        sample.TextChanged += (_,_) => Update(); Update();
        var mutedControl = Btn("Unavailable",()=>{});
        mutedControl.IsEnabled = false;
        var error = Label("Error example · Choose an input to continue.");
        error.Style = Design("BlockedText");
        var warning = Label("Warning example · Review the selected voice.");
        warning.Style = Design("AttentionText");
        Add(Pair(Heading(page),Btn("Appearance",()=>Go("Settings"))),
            Split(Col(SectionTitle("Reading sample"),Card(Col(readback,Rule(),Label("Secondary text and playback details",muted:true),
                Accent("Selected · Local workspace"),warning,error)),sample,size),
            Col(SectionTitle("Windows display"),
                Label(activeContrast ? "A Windows contrast theme is active." : $"Contrast themes are off. Current appearance is {Root.ActualTheme.ToString().ToLowerInvariant()}."),
                Label($"Display scale   ·   {Root.XamlRoot.RasterizationScale:P0}"),
                Label("Use Tab and Shift + Tab to compare focus outlines. Disabled controls are skipped.",muted:true),
                Row(Btn("Focus sample",()=>sample.Focus(FocusState.Keyboard),primary:true),mutedControl),
                Btn("Windows contrast settings",()=>Safe(async()=>{
                    if (!await Windows.System.Launcher.LaunchUriAsync(new Uri("ms-settings:easeofaccess-highcontrast")))
                        Say("Open Accessibility in Windows Settings and choose Contrast themes.",true);
                }))),350));
    }

    readonly List<(string scene,string script)> documentary = [("Opening","")];
    int sceneIndex;
    void DocumentaryDesk()
    {
        const string key = "Documentary script";
        var name = Notes(key,"Production title","Give your documentary a name");
        var list = new ListView { MaxHeight = 300, SelectionMode=ListViewSelectionMode.Single };
        AutomationProperties.SetName(list,"Scenes in order");
        var scene = new TextBox { Header="Scene title", MaxLength=120 };
        var script = new TextBox { Header="Narration", TextWrapping=TextWrapping.Wrap, AcceptsReturn=true,
            PlaceholderText="Write the passage for this scene…", MinHeight=180, MaxHeight=380, FontSize=19 };
        var total = Label("",muted:true);
        var create = Btn("Create narration project",()=>Safe(async()=>{
            var text=string.Join("\n\n",documentary.Select(x=>x.script).Where(t=>!string.IsNullOrWhiteSpace(t)));
            if (string.IsNullOrWhiteSpace(text)) throw new IOException("Write a passage first.");
            if (await Confirm("Create a narration project?", "Copy the narration in scene order into a new script. Scene labels and production notes stay here.", "Create project"))
                await UseProject(ScriptProject.New(string.IsNullOrWhiteSpace(name.Text) ? "Documentary" : name.Text.Trim(), "Narration", text, vm.Voice));
        }),primary:true);
        bool restoring=false;
        void Move(int delta)
        {
            var other=sceneIndex+delta;
            if (other < 0 || other >= documentary.Count) return;
            (documentary[sceneIndex],documentary[other])=(documentary[other],documentary[sceneIndex]);
            sceneIndex=other; Go(key);
        }
        var up=Btn("Up",()=>Move(-1));
        var down=Btn("Down",()=>Move(1));
        var remove=Btn("Remove scene",()=>Safe(async()=>{
            if (documentary.Count < 2 || !await Confirm("Remove this scene?", "The scene and its narration will leave this outline.", "Remove", destructive:true)) return;
            documentary.RemoveAt(sceneIndex); sceneIndex=Math.Min(sceneIndex,documentary.Count-1); Go(key);
        }));
        void Count()
        {
            total.Text=$"{documentary.Count} scene{(documentary.Count==1?"":"s")}   ·   {documentary.Sum(x=>x.script.Length):N0} characters";
            create.IsEnabled=documentary.Any(x=>!string.IsNullOrWhiteSpace(x.script));
        }
        static string Title(int index,string value) => $"{index+1:00}    {(value.Length==0 ? "Untitled scene" : value)}";
        foreach(var (title,_) in documentary) list.Items.Add(new ListViewItem{Content=Title(list.Items.Count,title)});
        list.SelectionChanged+=(_,_)=>{
            if(list.SelectedIndex<0)return;
            restoring=true;sceneIndex=list.SelectedIndex;
            (scene.Text,script.Text)=documentary[sceneIndex];
            up.IsEnabled=sceneIndex>0;down.IsEnabled=sceneIndex<documentary.Count-1;
            remove.IsEnabled=documentary.Count>1;
            restoring=false; Count();
        };
        scene.TextChanging+=(_,_)=>{
            if(restoring)return;
            documentary[sceneIndex]=(scene.Text,script.Text);
            ((ListViewItem)list.Items[sceneIndex]).Content=Title(sceneIndex,scene.Text);
        };
        script.TextChanging+=(_,_)=>{if(!restoring){documentary[sceneIndex]=(scene.Text,script.Text);Count();}};
        list.SelectedIndex=sceneIndex;
        Add(Pair(Heading(key),create),Split(Col(name,scene,script,total,Label(SessionNote,muted:true)),
            Col(Pair(SectionTitle("Scene order"),Btn("Add scene",()=>{sceneIndex=documentary.Count;documentary.Add(("",""));Go(key);})),
                list,Row(up,down,remove),Notes(key,"Production notes","Archive references, music and cues",true)),330));
    }

    void EvidenceDesk(bool embed)
    {
        var key = embed ? "Embedded audio" : "Speech detection";
        var plan = Workspaces.Plans.Single(p=>p.Name==key);
        var sources=db.Items.AsNoTracking().Where(i=>i.Kind!="reference").OrderByDescending(i=>i.Created)
            .AsEnumerable().Where(i=>i.PrivatePath==null && File.Exists(i.FileName)).ToArray();
        var selected=Array.FindIndex(sources,i=>i.Id==(plans.Get(key,"selected") is {Length:>0} saved ? saved : current?.Id));
        var picker=Choice("Library recording",sources.Select(i=>i.Title).ToArray(),selected);
        picker.PlaceholderText=sources.Length==0?"Add a recording in Asset library":"Select a source";
        picker.IsEnabled=sources.Length>0;
        var title=Notes(key,plan.Field,plan.Hint);
        var notes=Notes(key,plan.Detail,multiline:true);
        var layout=PreferenceChoice(key,plan.Option,plan.Choices);
        var preview=Col();
        var disabled=Btn(embed?"Publish player":"Run classifier",()=>{});
        disabled.IsEnabled=false;
        void Draw()
        {
            preview.Children.Clear();
            var clip=picker.SelectedIndex>=0?sources[picker.SelectedIndex]:null;
            string titleText=title.Text.Trim().Length==0 ? clip?.Title??"Choose a recording" : title.Text;
            preview.Children.Add(SectionTitle(embed ? "Local player preview" : "Source review"));
            if(embed) preview.Children.Add(Label(titleText,20,true));
            if(clip is null) preview.Children.Add(Label("Select an ordinary library recording. Private voice material is excluded.",muted:true));
            else
            {
                plans.Set(key,"selected",clip.Id);
                preview.Children.Add(Label(clip.Title+"   ·   "+MediaType(clip)));
                preview.Children.Add(Label(AudioDetails(clip),muted:true));
                preview.Children.Add(Row(Btn("Play or pause",()=>Safe(()=>PlayItem(clip)),"\uE768"),
                    Btn("Export audio",()=>Safe(()=>ExportAsset(clip)),"\uE896")));
                if(embed && layout.SelectedIndex==1)
                    preview.Children.Add(Label(clip.Script.Length>0?clip.Script:"No script is attached to this recording."));
            }
            if(!embed) preview.Children.Add(Advisory((string)layout.SelectedItem,layout.SelectedIndex switch {
                1=>"Document alternative explanations for processing artifacts.",
                2=>"Identify the missing evidence before drawing conclusions.",
                _=>"Record the original source, permissions and editing history."}));
        }
        layout.SelectionChanged+=(_,_)=>Draw(); picker.SelectionChanged+=(_,_)=>Draw();
        title.TextChanged+=(_,_)=>{if(embed)Draw();}; Draw();
        Add(Pair(Heading(key),Btn("Asset library",()=>Go("Asset library"))),
            Split(Col(picker,title,layout,notes,Label(SessionNote,muted:true)),Col(Card(preview),Label(plan.Limit,muted:true),disabled),390));
    }
}
