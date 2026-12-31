# SpendBear Frontend

Next.js 16 (App Router) and React 19 with the React compiler, in TypeScript's strict mode. Setup, environment variables and folders are in the [README](./README.md). What is ready and missing is in the [PRD](./PRD.md).

**Look and wording: [DESIGN.md](../DESIGN.md).** Read it before you change anything visible.

| Job | Package |
|---|---|
| Styling | Tailwind CSS v4, with own components in `src/components/ui`. No Shadcn |
| Data from the API | TanStack Query |
| Forms | React Hook Form with Zod |
| Signing in | `@auth0/nextjs-auth0` v4 |
| Requests | Axios in the browser, `fetch` on the server |
| Animation | `motion` |
| Dates | `react-day-picker` for the calendar, `src/lib/dates.ts` for everything else |
| Charts | Own components, no chart library |
| Messages | Sonner |

## How data flows

```
component → hook (lib/hooks) → endpoints.ts → /api/backend/* (Next.js route) → .NET API
```

- Components never fetch. They use a hook.
- The browser never sees the access token. The routes in `src/app/api/backend` add it with `proxyToBackend`.
- **A new endpoint** needs: a route, a function in `endpoints.ts`, types in `responses.ts` (answers) or `types.ts` (requests), and a hook. The API's endpoints are in [api.md](../backend/documentation/api.md).
- The API sends enums as names, such as `"Expense"`.
- After changing transactions call `refreshMoney`. The API updates budgets, totals and alerts a moment later, so it asks again after 2 and 6 seconds.
- Show failures with `apiErrorMessage`, and a failed load with `LoadError`. "No data" and "could not load" must never look the same.

## Rules

- **Colors only from the tokens** in `globals.css`, so that light and dark both work. A state is never shown by color alone.
- **One primary button per view.**
- **Mount dialogs only while they are open**, inside `AnimatePresence`. Then a form starts empty by itself, without `reset`.
- **Animations** use `motion/react-m` and the timing from `MotionProvider`. They are off for people who prefer reduced motion.
- **Dates** are calendar dates. Use the helpers in `lib/dates.ts` instead of `new Date(string)`, which can move them by a day.
- **Filters and dates live in the address** (`useUrlParams`), so that reloading and going back work.
- **Phones first**, from 320 px.
- Every field has a label, and every icon button a name.

## Commands

```bash
npm run dev
npm run type-check && npm run lint
npm run build && npm run test:e2e     # Needs Docker and the .NET SDK, see e2e/README.md
```

There are no unit tests. Add a browser test in `e2e/` for whatever a customer would notice if it broke.
