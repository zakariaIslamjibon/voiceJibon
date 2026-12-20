using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;

namespace VoiceJibon;

public static class DocumentReader
{
    // No archive extraction, relationships, remote entities or executable content.
    public static string Read(string file)
    {
        var ext = Path.GetExtension(file).ToLowerInvariant();
        if (ext == ".txt") return File.ReadAllText(file);
        if (ext is not (".epub" or ".docx")) throw new IOException("Use TXT, DOCX or EPUB.");
        using var zip = ZipFile.OpenRead(file);
        long remaining = 64 * 1024 * 1024;
        XDocument Load(string key)
        {
            if (key.StartsWith('/') || key.Contains('\\') || key.Split('/').Contains("..")) throw new IOException("Invalid document path.");
            var entry = zip.GetEntry(key) ?? throw new IOException("Document is incomplete or encrypted.");
            remaining -= entry.Length;
            if (remaining < 0) throw new IOException("Expanded document exceeds the 64 MiB safe import budget.");
            using var s = entry.Open();
            using var r = XmlReader.Create(s, new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore, XmlResolver = null, MaxCharactersInDocument = entry.Length + 1 });
            return XDocument.Load(r);
        }
        static string Lines(IEnumerable<string> text)
        {
            var result = string.Join("\n", text.Where(t => !string.IsNullOrWhiteSpace(t)));
            return result.Length > 0 ? result : throw new IOException("No readable text found.");
        }
        if (ext == ".docx")
        {
            XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
            return Lines(Load("word/document.xml").Descendants(w + "p").Select(p => string.Concat(p.Descendants(w + "t").Select(t => t.Value))));
        }
        var root = Load("META-INF/container.xml").Descendants().First(x => x.Name.LocalName == "rootfile").Attribute("full-path")!.Value;
        var book = Load(root);
        var prefix = root[..(root.LastIndexOf('/') + 1)];
        var pages = book.Descendants().Where(x => x.Name.LocalName == "item" && (string?)x.Attribute("media-type") == "application/xhtml+xml")
            .ToDictionary(x => x.Attribute("id")!.Value, x => prefix + Uri.UnescapeDataString(x.Attribute("href")!.Value));
        return Lines(book.Descendants().Where(x => x.Name.LocalName == "itemref")
            .Select(x => x.Attribute("idref")!.Value).Where(pages.ContainsKey)
            .SelectMany(id => Load(pages[id]).Descendants().Where(x => x.Name.LocalName is "p" or "h1" or "h2" or "h3").Select(x => x.Value)));
    }
}
