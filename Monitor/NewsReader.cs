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
    public DateTime NewsDate { get; set; }
}

// Reads the News table filled by the Scroll project
public static class NewsReader
{
    private const string ConnectionString =
        @"Server=(localdb)\Scroll;Database=ScrollPosts;Integrated Security=true;TrustServerCertificate=true;";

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
}