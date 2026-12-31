# Outbox Pattern & Analytics Rebuild - Implementation Summary

**Date:** 2026-02-09
**Status:** Implemented
**Scope:** Cross-cutting (SharedKernel, Infrastructure.Core, Spending, Analytics)

---

## Problem Statement

The Analytics module had several reliability problems:

1. **Seeded data bypassed events.** `DevelopmentDataSeeder` uses raw SQL, so domain events never fire. Analytics snapshots were pre-computed in the seeder and could diverge from real handler logic.

2. **No recovery from event handling failures.** Events were dispatched synchronously after `BaseDbContext.SaveChangesAsync()` committed. If the Analytics handler threw, the Spending transaction was already committed but analytics snapshots never updated. No retry, no logging, no rebuild mechanism.

3. **Statement import chain was fragile.** The chain is 3 levels deep (`StatementImportConfirmed -> Transaction.Create -> TransactionCreated -> Analytics`). A failure at any level after a prior DB commit left data permanently inconsistent.

---

## Solution Overview

Two complementary mechanisms were implemented:

1. **Outbox Pattern** — Domain events are written atomically alongside business data, then processed asynchronously by a background service with retry logic.
2. **Rebuild Command** — A `POST /api/analytics/rebuild` endpoint that recomputes all analytics snapshots from source transaction data.

---

## Architecture

### Event Flow (Before)

```
SaveChangesAsync()
    |-> base.SaveChanges() (commits business data)
    |-> IDomainEventDispatcher.DispatchAsync() (synchronous, inline)
         |-> Handler throws? Event lost forever.
```

### Event Flow (After)

```
SaveChangesAsync()
    |-> Collect domain events from aggregates as OutboxMessage rows
    |-> base.SaveChanges() (business data and events in one transaction: both or neither)
    |-> Clear events from aggregates

OutboxProcessor (BackgroundService, polls every 1s), one event at a time
    |-> SELECT ... LIMIT 1 FOR UPDATE SKIP LOCKED (the lock is held until the result is stored)
    |-> Deserialize event -> IDomainEventDispatcher.DispatchAsync() (all handlers run, even if one fails)
    |-> Conflict with another server: run the handlers again after a short random pause
    |-> Success: SET processed_at
    |-> Failure: wait 5s, 10s, 20s ... before the next try
    |-> After 10 failures: SET failed_at, log Critical, /health/events answers 503
    |-> Hourly: delete processed messages older than the retention period
```

An event can still run twice, for example when the server stops right after the handlers finish.
**Every handler must therefore be safe to repeat:** recalculate from the source data instead of adding
to a total, or store the `EventId` (or another unique key) with what it creates.

---

## Database Schema

```sql
CREATE SCHEMA IF NOT EXISTS shared;

CREATE TABLE shared.outbox_messages (
    id              UUID PRIMARY KEY,
    event_type      TEXT NOT NULL,           -- Assembly-qualified type name
    payload         JSONB NOT NULL,          -- JSON-serialized domain event
    occurred_on     TIMESTAMPTZ NOT NULL,    -- When the event originally occurred
    created_at      TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    processed_at    TIMESTAMPTZ NULL,        -- NULL = unprocessed
    retry_count     INTEGER NOT NULL DEFAULT 0,
    next_attempt_at TIMESTAMPTZ NULL,        -- Not tried again before this
    failed_at       TIMESTAMPTZ NULL,        -- Set when the processor gave up
    last_error      TEXT NULL,               -- Error from last failed attempt
    source_module   TEXT NOT NULL DEFAULT '' -- Module that generated the event
);

-- Partial index for efficient polling of unprocessed messages
CREATE INDEX ix_outbox_unprocessed ON shared.outbox_messages (created_at ASC)
    WHERE processed_at IS NULL;

-- Index for cleanup of old processed messages
CREATE INDEX ix_outbox_processed_cleanup ON shared.outbox_messages (processed_at)
    WHERE processed_at IS NOT NULL;
```

The table is created at startup by `OutboxTableInitializer.EnsureOutboxTableAsync()` (idempotent — safe to run every startup).

---

## Implementation Details

### New Files

