using System.Runtime.InteropServices;
using System.Security.Cryptography;
using NAudio.Wave;

namespace VoiceJibon;

// The user chooses the audio interval. A text match alone cannot locate a spoken phrase.
internal sealed record PassageInsert(string Path,string Hash,bool Blend)
{
    internal static bool Eligible(ScriptProject? project,Item source,Item take) =>
        project is {Options.Profile:null} && source is {Kind:"speech",PrivatePath:null} &&
        take is {Kind:"speech",PrivatePath:null} && source.Id!=take.Id &&
        Guid.TryParseExact(source.Id,"N",out _) && Guid.TryParseExact(take.Id,"N",out _) &&
        source.Voice==take.Voice && LocalVoice.Get(source.Voice)!=null &&
        source.Script==project.Script && take.Script.Length<source.Script.Length &&
        !string.IsNullOrWhiteSpace(take.Script) && source.Script.Contains(take.Script,StringComparison.Ordinal) &&
        project.Takes.Contains(source.Id) && project.Takes.Contains(take.Id);

    internal sealed class Reader : IDisposable
    {
        readonly WaveFileReader wave;
        readonly IncrementalHash digest=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        readonly byte[] buffer=new byte[65536];
        readonly PassageInsert take;
        readonly long size;
        readonly int ramp;
        long offset;
        public Reader(PassageInsert take,long size)
        {
            this.take=take;
            this.size=size;
            wave=new WaveFileReader(take.Path);
            try
            {
                if(!AudioCrop.Compatible(wave) || wave.Length<=0 || take.Hash.Length!=64)
                    throw new IOException("Select a verified passage.");
                if(wave.Length/2>size) throw new IOException("The take is longer than the selection. Extend the end time.");
                ramp=take.Blend ? (int)Math.Min(Track.Frames(.005),wave.Length/4) : 0;
            }
            catch { Dispose();throw; }
        }

        internal void Replace(Span<byte> span)
        {
            int read=(int)Math.Min(span.Length,wave.Length-wave.Position);
            if(read>0)
            {
                wave.ReadExactly(buffer,0,read);
                digest.AppendData(buffer,0,read);
            }
            buffer.AsSpan(read,span.Length-read).Clear();
            var source=MemoryMarshal.Cast<byte,short>(span);
            var retake=MemoryMarshal.Cast<byte,short>(buffer.AsSpan(0,span.Length));
            for(int i=0;i<source.Length;i++,offset++)
            {
                if(ramp==0) { source[i]=retake[i];continue; }
                // Fade into silence if the replacement ends before the selected interval.
                double mix=Math.Min(1,Math.Min(offset,size-1-offset)/(double)ramp);
                double inTake=Math.Clamp(Math.Min(offset,wave.Length/2-1-offset)/(double)ramp,0,1);
                source[i]=(short)Math.Round(source[i]*(1-mix)+retake[i]*inTake);
            }
        }

        internal void Verify()
        {
            if(offset!=size || wave.Position!=wave.Length || Convert.ToHexString(digest.GetHashAndReset())!=take.Hash)
                throw new IOException("The passage changed. Review the saved take first.");
        }
        public void Dispose() { wave.Dispose();digest.Dispose(); }
    }
}
