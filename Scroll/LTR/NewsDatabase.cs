using System.Text.Json;
using Dapper;
using Microsoft.Data.SqlClient;

internal static class NewsDatabase
{
    // Requires the database created by PostDatabase.Initialize
    public static void Initialize()
    {
        using var db = new SqlConnection(PostDatabase.ConnectionString);
        db.Execute("""
            IF OBJECT_ID('dbo.News') IS NULL
            CREATE TABLE dbo.News (
                Hash       CHAR(64)       NOT NULL PRIMARY KEY,
                Company    NVARCHAR(200)  NOT NULL,
                Source     NVARCHAR(400)  NOT NULL,
                Url        NVARCHAR(MAX)  NOT NULL,
                Title      NVARCHAR(MAX)  NOT NULL,
                Text       NVARCHAR(MAX)  NOT NULL,
                Published  DATETIME2      NULL,
                EventType  NVARCHAR(50)   NOT NULL,
                IsCritical BIT            NOT NULL,
                FirstSeen  DATETIME2      NOT NULL DEFAULT SYSDATETIME()
            );

            IF OBJECT_ID('dbo.KrsSnapshots') IS NULL
            CREATE TABLE dbo.KrsSnapshots (
                Krs       CHAR(10)      NOT NULL PRIMARY KEY,
                Data      NVARCHAR(MAX) NOT NULL,
                UpdatedAt DATETIME2     NOT NULL
            );
            """);
    }

    public static KrsSnapshot? LoadSnapshot(string krs)
    {
        using var db = new SqlConnection(PostDatabase.ConnectionString);
        string? json = db.QuerySingleOrDefault<string>("SELECT Data FROM dbo.KrsSnapshots WHERE Krs = @krs", new { krs });
        return json == null ? null : JsonSerializer.Deserialize<KrsSnapshot>(json);
    }

    // Skips items that are already stored and returns the new ones
    public static List<NewsItem> Save(List<NewsItem> news)
    {
        using var db = new SqlConnection(PostDatabase.ConnectionString);
        db.Open();
        using var transaction = db.BeginTransaction();
        var added = Insert(db, transaction, news);
        transaction.Commit();
        return added;
    }

    // One transaction: a snapshot saved without its news would lose the change for good
    public static List<NewsItem> SaveKrs(string krs, KrsSnapshot snapshot, List<NewsItem> news)
    {
        using var db = new SqlConnection(PostDatabase.ConnectionString);
        db.Open();
        using var transaction = db.BeginTransaction();
        var added = Insert(db, transaction, news);
        db.Execute("""
            UPDATE dbo.KrsSnapshots SET Data = @data, UpdatedAt = SYSDATETIME() WHERE Krs = @krs;

            IF @@ROWCOUNT = 0
            INSERT INTO dbo.KrsSnapshots (Krs, Data, UpdatedAt) VALUES (@krs, @data, SYSDATETIME());
            """,
            new { krs, data = JsonSerializer.Serialize(snapshot) }, transaction);
        transaction.Commit();
        return added;
    }

    private static List<NewsItem> Insert(SqlConnection db, SqlTransaction transaction, List<NewsItem> news) =>
        news.Where(item => db.Execute("""
            INSERT INTO dbo.News (Hash, Company, Source, Url, Title, Text, Published, EventType, IsCritical)
            SELECT @Hash, @Company, @Source, @Url, @Title, @Text, @Published, @EventType, @IsCritical
            WHERE NOT EXISTS (SELECT 1 FROM dbo.News WHERE Hash = @Hash);
            """, item, transaction) > 0).ToList();
}
