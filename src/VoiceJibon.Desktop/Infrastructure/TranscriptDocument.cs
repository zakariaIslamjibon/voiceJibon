using System.IO.Compression;
using System.Text;
using System.Xml;

namespace VoiceJibon;

// Deliberately omit media, source paths, local voice identifiers and document properties.
internal static class TranscriptDocument
{
    const string Word="http://schemas.openxmlformats.org/wordprocessingml/2006/main";
    internal static byte[] Write(Caption[] cues,bool labels,CancellationToken ct)
    {
        CaptionFiles.Check(cues);
        using var output=new MemoryStream();
        var utf8=new UTF8Encoding(false,true);
        using(var package=new ZipArchive(output,ZipArchiveMode.Create,true))
        {
            void Part(string path,string xml)
            {
                using var file=package.CreateEntry(path).Open();
                file.Write(utf8.GetBytes(xml));
            }
            Part("[Content_Types].xml","""
                <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
                  <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
                  <Override PartName="/word/document.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/>
                </Types>
                """);
            Part("_rels/.rels","""
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="word/document.xml"/>
                </Relationships>
                """);
            using var main=package.CreateEntry("word/document.xml").Open();
            using var writer=XmlWriter.Create(main,new XmlWriterSettings{Encoding=utf8});
            void Begin(string name)=>writer.WriteStartElement("w",name,Word);
            void End()=>writer.WriteEndElement();
            void Value(string property,string value)
            {
                Begin(property);
                writer.WriteAttributeString("w","val",Word,value);
                End();
            }
            void Text(string value)
            {
                Begin("t");
                writer.WriteAttributeString("xml","space","http://www.w3.org/XML/1998/namespace","preserve");
                writer.WriteString(value);
                End();
            }
            Begin("document");
            Begin("body");
            Begin("p");Begin("r");Begin("rPr");Value("b","1");Value("sz","36");End();Text("Transcript");End();End();
            foreach(var cue in cues)
            {
                ct.ThrowIfCancellationRequested();
                Begin("p");Begin("pPr");Value("keepNext","1");End();
                Begin("r");Begin("rPr");Value("color","35655A");Value("sz","20");End();
                Text(cue.Timing);
                End();End();
                Begin("p");
                if(labels && !string.IsNullOrWhiteSpace(cue.Speaker))
                {
                    Begin("r");Begin("rPr");Value("b","1");Value("bCs","1");End();
                    Text(cue.Speaker.Trim().ReplaceLineEndings(" ")+": ");
                    End();
                }
                Begin("r");
                bool first=true;
                foreach(var line in cue.Text.Trim().ReplaceLineEndings("\n").Split('\n'))
                {
                    if(!first){Begin("br");End();}
                    Text(line);
                    first=false;
                }
                End();End();
            }
            End();End();
        }
        return output.ToArray();
    }
}
