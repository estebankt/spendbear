# SpendBear

A personal finance management application built as a production-grade monorepo. SpendBear lets users track transactions, manage budgets, and analyse spending patterns through a web interface backed by a modular .NET API.

---

## Repository Structure

```
SpendBear/
├── backend/        .NET 10 Web API (modular monolith, DDD, CQRS)
├── frontend/       Next.js 16 web application
└── azure-pipelines.yml  (per-subdirectory pipelines in each subdir)
```

Each subdirectory is an independent deployable with its own pipeline, dependencies, and documentation.

---

## Tech Stack

| Concern | Backend | Frontend |
|---|---|---|
| Language | C# / .NET 10 | TypeScript |
| Framework | ASP.NET Core Web API | Next.js 16 (App Router) |
| Database | PostgreSQL 16 (Neon) | — |
| ORM / Data | Entity Framework Core 10 | — |
| Auth | Auth0 (JWT Bearer) | Auth0 (`@auth0/nextjs-auth0`) |
| Styling | — | Tailwind CSS v4 |
| State / Data | — | TanStack Query v5 |
| Forms | — | React Hook Form + Zod |
| API Docs | Scalar / OpenAPI 3 | — |
| Logging | Serilog (structured JSON) | — |
| Containerisation | Docker + Docker Compose | — |
| Hosting | Azure Web App + ACR | Vercel |
| CI/CD | Azure DevOps Pipelines | Azure DevOps Pipelines |

---

## Local Development

### Backend

**Prerequisites:** .NET 10 SDK, Docker, Docker Compose

```bash
cd backend

# Start PostgreSQL and pgAdmin
docker compose up -d postgres pgadmin

# Run the API (auto-applies migrations and seeds dev data)
dotnet run --project src/Api/SpendBear.Api/SpendBear.Api.csproj
```

| Service | URL |
|---|---|
| API | `http://localhost:5109` |
| Scalar docs | `http://localhost:5109/scalar` |
| pgAdmin | `http://localhost:5050` |

Auth0 validation is bypassed in development. All requests run as the seeded test user.

### Frontend

**Prerequisites:** Node.js 22+

```bash
cd frontend

# Install dependencies
npm install

# Create .env.local with the variables listed in frontend/README.md

# Start development server
npm run dev
```

App runs at `http://localhost:3000`. See [frontend/README.md](./frontend/README.md) for environment variable details.

---

## CI/CD

Both pipelines live in Azure DevOps (`spendbear` org, `SpendBear` project). Triggers are path-scoped so a change in `backend/` only runs the backend pipeline and vice versa.

After a merge the tests are skipped if the pull request passed them with exactly the same code (`ci/already-tested.sh`). That needs a branch that is up to date with `main`, and a merge commit rather than a squash or rebase. Otherwise they run again. Manual runs always run them. Changes to only documentation start no pipeline.

### Backend Pipeline (`backend/azure-pipelines.yml`)

| Stage | Trigger | Description |
|---|---|---|
| Build & Test | Every PR and merge | Compile, unit, integration and API tests. After a merge also the package and migration bundles |
| Migrate Staging | After build on `main` | Run EF Core migration bundles against the staging DB |
| Deploy Staging | Auto on `main` merge | Deploy container to Azure Web App (staging slot) + smoke test |
| Migrate Production | Manual (`deployTarget=production`) | Run the same bundles against the production DB |
| Deploy Production | Manual (`deployTarget=production`) | Promote to production slot + smoke test |

### Frontend Pipeline (`frontend/azure-pipelines.yml`)

| Stage | Trigger | Description |
|---|---|---|
| Build & Validate | Every PR and merge | Lint, `tsc --noEmit`, `next build`, browser tests |
| Deploy Staging | Auto on `main` merge | Vercel CLI preview deployment, served at `https://spendbear-staging.vercel.app` |
| Deploy Production | Manual (`deployTarget=production`) | Vercel CLI `--prod` deployment + smoke test |

Production frontend is live at `https://spendbear.vercel.app`.

---

## Documentation

| Document | Description |
|---|---|
| [backend/README.md](./backend/README.md) | Architecture decisions, tech stack, getting started, full docs index |
| [frontend/README.md](./frontend/README.md) | Frontend setup, project structure, environment variables, scripts |
| [backend/CLAUDE.md](./backend/CLAUDE.md) | AI agent context for backend development |
| [frontend/CLAUDE.md](./frontend/CLAUDE.md) | AI agent context for frontend development |
| [backend/documentation/](./backend/documentation/) | Architecture, modules, API reference, requirements, status, deployment and operations |
