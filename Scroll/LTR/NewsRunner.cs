// Collects company news from KRS and RSS. Unlike the LinkedIn part, it doesn't use the browser or keyboard.
internal static class NewsRunner
{
    public static async Task RunAsync()
    {
        NewsDatabase.Initialize();

        var companies = Company.Load(Path.Combine(AppContext.BaseDirectory, "LTR", "firmy.json"));
        var feeds = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "LTR", "feeds.txt"))
            .Select(l => l.Trim())
            .Where(l => l != "");

        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("NewsReader/1.0");

        foreach (Company company in companies)
            await RunSourceAsync($"KRS: {company.Name}", async () =>
            {
                KrsSnapshot? previous = NewsDatabase.LoadSnapshot(company.Krs);
                var (snapshot, news) = await KrsCollector.CollectAsync(http, company, previous);
                if (previous == null)
                    Console.WriteLine("  First reading, changes will be visible from the next run");
                return NewsDatabase.SaveKrs(company.Krs, snapshot, news);
            });

        foreach (string feed in feeds)
            await RunSourceAsync(feed, async () =>
                NewsDatabase.Save(await RssCollector.CollectAsync(http, feed, companies)));
    }

    // An error in one source must not stop the others
    private static async Task RunSourceAsync(string name, Func<Task<List<NewsItem>>> collect)
    {
        Console.WriteLine(name);
        try
        {
            var added = await collect();
            Console.WriteLine($"  New items: {added.Count}");
            foreach (NewsItem item in added)
                Console.WriteLine($"  {(item.IsCritical ? "!!! " : "")}[{item.EventType}] {item.Company}: {item.Title}");
        }
        catch (Exception error)
        {
            Console.WriteLine($"  ERROR: {error.Message}");
        }
    }
}
