namespace VoiceJibon;

public record ToolPage(string Name, string Group, string Glyph, string Purpose, string Keywords = "",
    bool InRail = true);

public record Brief(string Name, string Field, string Hint, string Option, string[] Choices, string Detail, string Limit);

public static class Workspaces
{
    public static readonly Brief[] Plans =
    [
        new("Sound effects brief", "Describe the sound", "Source, environment and movement", "Playback", ["One shot", "Loop", "Background bed"], "Duration and variations", "Free-form prompts need a compatible model. Open Sound effects for local synthesis."),
        new("Music", "Composition brief", "Genre, instruments, mood and arrangement", "Arrangement", ["Instrumental", "Vocals", "Score to picture"], "Lyrics, tempo and section notes", "Composition, adaptation and stem export are unavailable."),
        new("Images", "Image brief", "Subject, composition and lighting", "Frame", ["Landscape", "Portrait", "Square"], "Reference and edit notes", "Image generation and retouching are unavailable."),
        new("Video", "Scene description", "Describe a shot and its timing", "Source", ["Text", "Still frame", "Existing scene"], "Camera, duration and frame rate", "Video generation and extension are unavailable."),
        new("Avatar and sync", "Performance direction", "Use fictional identities only", "Cast", ["Single presenter", "Multiple speakers"], "Timing and dialogue notes", "Identity authorization and lip sync are unavailable. Do not enter personal details."),
        new("Voice design", "Voice description", "Describe an original timbre and speaking style", "Delivery", ["Narration", "Dialogue", "Announcement"], "Preview script", "Synthetic voice design and remixing are unavailable."),
        new("Producer", "Production brief", "Audience, message and deliverables", "Format", ["Podcast", "Documentary", "Advertisement", "Audiobook", "Social clip", "Lesson"], "Production steps, one per line", "Automated planning and tool execution are unavailable."),
        new("Conversation", "Conversation goals", "Define scope and handoff rules", "Interaction", ["Question and answer", "Guided session", "Practice"], "Interruption and evaluation scenarios", "Live agents, document retrieval and calls are unavailable."),
        new("Embedded audio", "Player title", "Title for the narration", "Layout", ["Compact", "With transcript"], "Author and accessibility notes", "Embed packaging and publishing are unavailable."),
        new("Speech detection", "Evaluation question", "Describe the evidence required", "Review", ["Provenance", "False positives", "Uncertainty"], "Limits of the assessment", "No classifier is installed. An estimate cannot establish identity.")
    ];

    public static readonly ToolPage[] Pages =
    [
        new("Home", "Workspace", "\uE80F", "Continue work or set up local speech.", "start dashboard"),
        new("Projects", "Workspace", "\uE8B7", "Organize scripts and reopen saved audio.", "history assets library"),
        new("Asset library","Workspace","\uE8B9","Preview, organize or export local audio.","media files sound effects import",false),
        new("Templates","Workspace","\uE8A5","Start from an editable script.","starter script",false),
        new("Quickstarts", "Workspace", "\uE8BC", "Start a guided task or plan a creative brief.", "templates recipes"),
        new("Create speech", "Speech", "\uE8BD", "Write a script and render narration.", "tts text to speech Bengali"),
        new("Instant Voice Cloning","Voices","\uE720","Preview a personal voice using approved samples on this PC.","clone instant conditioning reference voice",false),
        new("Voice training","Voices","\uE9D9","Adapt a local decoder using authorized personal recordings.","professional voice cloning fine tune training",false),
        new("Training dashboard","Voices","\uE9D2","Review held-out metrics and compare saved checkpoints.","voice training reports results",false),
        new("Dataset manager","Voices","\uE8B7","Organize private recordings and voice rights on this PC.","datasets permission consent speaker rights recordings",false),
        new("My voices", "Speech", "\uE77B", "Manage references and training checkpoints.", "clone recording adaptation"),
        new("Regional voices", "Speech", "\uE774", "Plan a Bangladesh language study.", "district variety dialect consent dataset"),
        new("Studio", "Production", "\uE8D6", "Trim, clean up or convert a recording.", "voice changer denoise pitch effects"),
        new("Video Studio","Production","\uE714","Replace a local video soundtrack with a selected recording.","dub footage MP4 MKV mux",false),
        new("Sound effects", "Production", "\uE9D9", "Create procedural sounds and organize local effects.", "sfx noise ambience rain chime sound design", false),
        new("Timeline", "Production", "\uE9D9", "Arrange clips and render a mix.", "tracks mix"),
        new("Podcasts", "Production", "\uE720", "Arrange speakers and render a local episode.", "dialogue podcast conversation",false),
        new("Audiobooks", "Production", "\uE736", "Import a manuscript and narrate chapters.", "books epub docx"),
        new("Speech to text", "Production", "\uE90F", "Transcribe, edit subtitles or dub audio.", "speech to text captions srt vtt dubbing microphone"),
        new("AI models", "System", "\uE950", "Check packs, terms and offline setup.", "install hardware"),
        new("Workspace management","System","\uE8B7","Name the local workspace and switch between productions.","local library",false),
        new("Usage analytics","System","\uE9D2","Review local audio size, duration and recent tasks.","storage disk memory",false),
        new("About voiceJibon","System","\uE946","View version information, licenses and creator credits.","updates source code",false),
        new("Settings", "System", "\uE713", "Manage appearance, hardware and privacy.", "about theme dictionary"),
        new("All tools", "Workspace", "\uE80A", "Browse workspaces and planning tools.", "directory", false),
        new("Flows", "Automation", "\uE8AB", "Run audio effects in order or plan a sequence.", "visual workflow nodes effects", false),
        new("AI dubbing", "Production", "\uE8C1", "Translate or render timed speech.", "dubbing captions language",false),
        new("Voice changer", "Production", "\uE8D6", "Apply an authorized reference to a clip.", "tone conversion",false),
        new("Subtitle editor", "Production", "\uE8D2", "Inspect, search and correct timed speech.", "subtitles cue editor transcript", false),
        new("Developer API", "System", "\uE943", "Inspect and save the running local API contract.", "OpenAPI schema endpoints status",false),
        new("Integrations", "System", "\uE943", "Prepare an offline speech request for the Python client.", "API SDK MCP automation", false),
        new("Voice remixing","Voices","\uE8D6","Compare voice settings for the same text.","remix delivery",false),
        new("Voice isolator","Voices","\uE720","Sample and reduce steady background noise in a local recording.","noise isolation",false),
        new("Music generation","Production","\uE8D6","Arrange lyrics, mood and instruments.","composition song",false),
        new("Image generation","Production","\uEB9F","Frame a prompt and a reference image.","image art",false),
        new("Video generation","Production","\uE714","Describe a shot and plan its motion.","motion sequence",false),
        new("Avatar creation","Production","\uE77B","Prepare an authorized presenter and script.","performance",false),
        new("Lip synchronization","Production","\uE768","Align a performance brief with an audio reference.","lip sync dialogue",false),
        new("AI Producer","Automation","\uE8A5","Outline a production and track its assets.","brief script plan",false),
        new("Conversational AI agents","Automation","\uE8BD","Prepare instructions and test scenarios.","assistant agent",false),
        new("Documentary script","Production","\uE70F","Prepare scene cues and narration.","script voiceover",false),
        new("Display and contrast","System","\uE7F4","Check text, focus and contrast settings.","accessibility",false),
        new("Notifications","System","\uEA8F","Read recent messages in this window.","updates errors",false),
        .. Plans.Select(x => new ToolPage(x.Name, "Planning", "\uE70F", x.Hint, x.Field + " " + x.Detail, false))
    ];

