#if VOICEJIBON_UI_TEST && VOICEJIBON_DESIGN_REVIEW
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    // Run in a disposable Windows review profile only. No model or file picker is used.
    async Task VerifyCreativeDesk(Action<string> mark)
    {
        void Check(bool pass,string name)
        {
            mark("Creative UI · "+name+" "+pass);
            if(!pass)throw new IOException("Creative UI check failed · "+name);
        }
        async Task Visit(string route)
        {
            Go(route);
            await Task.Delay(240);
            Body.UpdateLayout();
            Check(page==route && Body.Children.Count>1,route+" opened");
        }
        T Find<T>(string name) where T:Control =>
            DescendantsOf<T>(Body).FirstOrDefault(x=>AutomationProperties.GetName(x)==name)
                ??throw new IOException($"Missing control on {page} · {name}");
        bool TextVisible(string text)=>DescendantsOf<TextBlock>(Body).Any(t=>t.Text.Contains(text));
        async Task Click(string name)
        {
            var button=Find<Button>(name);
            if(!button.IsEnabled)throw new IOException("Disabled control · "+name);
            ((IInvokeProvider)new ButtonAutomationPeer(button).GetPattern(PatternInterface.Invoke)).Invoke();
            await Task.Delay(210);
            Body.UpdateLayout();
        }
        const string written="নদীর সুর · River theme";
        await Visit("Music generation");
        Find<TextBox>("Composition brief").Text=written;
        Find<ComboBox>("Arrangement").SelectedIndex=1;
        await Click("Keep version");
        Check(creativeHistory["Music"].Last().Fields["Composition brief"]==written &&
            creativeHistory["Music"].Last().Fields["Arrangement"]=="Vocals","Bilingual version retained");
        Check(!Find<Button>("Generate music").IsEnabled,"Composition blocked without a model");
        Note.IsOpen=false;

        await Visit("Image generation");
        Find<ComboBox>("Aspect ratio").SelectedIndex=1;
        Check(TextVisible("1080 × 1920") && !Find<Button>("Generate image").IsEnabled,"Portrait dimensions and image boundary");
        await Visit("Video generation");
        Find<NumberBox>("Seconds").Value=4;
        Find<ComboBox>("Frame rate").SelectedIndex=2;
        Check(TextVisible("120 planned frames") && !Find<Button>("Generate video").IsEnabled,"Shot timing and video boundary");
        await Visit("Avatar creation");
        Check(!Find<Button>("Animate").IsEnabled,"Identity animation unavailable");
        await Visit("Lip synchronization");
        Find<NumberBox>("Audio offset (ms)").Value=-180;
        Check(TextVisible("180 ms before") && !Find<Button>("Synchronize").IsEnabled,"Negative offset and sync boundary");

        await Visit("AI Producer");
        Find<TextBox>("Production steps, one per line").Text="Opening";
        await Click("Add outline");
        Check(Find<TextBox>("Production steps, one per line").Text.StartsWith("Opening") &&
            DescendantsOf<CheckBox>(Body).Count()>=4,"Manual outline preserves prior steps");
        Find<CheckBox>("Opening").IsChecked=true;
        Check(TextVisible("1 of "),"Checklist counts manual completion");
        await Visit("Conversational AI agents");
        Find<TextBox>("Draft turn").Text=written;
        await Task.Delay(120);
        await Click("Add turn");
        Check(TextVisible(written) && !Find<Button>("Start conversation").IsEnabled,"Manual rehearsal preserves Bengali");
        await Click("New agent");
        Check(agentKeys.Count>1 && !TextVisible(written),"Agent drafts are separate");
        await Visit("Music generation");
        Check(Find<TextBox>("Composition brief").Text==written,"Music draft restored after navigation");

        await Visit("Flows");
        await Click("Speech preset");
        await Click("Connect audio from Library audio");
        await Click("Connect audio to Compressor");
        Check(flowEffects[0]=="Compressor" && flowEffects.Count==3,"Forward port connection reorders without dropping nodes");
        await Click("Connect audio from Low cut");
        await Click("Connect audio to Compressor");
        Check(TextVisible("Only forward audio") && flowEffects[0]=="Compressor","Backward connection blocked");
        Find<TextBox>("Search audio effects").Text="normalize";
        await Task.Delay(150);
        await Click("Add step");
        Check(flowEffects[^1]=="Normalize loudness" && flowEffects.Count==4,"Search and append audio node");
        await Click("Speech preset");
    }
}
#endif
