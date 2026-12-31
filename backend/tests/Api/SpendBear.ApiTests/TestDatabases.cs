using Npgsql;
using Testcontainers.PostgreSql;

namespace SpendBear.ApiTests;

/// <summary>
/// One PostgreSQL server for all tests, because starting one per test took most of the time. Each test
/// still has a database of its own: a copy of one that is migrated and has the development data.
/// </summary>
internal static class TestDatabases
{
    private const string Template = "ready_to_copy";

    // Stopped by Testcontainers when the test run ends
    private static readonly PostgreSqlContainer Server = new PostgreSqlBuilder("postgres:16-alpine")
        .WithCommand("-c", "max_connections=500", "-c", "fsync=off")
        .Build();

    private static readonly Lazy<Task> Ready = new(StartAsync);

    /// <summary>Returns the connection string of a new database.</summary>
    public static async Task<string> CreateAsync()
    {
        await Ready.Value;
        var name = $"test_{Guid.NewGuid():N}";
        await ExecuteAsync($"CREATE DATABASE {name} TEMPLATE {Template}");
        return ConnectionTo(name);
    }

    /// <summary>Also closes its connections, so to the app the database is down.</summary>
    public static async Task DropAsync(string connectionString)
    {
        var name = new NpgsqlConnectionStringBuilder(connectionString).Database;
        await ExecuteAsync($"DROP DATABASE IF EXISTS {name} WITH (FORCE)");
        await using var connection = new NpgsqlConnection(connectionString);
        NpgsqlConnection.ClearPool(connection);
    }

    private static async Task StartAsync()
    {
        await Server.StartAsync();
        await ExecuteAsync($"CREATE DATABASE {Template}");

        // The app migrates and fills it while it starts
        var connectionString = ConnectionTo(Template);
        await using (var app = ApiTestBase.CreateFactory(connectionString))
            app.CreateClient().Dispose();

        // A database can only be copied while nobody is connected
        await using var connection = new NpgsqlConnection(connectionString);
        NpgsqlConnection.ClearPool(connection);
        await ExecuteAsync($"ALTER DATABASE {Template} ALLOW_CONNECTIONS false");
        await ExecuteAsync($"SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname = '{Template}'");
    }

    private static string ConnectionTo(string database)
        => new NpgsqlConnectionStringBuilder(Server.GetConnectionString()) { Database = database }.ConnectionString;

    private static async Task ExecuteAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(Server.GetConnectionString());
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
