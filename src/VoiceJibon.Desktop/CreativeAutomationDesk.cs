using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    readonly HashSet<(int Index,string Task)> producerChecks=[];
    void ProducerCreationDesk()
    {
        var d=new CreativeDraft(this,"Producer");
        d.Header("AI Producer");
        var brief=d.Write("Production brief","Describe the story, destination and deliverables.",true);
        var type=d.Pick("Format","Podcast","Documentary","Advertisement","Audiobook","Social clip","Lesson");
        var plan=d.Write("Production steps, one per line","Write the first task or add an outline below.",true);
        var tasks=Col();
        var progress=new ProgressBar {Maximum=1,Value=0};
        var count=Label("",14,false,true);
        AutomationProperties.SetName(progress,"Tasks marked complete");
        AutomationProperties.SetLiveSetting(count,Microsoft.UI.Xaml.Automation.Peers.AutomationLiveSetting.Polite);
        void Refresh()
        {
            var steps=plan.Text.Split(['\r','\n'],StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries)
                .Select((v,i)=>(Index:i,Task:v)).ToArray();
            producerChecks.IntersectWith(steps);
            tasks.Children.Clear();
            void ReportProgress()
            {
                progress.Maximum=Math.Max(steps.Length,1);
                progress.Value=producerChecks.Count;
                count.Text=steps.Length==0?"Add steps to see your checklist.":$"{producerChecks.Count} of {steps.Length} marked complete by you";
                progress.Visibility=DisplayIf(steps.Length>0);
            }
            ReportProgress();
            foreach(var step in steps.Take(60))
            {
                var check=new CheckBox {Content=Label(step.Task),IsChecked=producerChecks.Contains(step)};
                AutomationProperties.SetName(check,step.Task);
                check.Checked+=(_,_)=>{producerChecks.Add(step);ReportProgress();};
                check.Unchecked+=(_,_)=>{producerChecks.Remove(step);ReportProgress();};
                tasks.Children.Add(check);
            }
            if(steps.Length>60) tasks.Children.Add(Label("The checklist shows the first 60 steps. Export keeps every line.",13,false,true));
        }
        plan.TextChanged+=(_,_)=>Refresh();
        Refresh();
        var outline=Btn("Add outline",()=>
        {
            var steps=type.SelectedIndex switch
            {
                0=>"Confirm guests\nWrite the opening\nRecord each turn\nReview the mix",
                1=>"Check sources and permissions\nOutline scenes\nRecord narration\nVerify captions",
                2=>"Write the hook\nDescribe the product\nCheck the call to action",
                3=>"Organize chapters\nCast voices\nReview narration\nAssemble the book",
                4=>"Outline the shot\nPrepare voiceover\nCheck subtitle timing",
                _=>"Set the learning goal\nWrite the example\nRecord the explanation\nAdd a review question"
            };
            plan.Text+=(plan.Text.Length==0?"":"\n")+steps;
        },"\uE710");
        var project=Col(Pair(type,d.Write("Audience","Who will hear or see this?"),true),brief,
            Pair(SectionTitle("Production plan"),outline),plan,
            Inspector("Files and voice notes",Col(CreativeReference("producer","Project attachment",".txt",".pdf",".docx",".png",".jpg",".jpeg",".mp4"),
                CreativeAudio("producer","Voice note"))));
        var follow=Col(SectionTitle("Your checklist"),count,progress,tasks,Rule(),SectionTitle("Production assets"),
            CreativeAudio("producerOutput","Review a local take"),
            Row(Quiet("Projects",()=>Go("Projects"),"\uE8B7"),Quiet("Asset library",()=>Go("Asset library"),"\uE8B9")),
            Quiet("Arrange an audio flow",()=>Go("Flows"),"\uE8AB"));
        Add(Split(project,follow,340),d.Boundary("Run production","Outlines are editable templates. Automated planning and task execution are unavailable."));
    }

    readonly List<string> agentKeys=["Conversation"];
    readonly Dictionary<string,List<(string Role,string Line)>> rehearsals=[];
    int agentIndex;
    void AgentCreationDesk()
    {
        var key=agentKeys[agentIndex];
        var d=new CreativeDraft(this,key);
        d.Header("Conversational AI agents");
        string Name(int i)
        {
            string title=plans.Get(agentKeys[i],"Agent name").Trim();
            return $"Draft {i+1}"+(title.Length==0?"":"   ·   "+title);
        }
        var agents=Choice("Agent library · this session",Enumerable.Range(0,agentKeys.Count).Select(Name).ToArray(),agentIndex);
        agents.SelectionChanged+=(_,_)=>{
            if(agents.SelectedIndex<0||agents.SelectedIndex==agentIndex)return;
            agentIndex=agents.SelectedIndex;
            Go("Conversational AI agents");
        };
        var create=Btn("New agent",()=>
        {
            if(agentKeys.Count>=30){Say("This session has 30 drafts. Export a brief to keep a copy.",true);return;}
            agentKeys.Add("Agent "+Guid.NewGuid().ToString("N"));
            agentIndex=agentKeys.Count-1;
            Go("Conversational AI agents");
        },"\uE710");
        create.VerticalAlignment=VerticalAlignment.Bottom;
        var name=d.Write("Agent name","Name this draft");
        name.LostFocus+=(_,_)=>{
            if(page!="Conversational AI agents" || agents.SelectedIndex!=agentIndex || agentKeys[agentIndex]!=key) return;
            var selected=agentIndex;
            var names=Enumerable.Range(0,agentKeys.Count).Select(Name).ToArray();
            if(agents.SelectedItem as string==names[selected])return;
            agents.ItemsSource=names;
            agents.SelectedIndex=selected;
        };
        var voices=d.Pick("Preferred voice",LocalVoice.Catalog.Select(c=>c.Title+" · "+c.Language).ToArray());
        var instructions=d.Write("System instructions","Describe how to respond, what to avoid and when to hand off.",true);
        var guide=Col(Pair(name,d.Pick("Interaction","Question and answer","Guided session","Practice"),true),
            d.Write("Conversation goals","Define the purpose of this conversation."),instructions,voices,
            Inspector("Knowledge and handoff",Col(d.Write("Allowed topics","Boundaries"),d.Write("Handoff","When to stop"),
                CreativeReference(key+"/knowledge","Knowledge file",".txt",".pdf",".docx"),Label("Reference only. No retrieval service is connected.",14,false,true))),
            Inspector("Tools and integration",Col(d.Pick("Planned access","No tools","Read-only lookup","Explicit approval per action"),
                d.Pick("Planned channel","Local preview","Desktop integration","Voice call"),
                d.Write("Tool notes","Describe the permission needed. Leave out credentials."),PendingModel("Conversation"))));
        if(!rehearsals.TryGetValue(key,out var script))rehearsals[key]=script=[];
        var turns=Col();
        var input=Notes(key,"Draft turn","Write both sides of a test conversation.",true);
        var who=PreferenceChoice(key,"Speaker",["User","Agent"]);
        Button remove=null!, add=null!;
        remove=Quiet("Undo turn",()=>{if(script.Count>0)script.RemoveAt(script.Count-1);Draw();},"\uE7A7");
        add=Btn("Add turn",()=>
        {
            if(string.IsNullOrWhiteSpace(input.Text))return;
            if(script.Count>=60){Say("This rehearsal has reached 60 turns.",true);return;}
            script.Add(((string)who.SelectedItem,input.Text));
            input.Text="";
            Draw();
        },"\uE710");
        void Draw()
        {
            turns.Children.Clear();
            if(script.Count==0)turns.Children.Add(Label("Write a sample exchange. Every turn is yours.",14,false,true));
            foreach(var turn in script)
                turns.Children.Add(Col(Accent(turn.Role),Label(turn.Line)));
            remove.IsEnabled=script.Count>0;
            add.IsEnabled=!string.IsNullOrWhiteSpace(input.Text);
        }
        input.TextChanged+=(_,_)=>add.IsEnabled=!string.IsNullOrWhiteSpace(input.Text);
        Draw();
        var scriptView=new ScrollViewer{Content=turns,MaxHeight=240,HorizontalContentAlignment=HorizontalAlignment.Stretch};
        AutomationProperties.SetName(scriptView,"Rehearsal history");
        var preview=Col(SectionTitle("Manual rehearsal"),scriptView,who,input,Row(add,remove),
            Label("Turns stay in this window and are excluded from the brief.",13,false,true),
            Inspector("Evaluation notes",d.Write("Interruption and evaluation scenarios","What should a good reply include?",true)));
        Add(Pair(agents,create),Split(guide,preview,368),d.Boundary("Start conversation","Live responses, knowledge retrieval and tool calls require an agent runtime."));
    }
}
