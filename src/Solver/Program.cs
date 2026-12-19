using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;

// Użycie: dotnet run --project src/Solver -- <adres> [--no-open] [--delay ms] [--out folder]
Console.OutputEncoding = Encoding.UTF8;
if (args.Length == 0 || !Uri.TryCreate(args[0], UriKind.Absolute, out var root))
{
    Console.Error.WriteLine("Użycie: Solver <adres> [--no-open] [--delay ms] [--out folder]");
    return 1;
}
const string Agent = "GhostSolver";
bool open = !args.Contains("--no-open");
// 2,5 s daje najwyżej 25 żądań w minucie zegarowej (limit: 30, zdjęcia też się liczą).
var delay = TimeSpan.FromMilliseconds(int.Parse(Option("--delay") ?? "2500"));
var outDir = Path.GetFullPath(Option("--out") ?? Path.Combine("wyniki", DateTime.Now.ToString("yyyyMMdd-HHmmss")));
Directory.CreateDirectory(outDir);

var flagRx = new Regex(@"GHOST\{[A-Za-z0-9_-]+\}");
var codeRx = new Regex(@"(?<![A-Za-z0-9])[0-9a-fA-F]{16}(?![A-Za-z0-9])");             // cały klucz bez GHOST{}
var pieceRx = new Regex(@"(?<![A-Za-z0-9])([A-Z])[ :]+([0-9a-fA-F]{8})(?![A-Za-z0-9])"); // np. "A 1234abcd"
var reverseRx = new Regex("odwrot|odwróc|wspak|lustrz|od końca|revers|mirror", RegexOptions.IgnoreCase);
var parser = new HtmlParser();
using var http = new HttpClient(new HttpClientHandler { CookieContainer = new CookieContainer(), AllowAutoRedirect = false });
http.DefaultRequestHeaders.UserAgent.ParseAdd(Agent + "/1.0");
var last = DateTime.MinValue;

var robots = Robots.Parse(await http.GetStringAsync(new Uri(root, "/robots.txt")), Agent);
var queue = new Queue<Uri>();
var seen = new HashSet<string>();
var candidates = new List<(string Flag, string Source, bool Sure)>();
var decoys = new Dictionary<string, string>();
var parts = new SortedDictionary<int, string>();
var pieces = new SortedDictionary<string, string>(StringComparer.Ordinal);

try
{
    Enqueue(root);
    while (queue.TryDequeue(out var url))
    {
        var (bytes, type) = await Send(url, null);
        if (type.StartsWith("image/")) ReadImage(url, bytes, type);
        else if (type.Contains("json")) ReadJson(url, Encoding.UTF8.GetString(bytes));
        else if (type.Contains("html")) await ReadHtml(url, Encoding.UTF8.GetString(bytes));
        else { Save(url, ".bin", bytes); Console.WriteLine($"  ! Nieobsługiwany typ {type}, plik zapisany."); }
    }

    if (parts.Count > 0)
    {
        var joined = string.Concat(parts.Values);
        if (parts.Keys.SequenceEqual(Enumerable.Range(1, parts.Count)) && IsFlag(joined)) Add(joined, "złożone fragmenty data-part");
        else Console.WriteLine($"! Niekompletne fragmenty: {string.Join(", ", parts)}");
    }
    if (pieces.Count > 0)
    {
        var joined = string.Concat(pieces.Values);
        if (joined.Length == 16) Add($"GHOST{{{joined}}}", "połączone części " + string.Join(" + ", pieces.Keys));
        else Console.WriteLine($"! Nie umiem połączyć części: {string.Join(", ", pieces)}");
    }

    Report();
    await Submit();
    return 0;
}
catch (GameStopped e)
{
    Console.Error.WriteLine("STOP: " + e.Message);
    Report();
    return 2;
}

string? Option(string name) => Array.IndexOf(args, name) is >= 0 and var i && i + 1 < args.Length ? args[i + 1] : null;

bool IsFlag(string s) => flagRx.Match(s) is { Success: true } m && m.Length == s.Length;

