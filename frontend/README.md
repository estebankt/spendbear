# SpendBear Frontend

The web interface for SpendBear — a personal finance management application. Built with Next.js 16 (App Router), it provides transaction tracking, budget management, and spending analytics backed by the SpendBear .NET API.

---

## Tech Stack

| Layer | Technology |
|---|---|
| Framework | Next.js 16 (App Router) |
| Language | TypeScript (strict mode) |
| Styling | Tailwind CSS v4 |
| Server state | TanStack Query v5 |
| Forms | React Hook Form + Zod |
| Auth | Auth0 (`@auth0/nextjs-auth0` v4) |
| HTTP client | Axios |
| Toasts | Sonner |

---

## Local Development

### Prerequisites

- Node.js 22+
- A running instance of the [SpendBear backend API](../backend/README.md) (default: `http://localhost:5109`)
- Auth0 application credentials

### Setup

```bash
# Install dependencies
npm install

# Create local env file
cp .env.example .env.local
# Edit .env.local with your values (see Environment Variables below)

# Start the development server
npm run dev
```

The app runs at `http://localhost:3000`.

---

## Available Scripts

| Script | Command | Description |
|---|---|---|
| `dev` | `npm run dev` | Start the development server with hot reload |
| `build` | `npm run build` | Compile and bundle for production |
| `start` | `npm run start` | Run the production build locally |
| `lint` | `npm run lint` | Run ESLint |
| `type-check` | `npm run type-check` | Run `tsc --noEmit` without emitting files |

---

## Project Structure

```
src/
├── app/
│   ├── (dashboard)/          # Authenticated routes (layout enforces auth)
│   │   └── dashboard/
│   │       ├── page.tsx       # Dashboard overview
│   │       ├── transactions/  # Transaction list and management
│   │       ├── budgets/       # Budget list and management
│   │       ├── analytics/     # Spending analytics
│   │       └── settings/      # User settings
│   ├── (marketing)/           # Public marketing pages
│   │   └── home/
│   ├── api/
│   │   └── backend/           # Server-side proxy routes to the .NET API
│   │       ├── transactions/
│   │       ├── budgets/
│   │       ├── categories/
│   │       ├── analytics/
│   │       ├── notifications/
│   │       ├── identity/
│   │       └── statement-import/
│   └── layout.tsx             # Root layout
├── components/
│   ├── dashboard/             # Dashboard feature components
│   ├── marketing/             # Marketing page components
│   ├── providers/             # React context providers
│   └── ui/                    # Shared UI primitives (Button, Card, Logo)
└── lib/
    ├── api/
    │   ├── client.ts          # Axios instance with auth interceptor
    │   ├── endpoints.ts       # Typed API endpoint functions
    │   ├── schemas.ts         # Zod schemas for API responses
    │   ├── types.ts           # Shared API types
    │   ├── mappers.ts         # Response → domain model mappers
    │   └── server-proxy.ts    # Server-side request forwarding logic
    ├── hooks/                 # TanStack Query hooks (use-transactions, use-budgets, etc.)
    ├── providers/             # QueryProvider (TanStack Query client)
    ├── auth0.ts               # Auth0 client singleton
    ├── constants.ts           # App-wide constants
    ├── types.ts               # Shared domain types
    └── utils.ts               # Utility functions
```

**Key pattern:** components never call the backend directly. They use hooks from `lib/hooks/`, which call functions in `lib/api/endpoints.ts`, which go through the Next.js API routes in `app/api/backend/`. The API routes attach the Auth0 access token server-side before forwarding to the .NET backend.

---

## Environment Variables

Create a `.env.local` file at the root of the `frontend/` directory:

```bash
# Backend API base URL
NEXT_PUBLIC_API_URL=http://localhost:5109

# Auth0
AUTH0_SECRET='[generate with: openssl rand -hex 32]'
APP_BASE_URL='http://localhost:3000'
AUTH0_DOMAIN='[your-tenant].auth0.com'
AUTH0_CLIENT_ID='[your-client-id]'
AUTH0_CLIENT_SECRET='[your-client-secret]'
AUTH0_AUDIENCE='https://api.spendbear.com'
```

| Variable | Required | Description |
|---|---|---|
| `NEXT_PUBLIC_API_URL` | Yes | Base URL of the SpendBear backend API |
| `AUTH0_SECRET` | Yes | 32-byte random secret used to encrypt the session cookie |
| `APP_BASE_URL` | Yes | Base URL of this Next.js app (used for Auth0 callback URLs) |
| `AUTH0_DOMAIN` | Yes | Your Auth0 tenant domain (without `https://`) |
| `AUTH0_CLIENT_ID` | Yes | Auth0 application client ID |
| `AUTH0_CLIENT_SECRET` | Yes | Auth0 application client secret |
| `AUTH0_AUDIENCE` | Yes | Auth0 API identifier (used to request an access token for the backend) |

---

## CI/CD

The pipeline is defined in `azure-pipelines.yml` and runs in Azure DevOps (`spendbear` org). It triggers on changes to `frontend/**`.

| Stage | Trigger | What it does |
|---|---|---|
| Build & Validate | Every push and PR | Lint, type-check, `next build` |
| Deploy Staging | Auto on `main` merge | Vercel CLI preview deployment, served at `https://spendbear-staging.vercel.app` |
| Deploy Production | Manual (`deployTarget=production`) | Vercel CLI `--prod` deployment + smoke test |

Deployments use the Vercel CLI rather than Vercel's GitHub integration (GitHub auto-deploy is disabled). The production URL is `https://spendbear.vercel.app`.

---

## Related

- [Backend README](../backend/README.md) — API endpoints, architecture, local backend setup
- [Backend documentation](../backend/documentation/) — full API reference, architecture doc, module summaries
