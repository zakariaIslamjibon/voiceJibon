namespace VoiceJibon;

internal static class Effects
{
    internal static readonly string[] Names = ["Dry", "Low cut", "Presence EQ", "Compressor", "Peak limiter", "Room echo"];
    internal static string Apply(int preset, double semitones, double tempo)
    {
        if (!(semitones is >= -12 and <= 12 && tempo is >= .5 and <= 2))
            throw new IOException("Use a pitch between -12 and 12 and speed between 0.5 and 2.");
        var scale = Math.Pow(2, semitones / 12);
        var chain = semitones == 0 ? "" : $",asetrate={Math.Round(22050 * scale)},aresample=22050,atempo={Media.Sec(1 / scale)}";
        if (tempo != 1) chain += ",atempo=" + Media.Sec(tempo);
        return chain + (preset switch
        {
            0 => "",
            1 => ",highpass=f=85",
            2 => ",equalizer=f=3200:t=q:w=1:g=3",
            3 => ",acompressor=threshold=0.12:ratio=3:attack=15:release=120",
            4 => ",alimiter=limit=0.92:level=0",
            5 => ",aecho=0.8:0.75:45|86:0.25|0.14",
            _ => throw new IOException("Select an audio effect.")
        });
    }
}