| File | Purpose |
|------|---------|
| `Infrastructure.Core/Outbox/OutboxMessage.cs` | Outbox table row, mapped in `BaseDbContext` but left out of migrations |
| `Infrastructure.Core/Outbox/OutboxTableInitializer.cs` | Static method to create schema + table via raw Npgsql |
| `Infrastructure.Core/Outbox/OutboxProcessor.cs` | `BackgroundService` that polls, dispatches, retries, and cleans up |
| `SharedKernel/ITransactionReadService.cs` | Cross-module read contract + `TransactionReadModel` record |
| `Spending.Infrastructure/Services/TransactionReadService.cs` | Implementation that adds up transactions in the database |
| `Analytics.Application/Features/Commands/RebuildAnalytics/RebuildAnalyticsCommand.cs` | Command record with optional `UserId` |
| `Analytics.Application/Features/Commands/RebuildAnalytics/RebuildAnalyticsHandler.cs` | Recalculates all monthly snapshots from transaction data |

### Modified Files

| File | Change |
|------|--------|
| `Infrastructure.Core/Data/BaseDbContext.cs` | Writes events to outbox instead of dispatching inline; removed `IDomainEventDispatcher` dependency |
| `Infrastructure.Core/DependencyInjection.cs` | Accepts `IConfiguration`; registers `OutboxProcessorOptions` and `OutboxProcessor` hosted service |
| `SpendBear.Api/Program.cs` | Passes configuration to `AddInfrastructureCore()`; calls `OutboxTableInitializer` at startup; removed duplicate dispatcher registration |
| `SpendBear.Api/appsettings.json` | Added `"Outbox"` configuration section |
| 6 module DbContexts | Removed `IDomainEventDispatcher` constructor parameter |
| `Spending.Infrastructure/Extensions/ServiceCollectionExtensions.cs` | Registers `TransactionReadService` |
| `Analytics.Application/DependencyInjection.cs` | Registers `RebuildAnalyticsHandler` |
| `Analytics.Api/Controllers/AnalyticsController.cs` | Added `POST /api/analytics/rebuild` endpoint |

---

## Key Components

### Failed events

`/health/events` answers 503 when an event was given up on or is stuck. Point an uptime monitor at it.
It is separate from `/health/ready` because deployments depend on that one.

To run failed events again, fix the cause shown in `last_error`, then:

```bash
psql "$DATABASE_URL" -f scripts/replay-failed-events.sql
```

### Analytics

`MonthlySnapshotCalculator` works out monthly totals from the transactions, for one month after an event
or for all months on `POST /api/analytics/rebuild`. `AnalyticsReconciliationService` does it for every
user a minute after startup and then daily.

---

## Configuration

In `appsettings.json`:

```json
"Outbox": {
    "PollingIntervalMs": 1000,
    "BatchSize": 50,
    "MaxRetryCount": 10,
    "RetryBaseDelayMs": 5000
}
```

| Setting | Default | Description |
|---------|---------|-------------|
| `PollingIntervalMs` | 1000 | How often the processor checks for new messages (ms) |
| `BatchSize` | 50 | Maximum messages to process per polling cycle |
| `MaxRetryCount` | 10 | Attempts before giving up on an event (about 45 minutes) |
| `RetryBaseDelayMs` | 5000 | Wait after the first failure; doubles each time, up to an hour |

For tests, `PollingIntervalMs` is overridden to `200` for faster event processing.

---

## API Endpoint

### Rebuild Analytics

```
POST /api/analytics/rebuild
Authorization: Bearer <token>
```

Rebuilds analytics snapshots for the authenticated user from all their transactions.

**Response (200):**
```json
{ "message": "Analytics rebuilt successfully" }
```

**Response (400):** Returns error details if the rebuild fails.

**Response (401):** If no valid JWT is provided.

---

## Verification Checklist

1. **Build:** `dotnet build` — no compilation errors after DbContext constructor changes
2. **Startup:** Outbox table created in `shared` schema; `OutboxProcessor` logs startup message
3. **Event flow:** Create a transaction via `POST /api/spending/transactions`, then:
   - Row appears in `shared.outbox_messages` with `TransactionCreatedEvent` type
   - Within ~1s, `processed_at` is populated
   - `GET /api/analytics/summary/monthly` shows updated totals
4. **Rebuild:** `POST /api/analytics/rebuild` recomputes snapshots to match actual transactions
5. **Failure recovery:** If a handler fails, `retry_count` increments and the event is retried after a delay
6. **Existing tests:** `dotnet test` passes (unit tests mock `IUnitOfWork`, not `BaseDbContext`)

## References

- [Transactional Outbox Pattern](https://microservices.io/patterns/data/transactional-outbox.html)
- [Technical Architecture](./architecture.md)
- [Analytics Module Summary](./ANALYTICS_MODULE_SUMMARY.md)
