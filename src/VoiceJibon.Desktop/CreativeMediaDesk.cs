using Microsoft.EntityFrameworkCore;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    ComboBox PendingModel(string purpose)
    {
        var model=Choice("Model",["No compatible local model"]);
        model.IsEnabled=false;
        AutomationProperties.SetHelpText(model,purpose+" is unavailable.");
        return model;
    }

    void MusicCreationDesk()
    {
        var d=new CreativeDraft(this,"Music");
        d.Header("Music");
        Add(Pair(Label("Music generation is unavailable in this build.",14,false,true),
            Btn("Import music",()=>Safe(()=>Import(false,music:true)),"\uE8E5",true)));
        var music=d.Write("Composition brief","Describe the opening, development and ending of the track.",true);
        var style=d.Pick("Arrangement","Instrumental","Vocals","Timed score","Background");
        var lyrics=d.Write("Lyrics, tempo and section notes","Write each verse or mark time cues on separate lines.",true);
        void SetMode()
        {
            lyrics.MinHeight=style.SelectedIndex==1 ? 200 : 112;
            lyrics.PlaceholderText=style.SelectedIndex switch
            {
                1=>"Write verses, choruses and vocal direction.",
                2=>"Enter section changes and musical cues in time order.",
                _=>"Add tempo changes, breaks or cues for instruments."
            };
        }
        style.SelectionChanged+=(_,_)=>SetMode();
        SetMode();
        var sketch=Col(SectionTitle("Composition"),music,Inspector("Arrangement notes and lyrics",lyrics),
            CreativeAudio("score","Reference audio"),Quiet("Browse recordings",()=>Go("Asset library"),"\uE8B9"));
        var settings=Col(SectionTitle("Arrangement"),style,
            Pair(d.Write("Genre","Folk, ambient…"),d.Write("Duration","mm:ss"),true),
            d.Write("Mood","Tone and energy"),d.Write("Instruments","Lead and supporting parts"),
            Pair(d.Number("Tempo (BPM)",100,30,300),d.Pick("Meter","4/4","3/4","6/8","Free time"),true));
        async Task ApplyBrief(string text,int arrangement)
        {
            if(!string.IsNullOrWhiteSpace(music.Text) &&
                !await Confirm("Replace composition brief?","Only the brief and arrangement type will change. Your other notes will stay in place.","Replace"))return;
            style.SelectedIndex=arrangement;
            music.Text=text;
            music.Focus(FocusState.Programmatic);
        }
        var templates=FlowTiles(3,163,
            FeatureLink(3,"\uE720","Podcast intro","Short and inviting",()=>Safe(()=>ApplyBrief(
                "Open with a soft pulse and a bright, short phrase. Leave space for the host after eight seconds.",3))),
            FeatureLink(1,"\uE714","Short film","Build tension in stages",()=>Safe(()=>ApplyBrief(
                "00:00  Quiet opening with low strings.\r00:15  Introduce a steady rhythm.\r00:25  Resolve and fade to silence.",2))),
            FeatureLink(2,"\uE8A5","Spoken story","A gentle instrumental bed",()=>Safe(()=>ApplyBrief(
                "Keep a gentle acoustic texture under the narration. Pull back during dialogue and finish with a quiet instrumental ending.",0))));
        sketch.Children.Add(SectionTitle("Start with a brief"));
        sketch.Children.Add(templates);
        var compose=Split(Card(sketch),Card(settings),340);
        var search=SearchField("Search music by title","");
        var order=CompactChoice("Music order",["Newest first","Oldest first","Name A–Z"],0);
        var rows=Col();
        var count=SectionTitle("Tracks");
        var shelf=Col(Pair(count,Quiet("Open in Audio Studio",()=>Go("Timeline"),"\uE9D9")),Pair(search,order),rows);
        shelf.Visibility=Visibility.Collapsed;
        int section=0,limit=30;
        var tracks=db.Items.AsNoTracking().Where(i=>i.Kind!="reference").OrderByDescending(i=>i.Created)
            .AsEnumerable().Where(i=>i.PrivatePath==null && MediaType(i)=="Music").ToArray();
        void Browse()
        {
            rows.Children.Clear();
            var saved=db.Preferences.AsNoTracking().Where(x=>x.Key.StartsWith("star-audio/") && x.Value=="yes")
                .Select(x=>x.Key).ToHashSet();
            var found=tracks.Where(i=>i.Title.Contains(search.Text.Trim(),StringComparison.OrdinalIgnoreCase)
                && (section!=2 || saved.Contains("star-audio/"+i.Id)));
            var results=(order.SelectedIndex switch {1=>found.Reverse(),2=>found.OrderBy(x=>x.Title,StringComparer.CurrentCultureIgnoreCase),_=>found}).ToArray();
            count.Text=(section==2?"Saved":"Library")+"   ·   "+results.Length;
            if(results.Length==0)rows.Children.Add(Card(SectionHint(
                tracks.Length==0?"Add your first track":section==2 && search.Text.Length==0?"No saved tracks":"No matches",
                tracks.Length==0?"Import music or tag a recording as Music in Audio files.":
                section==2 && search.Text.Length==0?"Select the star beside a track in Library.":"Try a different title.")));
            foreach(var item in results.Take(limit))
            {
                var play=Btn("Play or pause",()=>Safe(()=>PlayItem(item)),"\uE768");
                var export=Quiet("Export",()=>Safe(()=>ExportAsset(item)),"\uE74E");
                play.IsEnabled=export.IsEnabled=File.Exists(item.FileName);
                var key="star-audio/"+item.Id;
                rows.Children.Add(Pair(SectionHint(item.Title,play.IsEnabled ? Modified(item.Created) : "Recording missing"),
                    Row(Star(key,item.Title,Browse,saved.Contains(key)),play,export)));
                rows.Children.Add(Rule());
            }
            if(results.Length>limit)rows.Children.Add(Btn("Show more",()=>{limit+=30;Browse();}));
        }
        search.TextChanged+=(_,_)=>{limit=30;Browse();};
        order.SelectionChanged+=(_,_)=>Browse();
        Add(Sections(["Compose","Library","Saved"],0,n=>{
            section=n;
            compose.Visibility=DisplayIf(n==0);
            shelf.Visibility=DisplayIf(n!=0);
            if(n!=0){limit=30;Browse();}
        }),compose,shelf);
    }

    UIElement OutputProfile(CreativeDraft d, bool video)
    {
        var ratio=d.Pick(video?"Frame":"Aspect ratio","16:9","9:16","1:1","2.39:1");
        var size=d.Pick("Resolution","1080p","720p","2160p");
        var detail=Accent("");
        void Update()
        {
            int h=size.SelectedIndex switch {1=>720,2=>2160,_=>1080};
            int w=h*16/9;
            (w,h)=ratio.SelectedIndex switch {1=>(h,w),2=>(h,h),3=>((int)Math.Round(h*2.39/2)*2,h),_=>(w,h)};
            detail.Text=$"{w} × {h} px   ·   Target frame";
        }
        ratio.SelectionChanged+=(_,_)=>Update();
        size.SelectionChanged+=(_,_)=>Update();
        Update();
        return Col(Pair(ratio,size,true),detail);
    }

    UIElement CreativeOptions(CreativeDraft draft,string purpose)
        => Inspector("Generation settings",Col(PendingModel(purpose),draft.Pick("Quality","Balanced","Draft","High"),
            Pair(draft.Number("Seed",0,0,int.MaxValue),draft.Number("Variations to plan",1,1,8),true)));

    void ImageCreationDesk()
    {
        var d=new CreativeDraft(this,"Images");
        d.Header("Image generation");
        var reference=CreativeReference("image","Reference image",".png",".jpg",".jpeg",".bmp");
        var notes=Col(d.Write("Image brief","Describe your subject, composition and lighting.",true),
            d.Pick("Technique","New image","Reference study","Retouch","Extend edges","Remove background","Upscale"),
            OutputProfile(d,false),CreativeOptions(d,"Image generation"));
        var series=Col(reference,d.Write("Reference and edit notes","Record crop, palette or retouching choices.",true),
            Inspector("Variation notes",Col(d.Write("Variations","Differences to explore"),d.Write("Target dimensions","Custom delivery notes"))));
        Add(Split(series,notes,352),d.Boundary("Generate image","Only your reference is previewed. Image synthesis and retouching are unavailable."));
    }

    void VideoCreationDesk()
    {
        var d=new CreativeDraft(this,"Video");
        d.Header("Video generation");
        var length=d.Number("Seconds",6,1,120);
        var rate=d.Pick("Frame rate","24","25","30","50","60");
        var caption=Label("",14,false,true);
        void Refresh()
        {
            if(rate.SelectedItem is string fps)caption.Text=$"{length.Value*int.Parse(fps):N0} planned frames at {fps} fps";
        }
        rate.SelectionChanged+=(_,_)=>Refresh();
        length.ValueChanged+=(_,_)=>Refresh();
        Refresh();
        var monitor=Col(CreativeReference("scene","Shot reference",".mp4",".mov",".mkv",".png",".jpg",".jpeg"),
            Pair(SectionTitle("Shot direction"),caption),Pair(d.Write("Opening frame","Where the shot begins"),d.Write("Closing frame","Where it ends"),true),
            Quiet("Edit an existing video",()=>Go("Video Studio"),"\uE714"));
        var setup=Col(d.Pick("Source","Text","Still frame","Existing scene"),
            d.Write("Scene description","Plan the action, camera motion and light.",true),
            Pair(length,rate,true),OutputProfile(d,true),CreativeOptions(d,"Video generation"));
        Add(Split(monitor,setup,352),Inspector("Camera notes",d.Write("Camera, duration and frame rate","Describe timing or movement for each cut.",true)),
            d.Boundary("Generate video","This shot plan needs a video model. Existing clips can be opened in Video Studio."));
    }

    FrameworkElement PerformanceRights()
    {
        var grant=new CheckBox{Content="I have permission to use these references."};
        var review=Label("Check rights for the picture and recording before production.",14,false,true);
        grant.Checked+=(_,_)=>review.Text="Acknowledged for this view only. No identity verification has taken place.";
        grant.Unchecked+=(_,_)=>review.Text="Permission is required before production.";
        return Col(grant,review);
    }

    void AvatarCreationDesk()
    {
        var d=new CreativeDraft(this,"Avatar and sync");
        d.Header("Avatar creation");
        var video=Col(CreativeReference("presenter","Presenter reference",".png",".jpg",".jpeg"),
            CreativeAudio("presenter","Voice recording"),PerformanceRights());
        var cast=Col(SectionTitle("Cast and performance"),
            d.Pick("Cast","Single presenter","Multiple speakers"),d.Write("Presenter","Name a fictional presenter"),
            d.Pick("Framing","Head and shoulders","Waist up","Full length"),
            d.Write("Performance direction","Describe expression, gaze and gestures.",true),
            Inspector("Animation settings",Col(PendingModel("Avatar animation"),d.Pick("Movement","Subtle","Conversational","Expressive"),
                d.Pick("Canvas","Landscape","Portrait","Square"))));
        Add(Split(video,cast,360),d.Boundary("Animate","Avatar synthesis and identity verification are unavailable."),
            Quiet("Plan lip synchronization",()=>Go("Lip synchronization"),"\uE72A"));
    }

    void LipSyncDesk()
    {
        var d=new CreativeDraft(this,"Lip timing");
        d.Header("Lip synchronization");
        var shift=d.Number("Audio offset (ms)",0,-5000,5000);
        var offset=Accent("");
        void Update()
        {
            var v=shift.Value;
            offset.Text=v==0 ? "Audio and picture start together" :
                $"Audio starts {Math.Abs(v):0} ms {(v<0?"before":"after")} the picture";
        }
        shift.ValueChanged+=(_,_)=>Update();
        Update();
        var monitor=Col(CreativeReference("sync","Picture source",".mp4",".mov",".mkv"),
            CreativeAudio("sync","Dialogue track"),PerformanceRights());
        var sync=Col(SectionTitle("Alignment plan"),shift,offset,
            d.Write("Picture cue","Scene and time",sourceKey:"Avatar and sync"),d.Write("Audio cue","Phrase and time",sourceKey:"Avatar and sync"),
            d.Write("Timing and dialogue notes","Mark pauses, new speakers and sync checks.",true,"Avatar and sync"),
            Inspector("Sync settings",Col(PendingModel("Lip synchronization"),d.Pick("Match by","Dialogue","Time cues"))));
        Add(Split(monitor,sync,360),d.Boundary("Synchronize","Picture and dialogue preview separately. Lip animation and timing changes are unavailable."),
            Quiet("Replace a soundtrack in Video Studio",()=>Go("Video Studio"),"\uE714"));
    }
}
