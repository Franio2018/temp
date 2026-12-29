using System.Globalization;
using System.Text.Json.Nodes;

// Section title -> its rows in the KRS extract
internal class KrsSnapshot : Dictionary<string, List<string>>;

// Compares the current KRS extract with the previous one.
// The API masks surnames (F*****), so it shows that the board changed, but not who joined it.
internal static class KrsCollector
{
    private static readonly (string Title, string[] Paths)[] Sections =
    [
        ("Zmiana nazwy lub formy prawnej w KRS", ["dzial1.danePodmiotu.nazwa", "dzial1.danePodmiotu.formaPrawna"]),
        ("Zmiana adresu w KRS", ["dzial1.siedzibaIAdres.siedziba", "dzial1.siedzibaIAdres.adres"]),
        ("Zmiana kapitału w KRS", ["dzial1.kapital"]),
        ("Zmiana wspólników w KRS", ["dzial1.wspolnicySpzoo", "dzial1.wspolnicy", "dzial1.jedynyAkcjonariusz"]),
        ("Zmiana składu zarządu w KRS", ["dzial2.reprezentacja"]),
        ("Zmiana rady nadzorczej w KRS", ["dzial2.organNadzoru"]),
        ("Zmiana prokurentów w KRS", ["dzial2.prokurenci"]),
        ("Zmiana przedmiotu działalności (PKD) w KRS", ["dzial3.przedmiotDzialalnosci"]),
        ("Zmiana wpisów o zaległościach i wierzytelnościach w KRS", ["dzial4", "dzial5"]),
        ("Postępowanie upadłościowe: zmiana wpisu w KRS", ["dzial6.postepowanieUpadlosciowe"]),
        ("Postępowanie układowe: zmiana wpisu w KRS", ["dzial6.postepowanieUkladowe"]),
        ("Postępowanie restrukturyzacyjne: zmiana wpisu w KRS",
            ["dzial6.postepowanieRestrukturyzacyjneNaprawczePrzymusowaRestrukturyzacjaUporzadkowanaLikwidacja"]),
        ("Likwidacja spółki lub rozwiązanie: zmiana wpisu w KRS", ["dzial6.likwidacja", "dzial6.rozwiazanieUniewaznienie"]),
        ("Połączenie lub podział spółek: zmiana wpisu w KRS", ["dzial6.polaczeniePodzialPrzeksztalcenie"]),
    ];

    // With no previous snapshot there is nothing to compare, so the news list is empty
    public static async Task<(KrsSnapshot Snapshot, List<NewsItem> News)> CollectAsync(
        HttpClient http, Company company, KrsSnapshot? previous)
    {
        string url = $"https://api-krs.ms.gov.pl/api/krs/OdpisAktualny/{company.Krs}?rejestr=P&format=json";
        JsonNode extract = JsonNode.Parse(await http.GetStringAsync(url))!["odpis"]!;
        return Compare(extract, url, company, previous);
    }

    public static (KrsSnapshot Snapshot, List<NewsItem> News) Compare(
        JsonNode extract, string url, Company company, KrsSnapshot? previous)
    {
        JsonNode header = extract["naglowekA"]!;
        string entry = header["numerOstatniegoWpisu"]!.ToString();
        DateTime published = DateTime.ParseExact(
            header["dataOstatniegoWpisu"]!.ToString(), "dd.MM.yyyy", CultureInfo.InvariantCulture);

        KrsSnapshot current = ReadSnapshot(extract["dane"]!);
        var news = new List<NewsItem>();

        foreach (var (title, rows) in current)
        {
            if (previous == null || !previous.TryGetValue(title, out var before)) continue;

            var added = Subtract(rows, before);
            var removed = Subtract(before, rows);
            if (added.Count == 0 && removed.Count == 0) continue;

            string text = $"Wpis nr {entry}.";
            if (added.Count > 0) text += $" Wpisano: {string.Join("; ", added)}.";
            if (removed.Count > 0) text += $" Wykreślono: {string.Join("; ", removed)}.";

            var (type, critical) = EventRules.Classify(title, "");
            news.Add(new NewsItem(company.Name, "KRS", url, title, text, published)
            {
                EventType = type,
                IsCritical = critical
            });
        }
        return (current, news);
    }

    private static KrsSnapshot ReadSnapshot(JsonNode data)
    {
        var snapshot = new KrsSnapshot();
        foreach (var (title, paths) in Sections)
            snapshot[title] = paths.SelectMany(p => Rows(Find(data, p))).Where(r => r != "").ToList();
        return snapshot;
    }

    private static JsonNode? Find(JsonNode? node, string path)
    {
        foreach (string key in path.Split('.'))
            node = (node as JsonObject)?[key];
        return node;
    }

    // A list element (e.g. a board member) becomes one row, any other value a row of its own
    private static IEnumerable<string> Rows(JsonNode? node) => node switch
    {
        JsonArray array => array.Select(e => string.Join(", ", Values(e))),
        JsonObject obj => obj.SelectMany(p => Rows(p.Value)),
        _ => Values(node)
    };

    private static IEnumerable<string> Values(JsonNode? node) => node switch
    {
        null => [],
        JsonObject obj => obj.SelectMany(p => Values(p.Value)),
        JsonArray array => array.SelectMany(Values),
        _ => [node.ToString().Trim()]
    };

    // Unlike Except, keeps repeats: two people can have identical masked names
    private static List<string> Subtract(List<string> from, List<string> what)
    {
        var rest = new List<string>(what);
        return from.Where(row => !rest.Remove(row)).ToList();
    }
}
