using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.EntityFrameworkCore;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    IQueryable<Item> Narrations => db.Items.AsNoTracking().Where(i => i.Kind == "speech" || i.Kind == "cloned speech")
        .OrderByDescending(i => i.Created);

    async Task History()
    {
        var takes = await Narrations.Take(100).ToListAsync();
        if (takes.Count == 0) { Say("Generate a take to see it here."); return; }
        var preferred = db.Get("preferred-take");
        var rows = new ListView { MaxHeight=Math.Clamp(Root.ActualHeight-230,100,350) };
        ScrollViewer.SetHorizontalScrollBarVisibility(rows,ScrollBarVisibility.Disabled);
        foreach(var take in takes)
        {
            var title=Label(take.Title,15,true);
            title.MaxLines=2;
            title.TextTrimming=TextTrimming.CharacterEllipsis;
            var voice=LocalVoice.Get(take.Voice)?.Title ?? names(take.Voice);
            var info=(take.Id==preferred ? "Preferred  ·  " : "")+
                $"{voice}  ·  {take.Created.ToLocalTime():dd MMM yyyy  HH:mm:ss}";
            var line=Col(title,Label(info,13,false,true));
            line.Spacing=3;
            line.Margin=new(0,6,0,6);
            var row=new ListViewItem { Content=line, HorizontalContentAlignment=HorizontalAlignment.Stretch };
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(row,take.Title+" · "+info);
            ToolTipService.SetToolTip(row,take.Title);
            rows.Items.Add(row);
        }
        rows.SelectedIndex=Math.Max(0,takes.FindIndex(i=>i.Id==(current?.Id ?? preferred)));
        rows.Loaded+=(_,_)=>rows.ScrollIntoView(rows.SelectedItem);
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(rows,"Recent speech takes");
        if (await Confirm("Generation history", rows, "Select take") && rows.SelectedIndex >= 0)
            await Preview(takes[rows.SelectedIndex]);
    }
    string Describe(Item item) => $"{item.Title}   /   {LocalVoice.Get(item.Voice)?.Title ?? names(item.Voice)}   /   {item.Created.ToLocalTime():HH:mm:ss}";
    async Task Compare()
    {
        var takes = await Narrations.Take(100).ToListAsync();
        if (current is { Kind:"speech" or "cloned speech" } pinned && takes.All(t=>t.Id!=pinned.Id))
            takes.Insert(0,pinned);
        if (takes.Count < 2) { Say("Generate two takes to compare their voices and settings."); return; }
        var first = Choice("Take A",takes.Select(Describe).ToArray(),Math.Max(0,takes.FindIndex(i=>i.Id == current?.Id)));
        var other = Choice("Take B",[]);
        var versions = new CheckBox { Content="Include different scripts" };
        var detail = Label("",15);
        var selected = Label("",15,true);
        var dialog = new ContentDialog { Title="Compare takes", CloseButtonText="Close", XamlRoot=Root.XamlRoot, RequestedTheme=Root.RequestedTheme };
        List<Item> matches = [];
        Item A() => takes[first.SelectedIndex];
        Item? B() => matches.ElementAtOrDefault(other.SelectedIndex);
        Button playA = null!, playB = null!, swap = null!;
        string after = "";
        var prefer = Btn("Prefer selected", () => { after = "prefer"; dialog.Hide(); });
        var export = Btn("Export selected", () => { after = "export"; dialog.Hide(); });
        var draft = Btn("Open as new draft", () => { after = "draft"; dialog.Hide(); });
        bool loading = false;
        void Update()
        {
            var b = B();
            bool valid = current != null && (A().Id == current.Id || b?.Id == current.Id) && session.ExportContext != null;
            selected.Text = valid ? $"Selected   ·   {current!.Title}   /   {session.ExportContext!.Duration}" : "Choose A or B to select a take.";
            playB.IsEnabled = swap.IsEnabled = !loading && b != null;
            first.IsEnabled = other.IsEnabled = versions.IsEnabled = playA.IsEnabled = !loading;
            prefer.IsEnabled = export.IsEnabled = draft.IsEnabled = valid && !loading;
            string Summary(Item i)
            {
                var voice = LocalVoice.Get(i.Voice);
                var settings = db.Get("take-"+i.Id,"Settings not recorded").Split(" · Reference ")[0];
                return $"{voice?.Title ?? names(i.Voice)} · {voice?.Model}   /   {settings}";
            }
            detail.Text = b == null ? "No other take uses this exact script. Record another take or include different scripts." :
                (SignatureSession.SameScript(A(),b) ? "Same script" : "Different scripts") +
                "\nA   "+Summary(A())+"\nB   "+Summary(b)+
                (SignatureSession.SameScript(A(),b) ? "\n"+A().Script : "\nA   "+A().Script+"\nB   "+b.Script);
        }
        async Task Listen(Item? clip,bool playNow)
        {
            if (clip == null || loading) return;
            var time = reader?.CurrentTime ?? TimeSpan.Zero;
            loading = true; Update();
            try
            {
                await Preview(clip);
                if (reader != null && current == clip)
                {
                    if (time < reader.TotalTime) reader.CurrentTime = time;
                    Sync();
                    if (playNow) ToggleAudio();
                }
            }
            finally { loading = false; Update(); }
        }
        void Match()
        {
            matches = takes.Where(i=>i.Id != A().Id && (versions.IsChecked==true || SignatureSession.SameScript(i,A()))).ToList();
            other.ItemsSource = matches.Select(Describe).ToArray();
            other.SelectedIndex = matches.Count==0 ? -1 : 0;
            Update();
        }
        playA = Btn("Play A", () => Safe(() => Listen(A(),true)));
        playB = Btn("Play B", () => Safe(() => Listen(B(),true)));
        swap = Btn("Switch takes", () => Safe(() => Listen(A().Id == current?.Id ? B() : A(),output?.PlaybackState == NAudio.Wave.PlaybackState.Playing)));
        first.SelectionChanged += (_,_) => Match();
        versions.Click += (_,_) => Match();
        other.SelectionChanged += (_,_) => Update();
        Match();
        dialog.Content = Col(first,versions,other,new ScrollViewer { MaxHeight=130, Content=detail },selected,
            Row(playA, playB, swap), Row(prefer,export,draft));
        await ShowDialog(dialog);
        if (current is not { } item) return;
        if (after=="export") await ExportSelected();
        if (after=="draft") await OpenDraft(item);
        if (after=="prefer") { db.Put("preferred-take",item.Id); Say("Preferred take saved. " + item.Title); }
    }
}
