using System.Text;
using System.Text.Json.Nodes;

// None of these tests use the internet or the database
public class NewsTests
{
    private static readonly Company Budimex = new("Budimex", "0000001764", "5261003187", ["Budimex"]);
    private static readonly Company Azoty = new("Grupa Azoty", "0000075450", null, ["Grupa Azoty"]);
    private static readonly Company Kghm = new("KGHM", "0000023302", null, ["KGHM"]);

    [Theory]
    [InlineData("Nowa aplikacja pozwala płacić telefonem", "inne")]
    [InlineData("Zmiana pozwoli obniżyć koszty", "inne")]
    [InlineData("Spółka złożyła pozew przeciwko bankowi", "spór")]
    [InlineData("Klienci pozwali bank", "spór")]
    [InlineData("Akcjonariusz pozwał spółkę", "spór")]
    [InlineData("Sąd zajmie się pozwem", "spór")]
    [InlineData("Zmiana składu zarządu w KRS", "zmiana zarządu")]
    [InlineData("Budimex podpisał umowę na budowę drogi", "kontrakt")]
    public void Classify_RecognizesType(string title, string expected) =>
        Assert.Equal(expected, EventRules.Classify(title, "").Type);

    [Fact]
    public void Classify_MarksCriticalAndPrefersTitle()
    {
        Assert.Equal(("upadłość", true), EventRules.Classify("Wniosek o upadłość spółki", "kontrakt"));
        Assert.Equal(("kontrakt", false), EventRules.Classify("Duży kontrakt", "upadłość konkurenta"));
    }

    [Theory]
    [InlineData("Akcje Budimeksu rosną", true)]
    [InlineData("Wykonawca, NIP 526-10-03-187", true)]
    [InlineData("KRS 0000001764", true)]
    [InlineData("Budimexpol wygrał przetarg", false)]
    [InlineData("Nowy budynek", false)]
    public void Matches_FindsNameAndNumbers(string text, bool expected) =>
        Assert.Equal(expected, CompanyMatcher.Matches(Budimex, text));

    [Fact]
    public void Matches_HandlesPhrasesAndAbbreviations()
    {
        Assert.True(CompanyMatcher.Matches(Azoty, "Zarząd Grupy Azoty"));
        Assert.False(CompanyMatcher.Matches(Azoty, "Azoty w nawozach"));
        Assert.True(CompanyMatcher.Matches(Kghm, "Wyniki KGHM-u"));
        Assert.False(CompanyMatcher.Matches(Kghm, "Kghmowiec"));
    }

    [Fact]
    public void Parse_KeepsOnlyArticlesAboutCompanies()
    {
        var news = ParseRss("""
            <rss><channel>
              <item><title>Kontrakt Budimeksu</title><link>https://a.pl/1</link>
                <description>&lt;p&gt;Nowa&lt;/p&gt;&lt;p&gt;droga&lt;/p&gt;</description>
                <pubDate>Tue, 29 Dec 2026 12:00:00 GMT</pubDate></item>
              <item><title>Pogoda</title><link>https://a.pl/2</link></item>
            </channel></rss>
            """);

        NewsItem item = Assert.Single(news);
        Assert.Equal("Budimex", item.Company);
        Assert.Equal("https://a.pl/1", item.Url);
        Assert.Equal("Nowa droga", item.Text);
        Assert.Equal("kontrakt", item.EventType);
        Assert.Equal(new DateTime(2026, 12, 29, 12, 0, 0, DateTimeKind.Utc), item.Published!.Value.ToUniversalTime());
    }

    [Fact]
    public void Parse_ReadsAtom() =>
        Assert.Equal("https://a.pl/1", Assert.Single(ParseRss("""
            <feed xmlns="http://www.w3.org/2005/Atom"><entry><title>Budimex</title>
              <link rel="self" href="https://a.pl/self"/><link href="https://a.pl/1"/></entry></feed>
            """)).Url);

    [Fact]
    public void Parse_RejectsOtherXml() =>
        Assert.Throws<InvalidDataException>(() => ParseRss("<html/>"));

    [Fact]
    public void Hash_IgnoresEditsInArticlesButNotInKrs()
    {
        var article = new NewsItem("Budimex", "https://a.pl/rss", "https://a.pl/1", "Tytł", "Tekst", null);
        Assert.Equal(article.Hash, (article with { Title = "Tytuł", Source = "https://b.pl/rss" }).Hash);
        Assert.NotEqual(article.Hash, (article with { Company = "KGHM" }).Hash);

        var krs = article with { Source = "KRS" };
        Assert.NotEqual(krs.Hash, (krs with { Text = "Inny wpis" }).Hash);
    }

    [Fact]
    public void Compare_FirstReadingGivesNoNews() =>
        Assert.Empty(KrsCollector.Compare(Extract("A", "B"), "url", Budimex, null).News);

    [Fact]
    public void Compare_NoChangeGivesNoNews()
    {
        var previous = KrsCollector.Compare(Extract("A", "B"), "url", Budimex, null).Snapshot;
        Assert.Empty(KrsCollector.Compare(Extract("B", "A"), "url", Budimex, previous).News);
    }

    [Fact]
    public void Compare_ReportsOnlyChangedRows()
    {
        var previous = KrsCollector.Compare(Extract("A", "B", "C"), "url", Budimex, null).Snapshot;
        NewsItem item = Assert.Single(KrsCollector.Compare(Extract("B", "C", "D"), "url", Budimex, previous).News);

        Assert.Equal("Zmiana składu zarządu w KRS", item.Title);
        Assert.Equal("Wpis nr 7. Wpisano: D. Wykreślono: A.", item.Text);
        Assert.Equal("zmiana zarządu", item.EventType);
    }

    // Two people can have the same masked name
    [Fact]
    public void Compare_NoticesOneOfTwoIdenticalRows()
    {
        var previous = KrsCollector.Compare(Extract("J***", "J***"), "url", Budimex, null).Snapshot;
        NewsItem item = Assert.Single(KrsCollector.Compare(Extract("J***"), "url", Budimex, previous).News);
        Assert.Equal("Wpis nr 7. Wykreślono: J***.", item.Text);
    }

    private static List<NewsItem> ParseRss(string xml) =>
        RssCollector.Parse(Encoding.UTF8.GetBytes(xml), "https://a.pl/rss", [Budimex, Azoty, Kghm]);

    private static JsonNode Extract(params string[] board) => new JsonObject
    {
        ["naglowekA"] = new JsonObject { ["numerOstatniegoWpisu"] = 7, ["dataOstatniegoWpisu"] = "29.12.2026" },
        ["dane"] = new JsonObject
        {
            ["dzial2"] = new JsonObject
            {
                ["reprezentacja"] = new JsonArray(board.Select(b => (JsonNode)new JsonObject { ["nazwisko"] = b }).ToArray())
            }
        }
    };
}
