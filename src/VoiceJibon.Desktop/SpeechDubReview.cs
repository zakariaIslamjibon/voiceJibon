#if VOICEJIBON_UI_TEST && VOICEJIBON_DESIGN_REVIEW
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using NAudio.Wave;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    async Task VerifySpeakerAssignment(Action<string> mark,Action<string> visit,Func<string,FrameworkElement?,Task> capture)
    {
        if(!freshReview || !reviewing || !Has("swara") || !Has("tone"))
            throw new IOException("Use a fresh synthetic Swara and OpenVoice preview.");
        void Check(bool ok,string label)
        {
            if(!ok) throw new IOException(label);
            mark(label+" passed");
        }
        visit("Create speech");
        var source=await Speak("আমাদের গ্রামের পাশে একটি নদী আছে। প্রতিদিন সকালে আমরা নদীর ধারে হাঁটতে যাই। আজ আকাশ পরিষ্কার।",null,narrator:"swara");
        var synthetic=new Item{Kind="reference",Title="Synthetic test voice",Voice="Consent confirmed"};
        File.Copy(source.FileName,synthetic.FileName);
        db.Items.Add(synthetic);db.SaveChanges();
        var track=new CaptionTrack(db,source.Id);
        track.Save([new(.25,1.55,"চলো যাই।","রিমা"),new(2,3.2,"সকাল হয়েছে।","Ben"),
            new(3.6,4.9,"আবার দেখা হবে।","রিমা")]);
        OpenCaptions(DubPage,source);
        await Task.Delay(550);
        void Click(Button button)=>((IInvokeProvider)new ButtonAutomationPeer(button).GetPattern(PatternInterface.Invoke)).Invoke();
        Button ActionButton(string name)=>DescendantsOf<Button>(Body).Single(b=>AutomationProperties.GetName(b)==name);
        ComboBox Voice()=>DescendantsOf<ComboBox>(Body).Single(c=>AutomationProperties.GetName(c)=="Voice reference");
        async Task Assign(bool apply)
        {
            reviewDialog=null;
            Click(ActionButton("Apply voice to speaker"));
            for(int i=0;i<60 && reviewDialog==null;i++) await Task.Delay(80);
            await Task.Delay(380);
            if(reviewDialog?.Content is not FrameworkElement panel) throw new IOException("Speaker dialog missing.");
            if(!apply) reviewDialog.Hide();
            else
            {
                while(panel.Name!="BackgroundElement" && Microsoft.UI.Xaml.Media.VisualTreeHelper.GetParent(panel) is FrameworkElement parent)
                    panel=parent;
                Click(DescendantsOf<Button>(panel).First(b=>b.Name=="PrimaryButton" || b.Content as string=="Apply voice"));
            }
            await Task.Delay(700);
        }
        Caption[] Rows()=>new CaptionTrack(db,source.Id).Rows;
        Voice().SelectedIndex=1;
        await Task.Delay(100);
        await Assign(false);
        Check(Rows()[0].Reference==synthetic.Id && Rows()[2].Reference==null,"Cancel preserved single selection");
        await Assign(true);
        Check(Rows().Select(c=>c.Reference).SequenceEqual(new string?[]{synthetic.Id,null,synthetic.Id}),"Speaker references restored");
        Click(ActionButton("Undo"));await Task.Delay(450);
        Check(Rows()[2].Reference==null && Rows()[0].Reference==synthetic.Id,"Undo speaker group");
        Click(ActionButton("Redo"));await Task.Delay(450);
        Check(Rows()[2].Reference==synthetic.Id,"Redo speaker group");
        await capture("SpeakerAssignment",null);
        await RenderTrack(new CaptionTrack(db,source.Id),source,"swara");
        Check(current?.Kind=="dub" && session.ExportContext?.Id==current.Id &&
            db.Items.Count(i=>i.Kind=="cloned speech")==2,"Two conditioned lines and one source line rendered");
        await ExportTake(current!,session.ExportContext!,Path.Combine(App.Root,"review","Speaker.wav"));
        OpenCaptions(DubPage,source);
        await Task.Delay(600);
        Voice().SelectedIndex=0;
        await Task.Delay(100);
        await Assign(true);
        Check(Rows().All(c=>c.Reference==null),"Reset speaker to source model");
        mark("Finished speaker checks");
    }
    async Task VerifySpokenDub(Action<string> mark, Action<string> visit, Func<string,FrameworkElement?,Task> capture)
    {
        if (!freshReview || !reviewing) throw new IOException("Use a fresh dubbing preview.");
        void Check(bool condition,string name)
        {
            if (!condition) throw new IOException(name);
            mark(name+" passed");
        }
        ComboBox Narrator()=>DescendantsOf<ComboBox>(Body).Single(x=>AutomationProperties.GetName(x)=="Narrator");
        const string text="সভা সকাল ১০:৩০টায় শুরু হবে। রাত ০০:০৫ মিনিটে আবার দেখা হবে। সবাইকে সময়মতো আসার অনুরোধ করছি।";
        visit("Create speech");
        var source=await Speak(text,null,narrator:"swara");
        Check(source.Script==text && source.Voice=="swara","Original clock phrases retained");
        await ExportTake(source,session.ExportContext!,Path.Combine(App.Root,"review","Clock.wav"));
        var track=new CaptionTrack(db,source.Id);
        Caption[] rows=[new(.25,1.9,"আমাদের সভা।"),new(2.3,4.4,"আজকের project update Windows 11-এ save করেছি।")];
        track.Save(rows);
        OpenCaptions(DubPage,source);
        await Task.Delay(550);
        bool rejected=false;
        try { await RenderTrack(track,source,"swara"); }
        catch(IOException ex) when(ex.Message.Contains("matching narrator")) {rejected=true;}
        Check(rejected && db.Items.Count()==1,"Invalid second cue stopped the entire dub before synthesis");
        rejected=false;
        try { ValidateDub([rows[0] with {Reference=source.Id}],"bilingual"); }
        catch(IOException ex) when(ex.Message.Contains("Source model")) {rejected=true;}
        Check(rejected,"Mixed dub rejected a reference");
        var narrator=Narrator();
        narrator.SelectedIndex=Array.IndexOf(dubModels,"bilingual");
        await Task.Delay(250);
        Check(db.Get("dub-model-"+source.Id)=="bilingual","Mixed narrator saved for this track");
        narrator.StartBringIntoView();
        await Task.Delay(450);
        await capture("MixedDub",null);
        await RenderTrack(track,source,dubModels[narrator.SelectedIndex]);
        var dub=current!;
        Check(dub.Kind=="dub" && db.Items.Count()==4 &&
            rows.All(c=>db.Items.Any(i=>i.Voice=="bilingual" && i.Script==c.Text)),"Mixed dub and exact original cue scripts saved");
        await ExportTake(dub,session.ExportContext!,Path.Combine(App.Root,"review","Dub.wav"));
        using var before=new WaveFileReader(source.FileName);
        using var after=new WaveFileReader(dub.FileName);
        Check(before.WaveFormat.SampleRate==after.WaveFormat.SampleRate &&
            before.Length/before.WaveFormat.BlockAlign==after.Length/after.WaveFormat.BlockAlign,
            "Dub matches original frame count");
        visit("Home");
        OpenCaptions(DubPage,source);
        await Task.Delay(550);
        Check(Narrator().SelectedItem as string=="Tiny Swara F + Piper · Mixed" &&
            new CaptionTrack(db,source.Id).Rows.SequenceEqual(rows),"Narrator and timed script restored");
        async Task Listen(string name,Item expected)
        {
            var button=DescendantsOf<Button>(Body).Single(x=>AutomationProperties.GetName(x)==name);
            Check(button.IsEnabled,name+" available");
            ((IInvokeProvider)new ButtonAutomationPeer(button).GetPattern(PatternInterface.Invoke)).Invoke();
            for(int i=0;i<100 && (current?.Id!=expected.Id || output?.PlaybackState!=PlaybackState.Playing);i++)
                await Task.Delay(30);
            Check(current?.Id==expected.Id && output?.PlaybackState==PlaybackState.Playing &&
                session.ExportContext?.Id==expected.Id,name+" selected matching take");
            for(int i=0;i<150 && output?.PlaybackState==PlaybackState.Playing;i++) await Task.Delay(30);
            Check(output?.PlaybackState==PlaybackState.Stopped && reader!=null &&
                reader.Position==Track.Frames(rows[0].End)*reader.WaveFormat.BlockAlign,name+" stopped at exact end frame");
        }
        await Listen("Play original cue",source);
        await Listen("Play dubbed cue",dub);
        await capture("CueComparison",null);
        Check(DubComparison.Find(db,track,"swara")==null &&
            DubComparison.Find(db,new CaptionTrack(db,source.Id,true),"bilingual")==null,
            "Other narrator and translation could not use the original comparison");
        var beforeHash=Media.Scan(dub.FileName).PcmHash;
        var fresh=new CaptionTrack(db,source.Id);
        var revised=rows.ToArray();
        revised[1]=rows[1] with {Text="এবার final report তৈরি হয়েছে।"};
        fresh.Save(revised);
        Check(DubComparison.Find(db,fresh,"bilingual")==null && DubComparison.Find(db,track,"bilingual")==null,
            "Changed transcript rejected a stale dub");
        await RenderDubLine(fresh,source,1,"bilingual");
        var chosen=current!;
        Check(chosen.Script==revised[1].Text && db.Items.Count()==5,"One edited line regenerated");
        using(var reopened=new Library())
        {
            var saved=new CaptionTrack(reopened,source.Id);
            var key=DubLine.Key(saved.TrackKey,1);
            var request=DubLine.RequestFor(key,revised[1],revised[1].Text,"bilingual",vm.Speed,pause);
            var found=await DubLine.Find(reopened,key,request,revised[1],"bilingual");
            Check(found?.Id==chosen.Id,"New line reopened from local storage");
        }
        await RenderTrack(new CaptionTrack(db,source.Id),source,"bilingual");
        var assembled=current!;
        Check(assembled.Kind=="dub" && assembled.Id!=dub.Id && db.Items.Count()==6 &&
            Media.Scan(dub.FileName).PcmHash==beforeHash,"Reassembled both saved lines without extra speech or overwriting the old dub");
        foreach(var format in Media.ExportFormats)
            await ExportTake(assembled,session.ExportContext!,Path.Combine(App.Root,"review","Revised."+format));
        Check(Media.Scan(Path.Combine(App.Root,"review","Revised.wav")).PcmHash==Media.Scan(assembled.FileName).PcmHash,
            "Selected revised dub WAV verified");
        // Substitute another valid file in the isolated library. Only the affected cue should regenerate.
        ClearPlayer();
        var savedLine=await File.ReadAllBytesAsync(chosen.FileName);
        try
        {
            File.Copy(source.FileName,chosen.FileName,true);
            await RenderTrack(new CaptionTrack(db,source.Id),source,"bilingual");
        }
        finally { await File.WriteAllBytesAsync(chosen.FileName,savedLine); }
        Check(db.Items.Count()==8 && db.Items.Count(x=>x.Script==revised[1].Text)==2 &&
            db.Items.Count(x=>x.Script==rows[0].Text)==1,"A substituted recording invalidated just one line");
        await ExportTake(current!,session.ExportContext!,Path.Combine(App.Root,"review","Recovered.wav"));
        var latest=current!;
        ClearPlayer();
        var originalBytes=await File.ReadAllBytesAsync(latest.FileName);
        try
        {
            File.Copy(source.FileName,latest.FileName,true);
            bool blocked=false;
            try { await CompareDubCue(fresh,0,"bilingual"); }
            catch(IOException) { blocked=true; }
            Check(blocked && current==null,"Substituted dub rejected before playback");
        }
        finally { await File.WriteAllBytesAsync(latest.FileName,originalBytes); }
        mark("Finished mixed dubbing checks");
        await VerifyMixedReading(mark,visit,capture);
    }

    async Task VerifyMixedReading(Action<string> mark,Action<string> visit,Func<string,FrameworkElement?,Task> capture)
    {
        T Control<T>(string name) where T:FrameworkElement =>
            DescendantsOf<T>(Body).Single(c=>AutomationProperties.GetName(c)==name);
        static void Click(Button b)=>((IInvokeProvider)new ButtonAutomationPeer(b).GetPattern(PatternInterface.Invoke)).Invoke();
        const string script="আজ সভা।";
        db.Put("dict","সভা=project meeting");
        visit("Voice remixing");
        await Task.Delay(350);
        var narrator=Control<ComboBox>("Original narrator");
        var open=Control<Button>("Open adjusted script");
        narrator.SelectedIndex=1;
        Control<TextBox>("Reading script").Text=script;
        await Task.Delay(240);
        if(open.IsEnabled) throw new IOException("Pronounced script language mismatch missed.");
        narrator.SelectedIndex=Array.FindIndex(VoiceReading.RemixVoices,v=>v.Id=="bilingual");
        Control<Slider>("Remix reading speed").Value=1.15;
        Control<Slider>("Remix sentence pause in milliseconds").Value=240;
        await Task.Delay(350);
        if(!open.IsEnabled) throw new IOException("Mixed reading unavailable.");
        await capture("Remix",null);
        reviewDialog=null;
        Click(open);
        for(int i=0;i<40 && reviewDialog==null;i++) await Task.Delay(100);
        await Task.Delay(400);
        if(reviewDialog?.Content is not FrameworkElement panel) throw new IOException("Expected a reading confirmation.");
        while(panel.Name!="BackgroundElement" && Microsoft.UI.Xaml.Media.VisualTreeHelper.GetParent(panel) is FrameworkElement parent)
            panel=parent;
        Click(DescendantsOf<Button>(panel).First(b=>b.Name=="PrimaryButton"));
        for(int i=0;i<50 && page!="Create speech";i++) await Task.Delay(100);
        await Task.Delay(500);
        if(page!="Create speech" || scriptBox?.Text!=script || vm.Voice!="bilingual" ||
            Math.Abs(vm.Speed-1.15)>.001 || pause!=240 || profile!=null)
            throw new IOException("Adjusted reading did not transfer.");
        await Generate(script);
        if(current?.Voice!="bilingual" || current.Script!=script || db.Get("draft")!=script)
            throw new IOException("The original reading was not preserved.");
        await ExportTake(current,session.ExportContext!,Path.Combine(App.Root,"review","Reading.wav"));
        await capture("MixedReading",null);
        mark("Remix kept original text and rendered the pronounced bilingual reading passed");
        var activeProject=Documents.Active;
        var previousDraft=vm.Draft;
        var previousSettings=options;
        const string sample="আমাদের গ্রামে একটি নদী আছে। ভোরে সেখানে নৌকা চলতে শুরু করে।";
        async Task Reading(string name,double expectedRate,int expectedPause,int expectedPitch)
        {
            var prior=current?.Id;
            var create=Control<Button>("Generate reading");
            for(int i=0;i<30 && !create.IsEnabled;i++) await Task.Delay(100);
            if(!create.IsEnabled)
            {
                await capture(name+"Unavailable",null);
                throw new IOException(name+" reading unavailable.");
            }
            Click(create);
            for(int i=0;i<240 && current?.Id==prior;i++) await Task.Delay(100);
            if(current==null || current.Id==prior || current.Script!=sample || current.Voice!="swara" ||
                session.ExportContext?.Id!=current.Id || vm.Draft!=previousDraft || db.Get("draft")!=previousDraft ||
                options!=previousSettings || Documents.Active!=activeProject || db.Get("dict")!="সভা=project meeting" ||
                Documents.Read(activeProject)?.Takes.Contains(current.Id)!=false)
                throw new IOException(name+" changed the speech project or failed to select the reading.");
            var stored=FromTake(current).Options;
            if(Math.Abs(stored.Speed-expectedRate)>.001 || stored.Pause!=expectedPause || stored.Pitch!=expectedPitch)
                throw new IOException(name+" lost its delivery settings.");
            await ExportTake(current,session.ExportContext!,Path.Combine(App.Root,"review",name+".wav"));
            await capture(name,null);
            mark(name+" saved a reading with independent settings and untouched speech project passed");
        }
        visit("Voice remixing");
        await Task.Delay(300);
        Control<ComboBox>("Original narrator").SelectedIndex=Array.FindIndex(VoiceReading.RemixVoices,v=>v.Id=="swara");
        Control<TextBox>("Reading script").Text=sample;
        Control<Slider>("Remix reading speed").Value=.9;
        Control<Slider>("Remix sentence pause in milliseconds").Value=320;
        Control<Slider>("Remix voice pitch").Value=-3;
        await Reading("Adjusted",.9,320,-3);
        visit("Voice design");
        await Task.Delay(300);
        Control<ComboBox>("Intended language").SelectedIndex=0;
        Control<ComboBox>("Existing narrator").SelectedIndex=0;
        Control<TextBox>("Preview script").Text=sample;
        await Reading("Natural",1,180,0);
        mark("Finished reading checks");
    }
}
#endif
