using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;
using SpendBear.SharedKernel;

namespace SpendBear.Infrastructure.Core.Outbox;

public sealed class OutboxProcessor : BackgroundService
{
    private const int MaxConflictAttempts = 10;
    private static readonly TimeSpan MaxRetryDelay = TimeSpan.FromHours(1);

    private readonly IServiceProvider _serviceProvider;
    private readonly OutboxProcessorOptions _options;
    private readonly ILogger<OutboxProcessor> _logger;
    private readonly string _connectionString;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public OutboxProcessor(
        IServiceProvider serviceProvider,
        IOptions<OutboxProcessorOptions> options,
        ILogger<OutboxProcessor> logger,
        Microsoft.Extensions.Configuration.IConfiguration configuration)
    {
        _serviceProvider = serviceProvider;
        _options = options.Value;
        _logger = logger;
        _connectionString = configuration.GetSection("ConnectionStrings")["DefaultConnection"]
            ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection not configured");
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("OutboxProcessor started. Polling every {IntervalMs}ms, batch size {BatchSize}, max retries {MaxRetries}",
            _options.PollingIntervalMs, _options.BatchSize, _options.MaxRetryCount);

        var nextCleanup = DateTime.UtcNow;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessPendingAsync(stoppingToken);

                if (DateTime.UtcNow >= nextCleanup)
                {
                    await CleanupProcessedMessagesAsync(stoppingToken);
                    nextCleanup = DateTime.UtcNow.AddHours(1);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing outbox messages");
            }

            try
            {
                await Task.Delay(_options.PollingIntervalMs, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }

        _logger.LogInformation("OutboxProcessor stopped");
    }

    /// <summary>Processes the events that are due, up to one batch.</summary>
    public async Task ProcessPendingAsync(CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        for (var i = 0; i < _options.BatchSize; i++)
        {
            if (!await ProcessNextAsync(connection, cancellationToken))
                break;
        }
    }

    /// <summary>
    /// Processes one event. The row stays locked until the result is stored, so no other server
    /// takes the same event, and if this one crashes the database releases it.
    /// </summary>
    private async Task<bool> ProcessNextAsync(NpgsqlConnection connection, CancellationToken cancellationToken)
    {
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        var message = await LockNextAsync(connection, transaction, cancellationToken);
        if (message is null)
            return false;

        try
        {
            await DispatchAsync(message, cancellationToken);
            await MarkProcessedAsync(connection, transaction, message.Id, cancellationToken);
        }
        catch (Exception) when (cancellationToken.IsCancellationRequested)
        {
            // Shutting down is not a failure: the event is released and runs again later
            throw;
        }
        catch (Exception ex)
        {
            await MarkFailedAsync(connection, transaction, message, ex, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    private static async Task<OutboxMessage?> LockNextAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT id, event_type, payload, retry_count
            FROM shared.outbox_messages
            WHERE processed_at IS NULL
              AND failed_at IS NULL
              AND (next_attempt_at IS NULL OR next_attempt_at <= NOW())
            ORDER BY created_at ASC
            LIMIT 1
            FOR UPDATE SKIP LOCKED
            """;

        await using var command = new NpgsqlCommand(sql, connection, transaction);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        if (!await reader.ReadAsync(cancellationToken))
            return null;

        return new OutboxMessage
        {
            Id = reader.GetGuid(0),
            EventType = reader.GetString(1),
            Payload = reader.GetString(2),
            RetryCount = reader.GetInt32(3)
        };
    }

    private async Task DispatchAsync(OutboxMessage message, CancellationToken cancellationToken)
    {
        var type = Type.GetType(message.EventType)
            ?? throw new InvalidOperationException($"Could not resolve type: {message.EventType}");

        var domainEvent = JsonSerializer.Deserialize(message.Payload, type, JsonOptions) as IDomainEvent
            ?? throw new InvalidOperationException("Deserialization returned null");

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var dispatcher = scope.ServiceProvider.GetRequiredService<IDomainEventDispatcher>();
                await dispatcher.DispatchAsync(domainEvent, cancellationToken);
                return;
            }
            catch (Exception ex) when (attempt < MaxConflictAttempts && IsConflict(ex))
            {
                // Someone else changed the same row first. Handlers can run again, so start over,
                // after a random pause so that servers don't keep colliding.
                await Task.Delay(Random.Shared.Next(10, 50) * attempt, cancellationToken);
            }
        }
    }

    private static bool IsConflict(Exception exception) => exception switch
    {
        AggregateException aggregate => aggregate.InnerExceptions.All(IsConflict),
        DbUpdateConcurrencyException => true,
        DbUpdateException { InnerException: PostgresException postgres } =>
            postgres.SqlState == PostgresErrorCodes.UniqueViolation,
        _ => false
    };

    private static async Task MarkProcessedAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid messageId,
        CancellationToken cancellationToken)
    {
        const string sql = "UPDATE shared.outbox_messages SET processed_at = clock_timestamp() WHERE id = @id";

        await using var command = new NpgsqlCommand(sql, connection, transaction);
        command.Parameters.AddWithValue("id", messageId);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task MarkFailedAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        OutboxMessage message,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var attempts = message.RetryCount + 1;
        var givingUp = attempts >= _options.MaxRetryCount;
        var delay = TimeSpan.FromMilliseconds(Math.Min(
            _options.RetryBaseDelayMs * Math.Pow(2, attempts - 1),
            MaxRetryDelay.TotalMilliseconds));

        const string sql = """
            UPDATE shared.outbox_messages
            SET retry_count = @attempts,
                last_error = @error,
                next_attempt_at = clock_timestamp() + @delay,
                failed_at = CASE WHEN @givingUp THEN clock_timestamp() END
            WHERE id = @id
            """;

        await using (var command = new NpgsqlCommand(sql, connection, transaction))
        {
            command.Parameters.AddWithValue("attempts", attempts);
            command.Parameters.AddWithValue("error", exception.Message);
            command.Parameters.AddWithValue("delay", delay);
            command.Parameters.AddWithValue("givingUp", givingUp);
            command.Parameters.AddWithValue("id", message.Id);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        if (givingUp)
        {
            _logger.LogCritical(exception,
                "Gave up on event {MessageId} ({EventType}) after {Attempts} attempts. Fix the cause, then run scripts/replay-failed-events.sql",
                message.Id, message.EventType, attempts);
        }
        else
        {
            _logger.LogWarning(exception,
                "Event {MessageId} ({EventType}) failed on attempt {Attempts}, next try in {Delay}",
                message.Id, message.EventType, attempts, delay);
        }
    }

    private async Task CleanupProcessedMessagesAsync(CancellationToken cancellationToken)
    {
        const string sql = "DELETE FROM shared.outbox_messages WHERE processed_at < @cutoff";

        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("cutoff", DateTime.UtcNow.AddDays(-_options.RetentionDays));

        var deleted = await command.ExecuteNonQueryAsync(cancellationToken);
        if (deleted > 0)
        {
            _logger.LogInformation("Cleaned up {Count} processed outbox messages older than {Days} days", deleted, _options.RetentionDays);
        }
    }
}
