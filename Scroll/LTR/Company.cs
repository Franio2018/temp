using System.Text.Json;

// One entry of firmy.json. Aliases are the names searched for in RSS articles.
internal record Company(string Name, string Krs, string? Nip, string[] Aliases)
{
    public static List<Company> Load(string path) =>
        JsonSerializer.Deserialize<List<Company>>(File.ReadAllText(path), JsonSerializerOptions.Web) ?? new();
}
