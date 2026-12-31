# Tests

All tests must pass before a merge: both pipelines run them on every pull request, and after a merge if the code differs from what the pull request tested. This page describes what exists. It holds no results, because those go out of date: see the latest pipeline run.

| Tests | Where | What they cover |
|---|---|---|
| Unit | `backend/tests/Unit` | Domain rules, value objects, handlers, validators |
| Integration | `backend/tests/Integration` | Events between modules, with a real PostgreSQL |
| API | `backend/tests/Api` | The whole API over HTTP, with a real PostgreSQL |
| Browser | `frontend/e2e` | The main things customers do, in Chromium, with the real API and database |

## Run them

```bash
cd backend && dotnet test                          # Needs Docker
cd frontend && npm run build && npm run test:e2e   # Needs Docker and the .NET SDK, see e2e/README.md
```

Integration and API tests start their own PostgreSQL containers. The API tests share one, in which every test gets its own copy of a ready database (`TestDatabases`).

## Where the important promises are tested

| Promise | Test |
|---|---|
| Customers can't see or change each other's data | `SecurityApiTests` |
| Every address needs signing in, except the health checks | `OperationsApiTests` |
| Budgets follow the spending, alert once and renew | `BudgetTrackingApiTests`, `EndToEndWorkflowTests`, `forms.spec.ts` |
| No event is lost or counted twice | `ReliableEventsApiTests` |
| Statements are read in the background, reviewed and imported once | `StatementUploadApiTests`, `import.spec.ts` |
| Totals and search cover every page | `TransactionListApiTests`, `ledger.spec.ts` |
| Outages and ended sessions are explained | `ledger.spec.ts` |
| Data can be downloaded and deleted completely | `SecurityApiTests`, `account.spec.ts` |
| The API reports when the database is down | `OperationsApiTests` |

## Not covered

Auth0 and OpenAI are always replaced by a stand-in. After changes to signing in or to statement import, try them on staging.

## Writing tests

- Events are handled in the background. Wait until the result is there, with a time limit, instead of a fixed delay.
- A new endpoint that needs no sign-in fails `OperationsApiTests` until you add it to the list there. Do that only on purpose.
