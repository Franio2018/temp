using Dapper;
using Microsoft.Data.SqlClient;

internal static class PostDatabase
{
    private const string Server =
        @"Server=(localdb)\Scroll;Integrated Security=true;TrustServerCertificate=true;";
    internal const string ConnectionString = Server + "Database=ScrollPosts;";

    // Creates the database and table if they don't exist yet
    public static void Initialize()
    {
        using (var master = new SqlConnection(Server + "Database=master;"))
            master.Execute("IF DB_ID('ScrollPosts') IS NULL CREATE DATABASE ScrollPosts;");

        using var db = new SqlConnection(ConnectionString);
        db.Execute("""
            IF OBJECT_ID('dbo.Posts') IS NULL
            CREATE TABLE dbo.Posts (
                Hash       CHAR(16)      NOT NULL PRIMARY KEY,
                Text       NVARCHAR(MAX) NOT NULL,
                Age        NVARCHAR(50)  NOT NULL,
                ApproxDate DATETIME2     NULL,
                Reactions  INT           NOT NULL,
                Comments   INT           NOT NULL,
                Reposts    INT           NOT NULL,
                FirstSeen  DATETIME2     NOT NULL DEFAULT SYSDATETIME(),
                LastSeen   DATETIME2     NOT NULL DEFAULT SYSDATETIME()
            );
            """);
        db.Execute("""
            IF COL_LENGTH('dbo.Posts', 'Source') IS NULL
            ALTER TABLE dbo.Posts ADD Source NVARCHAR(400) NULL;
            """);
    }

    // Updates a post that already exists, otherwise inserts it
    public static void Save(IEnumerable<Post> posts)
    {
        using var db = new SqlConnection(ConnectionString);
        db.Open();
        using var transaction = db.BeginTransaction();

        foreach (Post post in posts)
        {
            db.Execute("""
                UPDATE dbo.Posts
                SET Source = @Source, Age = @Age, Reactions = @Reactions, Comments = @Comments,
                    Reposts = @Reposts, LastSeen = SYSDATETIME()
                WHERE Hash = @Hash;

                IF @@ROWCOUNT = 0
                INSERT INTO dbo.Posts (Hash, Source, Text, Age, ApproxDate, Reactions, Comments, Reposts)
                VALUES (@Hash, @Source, @Text, @Age, @ApproxDate, @Reactions, @Comments, @Reposts);
                """,
                new
                {
                    post.Hash,
                    post.Source,
                    Text = string.Join("\n---\n", post.Texts),
                    post.Age,
                    post.ApproxDate,
                    post.Reactions,
                    post.Comments,
                    post.Reposts
                },
                transaction);
        }

        transaction.Commit();
    }
}