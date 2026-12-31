using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

namespace SpendBear.Infrastructure.Core.Outbox;

/// <summary>
/// Unhealthy when an event was given up on, or has waited longer than all its retries take.
/// </summary>
public sealed class OutboxHealthCheck : IHealthCheck
{
    private readonly string _connectionString;

    public OutboxHealthCheck(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection not configured");
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT COUNT(*) FILTER (WHERE failed_at IS NOT NULL),
                   COUNT(*) FILTER (WHERE failed_at IS NULL AND created_at < NOW() - INTERVAL '2 hours'
                                      AND (next_attempt_at IS NULL OR next_attempt_at < NOW() - INTERVAL '15 minutes'))
            FROM shared.outbox_messages
            WHERE processed_at IS NULL
            """;

        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);

        var failed = reader.GetInt64(0);
        var stuck = reader.GetInt64(1);

        return failed + stuck == 0
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy($"{failed} failed and {stuck} stuck events");
    }
}
