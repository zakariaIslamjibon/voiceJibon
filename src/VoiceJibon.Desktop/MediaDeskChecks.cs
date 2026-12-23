#if VOICEJIBON_UI_TEST && VOICEJIBON_DESIGN_REVIEW
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Automation;
using NAudio.Wave;
using System.Diagnostics;
namespace VoiceJibon;

public sealed partial class MainWindow
{
    async Task VerifyMediaDesk(string folder,Action<string> mark,Action<string> visit,Func<string,FrameworkElement?,Task> capture)
    {
        void Check(bool ok,string name)
        {
            mark(name+" "+ok);
            if(!ok)throw new IOException(name);
        }
        static IEnumerable<T> FindControls<T>(DependencyObject root) where T:FrameworkElement
        {
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)
            {
                var child=VisualTreeHelper.GetChild(root,i);
                if(child is T hit)yield return hit;
                foreach(var node in FindControls<T>(child))yield return node;
            }
        }
        async Task Shot(string name)
        {
            await capture(name,null);
            var left=Body.TransformToVisual(Root).TransformPoint(new Windows.Foundation.Point()).X;
            Check(Scroll.ScrollableWidth<=1 && left>=-1 && left+Body.ActualWidth<=Root.ActualWidth+1,name+" bounds");
        }
        muted=true;AppWindow.Resize(new(1330,930));await Task.Delay(520);
        visit(SpeechText);await Shot("Empty");
        if(!Has("swara") || !Has("tone") || !Has("asr_bn") || !Has("asr"))
        {
            mark("Finished missing packs");return;
        }
        var fixture=Path.Combine(AppContext.BaseDirectory,"fixtures");
        await Import(false,Path.Combine(fixture,"নদী.wav"));
        var source=current!;
        await Import(false,Path.Combine(fixture,"সকাল.wav"));
        var other=current!;
        var watch=Stopwatch.StartNew();
        await RecognizeBatch([other,source],"bn",false);
        mark("Two Bengali transcripts ms "+watch.ElapsedMilliseconds);
        var first=new CaptionTrack(db,source.Id);
        Check(first.Rows.Length>0 && first.Rows[0].Text.Any(c=>c>='\u0980' && c<='\u09ff'),"Zipformer Bengali");
        Check(new CaptionTrack(db,other.Id).Rows.Length>0,"Second transcript");
        await Preview(source);visit(SpeechText);
        await Shot("Recognized");
        var translated=new CaptionTrack(db,source.Id,true);
        await RecognizeTrack(source,translated,"bn",true);
        Check(translated.Rows.Length>0 && new CaptionTrack(db,source.Id).Version==first.Version,"Whisper English track separate");
        var duration=reader!.TotalTime.TotalSeconds;
        first.Save([new(.125,2.35,"আমার নাম জাকির।","তানভীর"),new(2.4,Math.Round(duration-.01,3),"বাংলাদেশে থাকি।","তানভীর")]);
        visit(SubtitlePage);await Task.Delay(430);
        var text=FindControls<TextBox>(Body).Single(x=>(x.Header as string)?.StartsWith("Cue ")==true);
        Check(text.Focus(FocusState.Keyboard),"Keyboard cue focus");
        text.Text="নদীর পাশে বসে\nRiver & sky";
        await Task.Delay(810);
        var edited=new CaptionTrack(db,source.Id);
        Check(edited.Rows[0].Text=="নদীর পাশে বসে\nRiver & sky","Multiline autosave");
        await Shot("Editor");
        foreach(var ext in new[]{".srt",".vtt",".txt",".json"})
        {
            var file=Path.Combine(folder,"সম্পাদনা"+ext);
            await CaptionFiles.Export(file,edited.Rows);
            if(ext!=".txt")
            {
                var read=CaptionFiles.Read(file);
                Check(read.Length==2 && read[0].Text==edited.Rows[0].Text && read[1].Start==2.4,"Round trip "+ext);
            }
        }
        await AuditionCue(source,edited.Rows[0]);
        await Task.Delay(385);
        Check(reader!.CurrentTime.TotalSeconds>.125,"Cue playback advanced");
        ToggleAudio();
        Root.RequestedTheme=ElementTheme.Dark;AppWindow.Resize(new(640,490));await Task.Delay(490);
        visit(SubtitlePage);await Shot("SmallEditor");
        Scroll.ChangeView(null,Scroll.ScrollableHeight,null,true);await Shot("SmallControls");
        Root.RequestedTheme=ElementTheme.Light;AppWindow.Resize(new(1330,930));await Task.Delay(480);
        edited.Save([new(.125,2.35,"আমার নাম জাকির।","তানভীর"),edited.Rows[1]]);
        db.Put("dub-model-"+source.Id,"swara");
        visit(DubPage);await Shot("Dubbing");
        watch.Restart();
        await RenderTrack(transcript!,source,"swara");
        mark("Dub ms "+watch.ElapsedMilliseconds);
        var dubbed=current!;
        var scan=Media.Scan(dubbed.FileName);
        Check(dubbed.Kind=="dub" && Math.Abs(scan.seconds-duration)<.00005 && scan.Rms>.002,"Timed two-line dub");
        await Shot("Dubbed");
        var target=new Item{Kind="reference",Title="Synthetic Bengali test",Voice="Consent confirmed"};
        await Media.Render(Path.Combine(fixture,"reference.wav"),target.FileName,default);
        db.Items.Add(target);db.SaveChanges();
        await Preview(source);visit(ChangePage);await Shot("ChangeVoice");
        var changed=await ChangeVoice(source,target);
        var conversion=Media.Scan(changed.FileName);
        Check(conversion.Rms>.002 && conversion.PcmHash!=Media.Scan(source.FileName).PcmHash,"OpenVoice source conversion");
        await Shot("Converted");
        mark("Finished media checks");
    }
}
#endif
