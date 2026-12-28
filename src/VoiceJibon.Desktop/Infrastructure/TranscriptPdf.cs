using Microsoft.Win32;
using System.Globalization;
using System.Runtime.InteropServices;

namespace VoiceJibon;

// Use the Windows PDF writer explicitly. Never use a default printer, a
// forwarded device, a shared queue or a fallback print dialog.
internal static class TranscriptPdf
{
    const string Queue="Microsoft Print to PDF";
    internal static bool Available
    {
        get
        {
            try
            {
                using var key=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Print\Printers\"+Queue);
                return string.Equals(key?.GetValue("Printer Driver") as string,Queue,StringComparison.OrdinalIgnoreCase) &&
                    key?.GetValue("Port") as string=="PORTPROMPT:" &&
                    string.IsNullOrEmpty(key.GetValue("Share Name") as string) &&
                    key.GetValue("Attributes") is int flags && (flags & 0x18)==0;
            }
            catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {return false;}
        }
    }
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct Doc
    {
        public int Size;
        public string Name,Output;
        public IntPtr DataType;
        public int Flags;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct Box {public int Left,Top,Right,Bottom;}

    [DllImport("gdi32.dll",CharSet=CharSet.Unicode)]
    static extern IntPtr CreateDC(string driver,string device,IntPtr output,IntPtr options);
    [DllImport("gdi32.dll",CharSet=CharSet.Unicode)]
    static extern int StartDoc(IntPtr dc,ref Doc doc);
    [DllImport("gdi32.dll")] static extern int StartPage(IntPtr dc);
    [DllImport("gdi32.dll")] static extern int EndPage(IntPtr dc);
    [DllImport("gdi32.dll")] static extern int EndDoc(IntPtr dc);
    [DllImport("gdi32.dll")] static extern int AbortDoc(IntPtr dc);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32.dll")] static extern uint SetTextColor(IntPtr dc,uint color);
    [DllImport("gdi32.dll")] static extern int GetDeviceCaps(IntPtr dc,int index);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
    [DllImport("gdi32.dll",CharSet=CharSet.Unicode)]
    static extern IntPtr CreateFont(int size,int width,int angle,int orientation,int weight,uint italic,uint underline,
        uint strikeout,uint charset,uint output,uint clip,uint quality,uint family,string face);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    static extern int DrawText(IntPtr dc,string text,int length,ref Box rect,uint format);

    internal static void Write(string temp,Caption[] cues,bool labels,CancellationToken token)
    {
        CaptionFiles.Check(cues);
        token.ThrowIfCancellationRequested();
        if(!Available || !Path.IsPathFullyQualified(temp) || Path.GetPathRoot(temp)!.StartsWith(@"\\",StringComparison.Ordinal))
            throw new IOException("Enable the local Microsoft Print to PDF printer and choose a local folder.");
        var dc=CreateDC("WINSPOOL",Queue,IntPtr.Zero,IntPtr.Zero);
        if(dc==IntPtr.Zero)throw new IOException("The local PDF writer is unavailable. Choose Word or HTML.");
        bool printing=false;
        IntPtr font=IntPtr.Zero;
        static void Require(bool ok)
        {
            if(!ok)throw new IOException("Windows could not create the PDF. Try a shorter transcript or export to Word.");
        }
        try
        {
            var doc=new Doc{Size=Marshal.SizeOf<Doc>(),Name="Transcript",Output=temp};
            int dpi=GetDeviceCaps(dc,90),width=GetDeviceCaps(dc,8),height=GetDeviceCaps(dc,10);
            int margin=dpi*2/3,page=0,y=0,bottom=height-margin;
            Require(dpi>0 && width>3*dpi && height>3*dpi);
            font=CreateFont(-dpi*12/72,0,0,0,400,0,0,0,1,0,0,0,0,"Nirmala UI");
            Require(font!=IntPtr.Zero && Available && StartDoc(dc,ref doc)>0);
            printing=true;
            int Draw(string value)
            {
                var box=new Box{Left=margin,Top=y,Right=width-margin,Bottom=bottom};
                // DT_NOPREFIX and DT_WORDBREAK.
                int drawn=DrawText(dc,value,value.Length,ref box,0x810u);
                Require(drawn>0);
                return drawn;
            }
            void Page()
            {
                token.ThrowIfCancellationRequested();
                if(page>0)Require(EndPage(dc)>0);
                Require(++page<=250 && StartPage(dc)>0);
                Require(SelectObject(dc,font)!=IntPtr.Zero);
                y=margin;
                SetTextColor(dc,0x201a17);
                y+=Draw($"Transcript    /    {page}")+dpi/3;
            }
            void Paragraph(string value)
            {
                // Split at text element boundaries, including unbroken input.
                var offsets=StringInfo.ParseCombiningCharacters(value);
                for(int i=0;i<offsets.Length;)
                {
                    token.ThrowIfCancellationRequested();
                    if(y+dpi*2/5>bottom)Page();
                    int end=Math.Min(offsets.Length,i+1800);
                    string Part(int n)=>value[offsets[i]..(n==offsets.Length?value.Length:offsets[n])];
                    bool Fits(int n)
                    {
                        var box=new Box{Left=margin,Top=y,Right=width-margin,Bottom=bottom};
                        var text=Part(n);
                        return DrawText(dc,text,text.Length,ref box,0xc10)>0 && box.Right<=width-margin && box.Bottom<=bottom;
                    }
                    if(!Fits(end))
                    {
                        int lo=i,hi=end;
                        while(lo+1<hi)
                        {
                            int mid=(lo+hi)/2;
                            if(Fits(mid))lo=mid;
                            else hi=mid;
                        }
                        Require(lo>i);
                        end=lo;
                    }
                    if(end<offsets.Length)
                        for(int k=end;k>Math.Max(i,end-40);k--)
                            if(char.IsWhiteSpace(value[offsets[k]])){end=k;break;}
                    y+=Draw(Part(end));
                    i=end;
                    while(i<offsets.Length && char.IsWhiteSpace(value[offsets[i]]))i++;
                }
            }
            Page();
            foreach(var cue in cues)
            {
                if(y+dpi*3/4>bottom)Page();
                SetTextColor(dc,0x6e760f);
                Paragraph(cue.Timing);
                SetTextColor(dc,0x201a17);
                var prefix=labels && !string.IsNullOrWhiteSpace(cue.Speaker)?cue.Speaker.Trim().ReplaceLineEndings(" ")+": ":"";
                foreach(var line in (prefix+cue.Text.Trim()).ReplaceLineEndings("\n").Split('\n'))Paragraph(line);
                y+=dpi/5;
            }
            token.ThrowIfCancellationRequested();
            Require(EndPage(dc)>0 && EndDoc(dc)>0);
            printing=false;
            using var file=File.OpenRead(temp);
            Span<byte> header=stackalloc byte[5];
            file.ReadExactly(header);
            Require(header.SequenceEqual("%PDF-"u8));
        }
        finally
        {
            if(printing)AbortDoc(dc);
            DeleteDC(dc);
            if(font!=IntPtr.Zero)DeleteObject(font);
        }
    }
}
