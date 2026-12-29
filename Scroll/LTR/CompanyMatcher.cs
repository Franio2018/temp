using System.Text.RegularExpressions;

// Checks whether a text is about a company: by KRS, NIP or name, also inflected ("Budimeksu").
internal static class CompanyMatcher
{
    // Endings that Polish adds to proper names
    private static readonly HashSet<string> Endings =
    [
        "", "a", "u", "y", "i", "e", "ę", "ą", "o", "em", "ie", "om", "owi", "ów", "ach", "ami", "iem",
        "ego", "emu", "ej", "ym", "iej", "iego", "iemu", "im", "ich", "imi", "ymi", "ych",
    ];

    public static bool Matches(Company company, string text)
    {
        var words = Tokenize(text);
        return HasNumber(text, company.Krs)
            || HasNumber(text, company.Nip)
            || company.Aliases.Any(alias => HasPhrase(words, Tokenize(alias)));
    }

    private static List<string> Tokenize(string text) =>
        Regex.Matches(text, @"\w+").Select(m => m.Value).ToList();

    // NIP is often written with dashes: 526-10-03-187
    private static bool HasNumber(string text, string? number) =>
        !string.IsNullOrEmpty(number)
        && Regex.IsMatch(text, $@"(?<!\d){string.Join("-?", number.ToCharArray())}(?!\d)");

    private static bool HasPhrase(List<string> words, List<string> phrase) =>
        phrase.Count > 0 && Enumerable.Range(0, Math.Max(0, words.Count - phrase.Count + 1))
            .Any(start => phrase.Select((p, i) => WordMatches(p, words[start + i])).All(ok => ok));

    private static bool WordMatches(string nameWord, string textWord)
    {
        if (nameWord == textWord) return true;
        if (char.IsUpper(nameWord[0]) && !char.IsUpper(textWord[0])) return false;

        // Abbreviations (KGHM, PKO) and very short words only match exactly
        bool isAbbreviation = nameWord.Length <= 5 && nameWord == nameWord.ToUpperInvariant();
        if (isAbbreviation || nameWord.Length < 4) return false;

        string name = nameWord.ToLowerInvariant();
        string word = textWord.ToLowerInvariant();

        var stems = new List<string> { name };
        if ("aeoyi".Contains(name[^1])) stems.Add(name[..^1]);  // Grupa -> Grup(y)
        if (name.EndsWith('x')) stems.Add(name[..^1] + "ks");   // Budimex -> Budimeks(u)

        return stems.Any(s => word.StartsWith(s, StringComparison.Ordinal) && Endings.Contains(word[s.Length..]));
    }
}
