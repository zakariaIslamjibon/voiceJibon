namespace VoiceJibon;

// Voice design and remixing create ordinary narration projects. Keep pronunciation
// substitutions out of the saved script, just as in Text to speech.
internal sealed record VoiceReading(LocalVoice Voice, string Script, string Spoken)
{
    internal static readonly LocalVoice[] RemixVoices = LocalVoice.Catalog
        .Where(v => v.Id is "en" or "swara" or "swara_m" or "bilingual").ToArray();

    internal bool Matches => !string.IsNullOrWhiteSpace(Script) && !string.IsNullOrWhiteSpace(Spoken)
        && Voice.Accepts(SignatureSession.Detect(Spoken));

    internal ScriptProject CreateProject(string title, double speed, int pauseMs)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new IOException("Enter a project name.");
        if (!Matches) throw new IOException("Choose a voice that matches the text after pronunciation rules.");
        var project = ScriptProject.New(title.Trim(), "Narration", Script, Voice.Id);
        return project with { Options = project.Options with { Speed = speed, Pause = pauseMs } };
    }
}
