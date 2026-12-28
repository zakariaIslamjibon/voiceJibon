#if VOICEJIBON_UI_TEST && VOICEJIBON_DESIGN_REVIEW
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    async Task CheckPhraseReadings(string folder,Action<string> mark,Func<string,FrameworkElement?,Task> capture,bool restart)
    {
        muted=true;
        const string text="আজ coffee shop থেকে small cup নিয়ে আসুন।";
        const string spoken="আজ কফি শপ থেকে স্মল কাপ নিয়ে আসুন।";
        var proof=Path.Combine(folder,"mixed-project.txt");
        void Check(bool ok,string label)
        {
            if(!ok)throw new IOException("Phrase reading check failed. "+label);
            mark("Pass "+label);
        }
        async Task Click(DependencyObject root,string name)
        {
            var b=DescendantsOf<Button>(root).First(b=>AutomationProperties.GetName(b)==name || b.Name==name);
            Check(b.IsEnabled,"Enabled "+name);
            ((IInvokeProvider)new ButtonAutomationPeer(b).GetPattern(PatternInterface.Invoke)).Invoke();
            await Task.Delay(380);
        }
        async Task<ContentDialog> Open()
        {
            reviewDialog=null;
            await Click(Body,"Bengali phrase readings");
            for(int i=0;i<40 && reviewDialog==null;i++)await Task.Delay(100);
            return reviewDialog??throw new IOException("Missing reading dialog");
        }
        if(restart)
        {
            await ResumeSpeech();
            await Task.Delay(450);
            var rows=File.ReadAllLines(proof);
            Check(Documents.Active==rows[0] && current?.Id==rows[1] && ScriptReading(text)==spoken &&
                scriptBox!.Text==text && db.Get("dict")=="","Project rules and original text after restart");
            var path=Path.Combine(folder,"phrase-export.wav");
            await ExportTake(current!,session.ExportContext!,path);
            Check(Media.Scan(path).PcmHash==rows[2],"Restored take export");
            var restoredPair=TakePair.Load(db,Documents.Read(rows[0])!);
            Check(restoredPair?.B==current!.Id && restoredPair!=null && await restoredPair.Verify(db),
                "Saved phrase comparison after restart");
            var dialog=await Open();
            var panel=ReviewDialogFrame(dialog);
            await Click(panel,"Clear readings");
            await Click(panel,"PrimaryButton");
            Check(ScriptReading(text)==text && Documents.Read(rows[0])?.Options.BengaliPhraseRules==null
                && current?.Id==rows[1],"Clear keeps selected recording");
            mark("Finished phrase restart");
            return;
        }
        Check(freshReview && !db.Items.Any() && Has("swara") && Has("en"),"Isolated original speech");
        var ids=new List<ScriptProject>();
        foreach(var voice in new[]{"bilingual","bilingual_m"})
        {
            var draft=ScriptProject.New("Bengali phrase reading","Speech",text,voice);
            await UseProject(draft);
            await Task.Delay(480);
            Check(options.BengaliPhraseRules==null && ScriptReading(text)==text,"No inherited rules "+voice);
            TakePair? prior=null;
            if(voice=="bilingual")
            {
                await Generate(text);
                var oldA=current!;
                await Generate(text);
                prior=await TakePair.Save(db,draft.Id,oldA,current!,()=>true);
            }
            var dialog=await Open();
            var panel=ReviewDialogFrame(dialog);
            Check(!dialog.IsSecondaryButtonEnabled,"No duplicate pair for an unchanged script");
            var input=DescendantsOf<TextBox>(panel).Single(b=>AutomationProperties.GetName(b)=="Reading for small cup");
            input.Text="wrong";
            await Task.Delay(150);
            Check(!dialog.IsPrimaryButtonEnabled && !dialog.IsSecondaryButtonEnabled,"Invalid input blocked");
            input.Text="স্মল কাপ";
            await Click(panel,"Use example for coffee shop");
            Check(dialog.IsPrimaryButtonEnabled && DescendantsOf<TextBlock>(panel).Any(b=>b.Text==spoken),"Live Bengali preview");
            if(voice=="bilingual")await capture("PhraseReadings",panel);
            Check(dialog.IsSecondaryButtonEnabled,"Mixed pair ready");
            reviewDialog=null;
            await Click(panel,"SecondaryButton");
            for(int i=0;i<400 && reviewDialog==null;i++)await Task.Delay(100);
            await Task.Delay(450);
            if(reviewDialog is not {Title:"Compare takes"} compare)
                throw new IOException("Expected phrase pair. "+Note.Message);
            var controls=ReviewDialogFrame(compare);
            var owner=Documents.Read(draft.Id)!;
            var a=db.Items.Find(owner.Takes[^2])!;
            var b=db.Items.Find(owner.Takes[^1])!;
            Check(TakePair.Eligible(owner,a,b) && a.Title.StartsWith("A · Original") &&
                b.Title.StartsWith("B · Bengali phrases") && a.Script==text && current?.Id==b.Id &&
                Media.Scan(a.FileName).PcmHash!=Media.Scan(b.FileName).PcmHash,"Distinct pair with original script "+voice);
            Check(db.Get("take-"+a.Id).EndsWith("Phrase rules off") && db.Get("take-"+b.Id).EndsWith("Phrase rules on"),
                "Comparison settings identify each reading");
            Check(TakePair.Load(db,owner)==prior,"Preserve previous comparison until explicit save");
            if(voice=="bilingual")await capture("PhraseComparison",controls);
            await Click(controls,"Play A");
            Check(current?.Id==a.Id && reader!.CurrentTime.TotalSeconds>0,"Play original take "+voice);
            await Click(controls,"Switch takes");
            Check(current?.Id==b.Id && reader!.CurrentTime.TotalSeconds>0,"Switch to phrase take "+voice);
            if(output?.PlaybackState==NAudio.Wave.PlaybackState.Playing)ToggleAudio();
            await Click(controls,"Save pair");
            Check(TakePair.Load(db,owner) is { } pair && pair.A==a.Id && pair.B==b.Id,"Save new comparison");
            compare.Hide();
            await Task.Delay(450);
            Check(ScriptReading(text)==spoken && LibraryScriptLanguage()==ScriptLanguage.Bengali &&
                ScriptReading("The coffee shop is open.")=="The coffee shop is open." && db.Get("dict")=="" &&
                scriptBox!.Text==text,"Scoped reading retains English sentences");
            var take=current!;
            Check(take.Script==text && take.Voice==voice && analysis!.seconds>1,"Bengali reading "+voice);
            var stored=Documents.Read(draft.Id)!;
            ids.Add(stored);
            if(voice=="bilingual")
            {
                var previous=pause;
                var run=CreatePhrasePair(text,voice,db.Get("dict"),viewRevision);
                pause=previous+1;
                bool interrupted=false;
                try{await run;}
                catch(IOException ex) when(ex.Message.Contains("Take A is in History")){interrupted=true;}
                finally{pause=previous;}
                var after=Documents.Read(draft.Id)!;
                Check(interrupted && after.Takes.Length==stored.Takes.Length+1 &&
                    TakePair.Load(db,after) is { } kept && kept.A==a.Id && kept.B==b.Id,
                    "Timing change stops the second render and keeps the saved pair");
            }
            var control=ScriptProject.New("Written in Bengali","Speech",spoken,voice=="bilingual"?"swara":"swara_m");
            await UseProject(control);
            await Task.Delay(400);
            await Generate(spoken);
            Check(current!.Id!=take.Id && Media.Scan(current.FileName).seconds==Media.Scan(take.FileName).seconds,
                "Matches written Bengali duration "+voice);
        }
        var last=ids.Last();
        await UseProject(last);
        await Task.Delay(400);
        var cancel=await Open();
        await Click(ReviewDialogFrame(cancel),"Clear readings");
        cancel.Hide();
        await Task.Delay(400);
        Check(ScriptReading(text)==spoken && current?.Id==last.Selected,"Cancel preserves rules and selection");
        File.WriteAllLines(proof,[last.Id,current!.Id,Media.Scan(current.FileName).PcmHash]);
        mark("Finished phrase render");
    }

    async Task CheckLoanwords(string folder,Action<string> mark,Func<string,FrameworkElement?,Task> capture,bool restart)
    {
        const string text="আজ আমি office থেকে ফিরেছি। আজ meeting-এর পর PIN ৩৪ ৫৬ দিন। আজ ৩–৫ km হাঁটব। আগে ticket দেখান। তারপর station-এ যাব। সময় লাগবে ২৫–৩০ মিনিট।";
        const string spoken="আজ আমি অফিস থেকে ফিরেছি। আজ মিটিংয়ের পর পিন ৩৪ ৫৬ দিন। আজ ৩–৫ km হাঁটব। আগে টিকিট দেখান। তারপর স্টেশনে যাব। সময় লাগবে ২৫–৩০ মিনিট।";
        const string full="আজ আমি অফিস থেকে ফিরেছি। আজ মিটিংয়ের পর পিন ৩৪ ৫৬ দিন। আজ তিন থেকে পাঁচ কিলোমিটার হাঁটব। আগে টিকিট দেখান। তারপর স্টেশনে যাব। সময় লাগবে পঁচিশ থেকে ত্রিশ মিনিট।";
        const string phrase="আজ একটি project update এসেছে।";
        var proof=Path.Combine(folder,"mixed-project.txt");
        var selection=Path.Combine(folder,"loanword-selection.txt");
        void Check(bool ok,string message)
        {
            if(!ok)throw new IOException("Failed loanwords "+message);
            mark("Pass "+message);
        }
        async Task Toggle(bool enable)
        {
            reviewDialog=null;
            var run=Pronunciation();
            for(int n=0;n<50 && reviewDialog==null;n++) await Task.Delay(80);
            await Task.Delay(450);
            if(reviewDialog?.Content is not FrameworkElement content) throw new IOException("Missing rules dialog.");
            var choice=DescendantsOf<CheckBox>(content).Single(x=>x.Content as string=="Use Bengali for common English words");
            var forms=DescendantsOf<CheckBox>(content).Single(x=>(x.Content as string)?.Contains("PIN and OTP")==true);
            Check(choice.IsChecked==!enable && choice.Visibility==Visibility.Visible,"Project pronunciation state");
            Check(forms.IsChecked==!enable && forms.Visibility==Visibility.Visible,"Project mixed form state");
            choice.IsChecked=enable;
            forms.IsChecked=enable;
            await Task.Delay(350);
            Check(DescendantsOf<TextBlock>(content).Any(t=>t.Text==(enable?spoken:text)),"Updated spoken preview");
            FrameworkElement panel=content;
            while(panel.Name!="BackgroundElement" && VisualTreeHelper.GetParent(panel) is FrameworkElement parent)
                panel=parent;
            if(enable) await capture("BengaliLoanwords",panel);
            var save=DescendantsOf<Button>(panel).First(b=>b.Name=="PrimaryButton" || b.Content as string=="Save rules");
            ((IInvokeProvider)new ButtonAutomationPeer(save).GetPattern(PatternInterface.Invoke)).Invoke();
            await run.WaitAsync(TimeSpan.FromSeconds(12));
        }
        muted=true;
        Check(Has("swara") && Has("en") && !Has("bn"),"Local original voices only");
        if(!restart)
        {
            Check(freshReview && !db.Items.Any() && db.Get("dict")=="","Fresh local project");
            var project=ScriptProject.New("One familiar word","Speech",text,"bilingual");
            await UseProject(project);
            await Task.Delay(450);
            Check(ScriptReading(text)==text && !options.BengaliLoanwords && !options.BengaliMixedForms,"Default keeps both languages");
            await Toggle(true);
            Check(ScriptReading(text)==spoken && ScriptReading(phrase)==phrase &&
                LibraryScriptLanguage()==ScriptLanguage.Bengali && Readiness(text)==SpeechState.Ready &&
                db.Get("dict")=="" && scriptBox!.Text==text,"Bengali reading with original script and shared rules intact");
            await Generate(text);
            Check(current is {Script:text,Voice:"bilingual"} && Documents.Read(project.Id)!.Options is {BengaliLoanwords:true,BengaliMixedForms:true},
                "Original script saved with spoken preference");
            var take=current!;
            File.WriteAllText(proof,project.Id);
            File.WriteAllLines(selection,[take.Id,Media.Scan(take.FileName).PcmHash]);
            var control=ScriptProject.New("Written in Bengali","Speech",full,"swara");
            await UseProject(control);
            await Task.Delay(400);
            Check(!options.BengaliLoanwords && !options.BengaliMixedForms && ScriptReading(text)==text,"Second project independent");
            await Generate(full);
            Check(current is {Script:full,Voice:"swara"} && current.Id!=take.Id &&
                Media.Scan(current.FileName).seconds==Media.Scan(take.FileName).seconds,
                "Same duration as a single Bengali Swara rendering");
            await UseProject(Documents.Read(project.Id)!);
            await Task.Delay(400);
            mark("Finished loanwords render");
            return;
        }
        await ResumeSpeech();
        await Task.Delay(450);
        var expected=File.ReadAllLines(selection);
        Check(Documents.Active==File.ReadAllText(proof) && options.BengaliLoanwords && options.BengaliMixedForms && current?.Id==expected[0] &&
            ScriptReading(text)==spoken && vm.Draft==text,"Reading restored with selected audio");
        var output=Path.Combine(folder,"loanwords.wav");
        await ExportTake(current!,session.ExportContext!,output);
        Check(Media.Scan(output).PcmHash==expected[1],"Restored original Bengali samples");
        await Toggle(false);
        Check(!options.BengaliLoanwords && !options.BengaliMixedForms && ScriptReading(text)==text && LibraryScriptLanguage()==ScriptLanguage.Mixed &&
            current?.Id==expected[0] && db.Items.Count()==2,"Bilingual routing restored without changing audio");
        mark("Finished loanwords restart");
    }

    async Task CheckMixedReading(string folder,Action<string> mark,Func<string,FrameworkElement?,Task> capture,string mode)
    {
        void Check(bool ok,string label)
        {
            if(!ok)throw new IOException("Failed mixed reading "+label);
            mark("Pass "+label);
        }
        const string first="আজ আমি office থেকে গাড়িতে করে বাড়ি ফিরেছি, চায়ের দাম BDT ২৫.৫০। Please call আমাকে tomorrow morning.";
        const string last="Weight 1,250.5 কেজির প্যাকেট এবং Distance 1,00,000 মিটারের পর গতি “৮০ km/h”, Limit (5 kg-এর) বেশি নয়, OTP: ১২৩ ৪৫৬ লিখুন।";
        const string text=first+"\r"+last;
        var proof=Path.Combine(folder,"mixed-project.txt");
        var saved=Path.Combine(folder,"mixed-selection.txt");
        muted=true;
        Check(Has("swara") && !Has("bn"),"Local Tiny Swara without MMS");
        if(mode=="mixed-missing")
        {
            Check(freshReview && !db.Items.Any() && !Has("en"),"Fresh profile without Piper");
            var project=ScriptProject.New("A bilingual reading","Speech","","bilingual");
            await UseProject(project with {Options=project.Options with {Pause=240,ParagraphPause=510}});
            await Task.Delay(350);
            scriptBox!.Text=text;
            await Task.Delay(450);
            Check(Readiness(text)==SpeechState.MissingPack && !generateButton!.IsEnabled &&
                DescendantsOf<TextBlock>(Body).Any(x=>x.Text=="Install Piper in AI models."),
                "Missing Piper explained");
            await Generate(text);
            Check(!db.Items.Any() && current==null,"No substitute or audio on missing pack");
            await capture("MissingPiper",null);
            var open=DescendantsOf<Button>(Body).Single(x=>AutomationProperties.GetName(x)=="Review voice packs");
            ((IInvokeProvider)new ButtonAutomationPeer(open).GetPattern(PatternInterface.Invoke)).Invoke();
            await Task.Delay(450);
            Check(page=="AI models" && prioritizePack=="en" && !Has("en") &&
                Documents.Read(project.Id) is {Script:text,Voice:"bilingual",Selected:null},
                "Review opened at the required pack and saved the draft");
            File.WriteAllText(proof,project.Id);
            mark("Finished mixed missing");
            return;
        }
        var id=File.ReadAllText(proof);
        await ResumeSpeech();
        await Task.Delay(400);
        Check(Has("en") && Documents.Active==id && scriptBox!.Text==text &&
            vm.Voice=="bilingual" && vm.Draft==text && pause==240 && options.ParagraphPause==510 &&
            generateButton!.IsEnabled && Readiness(text)==SpeechState.Ready,
            "Recovered draft, local mixed voice and independent pauses");
        if(mode=="mixed-render")
        {
            Check(!db.Items.Any() && current==null,"No duplicate after pack recovery");
            await Generate(text);
            Check(current is {Voice:"bilingual",Script:text,Kind:"speech"} &&
                Documents.Read(id)!.Selected==current.Id && db.Items.Count()==1,
                "Mixed generation selected and saved");
            File.WriteAllLines(saved,[current!.Id,Media.Scan(current.FileName).PcmHash]);
            await capture("MixedReading",null);
            mark("Finished mixed render");
            return;
        }
        var expected=File.ReadAllLines(saved);
        Check(current?.Id==expected[0] && current.Script==text && db.Items.Count()==1 &&
            Media.Scan(current.FileName).PcmHash==expected[1],"Original recording restored");
        var output=Path.Combine(folder,"mixed-selected.wav");
        await ExportTake(current!,session.ExportContext!,output);
        Check(Media.Scan(output).PcmHash==expected[1],"Reopened export has original samples");
        mark("Finished mixed restart");
    }
}
#endif