void Add(string flag, string source, bool sure = true)
{
    // Przykłady z instrukcji, np. GHOST{kod}, wyglądają jak flagi.
    if (!flag.Any(char.IsDigit) || source == "tekst w /") sure = false;
    int i = candidates.FindIndex(c => c.Flag == flag);
    if (i < 0) candidates.Add((flag, source, sure));
    else if (sure && !candidates[i].Sure) candidates[i] = (flag, source, true);
}

// Szuka flag i samych kluczy w dowolnym tekście: ze strony, z komentarza, ze zdjęcia.
void Scan(string text, string source)
{
    foreach (Match m in flagRx.Matches(text)) Add(m.Value, source);
    bool reversed = reverseRx.IsMatch(text);
    foreach (Match m in codeRx.Matches(flagRx.Replace(text, "")))
    {
        if (reversed) Add($"GHOST{{{string.Concat(m.Value.Reverse())}}}", source + ", odwrócony");
        Add($"GHOST{{{m.Value}}}", source + (reversed ? ", bez odwracania" : ""), !reversed);
    }
    foreach (Match m in pieceRx.Matches(text))
        if (!pieces.TryAdd(m.Groups[1].Value, m.Groups[2].Value) && pieces[m.Groups[1].Value] != m.Groups[2].Value)
            Console.WriteLine($"  ! Dwie różne części {m.Groups[1].Value}; sprawdź pliki ręcznie ({source}).");
}

string Save(Uri url, string ext, byte[] data)
{
    var name = Regex.Replace(url.PathAndQuery.Trim('/'), @"[^A-Za-z0-9.]+", "_").Trim('_');
    name = name == "" ? "index" : name;
    if (!name.EndsWith(ext, StringComparison.OrdinalIgnoreCase)) name += ext;
    File.WriteAllBytes(Path.Combine(outDir, name), data);
    return name;
}

void Report()
{
    candidates = candidates.OrderByDescending(c => c.Sure).ToList();
    var sb = new StringBuilder("Kandydaci:\n");
    for (int i = 0; i < candidates.Count; i++)
        sb.AppendLine($"  [{i + 1}] {candidates[i].Flag}  <- {candidates[i].Source}{(candidates[i].Sure ? "" : "  (NIEPEWNA)")}");
    foreach (var (f, src) in decoys) sb.AppendLine($"  POMINIĘTA {f}  <- {src}");
    File.WriteAllText(Path.Combine(outDir, "_raport.txt"), sb.ToString());
    Console.WriteLine($"\n{sb}\nPliki: {outDir}");
}

async Task Submit()
{
    Console.WriteLine("\nBłędna flaga kończy grę. Wpisz numer z listy albo całą flagę. Pusta linia kończy.");
    while (true)
    {
        Console.Write("> ");
        var input = Console.ReadLine()?.Trim();
        if (string.IsNullOrEmpty(input)) return;
        var flag = int.TryParse(input, out int n) && n >= 1 && n <= candidates.Count ? candidates[n - 1].Flag : input;
        if (!IsFlag(flag)) { Console.WriteLine("  Nie wysłano: to nie jest numer ani flaga GHOST{...}."); continue; }
        if (candidates.Any(c => c.Flag == flag && !c.Sure))
        {
            Console.Write($"  {flag} jest NIEPEWNA. Na pewno wysłać? [t/N] ");
            if (Console.ReadLine()?.Trim().ToLowerInvariant() != "t") continue;
        }
        var doc = parser.ParseDocument(Encoding.UTF8.GetString((await Send(new Uri(root, "/submit"), flag)).Body));
        Console.WriteLine($"  {doc.QuerySelector("[role=status]")?.TextContent} | {doc.QuerySelector(".score")?.TextContent}");
    }
}

