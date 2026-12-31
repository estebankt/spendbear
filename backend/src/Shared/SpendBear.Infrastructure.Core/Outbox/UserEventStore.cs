using Microsoft.Extensions.Configuration;
using Npgsql;
using SpendBear.SharedKernel;

namespace SpendBear.Infrastructure.Core.Outbox;

public sealed class UserEventStore : IUserEventStore
{
    private readonly string _connectionString;

    public UserEventStore(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection not configured");
    }

    public async Task<int> DeleteAsync(Guid userId, CancellationToken cancellationToken)
    {
        // The processor keeps a row locked while it handles the event, so this waits for it
        const string sql = "DELETE FROM shared.outbox_messages WHERE payload->>'UserId' = @userId";

        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("userId", userId.ToString());
        return await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
