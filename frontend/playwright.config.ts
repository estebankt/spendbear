import { defineConfig } from '@playwright/test';
import { API_URL, APP_URL, appEnv, STAND_IN_URL } from './e2e/support/environment';

/**
 * Runs the built app against the real API and a real database. Only Auth0 and OpenAI are replaced.
 * Needs Docker, the .NET SDK and `npm run build`. See e2e/README.md.
 */
export default defineConfig({
  testDir: './e2e',
  fullyParallel: true, // Each test signs up its own customer
  forbidOnly: !!process.env.TF_BUILD,
  retries: process.env.TF_BUILD ? 1 : 0,
  workers: process.env.TF_BUILD ? 2 : 4,
  timeout: 60_000,
  expect: { timeout: 15_000 },
  reporter: process.env.TF_BUILD ? [['list'], ['junit', { outputFile: 'test-results/junit.xml' }]] : 'list',
  use: {
    baseURL: APP_URL,
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure',
    channel: process.env.PLAYWRIGHT_CHANNEL,
    launchOptions: { executablePath: process.env.PLAYWRIGHT_CHROMIUM },
  },
  webServer: [
    {
      name: 'stand-in',
      command: 'bash e2e/support/start-stand-in.sh',
      url: `${STAND_IN_URL}/jwks`,
      ignoreHTTPSErrors: true,
    },
    {
      name: 'api',
      command: 'bash e2e/support/start-api.sh',
      url: `${API_URL}/health/ready`,
      timeout: 180_000,
      gracefulShutdown: { signal: 'SIGTERM', timeout: 10_000 }, // Removes its database
    },
    {
      name: 'app',
      command: `npx next start -p ${new URL(APP_URL).port}`,
      url: `${APP_URL}/api/backend/identity/me`, // Answers 401 without a session
      env: appEnv,
    },
  ],
});
