using System.Text.RegularExpressions;

// A first guess at the type of event, based on words only: a bank warning about fraud is also marked as "oszustwo".
// Order matters: the first matching rule wins.
internal static class EventRules
{
    public const string Other = "inne";

    private static readonly (string Type, bool Critical, Regex Pattern)[] Rules =
    [
        Rule("upadłość", true, @"\bupadłoś|\bbankru|\bniewypłacaln|\blikwidacj\w+ (spółki|firmy|majątku)"),
        Rule("restrukturyzacja", true, @"postępowani\w+ (restrukturyzac|sanac|układow)|\bsanac(j|yjn)|restrukturyzacj\w+ (zadłużeni|długu|spółki|firmy)|układ\w* z wierzycielami"),
        Rule("sankcje", true, @"\bsankc(j|yjn)"),
        Rule("oszustwo", true, @"\boszust|\bwyłudz|\bkorupcj|\błapów|pranie pieniędzy|zarzut\w* (karn|prokurat)|\bCBA\b|\bdefraud"),
        Rule("incydent bezpieczeństwa", true, @"\bcyberatak|\bransomware|wyciek\w* danych|atak\w* haker|haker\w* zaatak|incydent\w* bezpieczeństwa"),
        Rule("zmiana zarządu", false, @"zmian\w+ (w|składu) zarząd|(powoła|odwoła|rezygnacj|rezygnuje|zrezygnowa)\w*.{0,60}(prezes|zarząd|osob\w+ zarządzając)|now(y|a|ego|ą) (wice)?prezes|(prezes|członek zarządu).{0,40}(odchodzi|odwołan|rezygn)"),
        Rule("przejęcie", false, @"\bprzej(ęci|muj|mie|ęł|ąć)|\bakwizycj|\bfuzj|połączeni\w+ (spół|z |w KRS|lub podział)|sprzeda\w* (spółk|udział|pakiet)|kup\w* (spółk|udział|pakiet)|\bwezwani\w+ na akcje"),
        Rule("zwolnienia", false, @"zwolnieni\w+ grupow|redukcj\w+ zatrudnieni"),
        Rule("zmiana wspólników", false, @"zmian\w+ wspólnik|zmian\w+ jedynego akcjonariusz"),
        Rule("kontrakt", false, @"\bkontrakt|(podpis|zawar)\w* umow|\bumow\w+ (na|o wartości|z |ramow)|wygra\w* przetarg|najkorzystniejsz\w+ ofert|\bzamówieni\w+ (o wartości|na )"),
        Rule("inwestycja", false, @"\binwestycj|\bzainwest(uj|owa)|now\w+ (fabryk|zakład|centrum|magazyn)|rozpocz\w+ budow"),
        Rule("finansowanie", false, @"emisj\w+ (akcji|obligacji)|\bkredyt|zmian\w+ kapitału|podwyższeni\w+ kapitału|\bdywidend"),
        Rule("wyniki", false, @"wynik\w* (finansow|kwarta|za )|zysk\w* netto|\bEBITDA\b|\bprzychod|raport (kwartaln|okresow|roczn)"),
        Rule("spór", false, @"\bpoz(ew|wu|wem|wie|wy|wów|wom|wami|wach)\b|\bpozwał|\bpozwali\b|\bpozwan|\bUOKiK\b|kar[aęy] (dla|finansow|w wysokości)|\barbitraż"),
        Rule("zmiana rejestrowa", false, @"zmiana .{0,50}w KRS"),
        Rule("rutynowe", false, @"\bWIG(20|30)?\b|\bnotowani|\bsponsor|\bkonkurs\w* dla|\bmecz|\bplebiscyt"),
    ];

    // The title is more reliable than the text, so it is checked first
    public static (string Type, bool Critical) Classify(string title, string text)
    {
        foreach (string part in new[] { title, text })
            foreach (var (type, critical, pattern) in Rules)
                if (pattern.IsMatch(part))
                    return (type, critical);
        return (Other, false);
    }

    private static (string, bool, Regex) Rule(string type, bool critical, string pattern) =>
        (type, critical, new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant));
}