void Enqueue(Uri url)
{
    if (url.Host != root.Host || url.Port != root.Port || url.Scheme != root.Scheme) return;
    var key = url.AbsolutePath.TrimEnd('/') + url.Query;
    if (key == "/robots.txt" || !robots.Allowed(url.PathAndQuery)) return;
    if (seen.Add(key)) queue.Enqueue(new Uri(url.GetLeftPart(UriPartial.Query)));
}

// Każde żądanie przechodzi tędy: jedno naraz, w stałych odstępach, bez ponowień.
async Task<(byte[] Body, string Type)> Send(Uri url, string? flag)
{
    var wait = last + delay - DateTime.UtcNow;
    if (wait > TimeSpan.Zero) await Task.Delay(wait);
    using var req = new HttpRequestMessage(flag is null ? HttpMethod.Get : HttpMethod.Post, url);
    if (flag is not null) req.Content = new FormUrlEncodedContent([new("flag", flag)]);
    using var res = await http.SendAsync(req);
    last = DateTime.UtcNow;
    var body = await res.Content.ReadAsByteArrayAsync();
    Console.WriteLine($"{req.Method} {url.PathAndQuery} -> {(int)res.StatusCode}");
    if (!res.IsSuccessStatusCode)
    {
        var why = parser.ParseDocument(Encoding.UTF8.GetString(body)).QuerySelector(".notice, .sub p")?.TextContent;
        throw new GameStopped($"{url.PathAndQuery} zwrócił {(int)res.StatusCode}. {why}");
    }
    return (body, res.Content.Headers.ContentType?.MediaType ?? "");
}

async Task ReadHtml(Uri url, string html)
{
    var doc = parser.ParseDocument(html);

    // CAPTCHA rozwiązuje człowiek. Formularz wysyłania flag ma action="/submit", więc tu nie pasuje.
    while (doc.QuerySelector("form[method=post]:not([action])") is not null && doc.QuerySelector("svg[role=img]") is { } svg)
    {
        var shown = DateTime.UtcNow;
        var file = Path.Combine(outDir, "captcha.html");
        File.WriteAllText(file, "<meta charset=utf-8>" + svg.OuterHtml);
        if (open) Process.Start(new ProcessStartInfo(file) { UseShellExecute = true });
        Console.Write($"CAPTCHA: {file}\nPrzepisz kod (Enter = nowy obrazek): ");
        var code = (Console.ReadLine() ?? throw new GameStopped("Brak kodu CAPTCHA.")).Trim();
        // Zły lub wygasły kod kończy grę, więc w razie wątpliwości pobieramy nowy.
        bool ok = Regex.IsMatch(code, "^[0-9]{5}$") && DateTime.UtcNow - shown < TimeSpan.FromSeconds(160);
        if (!ok) Console.WriteLine("Kod nie został wysłany (zły format albo za późno). Pobieram nowy.");
        html = Encoding.UTF8.GetString((await Send(url, ok ? code : null)).Body);
        doc = parser.ParseDocument(html);
    }

    var where = url.PathAndQuery;
    var text = doc.QuerySelector("main") is { } main ? VisibleText(main) : VisibleText(doc.Body!);
    Save(url, ".html", Encoding.UTF8.GetBytes(html));
    Save(url, ".txt", Encoding.UTF8.GetBytes(text));
    Scan(text, $"tekst w {where}");

    foreach (var c in doc.Descendants<IComment>()) Scan(c.Data, $"komentarz w {where}");
    foreach (var t in doc.QuerySelectorAll("template"))
        foreach (Match m in flagRx.Matches(t.OuterHtml)) decoys.TryAdd(m.Value, $"<template> w {where}");

    foreach (var el in doc.All.Where(e => e.LocalName != "template"))
    {
        bool hidden = Hidden(el);
        foreach (var a in el.Attributes.Where(a => a.Name != "placeholder"))
            foreach (Match m in flagRx.Matches(a.Value))
                if (hidden) decoys.TryAdd(m.Value, $"ukryty atrybut {a.Name} w {where}");
                else Add(m.Value, $"atrybut {a.Name} w {where}");
        if (hidden) continue;
        if (int.TryParse(el.GetAttribute("data-part"), out int n) && el.GetAttribute("data-fragment") is { } frag) parts[n] = frag;
        // Pojedyncze wyróżnione znaki w jednym akapicie, czytane po kolei.
        var letters = string.Concat(el.Children.Where(c => c.LocalName is "strong" or "b" or "em" or "i" or "mark" or "span" or "u")
            .Select(c => c.TextContent.Trim()).Where(t => t.Length == 1));
        if (letters.Length >= 8) Scan(letters, $"wyróżnione znaki w {where}");
    }

    // Wiadomości z fragmentami: kolejność według godziny w nagłówku, nie według położenia na stronie.
    var message = string.Concat(doc.QuerySelectorAll("article")
        .Select(a => (Time: Regex.Match(a.QuerySelector("h3")?.TextContent ?? "", @"\d{1,2}:\d{2}").Value, Code: a.QuerySelector("code")?.TextContent))
        .Where(x => x.Time != "" && x.Code is not null).OrderBy(x => TimeOnly.Parse(x.Time)).Select(x => x.Code));
    if (IsFlag(message)) Add(message, $"wiadomości w {where}");

    foreach (var e in doc.QuerySelectorAll("a[href], img[src]"))
        if (!Hidden(e) && Uri.TryCreate(url, e.GetAttribute("href") ?? e.GetAttribute("src"), out var next)) Enqueue(next);
}

