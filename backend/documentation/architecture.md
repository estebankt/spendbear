# Technical Architecture

SpendBear's API is a modular monolith: one program and one database, with six modules that keep to themselves. What each module does is in [MODULES.md](./MODULES.md).

```
Browser ──> Next.js on Vercel ──(Auth0 token)──> ASP.NET Core API on Azure
            app/api/backend/*                     │
                                                  ├─ Identity ───────── Auth0 (email, removing logins)
                                                  ├─ Spending
                                                  ├─ Budgets
                                                  ├─ Analytics
                                                  ├─ Notifications ──── SendGrid (optional, off today)
                                                  ├─ StatementImport ── OpenAI
                                                  │
                                                  └─ PostgreSQL on Neon: a schema per module, and the outbox
```

There is no cache, message broker or API gateway. The database is fast enough so far, and the outbox does the job of a broker inside one program.

## Principles

**Modules.** Each has four projects: `Domain`, `Application`, `Infrastructure`, `Api`. References only point inwards, towards `Domain`. Modules reach each other in two ways:

- *Events*, for reacting to something that happened. The listening module references the other's `Domain` project for the event types, and nothing else of it. One exception exists: `SpendingCategoryProvider` in StatementImport reads categories through Spending's repository. Don't add more.
- *Interfaces in the SharedKernel*, for asking something: `ITransactionReadService`, `ICategoryAccessService`, `IUserContactService`, `IUserDataStore`.

**Domain-Driven Design.** Rules live in the aggregates, such as `Budget` and `StatementUpload`, not in handlers. They are created with a static `Create` that returns a `Result`.

**CQRS without MediatR.** One folder per feature under `Application/Features`, with a command or query and its handler. Controllers call handlers directly.

**Results instead of exceptions.** Expected failures return `Result` with an `Error(Code, Message)`. Exceptions are for bugs and outages; `GlobalExceptionHandlerMiddleware` turns them into Problem Details.

## Events and the outbox

```
A transaction is saved
  └─ same database transaction: TransactionCreatedEvent in shared.outbox_messages
       └─ OutboxProcessor, about every second
            ├─ Budgets:   adds up the period again ──> BudgetWarningEvent, if a level was crossed
            │                                             └─ Notifications: stores the alert
            └─ Analytics: calculates the month again
```

The change and its event are saved together, so neither exists without the other. Failed events are tried again with growing pauses. An event can run more than once, so **every handler must be safe to repeat**: calculate from the source instead of adding to a total, or store the event's id with the result. Details: [OUTBOX_PATTERN_SUMMARY.md](./OUTBOX_PATTERN_SUMMARY.md).

Two changes at once are caught with PostgreSQL's `xmin` as row version: the second one reads again and repeats its work.

## Database

| Schema | Tables |
|---|---|
| `identity` | `Users` |
| `spending` | `Transactions`, `categories` |
| `budgets` | `Budgets` |
| `analytics` | `analytic_snapshots` |
| `notifications` | `Notifications`, `AlertPreferences` |
| `statement_import` | `StatementUploads`, `ParsedTransactions`, `ParsingProgress` |
| `shared` | `outbox_messages` |

- One `DbContext` and one migration history per module. No foreign keys between modules.
- The columns are in each module's `Configurations` folder, which is what counts.
- The pipeline applies migrations before it deploys. Only in development does the API apply them at startup.

New migration, from `backend/`:

```bash
dotnet ef migrations add <Name> --project src/Modules/<Module>/<Module>.Infrastructure \
  --startup-project src/Api/SpendBear.Api --context <Module>DbContext
```

Check that the files land next to the module's other migrations; otherwise add `--output-dir`.

## Security

- Auth0 signs in. The API checks the token's issuer and audience, and everything except the health checks needs one.
- The browser never sees the token: Next.js keeps it in an encrypted cookie and adds it to each request.
- Handlers get the user id from the token, never from the request, and every query filters by it. PostgreSQL's own row-level security isn't used.
- Limits per customer, in `RateLimiting.cs`.
- Secrets are environment variables: app settings in Azure, filled from the pipeline's variable groups.
- Logs contain ids, no names, emails or descriptions of transactions.

## Logging and monitoring

Serilog writes structured logs. Errors, also those in the browser, go to Azure Application Insights when it is configured. What to watch and what to do is in [OPERATIONS.md](./OPERATIONS.md).

## Hosting

The API runs on Azure Web Apps, the app on Vercel and the database on Neon. The Azure DevOps pipeline tests, migrates and deploys staging after every merge to `main`; production is started by hand. See [AZURE_DEPLOYMENT_GUIDE.md](./AZURE_DEPLOYMENT_GUIDE.md).

## Why

- **Why a modular monolith?** One thing to deploy and debug, for a small team. The borders between modules leave the way open to split one off.
- **Why no MediatR or AutoMapper?** You can follow a call from the controller to the database with "go to definition".
- **Why an outbox?** Without it, a crash between saving and publishing loses the event, and a budget stays wrong.
- **Why PostgreSQL?** Transactions, JSON columns, good support in .NET, and cheap to host on Neon.
