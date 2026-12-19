// Dekoduje ścieżki z robots.txt zaszyfrowane szyfrem Cezara (+3).
// Użycie: dotnet run --project src/RobotsDecoder -- <plik>
if (args.Length != 1 || !File.Exists(args[0]))
{
    Console.Error.WriteLine("Użycie: RobotsDecoder <plik>");
    return 1;
}

foreach (var line in File.ReadLines(args[0]))
{
    int i = line.IndexOf(": /");
    bool rule = line.StartsWith("Disallow") || line.StartsWith("Allow");
    Console.WriteLine(rule && i > 0
        ? line[..(i + 2)] + string.Concat(line[(i + 2)..].Select(Decode))
        : line);
}
return 0;

static char Decode(char c) =>
    char.IsAsciiLetterLower(c) ? (char)('a' + (c - 'a' + 23) % 26) :
    char.IsAsciiLetterUpper(c) ? (char)('A' + (c - 'A' + 23) % 26) : c;
