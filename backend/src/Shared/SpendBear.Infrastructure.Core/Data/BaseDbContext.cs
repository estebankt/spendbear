using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using SpendBear.Infrastructure.Core.Outbox;
using SpendBear.SharedKernel;

namespace SpendBear.Infrastructure.Core.Data;

/// <summary>
/// Base DbContext for all module contexts.
/// Writes domain events to the outbox table atomically with business data.
/// </summary>
public abstract class BaseDbContext : DbContext, IUnitOfWork
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected BaseDbContext(DbContextOptions options) : base(options)
    {
    }

    /// <summary>
    /// Saves the changes and their domain events in one transaction: either both are stored or neither.
    /// </summary>
    public override async Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        var pending = AddOutboxMessages();
        try
        {
            var result = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
            ClearDomainEvents(pending);
            return result;
        }
        finally
        {
            StopTracking(pending);
        }
    }

    /// <inheritdoc cref="SaveChangesAsync(bool, CancellationToken)"/>
    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        var pending = AddOutboxMessages();
        try
        {
            var result = base.SaveChanges(acceptAllChangesOnSuccess);
            ClearDomainEvents(pending);
            return result;
        }
        finally
        {
            StopTracking(pending);
        }
    }

    private sealed record PendingEvents(List<AggregateRoot> Aggregates, List<OutboxMessage> Messages);

    private PendingEvents AddOutboxMessages()
    {
        var aggregates = ChangeTracker
            .Entries<AggregateRoot>()
            .Select(e => e.Entity)
            .Where(a => a.DomainEvents.Count > 0)
            .ToList();

        // Events are handled in the order of CreatedAt, so it follows the order they were raised in
        var now = DateTime.UtcNow;
        var messages = aggregates
            .SelectMany(a => a.DomainEvents)
            .OrderBy(domainEvent => domainEvent.OccurredOn)
            .Select((domainEvent, index) => ToOutboxMessage(domainEvent, now.AddMicroseconds(index)))
            .ToList();

        Set<OutboxMessage>().AddRange(messages);
        return new PendingEvents(aggregates, messages);
    }

    private OutboxMessage ToOutboxMessage(IDomainEvent domainEvent, DateTime createdAt)
    {
        var eventType = domainEvent.GetType();
        return new OutboxMessage
        {
            Id = domainEvent.EventId,
            EventType = $"{eventType.FullName}, {eventType.Assembly.GetName().Name}",
            Payload = JsonSerializer.Serialize(domainEvent, eventType, JsonOptions),
            OccurredOn = DateTime.SpecifyKind(domainEvent.OccurredOn, DateTimeKind.Utc),
            CreatedAt = createdAt,
            SourceModule = GetType().Name.Replace("DbContext", "")
        };
    }

    // Only after a successful save, so a failed one can be tried again with its events
    private static void ClearDomainEvents(PendingEvents pending)
    {
        foreach (var aggregate in pending.Aggregates)
            aggregate.ClearDomainEvents();
    }

    private void StopTracking(PendingEvents pending)
    {
        foreach (var message in pending.Messages)
            Entry(message).State = EntityState.Detached;
    }

    public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        await Database.BeginTransactionAsync(cancellationToken);
    }

    public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
    {
        await Database.CommitTransactionAsync(cancellationToken);
    }

    public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
    {
        await Database.RollbackTransactionAsync(cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Ignore domain events collection
        modelBuilder.Ignore<IDomainEvent>();

        // The table is created by outbox-init.sql, so no module's migrations include it
        modelBuilder.Entity<OutboxMessage>(message =>
        {
            message.ToTable("outbox_messages", "shared", table => table.ExcludeFromMigrations());
            message.HasKey(m => m.Id);
            message.Property(m => m.Id).HasColumnName("id").ValueGeneratedNever();
            message.Property(m => m.EventType).HasColumnName("event_type");
            message.Property(m => m.Payload).HasColumnName("payload").HasColumnType("jsonb");
            message.Property(m => m.OccurredOn).HasColumnName("occurred_on");
            message.Property(m => m.CreatedAt).HasColumnName("created_at");
            message.Property(m => m.ProcessedAt).HasColumnName("processed_at");
            message.Property(m => m.RetryCount).HasColumnName("retry_count");
            message.Property(m => m.NextAttemptAt).HasColumnName("next_attempt_at");
            message.Property(m => m.FailedAt).HasColumnName("failed_at");
            message.Property(m => m.LastError).HasColumnName("last_error");
            message.Property(m => m.SourceModule).HasColumnName("source_module");
        });

        // Global DateTime converter for PostgreSQL UTC requirements
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            var properties = entityType.GetProperties()
                .Where(p => p.ClrType == typeof(DateTime) || p.ClrType == typeof(DateTime?));

            foreach (var property in properties)
            {
                property.SetValueConverter(new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateTime, DateTime>(
                    v => v.Kind == DateTimeKind.Utc ? v : DateTime.SpecifyKind(v, DateTimeKind.Utc),
                    v => v.Kind == DateTimeKind.Utc ? v : DateTime.SpecifyKind(v, DateTimeKind.Utc)));
            }
        }
    }
}
