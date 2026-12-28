using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.UI.Xaml;
using Serilog;

namespace VoiceJibon;

public partial class App : Application
{
    private Window? window;
    private IHost? host;
#if VOICEJIBON_UI_TEST
    internal static readonly string Root = Path.Combine(AppContext.BaseDirectory, "preview-data", "voiceJibon");
#elif VOICEJIBON_CORE
    // Keep the local Core Voice edition independent of installed and preview libraries.
    internal static readonly string Root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "voiceJibonCore", "voiceJibon");
#else
    internal static readonly string Root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "voiceJibon");
#endif
#if VOICEJIBON_UI_TEST && VOICEJIBON_DESIGN_REVIEW
    internal static readonly double StartupMs = (DateTime.Now - System.Diagnostics.Process.GetCurrentProcess().StartTime).TotalMilliseconds;
#endif
    public App() { InitializeComponent(); }
    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        Directory.CreateDirectory(Root);
        Log.Logger = new LoggerConfiguration().WriteTo.File(Path.Combine(Root, "diagnostics.log"), fileSizeLimitBytes: 1_000_000, rollOnFileSizeLimit: true, retainedFileCountLimit: 3).CreateLogger();
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Log.Error("Fatal {Kind} {Stack}", e.ExceptionObject.GetType().Name, (e.ExceptionObject as Exception)?.StackTrace);
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Services.AddSingleton<Library>().AddSingleton<Engine>().AddSingleton<MainWindow>();
        host = builder.Build();
        window = host.Services.GetRequiredService<MainWindow>();
        window.Closed += (_, _) => { host.Dispose(); Log.CloseAndFlush(); };
        window.Activate();
    }
}
