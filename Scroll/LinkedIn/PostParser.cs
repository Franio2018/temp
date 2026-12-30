using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;

internal static class PostParser
{
    private const string ContainerSelector = "[data-lazy-mount-id]";
    private const string TextSelector = "[data-lazy-mount-id] [data-testid='expandable-text-box']";
    private const string MoreButtonSelector = "[data-testid='expandable-text-button']";

    public static List<Post> Parse(string html, DateTime savedAt)
    {
        var result = new List<Post>();
        var document = new HtmlParser().ParseDocument(html);

        var groups = document.QuerySelectorAll(TextSelector)
            .GroupBy(box => box.Closest(ContainerSelector));

        foreach (var group in groups)
        {
            IElement? container = group.Key;
            if (container == null) continue;

            var texts = group.Select(ReadText).Where(t => t != "").Distinct().ToList();
            if (texts.Count == 0) continue;

            var post = new Post
            {
                Texts = texts,
                Reactions = ReadCount(container, "Stan przycisku reakcji"),
                Comments = ReadCount(container, "Skomentuj"),
                Reposts = ReadCount(container, "Opublikuj ponownie")
            };
            ReadAge(container, post, savedAt);
            result.Add(post);
        }

        return result;
    }

    private static string ReadText(IElement box)
    {
        box.QuerySelector(MoreButtonSelector)?.Remove();
        foreach (var br in box.QuerySelectorAll("br")) br.TextContent = "\n";
        return box.TextContent.Trim();
    }

    private static int ReadCount(IElement container, string label)
    {
        string raw = container.QuerySelector($"button[aria-label^='{label}']")?.TextContent ?? "";
        string digits = Regex.Replace(raw, @"\D", "");
        return digits == "" ? 0 : int.Parse(digits);
    }

    // Finds text like "1 mies. •", or "wspólnie z użytkownikiem Jan Kowalski • 2 tyg. •" in shared posts
    private static void ReadAge(IElement container, Post post, DateTime savedAt)
    {
        var match = container.QuerySelectorAll("p")
            .Select(p => Regex.Match(p.TextContent.Trim(), @"(?:^|•)\s*((\d+)\s*(\p{L}+)\.?)\s*•"))
            .FirstOrDefault(m => m.Success);
        if (match == null) return;

        post.Age = match.Groups[1].Value;
        post.ApproxDate = ToDate(int.Parse(match.Groups[2].Value), match.Groups[3].Value, savedAt);
    }

    private static DateTime? ToDate(int n, string unit, DateTime savedAt)
    {
        unit = unit.ToLowerInvariant();
        if (unit.StartsWith("min")) return savedAt.AddMinutes(-n);
        if (unit.StartsWith("g")) return savedAt.AddHours(-n);     // godz.
        if (unit.StartsWith("d")) return savedAt.AddDays(-n);      // dzień, dni
        if (unit.StartsWith("ty")) return savedAt.AddDays(-7 * n); // tydzień, tyg.
        if (unit.StartsWith("mies")) return savedAt.AddMonths(-n);
        if (unit.StartsWith("r") || unit.StartsWith("l")) return savedAt.AddYears(-n); // rok, lata, lat
        return null;
    }
}