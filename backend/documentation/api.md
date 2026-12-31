# API Reference

What the API really offers. The exact, generated description is at `http://localhost:5109/scalar` and `/openapi/v1.json` while the API runs in development. If the two differ, that one is right and this page needs a fix.

## Basics

| | |
|---|---|
| Address | `http://localhost:5109` in development. There is no version in the paths |
| Sign-in | `Authorization: Bearer <Auth0 access token>` on everything except the health checks. In development without a token, requests run as the seeded test user |
| Format | JSON, without a wrapper around the data. The two exceptions are the CSV download and the PDF upload |
| Enums | Names, such as `"Expense"`. Numbers are accepted too |
| Money | Decimal amounts, such as `45.99`, with a 3-letter currency. The app only uses `USD` |
| Dates | Calendar dates marked as UTC: `2026-12-31T00:00:00Z`. Analytics takes plain days: `2026-12-31` |

Customers only ever reach their own data. Another customer's id gives an error: 403 for notifications, 400 elsewhere.

### Errors

```json
{ "code": "Budget.NotFound", "message": "Budget not found." }
```

`message` can be shown to the customer. Requests that ASP.NET itself rejects, such as an unreadable date, and unexpected errors answer with Problem Details (`application/problem+json`) instead.

| Status | Meaning |
|---|---|
| 400 | Not valid. **Spending, budgets and statement import also use this when the id doesn't exist** |
| 401 | Not signed in, or the token expired |
| 403 | Another customer's notification |
| 404 | No profile yet (register first), or no such notification |
| 429 | Too many requests. `Retry-After` says how many seconds to wait |
| 503 | Something the API needs is down |

### Limits

Per customer: 300 requests a minute (`RateLimits:RequestsPerMinute`), and 10 statement uploads and retries an hour (`RateLimits:StatementUploadsPerHour`).

### Delay after a change

Budgets, monthly totals and alerts follow a changed transaction through events, usually within a second or two. Reading them right after the change can still give the old numbers.

---

## Identity

| Method and path | What it does | Answer |
|---|---|---|
| `POST /api/identity/register` | Creates the profile on the first sign-in. Body: `firstName`, `lastName`. The email comes from Auth0 | 200 `{ "userId" }` |
| `GET /api/identity/me` | The profile | 200 `{ id, email, firstName, lastName }`, 404 before registering |
| `PUT /api/identity/me` | Changes `firstName` and `lastName` | 200 |
| `GET /api/identity/me/export` | Everything stored about the customer | 200 JSON |
| `DELETE /api/identity/me` | Deletes the customer's data, then the login at Auth0. Can't be undone | 204. 503 `User.LoginNotRemoved` when the data is gone but the login isn't: ask again. 503 `User.DeletionUnavailable` when removing logins isn't set up: nothing was deleted |

