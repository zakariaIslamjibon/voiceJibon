#if VOICEJIBON_UI_TEST && VOICEJIBON_DESIGN_REVIEW
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media.Imaging;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace VoiceJibon;

public sealed partial class MainWindow
{
    // Opt-in, disposable preview host only. Never capture an existing library.
    readonly bool freshReview = !File.Exists(Path.Combine(App.Root, "library.db"));

    async Task ReviewScreens()
    {
        if (!freshReview || db.Items.Any() || vm.Draft.Length != 0) return;
        var folder = Directory.CreateDirectory(Path.Combine(App.Root, "review")).FullName;
        var measurements = new List<string> { "theme,page,width,height,scale,extent,viewport,renderMs" };
        Root.IsHitTestVisible = false;
        try
        {
            foreach (var theme in new[] { ElementTheme.Light, ElementTheme.Dark, ElementTheme.Default })
            {
                Root.RequestedTheme = theme;
                if (theme == ElementTheme.Default) AppWindow.Resize(new(690, 660));
                await Task.Delay(300);
                foreach (var name in routes.Keys)
                {
                    var timer = System.Diagnostics.Stopwatch.StartNew();
                    Go(name);
                    Root.UpdateLayout();
                    await Task.Delay(180);
                    if (page != name || Body.Children.Count < 2) throw new IOException("Unexpected review destination.");
                    var bitmap = new RenderTargetBitmap();
                    await bitmap.RenderAsync(Root);
                    timer.Stop();
                    measurements.Add(FormattableString.Invariant($"{theme},{name},{bitmap.PixelWidth},{bitmap.PixelHeight},{Root.XamlRoot.RasterizationScale},{Scroll.ExtentWidth},{Scroll.ViewportWidth},{timer.ElapsedMilliseconds}"));
                    var bytes = (await bitmap.GetPixelsAsync()).ToArray();
                    using var stream = new InMemoryRandomAccessStream();
                    var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, stream);
                    encoder.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied,
                        (uint)bitmap.PixelWidth, (uint)bitmap.PixelHeight, 96, 96, bytes);
                    await encoder.FlushAsync();
                    stream.Seek(0);
                    await using var file = File.Create(Path.Combine(folder, $"{theme}-{name}.png"));
                    await stream.AsStreamForRead().CopyToAsync(file);
                }
            }
            await File.WriteAllLinesAsync(Path.Combine(folder, "measurements.csv"), measurements);
        }
        finally
        {
            Root.IsHitTestVisible = true;
            Root.RequestedTheme = ElementTheme.Default;
            AppWindow.Resize(new(1160, 800));
            Go("Home");
        }
    }
}
#endif