void ReadImage(Uri url, byte[] bytes, string type)
{
    var ext = type switch { "image/jpeg" => ".jpg", "image/svg+xml" => ".svg", _ => "." + type["image/".Length..] };
    var name = Save(url, ext, bytes);
    var found = ImageText.Read(bytes, type);
    File.WriteAllLines(Path.Combine(outDir, name + ".txt"), found.Select(f => $"{f.Where}: {f.Text}"));
    foreach (var (where, text) in found) Scan(text, $"{where} w {url.PathAndQuery}");
}

void ReadJson(Uri url, string body)
{
    Save(url, ".json", Encoding.UTF8.GetBytes(body));
    Scan(body, $"JSON w {url.PathAndQuery}");
    using var json = JsonDocument.Parse(body);
    if (json.RootElement.ValueKind == JsonValueKind.Object && json.RootElement.TryGetProperty("next", out var nx)
        && nx.ValueKind == JsonValueKind.String && Uri.TryCreate(url, nx.GetString(), out var next)) Enqueue(next);
}

// Widoczny tekst; elementy blokowe rozdzielone nową linią, żeby klucz nie skleił się z sąsiednim słowem.
static string VisibleText(INode root)
{
    var sb = new StringBuilder();
    void Walk(INode n)
    {
        if (n is IText t) { sb.Append(t.Data); return; }
        if (n is not IElement e || e.LocalName is "script" or "style" or "template" || Hidden(e)) return;
        bool inline = e.LocalName is "strong" or "b" or "em" or "i" or "mark" or "span" or "u";
        if (!inline) sb.Append('\n');
        foreach (var c in e.ChildNodes) Walk(c);
        if (!inline) sb.Append('\n');
    }
    Walk(root);
    return Regex.Replace(sb.ToString(), @"\s*\n\s*", "\n").Trim();
}

// Nie widzi ukrywania przez reguły w arkuszach CSS, tylko atrybuty i style w elemencie.
static bool Hidden(IElement e)
{
    for (IElement? x = e; x is not null; x = x.ParentElement)
    {
        var style = Regex.Replace(x.GetAttribute("style") ?? "", @"\s", "").ToLowerInvariant();
        if (x.HasAttribute("hidden") || x.HasAttribute("inert") || x.GetAttribute("aria-hidden") == "true"
            || Regex.IsMatch(style, @"display:none|visibility:hidden|opacity:0(;|$)|(left|top|text-indent):-\d{3,}|font-size:0(px)?(;|$)"))
            return true;
    }
    return (e.GetAttribute("rel") ?? "").Contains("nofollow");
}

class GameStopped(string message) : Exception(message);
