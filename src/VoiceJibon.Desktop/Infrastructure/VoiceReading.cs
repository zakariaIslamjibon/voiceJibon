namespace VoiceJibon;

// Membership is a local preference. It never grants access to a voice.
internal static class VoiceCategories
{
    internal static readonly string[] Names=["Narration","Dialogue","News","Learning","Audiobooks","Podcasts"];
    internal static string Key(string voice) => "original-categories-"+voice;
    internal static string[] Read(string value) =>
        Names.Intersect(value.Split('|'),StringComparer.Ordinal).ToArray();
    internal static string Encode(IEnumerable<string> selected) =>
        string.Join("|",Names.Intersect(selected,StringComparer.Ordinal));
}

// Voice design and remixing create ordinary narration projects. Keep pronunciation
// substitutions out of the saved script, just as in Text to speech.
internal sealed record VoiceReading(LocalVoice Voice, string Script, string Spoken)
{
    internal static readonly LocalVoice[] RemixVoices = LocalVoice.Catalog
        .Where(v => v.Id is "en" or "swara" or "swara_m" or "bilingual" or "bilingual_m").ToArray();

    internal bool Matches => !string.IsNullOrWhiteSpace(Script) && !string.IsNullOrWhiteSpace(Spoken)
        && Voice.Accepts(SignatureSession.Detect(Spoken));

    internal ScriptProject CreateProject(string title, double speed, int pauseMs, int pitch=0)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new IOException("Enter a project name.");
        if (!Matches) throw new IOException("Choose a voice that matches the text after pronunciation rules.");
        if(!double.IsFinite(speed) || speed is <.6 or >1.6 || pauseMs is <0 or >2000 ||
            pitch is < -3 or >3 || pitch!=0 && !DraftOptions.HasPitch(Voice.Id,null))
            throw new IOException("Review the delivery controls for this narrator.");
        var project = ScriptProject.New(title.Trim(), "Narration", Script, Voice.Id);
        return project with { Options = project.Options with { Speed = speed, Pause = pauseMs, Pitch = pitch } };
    }
}