    public static IEnumerable<ToolPage> Match(string query) =>
        Pages.Where(p => $"{p.Name} {p.Keywords} {p.Purpose}".Contains(query.Trim(), StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(p => p.Name.StartsWith(query.Trim(), StringComparison.OrdinalIgnoreCase));

    public static bool CanNarrate(string voice, bool reference, bool noncommercial, Func<string, bool> installed) =>
        (!reference || installed("tone")) && voice switch
        {
            "en" => installed("en"),
            "bn" => noncommercial && installed("bn"),
            "auto" => noncommercial && installed("bn") && installed("en"),
            "bilingual" or "bilingual_m" => !reference && installed("swara") && installed("en"),
            "swara" or "swara_m" => installed("swara"),
            _ => false
        };

    // Geographic filters only. A district is never a dialect or a model identifier.
    public static readonly IReadOnlyDictionary<string, string[]> Districts = new Dictionary<string, string[]>
    {
        ["Dhaka"] = ["Dhaka", "Faridpur", "Gazipur", "Gopalganj", "Kishoreganj", "Madaripur", "Manikganj",
            "Munshiganj", "Narayanganj", "Narsingdi", "Rajbari", "Shariatpur", "Tangail"],
        ["Chattogram"] = ["Bandarban", "Brahmanbaria", "Chandpur", "Chattogram", "Cumilla", "Cox's Bazar",
            "Feni", "Khagrachhari", "Lakshmipur", "Noakhali", "Rangamati"],
        ["Rajshahi"] = ["Bogura", "Chapainawabganj", "Joypurhat", "Naogaon", "Natore", "Pabna", "Rajshahi", "Sirajganj"],
        ["Khulna"] = ["Bagerhat", "Chuadanga", "Jashore", "Jhenaidah", "Khulna", "Kushtia", "Magura", "Meherpur", "Narail", "Satkhira"],
        ["Barishal"] = ["Barguna", "Barishal", "Bhola", "Jhalakathi", "Patuakhali", "Pirojpur"],
        ["Sylhet"] = ["Habiganj", "Moulvibazar", "Sunamganj", "Sylhet"],
        ["Rangpur"] = ["Dinajpur", "Gaibandha", "Kurigram", "Lalmonirhat", "Nilphamari", "Panchagarh", "Rangpur", "Thakurgaon"],
        ["Mymensingh"] = ["Jamalpur", "Mymensingh", "Netrokona", "Sherpur"]
    };
    public static readonly string[] Divisions = Districts.Keys.ToArray();
}

public sealed class PlanningSession
{
    readonly Dictionary<(string, string), string> values = [];
    public string Get(string page, string field) => values.GetValueOrDefault((page, field), "");
    public void Set(string page, string field, string value) => values[(page, field)] = value;
    public List<FlowStep> Steps { get; } = [];
}

public record FlowStep(string Name, string Input, string Output)
{
    public static readonly FlowStep[] Types =
    [
        new("Write script", "Start", "Text"), new("Import audio", "Start", "Audio"),
        new("Translate", "Text", "Text"), new("Narrate", "Text", "Audio"),
        new("Transcribe", "Audio", "Text"), new("Change voice", "Audio", "Audio"),
        new("Mix sound", "Audio", "Audio"), new("Compose music", "Text", "Audio"),
        new("Create image", "Text", "Image"), new("Animate", "Image", "Video"),
        new("Export audio", "Audio", "File"), new("Export video", "Video", "File")
    ];
    public static FlowStep[] Next(IReadOnlyList<FlowStep> steps) =>
        Types.Where(t => t.Input == (steps.Count == 0 ? "Start" : steps[^1].Output)).ToArray();
}
