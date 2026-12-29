using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using AngleSharp.Html.Parser;

// Reads RSS and Atom feeds and keeps only articles about the given companies.
internal static class RssCollector
{
    public static async Task<List<NewsItem>> CollectAsync(HttpClient http, string feedUrl, List<Company> companies) =>
        Parse(await http.GetByteArrayAsync(feedUrl), feedUrl, companies);

    public static List<NewsItem> Parse(byte[] xml, string feedUrl, List<Company> companies)
    {
        using var reader = XmlReader.Create(new MemoryStream(xml),
            new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore });
        var document = XDocument.Load(reader);

        if (document.Root!.Name.LocalName is not ("rss" or "feed" or "RDF"))
            throw new InvalidDataException("the response is not an RSS or Atom feed");

        var result = new List<NewsItem>();
        foreach (var item in document.Descendants().Where(e => e.Name.LocalName is "item" or "entry"))
        {
            string title = ToPlainText(Child(item, "title") ?? "");
            string? link = ReadLink(item);
            if (title == "" || link == null) continue;

            string text = ToPlainText(Child(item, "description", "summary", "content") ?? "");
            DateTime? published = ParseDate(Child(item, "pubDate", "published", "date", "updated"));
            var (type, critical) = EventRules.Classify(title, text);

            foreach (var company in companies.Where(c => CompanyMatcher.Matches(c, $"{title}\n{text}")))
                result.Add(new NewsItem(company.Name, feedUrl, link, title, text, published)
                {
                    EventType = type,
                    IsCritical = critical
                });
        }
        return result;
    }

    // Value of the first of the given elements that exists
    private static string? Child(XElement item, params string[] names) =>
        names.Select(n => item.Elements().FirstOrDefault(e => e.Name.LocalName == n)?.Value)
            .FirstOrDefault(v => v != null);

    // RSS keeps the address in the text of <link>, Atom in its href attribute
    private static string? ReadLink(XElement item)
    {
        var links = item.Elements().Where(e => e.Name.LocalName == "link").ToList();
        var link = links.FirstOrDefault(l => (string?)l.Attribute("rel") is null or "alternate") ?? links.FirstOrDefault();
        string? url = (string?)link?.Attribute("href") ?? link?.Value;
        return string.IsNullOrWhiteSpace(url) ? null : url.Trim();
    }

    private static string ToPlainText(string html)
    {
        string text = new HtmlParser().ParseDocument(html.Replace("<", " <")).Body?.TextContent ?? "";
        return Regex.Replace(text, @"\s+", " ").Trim();
    }

    // Converts to local time. Dates without a time zone are assumed to be local.
    private static DateTime? ParseDate(string? raw)
    {
        string text = Regex.Replace(raw?.Trim() ?? "", @"^\p{L}{3},\s*", ""); // "Tue, "
        text = Regex.Replace(text, @"\bCEST$", "+02:00");
        text = Regex.Replace(text, @"\bCET$", "+01:00");
        return DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var date)
            ? date.LocalDateTime
            : null;
    }
}
