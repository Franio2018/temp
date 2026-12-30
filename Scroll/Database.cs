using Dapper;
using Microsoft.Data.SqlClient;

// The database shared by both parts. Each part creates its own tables.
internal static class Database
{
    private const string Server =
        @"Server=(localdb)\Scroll;Integrated Security=true;TrustServerCertificate=true;";
    public const string ConnectionString = Server + "Database=ScrollPosts;";

    public static void Initialize()
    {
        using var master = new SqlConnection(Server + "Database=master;");
        master.Execute("IF DB_ID('ScrollPosts') IS NULL CREATE DATABASE ScrollPosts;");
    }
}
