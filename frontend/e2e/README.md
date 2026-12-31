# Browser tests

They use the built app in Chromium, with the real API and an empty PostgreSQL database. Only Auth0 and OpenAI are replaced, by `support/stand-in.mjs`.

```bash
npm run build
npx playwright install chromium   # once
npm run test:e2e
```

Docker must be running and the .NET 10 SDK installed. To use a Chromium that you already have, set `PLAYWRIGHT_CHROMIUM=/usr/bin/chromium` instead of installing one.

- Every test signs up its own customer (`customer` in `support/customer.ts`), so tests don't see each other's data.
- A page that crashes fails the test.
- After a failure, `test-results/` has a screenshot and a trace: `npx playwright show-trace test-results/<test>/trace.zip`. The API's log is `support/.api.log`.
- `STAND_IN_URL/calls` lists what the app asked Auth0 to do, such as removing a login.
- Ports used: 3123 (app), 5109 (API), 9443 (stand-in), 55433 (database).
