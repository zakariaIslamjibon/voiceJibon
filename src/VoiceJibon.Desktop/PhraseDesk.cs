using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    async Task EditPhraseReadings()
    {
        if(profile!=null || active!=null || composing || renderingParagraphs)return;
        var project=Documents.Active;
        var original=vm.Draft;
        var revision=viewRevision;
        var shared=db.Get("dict");
        var before=options;
        var voice=vm.Voice;
        var input=PronunciationRules.Apply(original,before.ProjectRules??shared,before.ProjectRules!=null);
        var saved=PhraseReadings.Parse(before.BengaliPhraseRules);
        var found=PhraseReadings.Find(input);
        var phrases=saved.Keys.Concat(found).Distinct(StringComparer.Ordinal).ToArray();
        if(phrases.Length==0)
        {
            Say("Use two to four lowercase English words between Bengali words on the same line.");
            return;
        }
        var dialog=new ContentDialog{Title="Bengali phrase readings",PrimaryButtonText="Save readings",
            CloseButtonText="Cancel",XamlRoot=Root.XamlRoot,RequestedTheme=Root.RequestedTheme};
        var baseline=(before with {BengaliPhraseRules=null}).ReadText(original,shared);
        bool compare=LocalVoice.IsPair(voice) && SpokenStatus(baseline)==SpeechState.Ready;
        if(compare)
        {
            dialog.SecondaryButtonText="Create pair";
            dialog.SecondaryButtonStyle=Design("DialogClose");
        }
        var pairInfo=Label("Create pair saves these readings and generates two full takes. Compare A without these spellings and B with them.",13,false,true);
        pairInfo.Visibility=DisplayIf(compare);
        var fields=new Dictionary<string,TextBox>(StringComparer.Ordinal);
        var rows=Col();
        var warning=Label("",13,true);
        AutomationProperties.SetLiveSetting(warning,Microsoft.UI.Xaml.Automation.Peers.AutomationLiveSetting.Polite);
        var preview=Label("",16);
        preview.IsTextSelectionEnabled=true;
        preview.MaxLines=5;
        preview.TextTrimming=TextTrimming.CharacterEllipsis;
        var hint=Label("This script only. Enter Bengali spellings for phrases between Bengali words. Leave a field blank to keep the English voice. Your script stays unchanged.",14,false,true);
        string? rules=null;
        void Update()
        {
            dialog.IsSecondaryButtonEnabled=false;
            var invalid=fields.FirstOrDefault(p=>p.Value.Text.Trim().Length>0 && !PhraseReadings.Valid(p.Value.Text.Trim())).Key;
            dialog.IsPrimaryButtonEnabled=invalid==null;
            warning.Visibility=DisplayIf(invalid!=null);
            if(invalid!=null)
            {
                warning.Text="Use Bengali words with single spaces for “"+invalid+"”.";
                preview.Text="";
                return;
            }
            rules=PhraseReadings.Save(fields.Select(p=>KeyValuePair.Create(p.Key,p.Value.Text)));
            var proposed=before with {BengaliPhraseRules=rules};
            var reading=proposed.ReadText(original,shared);
            dialog.IsSecondaryButtonEnabled=compare && PhraseReadings.CanCompare(voice,proposed,baseline,reading) &&
                SpokenStatus(reading)==SpeechState.Ready;
            if(reading.Length==0 && original.Length>0)
            {
                warning.Text="Check pronunciation rules or shorten the spoken result.";
                warning.Visibility=Visibility.Visible;
                dialog.IsPrimaryButtonEnabled=false;
            }
            preview.Text=reading;
        }
        var examples=new Dictionary<string,string>(StringComparer.Ordinal)
        {
            ["coffee shop"]="কফি শপ",["small cup"]="স্মল কাপ",
            ["first class"]="ফার্স্ট ক্লাস",["stop sign"]="স্টপ সাইন"
        };
        foreach(var phrase in phrases.Take(PhraseReadings.MaxRules))
        {
            var box=new TextBox{Header=phrase,Text=saved.GetValueOrDefault(phrase,""),
                PlaceholderText="Keep English",MaxLength=PhraseReadings.MaxReading,FontSize=17};
            AutomationProperties.SetName(box,"Reading for "+phrase);
            fields.Add(phrase,box);
            box.TextChanged+=(_,_)=>Update();
            if(examples.TryGetValue(phrase,out var sample))
            {
                var use=Btn("Use example",()=>{box.Text=sample;box.Focus(FocusState.Programmatic);});
                use.VerticalAlignment=VerticalAlignment.Bottom;
                ToolTipService.SetToolTip(use,sample);
                AutomationProperties.SetName(use,"Use example for "+phrase);
                rows.Children.Add(Columns(box,use,GridLength.Auto,8));
            }
            else rows.Children.Add(box);
        }
        if(phrases.Length>PhraseReadings.MaxRules)
            rows.Children.Add(Label("Up to 32 phrases per script. Clear unused readings and reopen to show more.",13,false,true));
        var clear=Quiet("Clear readings",()=>{foreach(var field in fields.Values)field.Text="";},"\uE75C");
        var body=Col(hint,rows,warning,clear,Rule(),SectionTitle("Spoken preview"),preview,pairInfo);
        dialog.Content=new ScrollViewer{Content=body,MaxHeight=Math.Max(110,Root.ActualHeight-255),
            HorizontalContentAlignment=HorizontalAlignment.Stretch};
        Update();
        var action=await ShowDialog(dialog);
        if(action==ContentDialogResult.None || !dialog.IsPrimaryButtonEnabled ||
            action==ContentDialogResult.Secondary && (!compare || !dialog.IsSecondaryButtonEnabled))return;
        if(viewRevision!=revision || Documents.Active!=project || profile!=null || vm.Draft!=original || vm.Voice!=voice ||
            shared!=db.Get("dict") || active!=null || composing || renderingParagraphs || options.RulesKey(shared)!=before.RulesKey(shared))
            throw new IOException("The script changed. Reopen phrase readings to continue.");
        var prior=options;
        options=options with {BengaliPhraseRules=rules};
        try {SaveDraft();}
        catch {options=prior;throw;}
        refreshNarrator?.Invoke();
        if(action==ContentDialogResult.Secondary)
        {
            await CreatePhrasePair(original,voice,shared,revision);
            return;
        }
        Say("Readings saved for this script. Generate speech to hear the changes.");
    }

    async Task CreatePhrasePair(string script,string voice,string shared,int revision)
    {
        var saved=options;
        var baseline=(saved with {BengaliPhraseRules=null}).ReadText(script,shared);
        var reading=saved.ReadText(script,shared);
        if(!PhraseReadings.CanCompare(voice,saved,baseline,reading) ||
            SpokenStatus(baseline)!=SpeechState.Ready || SpokenStatus(reading)!=SpeechState.Ready)
            throw new IOException("Check the mixed voice and phrase readings before comparing.");
        var project=Documents.EnsureForRender();
        var title=string.IsNullOrWhiteSpace(saved.Title)?"Phrase comparison":saved.Title;
        bool Unchanged()=>active==null && !composing && !renderingParagraphs && viewRevision==revision &&
            Documents.Active==project && profile==null && vm.Draft==script && vm.Voice==voice &&
            vm.Speed==saved.Speed && pause==saved.Pause && options.ParagraphPause==saved.ParagraphPause &&
            options.Pitch==saved.Pitch && shared==db.Get("dict") && options.RulesKey(shared)==saved.RulesKey(shared);
        try
        {
            if(!Unchanged())throw new IOException("The script changed. Reopen phrase readings.");
            var first=await Speak(script,null,customTitle:"A · Original · "+title,projectId:project,
                pitch:saved.PitchFor(voice,null),withoutPhraseReadings:true);
            if(!Unchanged() || current?.Id!=first.Id || SpokenStatus(reading)!=SpeechState.Ready)
                throw new IOException("The script or selection changed. Take A is in History. Reopen phrase readings to compare.");
            var second=await Speak(script,null,customTitle:"B · Bengali phrases · "+title,projectId:project,
                pitch:saved.PitchFor(voice,null));
            if(Unchanged() && current?.Id==second.Id)await CompareTakes(first,second);
        }
        finally
        {
            if(page=="Create speech"){refreshSpeechTools?.Invoke();refreshNarrator?.Invoke();}
        }
    }
}
