using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System.Text.Json;
using Microsoft.UI.Xaml.Shapes;
using MapShape = Microsoft.UI.Xaml.Shapes.Path;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    static readonly Lazy<Dictionary<string,double[][][]>> boundaries = new(() =>
    {
        using var input = typeof(MainWindow).Assembly.GetManifestResourceStream("VoiceJibon.Divisions.json")!;
        return JsonSerializer.Deserialize<Dictionary<string,double[][][]>>(input)!;
    });
    bool mapMode = true;
    void RegionDesk()
    {
        var place = Choice("District",[]);
        var div = Choice("Division",Workspaces.Divisions,Array.IndexOf(Workspaces.Divisions,division));
        var search = new AutoSuggestBox { PlaceholderText="Search a division or district" };
        AutomationProperties.SetName(search,"Search Bangladesh");
        var speech = new AutoSuggestBox { Header="Speech variety", Text=variety, PlaceholderText="Filter reviewed varieties" };
        AutomationProperties.SetName(speech, "Search regional speech varieties");
        var results = Col();
        var counts=Label("",14,false,true);
        AutomationProperties.SetName(counts,"Regional dataset counts");
        AutomationProperties.SetLiveSetting(counts,Microsoft.UI.Xaml.Automation.Peers.AutomationLiveSetting.Polite);
        var coverage=Col(counts,Label("Local inventory only. Location and review labels do not certify an accent or a model.",13,false,true),
            Quiet("Dataset manager",()=>Go(DatasetPage),"\uE8F1"));
        coverage.Visibility=Visibility.Collapsed;
        int selectionVersion=0;
        var inventory=Btn("Check local datasets",()=>Safe(async ()=>{
            int selected=++selectionVersion;
            coverage.Visibility=Visibility.Visible;
            counts.Text="Checking saved Bengali and mixed datasets…";
            (VoiceSet[] rows,HashSet<Guid> missing) loaded;
            try {loaded=await Task.Run(sets.Load);}
            catch
            {
                if(selected==selectionVersion) counts.Text="Local inventory unavailable. Review the library in Dataset manager.";
                throw;
            }
            if(selected!=selectionVersion || page!="Regional voices") return;
            var data=RegionalCoverage.Measure(loaded.rows,loaded.missing,sets.Store.Today,division,district,variety);
            counts.Text= $"Ready datasets  {data.Sets}   ·   Distinct clips  {data.Clips}   ·   {data.Seconds:0.0} s\n"+
                $"With transcripts  {data.WithText}   ·   Sets marked reviewed  {data.ReviewedSets}   ·   Sets to check  {data.NeedReview}";
        }));
        var summary=Col(Label("Count saved datasets with current model adaptation permission for this location and speech variety.",13,false,true),
            inventory,coverage);
        var map = new Canvas { Width=308,Height=432 };
        var areas = new Dictionary<string,MapShape>();
        var list = Col();
        list.Spacing = 4;
        var labels = new Dictionary<string,Button>();
        var chosen = Accent("",17);
        var placeTitle = Label("",21,true);
        var status = Label("",14,false,true);
        AutomationProperties.SetLiveSetting(status,Microsoft.UI.Xaml.Automation.Peers.AutomationLiveSetting.Polite);
        var saved = db.Items.Where(i=>i.Kind=="speech").Select(i=>i.Voice).Distinct().ToHashSet();
        bool binding=false;
        void Results()
        {
            selectionVersion++;
            coverage.Visibility=Visibility.Collapsed;
            counts.Text="";
            results.Children.Clear();
            var matches = regionalCatalog.Where(v=>v.Matches(division,district,variety)).ToArray();
            speech.ItemsSource=matches.Where(v=>v.Validated).Select(v=>v.Variety).Distinct().Order().ToArray();
            var available=matches.Count(v=>v.Available(Has));
            status.Text=$"{available} available   ·   {matches.Count(v=>v.Validated)} validated for this search";
            placeTitle.Text = district == "All districts" ? division+" Division" : district+" District · "+division;
            chosen.Text = division+"   /   "+Workspaces.Districts[division].Length+" districts";
            foreach (var entry in matches)
            {
                results.Children.Add(Label(entry.Variety,17,true));
                if (!entry.Available(Has))
                {
                    results.Children.Add(Label(entry.InResearch ? "Experimental · Research only" : !entry.Validated ? "Unverified · No preview" : "Model unavailable"));
                    continue;
                }
                var id = entry.Narrator!;
                bool favorite = db.Get("star-"+id)=="yes";
                var listen=Btn("Preview",()=>Safe(()=>Audition(id)));
                listen.IsEnabled=saved.Contains(id);
                results.Children.Add(Row(listen,
                    Btn(favorite ? "Remove favorite" : "Favorite",()=>{db.Put("star-"+id,favorite?"":"yes"); Results();}),
                    Btn("Use in editor",()=>{ profile=null; vm.Voice=id; db.Put("voice",id); Go("Create speech"); })));
            }
            if (matches.Length == 0)
            {
                results.Children.Add(Advisory("No verified regional voice for this selection",
                    "The Bengali narrators in the voice library have no verified district accent."));
                results.Children.Add(Btn("Browse general Bengali voices",()=>{filterBengali=true; Go("Voice library");},"\uE720"));
                foreach (var narrator in LocalVoice.Catalog.Where(v=>v.Id is "swara" or "swara_m" && v.Installed(Has) && saved.Contains(v.Id)))
                    results.Children.Add(Quiet("Preview "+narrator.Title+" · General Bengali",()=>Safe(()=>Audition(narrator.Id)),"\uE768"));
            }
        }
        void Choose(string name,string area="All districts")
        {
            binding=true;
            division=name; district=area; search.Text="";
            div.SelectedIndex=Array.IndexOf(Workspaces.Divisions,name);
            string[] places = ["All districts",..Workspaces.Districts[name]];
            place.ItemsSource=places;
            place.SelectedIndex=Array.IndexOf(places,area);
            foreach (var (key,shape) in areas)
            {
                shape.Style=Design(key==name?"ChosenArea":"MapPart");
                labels[key].Style=Design(key==name?"Current":"Destination");
                ((TextBlock)((Grid)labels[key].Content).Children[0]).Style=Design(key==name?"AccentText":"NormalText");
                AutomationProperties.SetItemStatus(labels[key],key==name?"Selected":"");
            }
            binding=false;
            Results();
        }
        foreach (var name in Workspaces.Divisions)
        {
            var geo = new PathGeometry { FillRule=FillRule.EvenOdd };
            foreach (var ring in boundaries.Value[name])
            {
                var figure = new PathFigure { StartPoint=new(ring[0][0],ring[0][1]), IsClosed=true };
                var lines = new PolyLineSegment();
                foreach (var point in ring.Skip(1)) lines.Points.Add(new(point[0],point[1]));
                figure.Segments.Add(lines); geo.Figures.Add(figure);
            }
            var shape = new MapShape { Data=geo };
            AutomationProperties.SetName(shape,name+" Division");
            ToolTipService.SetToolTip(shape,name);
            shape.Tapped += (_,_) => Choose(name);
            shape.PointerEntered += (_,_)=>shape.Opacity=.73;
            shape.PointerExited += (_,_)=>shape.Opacity=1;
            map.Children.Add(shape);
            areas.Add(name,shape);
            var b = Btn(name,()=>Choose(name));
            b.Content=Columns(Label(name,16,true),Label(Workspaces.Districts[name].Length+" districts",14,false,true),GridLength.Auto);
            b.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            list.Children.Add(b); labels.Add(name,b);
        }
        var mapView = new Viewbox {Child=map,Height=300,Stretch=Stretch.Uniform};
        void FitMap()=>mapView.Height=Math.Clamp(Scroll.ActualHeight-232,172,410);
        void Changed(object sender,SizeChangedEventArgs args)=>FitMap();
        mapView.Loaded+=(_,_)=>{Scroll.SizeChanged+=Changed;FitMap();};
        mapView.Unloaded+=(_,_)=>Scroll.SizeChanged-=Changed;
        Button mapButton=null!,listButton=null!;
        mapButton = Btn("Map",()=>ChangeView(true),"\uE909");
        listButton = Btn("List",()=>ChangeView(false),"\uE8FD");
        void ChangeView(bool show)
        {
            mapMode=show; mapView.Visibility=DisplayIf(show); list.Visibility=DisplayIf(!show);
            mapButton.Style=Design(show?"Current":"Command"); listButton.Style=Design(show?"Command":"Current");
            AutomationProperties.SetItemStatus(mapButton,show?"Selected":"");
            AutomationProperties.SetItemStatus(listButton,show?"":"Selected");
        }
        ChangeView(mapMode);
        Choose(division,district);
        div.SelectionChanged += (_,_)=>{ if(!binding && div.SelectedItem is string v) Choose(v); };
        place.SelectionChanged += (_,_)=>{ if(!binding && place.SelectedItem is string v){district=v; Results();} };
        speech.TextChanged += (_,_)=>{variety=speech.Text; Results();};
        var locations = Workspaces.Divisions.SelectMany(d=>new[]{(name:d+" Division",region:d,area:"All districts")}
            .Concat(Workspaces.Districts[d].Select(t=>(name:t+" District",region:d,area:t)))).ToArray();
        search.TextChanged += (_,e)=>
        {
            if(e.Reason==AutoSuggestionBoxTextChangeReason.UserInput)
                search.ItemsSource=locations.Where(x=>x.name.Contains(search.Text.Trim(),StringComparison.OrdinalIgnoreCase)).Select(x=>x.name).ToArray();
        };
        search.QuerySubmitted += (_,e)=>
        {
            var term=e.ChosenSuggestion as string ?? e.QueryText.Trim();
            var match=locations.FirstOrDefault(x=>x.name.Equals(term,StringComparison.OrdinalIgnoreCase) ||
                x.area!="All districts" && x.area.Equals(term,StringComparison.OrdinalIgnoreCase));
            if(match.region==null)
                match=locations.FirstOrDefault(x=>x.region.Equals(term,StringComparison.OrdinalIgnoreCase));
            if(match.region!=null) { Choose(match.region,match.area); search.Text=""; }
            else Say("Select a division or district from the search results.");
        };
        var left=Card(Col(Pair(chosen,Row(mapButton,listButton),stackBelow:370),mapView,list,
            Label("8 divisions    /    64 districts     ·     geoBoundaries, 2015",13,false,true)));
        AutomationProperties.SetLiveSetting(placeTitle,Microsoft.UI.Xaml.Automation.Peers.AutomationLiveSetting.Polite);
        var reset=Quiet("Reset to Sylhet",()=>{search.Text="";speech.Text="";Choose("Sylhet","Sylhet");},"\uE777");
        var right=Col(Pair(placeTitle,reset,stackBelow:400),search,Pair(div,place,true),speech,status,results,Inspector("Regional dataset coverage",summary),
            Quiet("Return to editor",()=>Go("Create speech"),"\uE72B"));
        right.Spacing=Token("SpaceSmall");
        Add(Pair(Heading("Regional Voices"),Quiet("Recording guide",()=>Go("Voice Lab"),"\uE9D9")),
            Label("A speech variety can span several districts.",14,false,true),Split(left,right,444));
    }
}
