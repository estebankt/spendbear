# Status

What is ready, what is missing and what comes later. The state of every single requirement is in the [PRD](./PRD.md) and the [frontend's PRD](../../frontend/PRD.md). Test results and numbers of tests aren't kept here, because the pipeline shows them.

Update this page in the pull request that changes it.

## Ready

- **Accounts**: signing in with Auth0, name, downloading everything, deleting the account and its login
- **Transactions**: adding, changing, deleting, notes, search, filters, CSV
- **Categories**: built-in ones, and up to 50 of the customer's own with icon and color
- **Budgets**: daily, weekly, monthly and yearly, renewing by themselves, up to five alert levels, pausing
- **Alerts** in the app, with a choice of which ones
- **Analytics** for any dates, compared with an earlier period
- **Statement import** from PDF, with progress and a review
- **Operations**: health checks, error tracking, limits per customer, restoring a backup

## Before launch

- [ ] Auth0: allow the API to remove logins ([how](./OPERATIONS.md#removing-logins-from-auth0))
- [ ] Auth0: look at the red icon on the staging login page. Probably Google login uses Auth0's shared test keys, and needs our own from the Google Cloud console
- [ ] Privacy policy and terms: approve the text, and add which country's law applies
- [ ] On staging: import a real statement, change a password, delete an account. The tests replace Auth0 and OpenAI

## Later

| What | Note |
|---|---|
| Alerts by email | The code exists and starts working with `SendGrid:ApiKey` and a sender address |
| More currencies | Needs exchange rates, and a choice of which rate counts for budgets |
| Spanish | Planned in [MULTI_LANGUAGE.md](./MULTI_LANGUAGE.md) |
| Receipt photos | Needs file storage |
| Monthly report as PDF or email | After alerts by email |
| Push notifications | |

## Ideas

Not decided, and in no order: recurring transactions, reminders for bills, savings goals, splitting expenses, carrying over what is left of a budget, budget templates, shared budgets, warnings about unusual spending, forecasts, CSV and OFX import, comparing with friends, versions in the API's paths, an iOS app.
