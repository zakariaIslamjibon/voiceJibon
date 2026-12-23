using Microsoft.EntityFrameworkCore;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using System.Text.Json;
using Windows.ApplicationModel.DataTransfer;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    readonly List<string> flowEffects = [.. AudioFlow.Speech];
    string? flowSource, flowResult;
    bool showPlanner, runningFlow;

    async Task RunFlow(string id, int? through = null)
    {
        if (active != null) throw new IOException("Wait for the current job.");
        if (through is int count && (count < 1 || count > flowEffects.Count))
            throw new IOException("Select a current step and try again.");
        var steps = AudioFlow.Steps(flowEffects.Take(through ?? flowEffects.Count));
        AudioFlow.Compile(steps);
        var source = AudioFlow.Input(db, id);
        using var stop = new CancellationTokenSource();
        active = stop;
        runningFlow = true;
        Stage.Text = "Running audio flow";
        Progress.IsIndeterminate = true;
        Job.Visibility = Visibility.Visible;
        try
        {
            var result = await TrackWork("Audio flow · " + source.Title, async entry =>
            {
                entry.Update(false, null);
                refreshTasks?.Invoke();
                return await AudioFlow.Run(db, id, steps, stop.Token);
            });
            flowResult = result.Id;
            flowRunIds.Insert(0,result.Id);
            if(flowRunIds.Count>12)flowRunIds.RemoveAt(12);
            if (page == "Flows") await Preview(result);
        }
        finally
        {
            runningFlow = false;
            active = null;
            Job.Visibility = Visibility.Collapsed;
            Progress.IsIndeterminate = false;
            if (page == "Flows") Go("Flows");
        }
    }

    void FlowDesk()
    {
        Add(Pair(Heading("Visual flows"), Btn(showPlanner ? "Audio flow" : "Sequence planner",
            () => { showPlanner = !showPlanner; Go("Flows"); })));
        if (showPlanner) { FlowEditor(); return; }
        if (runningFlow)
        {
            Add(SectionHint("Running audio flow", "Cancel from the progress bar. The original stays in your library."));
            return;
        }

        var sources = db.Items.AsNoTracking().Where(i => i.Kind != "reference")
            .OrderByDescending(i => i.Created).ToArray().Where(i => i.PrivatePath == null).ToArray();
        int index = Array.FindIndex(sources, i => i.Id == (flowSource ?? current?.Id));
        if (index < 0 && flowSource == null && sources.Length > 0) index = 0;
        if (index >= 0) flowSource = sources[index].Id;
        var input = Choice("Source audio", sources.Select(i => $"{i.Title}   ·   {Modified(i.Created)}").ToArray(), index);
        input.PlaceholderText = "Choose a recording";
        input.IsEnabled = sources.Length > 0;
        var import=Btn("Import audio", () => Safe(() => Import(false)), "\uE8E5");
        var status = Label("", 14, false, true);
        var chain = Col();
        var board = Col();
        var search = new TextBox {Header="Node library",PlaceholderText="Search effects"};
        AutomationProperties.SetName(search,"Search audio effects");
        var effect = Choice("Add an effect", AudioFlow.Options);
        System.Action refresh = null!;
        var add = Btn("Add step", () =>
        {
            if (flowEffects.Count >= AudioFlow.Limit || effect.SelectedItem is not string name) return;
            flowEffects.Add(name);
            selectedFlowNode=flowEffects.Count;
            refresh();
        }, "\uE710");
        string? dragging=null;
        add.CanDrag=true;
        ToolTipService.SetToolTip(add,"Add at the end, or drag onto a node to insert after it.");
        add.DragStarting+=(_,e)=>
        {
            if(effect.SelectedItem is not string name||flowEffects.Count>=AudioFlow.Limit){e.Cancel=true;return;}
            dragging=name;
            e.AllowedOperations=DataPackageOperation.Copy;
            e.Data.SetText(name);
        };
        add.DropCompleted+=(_,_)=>dragging=null;
        var run = Btn("Run flow", () => Safe(() => RunFlow(flowSource ?? "")), "\uE768", true);
        var save = Btn("Save steps", () =>
        {
            AudioFlow.Compile(AudioFlow.Steps(flowEffects));
            db.Put(AudioFlow.SavedKey, JsonSerializer.Serialize(flowEffects));
            Say("Saved this effect order without the source audio.");
            refresh();
        });
        void Load(string[] names)
        {
            flowEffects.Clear();
            flowEffects.AddRange(names);
            refresh();
        }
        var load = Btn("Load saved", () => Load(AudioFlow.Restore(db.Get(AudioFlow.SavedKey))));
        refresh = () =>
        {
            run.IsEnabled = false;
            try
            {
                AudioFlow.Compile(AudioFlow.Steps(flowEffects));
                AudioFlow.Input(db, flowSource ?? "");
                status.Text = $"Ready · {flowEffects.Count} of {AudioFlow.Limit} steps   →   New WAV in Asset library";
                run.IsEnabled = true;
            }
            catch (IOException error) { status.Text = error.Message; }
            chain.Children.Clear();
            for (int i = 0; i < flowEffects.Count; i++)
            {
                int position = i;
                var name = flowEffects[i];
                void Move(int delta)
                {
                    int other = position + delta;
                    (flowEffects[other], flowEffects[position]) = (flowEffects[position], flowEffects[other]);
                    refresh();
                }
                Button Action(string title, System.Action invoke, bool enabled = true)
                {
                    var button = Btn(title, invoke);
                    button.IsEnabled = enabled;
                    AutomationProperties.SetName(button, $"{title} effect {position + 1}, {name}");
                    return button;
                }
                chain.Children.Add(Pair(Label($"{position + 1:00}    {name}", 15, true),
                    Row(Action("Render to here", () => Safe(() => RunFlow(flowSource ?? "", position + 1)), run.IsEnabled),
                        Action("Up", () => Move(-1), position > 0),
                        Action("Down", () => Move(1), position + 1 < flowEffects.Count),
                        Action("Remove", () => { flowEffects.RemoveAt(position); refresh(); }))));
            }
            board.Children.Clear();
            board.Children.Add(FlowBoard(refresh,()=>dragging));
            add.IsEnabled = flowEffects.Count < AudioFlow.Limit && effect.SelectedIndex>=0;
            save.IsEnabled = flowEffects.Count > 0;
            load.IsEnabled = db.Get(AudioFlow.SavedKey).Length > 0;
        };
        search.TextChanged+=(_,_)=>{
            var found=AudioFlow.Options.Where(o=>o.Contains(search.Text.Trim(),StringComparison.OrdinalIgnoreCase)).ToArray();
            effect.ItemsSource=found;
            effect.SelectedIndex=found.Length==0?-1:0;
            effect.PlaceholderText="No matching effects";
            add.IsEnabled=found.Length>0 && flowEffects.Count<AudioFlow.Limit;
        };
        input.SelectionChanged += (_, _) =>
        {
            if (input.SelectedIndex < 0) return;
            flowSource = sources[input.SelectedIndex].Id;
            refresh();
        };
        refresh();
        var actions=Row(import,run);
        actions.VerticalAlignment=VerticalAlignment.Bottom;
        var source=Pair(input,actions);
        var importLabel=(TextBlock)((StackPanel)import.Content).Children[1];
        ToolTipService.SetToolTip(import,"Import audio");
        source.SizeChanged+=(_,e)=>importLabel.Visibility=DisplayIf(e.NewSize.Width>=690);
        var body=Col(source,status,board);
        body.Spacing=Token("SpaceSmall");
        Add(body,
            Pair(SectionTitle("Effect order"), Row(Btn("Speech preset", () => Load(AudioFlow.Speech)),
                Btn("Cleanup preset",()=>Load(["Reduce noise","Normalize loudness"])),save,load)),
            Pair(search,Pair(effect,add),true), Inspector("Ordered steps",chain,true),
            Label("Render to here saves a new WAV from the source through the chosen step. Only one ordered audio path runs.",13,false,true));
        if (sources.FirstOrDefault(i => i.Id == flowResult) is { } last && File.Exists(last.FileName))
            Add(Rule(), Pair(SectionHint("Last saved copy", last.Title),
                Row(Btn("Play or pause", () => Safe(() => PlayItem(last))),
                    Btn("Export copy", () => Safe(() => ExportAsset(last))))));
        var recent=Col();
        foreach(var id in flowRunIds.Skip(1))
        {
            var result=sources.FirstOrDefault(i=>i.Id==id);
            if(result!=null && File.Exists(result.FileName))
                recent.Children.Add(Pair(SectionHint(result.Title,Modified(result.Created)),
                    Btn("Play or pause",()=>Safe(()=>PlayItem(result)))));
        }
        if(recent.Children.Count>0)Add(Inspector("Earlier runs in this session",recent));
    }
}
