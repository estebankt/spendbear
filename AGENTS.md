# SpendBear — Agent Context

This file provides monorepo-level context for AI coding agents. For deeper context, read the subproject files listed at the bottom.

---

## What This Repo Is

SpendBear is a personal finance management system. It is a monorepo containing:

- `backend/` — a .NET 10 modular monolith REST API (DDD, CQRS, outbox pattern)
- `frontend/` — a Next.js 16 web application (App Router, TanStack Query, Auth0)

Each subdirectory is independently deployable with its own CI/CD pipeline.

---

## Monorepo Navigation

```
SpendBear/
├── backend/
│   ├── src/
│   │   ├── Modules/          # Six bounded contexts (Identity, Spending, Budgets,
│   │   │                     #   Analytics, Notifications, StatementImport)
│   │   ├── Shared/           # SharedKernel, Infrastructure.Core
│   │   └── Api/              # SpendBear.Api — composition root
│   ├── tests/
│   ├── documentation/        # Architecture, API ref, deployment guide, module docs
│   ├── azure-pipelines.yml
│   ├── CLAUDE.md             # Detailed backend agent context
│   └── README.md
├── frontend/
│   ├── src/
│   │   ├── app/              # Next.js App Router pages and API routes
│   │   ├── components/       # UI components
│   │   └── lib/              # API client, hooks, types, utilities
│   ├── azure-pipelines.yml
│   ├── CLAUDE.md             # Detailed frontend agent context
│   └── README.md
├── AGENTS.md                 # This file
└── README.md
```

Path conventions:
- Backend source lives under `backend/src/`; tests under `backend/tests/`
- Frontend source lives entirely under `frontend/src/`
- Never mix backend and frontend source; they share no runtime code

---

## Backend Hard Constraints

These are non-negotiable. Do not introduce patterns that violate them.

- **No MediatR** — handlers are registered directly with the DI container and invoked explicitly. No pipeline magic.
- **No AutoMapper** — use explicit mapping methods or simple static mappers.
- **No direct cross-module references** — modules may not reference each other's projects. Cross-module communication happens via domain events (reference only the other module's `Domain`, for the event types) or interfaces in the SharedKernel.
- **Result\<T\> over exceptions** — expected failures (validation, not-found, business rule violations) return `Result<T>`. Exceptions are reserved for invariant violations and unexpected infrastructure failures.
- **Layer order: Domain → Application → Infrastructure → Api** — no upward references. Domain has no dependencies on outer layers.
- **Outbox pattern for event delivery** — domain events are written atomically to `shared.outbox_messages` within the same transaction as the state change. A background processor dispatches them asynchronously.
- **Migration bundles** — EF Core migrations are compiled at build time and executed as a dedicated pipeline stage. Migrations never run on app startup in non-development environments.

---

## Frontend Hard Constraints

- **App Router only** — no Pages Router. All routing uses `src/app/`.
- **TanStack Query for all server state** — do not manage server data in `useState` or Zustand. All API calls go through hooks in `src/lib/hooks/`.
- **Zod for all validation** — form schemas and API response parsing use Zod. Do not use `any` to skip validation.
- **Never fetch directly in components** — components call hooks; hooks call the API client in `src/lib/api/`. Components have no direct knowledge of endpoints or HTTP.
- **Server-proxy pattern** — the browser never calls the backend directly. Next.js API routes in `src/app/api/backend/` act as a server-side proxy, attach the Auth0 access token, and forward requests to the backend API.
- **No Shadcn/ui installed** — the project uses Tailwind CSS v4 with custom components in `src/components/ui/`. Do not add Shadcn.

---

## Testing

**Backend:**
- Unit tests cover domain invariants, value objects, and application handlers
- Integration tests use TestContainers (real PostgreSQL) via `WebApplicationFactory` — no mocks for database interactions
- Run with `dotnet test` from `backend/`

**Frontend:**
- Browser tests in `frontend/e2e/` (Playwright) use the built app with the real API and a PostgreSQL container; Auth0 and OpenAI are replaced by a stand-in
- Run with `npm run build && npm run test:e2e` from `frontend/`. See `frontend/e2e/README.md`
- There are no component or unit tests

---

## CI/CD

Both pipelines in Azure DevOps (`spendbear` org, `SpendBear` project) are path-scoped:

- `backend/**` changes trigger `backend/azure-pipelines.yml`
- `frontend/**` changes trigger `frontend/azure-pipelines.yml`

**`deployTarget` parameter** controls promotion:
- `staging` (default) — auto on `main` merge
- `production` — manual trigger only; requires explicit parameter
- `none` — build/validate only, no deployment

**Frontend Vercel deployments:**
- Vercel CLI must run from the **repo root**, not from `workingDirectory: frontend` — Vercel reads the `projectJson` root directory setting (`frontend/`), and running from inside it doubles the path.
- Every staging deploy is aliased to `https://spendbear-staging.vercel.app`. Auth0 login only works there, not on the per-deploy URLs, because `APP_BASE_URL` for Vercel Preview is that address.
- Vercel Authentication (Deployment Protection) is enabled on preview URLs — curl smoke tests against staging URLs will fail with 401. Smoke tests only run against the production URL (`spendbear.vercel.app`).

---

## Detailed Context

| File | Contents |
|---|---|
| `backend/CLAUDE.md` | Backend structure, rules and commands |
| `frontend/CLAUDE.md` | Frontend data flow, rules and commands |
| `DESIGN.md` | Look, wording and animation of the app |
| `backend/documentation/OPERATIONS.md` | Health checks, alerts, undoing a release, restoring the database |
| `backend/documentation/` | Architecture, modules, API reference, requirements and status, tests, Azure deployment guide, outbox pattern |
