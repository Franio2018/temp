using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

// Wyciąga z pliku obrazu tekst, którego nie widać w przeglądarce (oraz napisy z SVG).
static class ImageText
{
    public static List<(string Where, string Text)> Read(byte[] b, string type)
    {
        var found = new List<(string, string)>();
        if (type.Contains("svg")) ReadSvg(b, found);
        else if (b.Length > 4 && b[0] == 0xFF && b[1] == 0xD8) ReadJpeg(b, found);
        else if (b.Length > 8 && b[0] == 0x89 && b[1] == 'P') ReadPng(b, found);
        else found.AddRange(Strings(b, 12).Select(s => ("ciąg znaków", s)));
        return found;
    }

    static void ReadSvg(byte[] b, List<(string, string)> found)
    {
        var doc = XDocument.Load(new MemoryStream(b));
        foreach (var e in doc.Descendants().Where(e => e.Name.LocalName is "text" or "title" or "desc" or "metadata"))
            found.Add(($"SVG <{e.Name.LocalName}>", e.Value));
        foreach (var c in doc.DescendantNodes().OfType<XComment>()) found.Add(("komentarz SVG", c.Value));
    }

    static void ReadJpeg(byte[] b, List<(string, string)> found)
    {
        int i = 2;
        while (i + 4 <= b.Length && b[i] == 0xFF)
        {
            int marker = b[i + 1], len = b[i + 2] << 8 | b[i + 3];
            if (marker == 0xDA) break;
            if (len < 2 || i + 2 + len > b.Length) return;
            var data = b.AsSpan(i + 4, len - 2).ToArray();
            if (marker == 0xFE) found.Add(("komentarz JPEG", Encoding.UTF8.GetString(data)));
            else if (marker is 0xE1 or 0xED) found.AddRange(Strings(data, 8).Select(s => (marker == 0xE1 ? "EXIF/XMP" : "IPTC", s)));
            i += 2 + len;
        }
        int end = b.AsSpan(i).IndexOf(new byte[] { 0xFF, 0xD9 });
        if (end >= 0) Trailing(b, i + end + 2, found);
    }

    static void ReadPng(byte[] b, List<(string, string)> found)
    {
        for (int i = 8; i + 12 <= b.Length;)
        {
            int len = b[i] << 24 | b[i + 1] << 16 | b[i + 2] << 8 | b[i + 3];
            if (len < 0 || len > b.Length - i - 12) return;
            var name = Encoding.ASCII.GetString(b, i + 4, 4);
            if (name is "tEXt" or "iTXt" or "eXIf") found.Add(("PNG " + name, Encoding.UTF8.GetString(b, i + 8, len).Replace('\0', ' ')));
            i += 12 + len;
            if (name == "IEND") { Trailing(b, i, found); return; }
        }
    }

    static void Trailing(byte[] b, int from, List<(string, string)> found)
    {
        if (from >= b.Length) return;
        found.Add(("UWAGA", $"{b.Length - from} bajtów za końcem obrazu"));
        found.AddRange(Strings(b[from..], 6).Select(s => ("dane za końcem obrazu", s)));
    }

    static IEnumerable<string> Strings(byte[] b, int min) =>
        Regex.Matches(Encoding.Latin1.GetString(b), $@"[\x20-\x7E]{{{min},}}").Select(m => m.Value);
}
