# SpendBear Backend

ASP.NET Core Web API on .NET 10, with controllers. A modular monolith with DDD, CQRS and events through an outbox. PostgreSQL is the only infrastructure: there is no Redis, Kafka or Prometheus, so don't add code that expects them.

## Read first

| | |
|---|---|
| [MODULES.md](./documentation/MODULES.md) | What each module does, and its rules |
| [architecture.md](./documentation/architecture.md) | How modules talk to each other, database, security |
| [api.md](./documentation/api.md) | Endpoints |
| [OUTBOX_PATTERN_SUMMARY.md](./documentation/OUTBOX_PATTERN_SUMMARY.md) | Events, retries, failed events |
| [PROJECT_STATUS.md](./documentation/PROJECT_STATUS.md), [PRD.md](./documentation/PRD.md) | What is ready, missing and planned |
| [TEST_STATUS.md](./documentation/TEST_STATUS.md) | What is tested where |
| [OPERATIONS.md](./documentation/OPERATIONS.md) | Alerts, undoing a release, restoring |

## Structure

```
src/
├── Modules/{Identity,Spending,Budgets,Analytics,Notifications,StatementImport}/
│   ├── *.Domain           Aggregates, events, repository interfaces
│   ├── *.Application      Features/{Feature}/: command or query, handler, validator
│   ├── *.Infrastructure   DbContext, configurations, migrations, repositories
│   └── *.Api              Controllers
├── Shared/                SharedKernel, Infrastructure.Core (outbox, BaseDbContext)
└── Api/SpendBear.Api      Program.cs, middleware, development data
tests/{Unit,Integration,Api}
```

## Rules

- **No MediatR, no AutoMapper.** Controllers call handlers directly, and mapping is written out.
- **Rules live in the aggregate.** It is created with a static `Create`, and changed through methods that return `Result`.
- **`Result<T>` for expected failures**, exceptions only for bugs and outages.
- **Modules talk through events or SharedKernel interfaces.** Never use another module's `Application` or `Infrastructure`.
- **Event handlers must be safe to repeat.** Calculate from the source instead of adding to a total, or store the event's id.
- **Take the user id from the token**, and filter every query by it.
- **A module that stores something about customers implements `IUserDataStore`**, so downloading and deleting an account stay complete.
- **Money** is a decimal in the API and whole cents in Spending's tables.
- **Dates** are the customer's calendar dates marked as UTC. "Today" can be a day ahead of UTC.
- **No personal data in logs**: ids only.
- **A new endpoint** needs `[Authorize]`, API tests and a line in `api.md`.

## Commands

```bash
docker compose up -d postgres                     # Database for development
dotnet run --project src/Api/SpendBear.Api        # Applies migrations and adds sample data
dotnet test                                       # Needs Docker
```

New migration (the module's other migrations show the right `--output-dir`):

```bash
dotnet ef migrations add <Name> --project src/Modules/<Module>/<Module>.Infrastructure \
  --startup-project src/Api/SpendBear.Api --context <Module>DbContext --output-dir <folder>
```

Outside development the pipeline applies migrations, before it deploys. The old version still runs at that moment, so a migration must not break it.

In development, requests without a token run as the seeded test user (`DevelopmentAuthMiddleware`).
