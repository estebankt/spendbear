# Modules

What each module is responsible for, and the rules that aren't obvious from one file. Endpoints are in [api.md](./api.md), the overall design in [architecture.md](./architecture.md).

## Identity

The customer's profile. Auth0 does everything about passwords and signing in.

- The profile is created on the first sign-in. The email is read from Auth0, never taken from the request.
- `UserResolutionMiddleware` turns the Auth0 id in the token into our own user id for the other modules.
- Deleting or downloading an account asks every module through `IUserDataStore`. **A new module that stores something about customers must implement it**, or its data is left behind.
- Deleting removes the data first and the Auth0 login last. If Auth0 fails, the customer can ask again.

## Spending

Transactions and categories. The only source of truth about money: budgets and analytics can always be calculated again from here.

- `Money` keeps an amount with its currency. The database stores whole cents.
- Built-in categories can't be changed. Customers can add up to 50, with an icon and a color from the app's set.
- Customers who had their own "Salary" before it became built-in only see their own. The statement import never picks the built-in one, because its rows are spending.
- Deleting a category needs another one to move its transactions to. `CategoryDeletedEvent` lets budgets and unconfirmed statement rows follow.
- `ITransactionReadService` (totals for other modules) and `ICategoryAccessService` (may this customer use this category?) are the ways in for other modules.

Events: `TransactionCreatedEvent`, `TransactionUpdatedEvent`, `TransactionDeletedEvent`, `CategoryDeletedEvent`. Listens to: `StatementImportConfirmedEvent`.

## Budgets

A limit for a day, week, month or year, for one category or for all spending.

- Each period is a row of its own. When it ends, the budget renews: a new row for the next period, and the old one stays as history. Rows of one budget share a `SeriesId`.
- Later periods are counted from the first start date (`AnchorDate`). A budget that starts on the 31st returns to the 31st after a short month.
- A budget that starts in the past gets its periods up to today when it is saved. The maintenance service, once a minute, adds later ones.
- Deleting any period stops the budget. Other periods that are over stay as history. Editing a period that is over changes only that one.
- Spending is never added up step by step. Every event makes the budget ask Spending for the total of its period, so repeating an event changes nothing.
- Up to five alert levels. Each is reported once per period (`AlertedLevel`). Jumping over several levels at once gives one alert.
- Going over the limit is reported separately, also once per period.
- A paused budget still counts and renews, but sends no alerts and is left out of the totals in the app.
- Only expenses in the budget's own currency count.

Events: `BudgetWarningEvent`, `BudgetExceededEvent`, `BudgetCreatedEvent`, `BudgetUpdatedEvent`. Listens to: the transaction events and `CategoryDeletedEvent`.

## Notifications

Budget alerts in the app, and by email once that is set up.

- Without `SendGrid:ApiKey` no email is sent, and alerts are only shown in the app. That is the case today.
- Customers choose which alerts they want. An alert that is turned off isn't stored either.
- The event's id is stored with the alert, so an event that runs twice gives one alert.
- An alert whose email failed still shows in the app.

Listens to: `BudgetWarningEvent`, `BudgetExceededEvent`.

## Analytics

Totals for the dashboard and the analytics page.

- Months are stored ready-made (`analytic_snapshots`), and calculated again from the transactions after each change.
- Any other range is added up from the transactions when asked.
- A range is compared with an earlier one: December 1 to 10 with November 1 to 10, a year so far with the same days of the year before, whole months with as many months before, and anything else with the same number of days right before it (`ComparisonPeriod`).
- `AnalyticsReconciliationService` calculates every customer's months again a minute after startup and then daily, so a mistake doesn't stay.

Listens to: the transaction events.

## Statement import

Reads a PDF bank statement with AI and lets the customer check the rows before they become transactions.

1. The upload takes the text out of the PDF (PdfPig) and saves it. The PDF itself is never stored.
2. `StatementParsingWorker` sends the text to OpenAI in the background. It picks out purchases, fees, taxes and interest, but no payments or refunds. The answer arrives bit by bit, and what has been read so far is kept in `ParsingProgress` for the progress bar.
3. The customer reviews: correct a row, leave it out, see possible duplicates.
4. Confirming raises `StatementImportConfirmedEvent`, and Spending creates the transactions. Doing it twice creates nothing twice.

- The model is a setting, `OpenAI:Model`. The key is `OpenAI:ApiKey`.
- Rows that aren't usable, such as totals and balances, are left out and counted in `leftOutRows`.
- Scans and photos can't be read, because they contain no text.
- A server that stops halfway doesn't lose the import: another one picks it up when its reservation runs out.

Events: `StatementImportConfirmedEvent`. Listens to: `CategoryDeletedEvent`.