Removing the login needs setup, see [OPERATIONS.md](./OPERATIONS.md#removing-logins-from-auth0).

## Transactions

| Method and path | What it does | Answer |
|---|---|---|
| `GET /api/spending/transactions` | One page, newest first | 200 |
| `GET /api/spending/transactions/export` | All matches as CSV. Same filters, no paging | 200 `text/csv` |
| `POST /api/spending/transactions` | Creates one | 201, the transaction |
| `PUT /api/spending/transactions/{id}` | Replaces it. Same body as creating | 200, the transaction |
| `DELETE /api/spending/transactions/{id}` | Deletes it | 204 |

Filters: `startDate`, `endDate`, `categoryId`, `type` (`Expense` or `Income`), `search` in descriptions and notes (up to 200 characters). Paging: `pageNumber` (1), `pageSize` (50, at most 100).

```json
// POST /api/spending/transactions
{
  "amount": 45.99,
  "currency": "USD",
  "date": "2026-12-31T00:00:00Z",
  "description": "Lunch",
  "categoryId": "5f0c…",
  "type": "Expense",
  "notes": "With the team"
}
```

`notes` is optional, up to 1000 characters. The date can't be in the future.

```json
// GET /api/spending/transactions
{
  "items": [{ "id": "…", "amount": 45.99, "currency": "USD", "date": "…", "description": "Lunch",
              "categoryId": "…", "type": "Expense", "notes": "With the team" }],
  "totalCount": 120, "pageNumber": 1, "pageSize": 50, "totalPages": 3,
  "hasPreviousPage": false, "hasNextPage": true,
  "totalIncome": 3000.00, "totalExpense": 1250.40, "otherCurrencies": 0
}
```

The totals cover every page of the filter. `otherCurrencies` counts the transactions they leave out because they aren't in US dollars.

## Categories

| Method and path | What it does | Answer |
|---|---|---|
| `GET /api/spending/categories` | The built-in ones, then the customer's own | 200, a list |
| `POST /api/spending/categories` | Creates one. Body: `name`, and optional `description`, `icon`, `color` | 201, the category |
| `PUT /api/spending/categories/{id}` | Changes one of the customer's own. Same body | 200, the category |
| `DELETE /api/spending/categories/{id}?moveTo={id}` | Deletes one of the customer's own and moves its transactions, budgets and unconfirmed statement rows to `moveTo`, which is required | 204 |

```json
{ "id": "…", "name": "Climbing", "description": null, "isSystemCategory": false, "icon": "fitness_center", "color": "olive" }
```

- At most 50 of the customer's own. Names are unique without regard to capitals, also against the built-in ones. A built-in category added later stays hidden from customers who already have one of that name.
- `color`: `clay`, `steel`, `olive`, `mauve`, `teal`, `green` or `gray`. `icon`: the name of an icon that the app has.

## Budgets

| Method and path | What it does | Answer |
|---|---|---|
| `GET /api/budgets` | All periods. Filters: `activeOnly`, `categoryId`, `date` (budgets that cover this day). Or `from` and `to` (days, both included): every period that shares a day with them | 200, a list |
| `POST /api/budgets` | Creates one, with every period up to today if it starts in the past | 201, the first period |
| `PUT /api/budgets/{id}` | Changes it. Same body without `currency` | 200, the budget |
| `PUT /api/budgets/{id}/paused` | Body: `{ "isPaused": true }` | 200, the budget |
| `DELETE /api/budgets/{id}` | Deletes this period and stops the budget. Its other periods that are over stay | 204 |

```json
// POST /api/budgets
{
  "name": "Groceries",
  "amount": 500,
  "currency": "USD",
  "period": "Monthly",
  "startDate": "2026-12-01T00:00:00Z",
  "categoryId": "5f0c…",
  "alertLevels": [50, 75, 90]
}
```

- `period`: `Daily`, `Weekly`, `Monthly` or `Yearly`. There are no custom periods.
- `categoryId`: `null` counts all spending.
- `alertLevels`: one to five percentages. Without them, `warningThreshold` (80) is the only level.

- `amount`: at most 999,999,999.99, like a transaction's.

The answer adds `id`, `seriesId` (shared by every period of a budget), `hasEnded`, `endDate`, `currentSpent`, `remainingAmount`, `percentageUsed`, `warningThreshold` (the highest level), `isPaused`, `isExceeded` and `warningTriggered`.

## Analytics

| Method and path | What it does |
|---|---|
| `GET /api/analytics/summary?from=2026-12-01&to=2026-12-31` | Totals between two days, both included, up to ten years |
| `GET /api/analytics/summary/monthly?year=2026&month=12` | Totals of one month. All zero without data |
| `POST /api/analytics/rebuild` | Calculates the customer's monthly totals again. Also happens daily by itself |

```json
// GET /api/analytics/summary
{
  "current":  { "from": "2026-12-01", "to": "2026-12-31", "totalIncome": 3000, "totalExpense": 1250.4,
                "spendingByCategory": { "5f0c…": 420.1 } },
  "previous": { "from": "2026-11-01", "to": "2026-11-30", "…": "same fields" },
  "dailySpending": [{ "date": "2026-12-03", "amount": 45.99 }]
}
```

`dailySpending` leaves out days without spending. The monthly answer has `periodStart`, `periodEnd`, `totalIncome`, `totalExpense`, `netBalance`, `spendingByCategory` and `incomeByCategory`.

## Notifications

| Method and path | What it does | Answer |
|---|---|---|
| `GET /api/notifications` | One page, with the same paging fields as transactions. Filters: `status`, `type`, `unreadOnly` | 200 |
| `PUT /api/notifications/{id}/read` | Marks it as read | 204 |
| `PUT /api/notifications/read` | Marks all as read | 204 |
| `GET /api/notifications/preferences` | Which alerts the customer wants. Everything is on at first | 200 |
| `PUT /api/notifications/preferences` | Body: `nearLimit`, `overLimit`, `defaultWarningPercent` (1 to 100) | 200 |

`type`: `BudgetWarning` or `BudgetExceeded`. `status`: `Pending`, `Sent`, `Failed` (the email, it still shows in the app) or `Read`.

## Statement import

| Method and path | What it does | Answer |
|---|---|---|
| `POST /api/statement-import/upload` | `multipart/form-data` with the PDF in `file`, up to 10 MB. Reading happens in the background | 201, the import |
| `GET /api/statement-import` | All imports | 200, a list |
| `GET /api/statement-import/{id}` | One import with its rows. Ask every few seconds while `status` is `Parsing` | 200 |
| `PUT /api/statement-import/{id}/transactions` | Corrects rows before confirming | 200, the import |
| `POST /api/statement-import/{id}/confirm` | Creates the transactions | 204 |
| `POST /api/statement-import/{id}/cancel` | Drops the import and its rows | 204 |
| `POST /api/statement-import/{id}/retry` | Reads it again after a failure, when `canRetry` is true | 200, the import |

```json
// GET /api/statement-import/{id} while the AI reads
{ "id": "…", "originalFileName": "december.pdf", "status": "Parsing",
  "progress": { "transactionsFound": 18, "percent": 60 }, "parsedTransactions": [] }
```

```json
// PUT /api/statement-import/{id}/transactions. Leave out what stays the same
{ "updates": [{ "parsedTransactionId": "…", "newCategoryId": "…", "amount": 12.5, "isIncluded": false }] }
```

- `status`: `Uploading`, `Parsing`, `PendingReview`, `Confirmed`, `Failed` or `Cancelled`.
- `percent` is an estimate: how far into the statement the latest transaction is.
- Rows can have `needsCheck` and `possibleDuplicate`, the transaction that they look like.

## Health and errors

| Method and path | What it does |
|---|---|
| `GET /health` | The API runs |
| `GET /health/ready` | The database answers too. Deployments wait for this |
| `GET /health/events` | 503 when an event failed for good or is stuck |
| `POST /api/client-errors` | The app reports errors in the browser here. Needs sign-in |
