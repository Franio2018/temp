using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

internal class Post
{
    public string Source { get; set; } = "";
    public List<string> Texts { get; set; } = new();
    public string Age { get; set; } = "";
    public DateTime? ApproxDate { get; set; }
    public int Reactions { get; set; }
    public int Comments { get; set; }
    public int Reposts { get; set; }

    public string Hash
    {
        get
        {
            string normalized = Regex.Replace(string.Join("\n", Texts), @"\s+", " ").Trim();
            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(normalized));
            return Convert.ToHexString(hash)[..16];
        }
    }

    public override string ToString() =>
        $"[{Hash}] {Age} (~{ApproxDate:yyyy-MM-dd}) " +
        $"reactions: {Reactions}, comments: {Comments}, reposts: {Reposts}\n" +
        $"{string.Join("\n---\n", Texts)}\n";
}