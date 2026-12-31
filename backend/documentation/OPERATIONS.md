# Operations

What to watch, and what to do when something breaks.

## Health addresses

| Address | Answers 503 when | Used by |
|---|---|---|
| `/health` | Never, as long as the process runs | Whoever only wants to know that |
| `/health/ready` | The database can't be reached | Deployments, uptime monitor |
| `/health/events` | An event was given up on, or is stuck | Uptime monitor |

A deployment fails when `/health/ready` doesn't answer 200. Failed events don't stop a deployment: it may contain the fix.

## Error tracking and alerts

The API sends its logs, errors and slow requests to Azure Application Insights once `APPLICATIONINSIGHTS_CONNECTION_STRING` is set. Without it, nothing is sent. Errors in customers' browsers go there too, through `/api/client-errors`, and start with "Error in the browser". They hold the page, the message and the stack, not what the customer typed.

Set up once, for `spendbear-api-dev` and `spendbear-api`:

1. In the Azure portal, create an Application Insights resource and copy its connection string.
2. In the app, under Environment variables, add `APPLICATIONINSIGHTS_CONNECTION_STRING`. Don't also turn on monitoring under the app's Application Insights page: that can record everything twice.
3. In Application Insights, under Availability, add a Standard test for `https://<app>.azurewebsites.net/health/ready` and one for `/health/events`.
4. Open the alert rule of each test and add an action group with your email address. Without it, alerts only show up in the portal.

Standard tests cost money for each run, so check the price before choosing how often they run. Any other uptime monitor works for step 3.

What the alerts mean:

- **`/health/ready`**: customers can't use the app. Look at the status of Neon, then at the app's log.
- **`/health/events`**: a total, budget or alert may be behind. Find "Critical" in the log, fix the cause, then run `scripts/replay-failed-events.sql`. See [OUTBOX_PATTERN_SUMMARY.md](./OUTBOX_PATTERN_SUMMARY.md). A failed statement import adds its transactions when it is replayed, and the customer may have added them by hand since.
- **"OpenAI refuses our requests"** in the log: the key, the model or the credit. Statement import doesn't work until that is fixed.

## Removing logins from Auth0

When a customer deletes their account, the API also removes their login from Auth0. That needs an application with access to Auth0's Management API. Without it accounts can't be deleted: the customer is told to try again later, nothing is deleted, and the log says "Accounts can't be deleted".

Set up once per Auth0 tenant:

1. In Auth0, under Applications, create a **Machine to Machine** application, for example "SpendBear account removal".
2. Authorize it for the **Auth0 Management API** with only the `delete:users` permission.
3. In the Azure portal, open the API's app and add under Environment variables: `Auth0__ManagementClientId` and `Auth0__ManagementClientSecret`.
4. If `Auth0__Domain` is a custom domain, also add `Auth0__ManagementDomain` with the original one (`<tenant>.us.auth0.com`).
5. Create a customer on staging, delete the account, and check that it is gone under User Management.

If Auth0 can't be reached, the customer is asked to try again. Everything except the login is deleted by then.

## Undo a release

Undo the backend and the frontend together if the release changed both.

**Backend:** in Azure DevOps, open the last good run of the backend pipeline and run its deploy stage again. That works for as long as Azure keeps the run and its package. Otherwise, revert the commit on `main` and deploy.

**Frontend:** in Vercel, open the last good production deployment and choose Instant Rollback. For staging, run the deploy stage of the last good run again.

**Database:** undoing a release doesn't undo its migrations, and usually doesn't need to. The old version ignores added tables, indexes and columns. Look at the release's migrations first: when one removes or renames something that the old version uses, fix forward with a new release instead. Don't restore a backup for this, because everything that customers entered since would be lost.

## Restore the database

Use this when data was lost or damaged. The database runs on Neon, which can go back to any moment within its history window. **How long that window is depends on the plan and a setting**: at the time of writing 6 hours on the free plan, up to 7 days on Launch and 30 on Scale ([Neon](https://neon.com/docs/postgres/backup-restore/history-window)). Damage found later than that can't be undone this way, so check the window before inviting customers.

1. Write down the moment just before the damage, in UTC.
2. Stop the API in the Azure portal, so nothing is added meanwhile.
3. In Neon, create a branch of the production branch as it was at that moment. The original stays as it is.
4. Check the data in the new branch.
5. Point the API to it: change `CONNECTIONSTRING_DEFAULTCONNECTION` in the `spendbear-production-vars` group in Azure DevOps **and** `ConnectionStrings__DefaultConnection` in the app. With only the second, the next deployment goes back to the damaged database.
6. Start the API and check `/health/ready` and `/health/events`.
7. Tell customers from which moment on their changes are missing. They are still in the original branch.

If only some rows are damaged, copy them from the new branch instead of moving everybody back.

### Test it

`scripts/test-restore.sh` makes a backup with `pg_dump`, restores it into a temporary container and compares every table. It only reads from the source. Run it before inviting customers, then every few months:

```bash
read -rs PGPASSWORD && export PGPASSWORD
PGHOST=<host without -pooler> PGDATABASE=<name> PGUSER=<user> ./scripts/test-restore.sh
```

The backup holds customers' data. The script removes it and the container when it is done, unless you ask it to keep the container.

This tests backups made with `pg_dump`. It doesn't test Neon's own restore: do steps 1, 3 and 4 above once on staging for that.

| Date | Database | Result |
|---|---|---|
| 2026-12-31 | Local, with sample data (15 tables, 208 transactions) | All rows restored. The API started on the copy and gave the same totals |
