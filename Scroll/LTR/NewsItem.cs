using System.Security.Cryptography;
using System.Text;

internal record NewsItem(string Company, string Source, string Url, string Title, string Text, DateTime? Published)
{
    public string EventType { get; init; } = EventRules.Other;
    public bool IsCritical { get; init; }

    // An article is identified by its address, so an edited one is not stored again.
    // The KRS address never changes, so there the content tells entries apart.
    public string Hash => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
        Source == "KRS" ? $"{Company}\n{Url}\n{Title}\n{Text}" : $"{Company}\n{Url}")));
}
