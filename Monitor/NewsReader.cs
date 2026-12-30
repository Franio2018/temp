using System.Text.Json;
using Dapper;
using Microsoft.Data.SqlClient;

public class NewsRow
{
    public string Company { get; set; } = "";
    public string Title { get; set; } = "";
    public string Text { get; set; } = "";
    public string Url { get; set; } = "";
    public string EventType { get; set; } = "";
    public bool IsCritical { get; set; }
    public DateTime NewsDate { get; set; } // DateTime.MinValue = unknown

    public const string LinkedIn = "post LinkedIn";
    public bool IsPost => EventType == LinkedIn;
}

// One entry of firmy.json. LinkedIn is the page name from its address.
public record Company(string Name, string? LinkedIn);

public class PostRow
{
    public string Hash { get; set; } = "";
    public string Text { get; set; } = "";
    public string Source { get; set; } = "";
    public int Reactions { get; set; }
    public DateTime ApproxDate { get; set; } // DateTime.MinValue = unknown

    // https://www.linkedin.com/company/pko-bp/posts/ -> pko-bp -> PKO Bank Polski
    public string Company
    {
        get
        {
            string page = Source.Split('/', StringSplitOptions.RemoveEmptyEntries) is [_, _, _, var name, ..] ? name : Source;
            return NewsReader.Companies.FirstOrDefault(c => c.LinkedIn == page)?.Name ?? page;
        }
    }

    public NewsRow ToNews()
    {
        string firstLine = Text.Trim().Split('\n')[0].Trim();
        return new NewsRow
        {
            Company = Company,
            Title = firstLine.Length <= 140 ? firstLine : firstLine[..140] + "…",
            Text = Text,
            Url = $"{Source}#{Hash}", // a post has no address of its own, so this opens the company's page
            EventType = NewsRow.LinkedIn,
            NewsDate = ApproxDate
        };
    }
}

// Reads the tables filled by the Scroll project
public static class NewsReader
{
    private const string ConnectionString =
        @"Server=(localdb)\Scroll;Database=ScrollPosts;Integrated Security=true;TrustServerCertificate=true;";

    public static readonly List<Company> Companies = JsonSerializer.Deserialize<List<Company>>(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "firmy.json")), JsonSerializerOptions.Web) ?? new();

    public static async Task<List<NewsRow>> GetTopAsync(int days)
    {
        using var db = new SqlConnection(ConnectionString);
        var rows = await db.QueryAsync<NewsRow>("""
            SELECT TOP 10 Company, Title, Text, Url, EventType, IsCritical,
                   COALESCE(Published, FirstSeen) AS NewsDate
            FROM dbo.News
            WHERE COALESCE(Published, FirstSeen) >= @since
            ORDER BY IsCritical DESC, NewsDate DESC;
            """, new { since = DateTime.Now.AddDays(-days) });
        return rows.ToList();
    }

    public static async Task<List<NewsRow>> GetAllAsync()
    {
        using var db = new SqlConnection(ConnectionString);
        var rows = await db.QueryAsync<NewsRow>("""
            SELECT TOP 1000 Company, Title, Text, Url, EventType, IsCritical,
                   COALESCE(Published, FirstSeen) AS NewsDate
            FROM dbo.News
            ORDER BY NewsDate DESC;
            """);
        return rows.ToList();
    }

    // Empty if the LinkedIn part of Scroll has never been run
    public static async Task<List<PostRow>> GetPostsAsync()
    {
        using var db = new SqlConnection(ConnectionString);
        var rows = await db.QueryAsync<PostRow>("""
            IF OBJECT_ID('dbo.Posts') IS NOT NULL
            SELECT Hash, Text, Source, Reactions, ApproxDate FROM dbo.Posts WHERE Source IS NOT NULL;
            """);
        return rows.ToList();
    }

    public static async Task<DateTime?> GetLastKrsCheckAsync()
    {
        using var db = new SqlConnection(ConnectionString);
        return await db.ExecuteScalarAsync<DateTime?>("SELECT MAX(UpdatedAt) FROM dbo.KrsSnapshots;");
    }
}
