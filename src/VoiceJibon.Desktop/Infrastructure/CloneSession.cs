using CommunityToolkit.Mvvm.ComponentModel;

namespace VoiceJibon;

internal sealed class CloneSession : ObservableObject
{
    internal static readonly string[] Scripts=[
        "আজকের সকালটা অনেক সুন্দর। নদীর পাশে বসে পাখির ডাক শুনছি।",
        "আমার নাম জাকির। আমি বাংলাদেশে বসবাস করি।",
        "আগামী শুক্রবার সকাল দশটায় আমাদের একটি গুরুত্বপূর্ণ সভা অনুষ্ঠিত হবে।",
        "আজকের temperature প্রায় ৩০ ডিগ্রি।",
        "ঢাকা, চট্টগ্রাম, সিলেট, রাজশাহী, খুলনা, বরিশাল, রংপুর ও ময়মনসিংহ।",
        "Today the river is quiet. The ferry leaves at eight."];
    internal static readonly string[] Models=["swara","swara_m","en","swara_mix"];
    internal static readonly string[] Names=["Tiny Swara F · Bengali","Tiny Swara M · Bengali","Piper · English","Tiny Swara + Piper · Mixed"];
    int step;
    internal int Step {get=>step;set=>SetProperty(ref step,value);}
    internal string Name="",Description="",Variety="",Tags="",Voice="swara",Text=Scripts[0];
    internal VoiceSet? Source { get; set; }
    internal HashSet<string> Selected=new();
    internal VoicePermit? Approved { get; set; }
    internal byte[]? Preview;
    internal VoiceCard? Candidate;
    internal static bool Compatible(string voice,Func<string,bool> installed)=>installed("tone") && (voice switch
    {
        "swara" or "swara_m"=>installed("swara"),
        "swara_mix"=>installed("swara") && installed("en"),
        "en"=>installed("en"),_=>false
    });
    internal void ResetPreview(){Preview=null;Candidate=null;}
    internal VoiceCard Card()
    {
        var d=Source??throw new IOException("Choose a dataset.");
        return new(Guid.NewGuid().ToString("N"),d.Id,d.Revision,d.Clips.Where(x=>Selected.Contains(x.Id)).Select(x=>x.Id).ToArray(),
            Name.Trim(),Description,Variety,Tags,Voice,DateTime.UtcNow);
    }
}
