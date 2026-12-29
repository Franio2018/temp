using System.Security.Cryptography;
using System.Text;

internal record NewsItem(string Company, string Source, string Url, string Title, string Text, DateTime? Published)
{
    public string EventType { get; init; } = EventRules.Other;
    public bool IsCritical { get; init; }

    // Without Source, so an article repeated in two feeds is stored once
    public string Hash =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{Company}\n{Url}\n{Title}\n{Text}")));
}
