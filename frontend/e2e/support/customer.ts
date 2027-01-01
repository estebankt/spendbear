import { randomUUID } from 'node:crypto';
import { generateSessionCookie } from '@auth0/nextjs-auth0/testing';
import { test as base, expect, type APIRequestContext, type Page } from '@playwright/test';
import { APP_URL, SESSION_SECRET, STAND_IN_URL } from './environment';

/** Gives the page the session that a login at Auth0 would. */
export async function signIn(page: Page, request: APIRequestContext, name: string, emailVerified = true) {
  const sub = `auth0|${name}`;
  const response = await request.get(`${STAND_IN_URL}/token-for-tests`, { params: { sub }, ignoreHTTPSErrors: true });
  const { token } = await response.json();
  const now = Math.floor(Date.now() / 1000);
  const scope = 'openid profile email';
  const value = await generateSessionCookie(
    {
      user: { sub, given_name: 'Ana', email: `${name}@example.com`, email_verified: emailVerified },
      tokenSet: { accessToken: token, scope, requestedScope: scope, audience: 'api', expiresAt: now + 3600 },
      internal: { sid: name, createdAt: now },
    },
    { secret: SESSION_SECRET }
  );
  await page.context().addCookies([{ name: '__session', value, url: APP_URL }]);
}

/** `customer` is the name of a new customer, signed in and with an account. A page that crashes fails the test. */
export const test = base.extend<{ customer: string }>({
  customer: async ({ page, request }, provide) => {
    const crashes: string[] = [];
    page.on('pageerror', (error) => crashes.push(String(error)));

    const name = `ana-${randomUUID()}`;
    await signIn(page, request, name);
    await page.goto('/dashboard/settings');
    await page.getByRole('button', { name: 'Create account' }).click();
    // Its content only shows once the account exists
    await expect(page.getByRole('heading', { name: 'Profile' })).toBeVisible();

    await provide(name);
    expect(crashes).toEqual([]);
  },
});

export { expect };

/** Adds transactions through the API, as the signed-in customer. */
export async function addTransactions(page: Page, descriptions: string[], amount = 1) {
  await page.evaluate(
    async ([descriptions, amount]) => {
      const categories = await (await fetch('/api/backend/categories')).json();
      for (const description of descriptions) {
        const response = await fetch('/api/backend/transactions', {
          method: 'POST',
          headers: { 'content-type': 'application/json' },
          body: JSON.stringify({
            amount, description, currency: 'USD', type: 'Expense', categoryId: categories[0].id,
            date: new Date(Date.now() - 86_400_000).toISOString(),
          }),
        });
        if (!response.ok) throw new Error(`Adding failed with ${response.status}`);
      }
    },
    [descriptions, amount] as const
  );
}

/** A small, real PDF with one line of text per entry. */
export function pdf(lines: string[]) {
  const text = lines.map((line) => `(${line}) Tj 0 -16 Td`).join(' ');
  const content = lines.length > 0 ? `BT /F1 10 Tf 40 740 Td ${text} ET` : '';
  const objects = [
    '<</Type/Catalog/Pages 2 0 R>>',
    '<</Type/Pages/Kids[3 0 R]/Count 1>>',
    '<</Type/Page/Parent 2 0 R/MediaBox[0 0 612 792]/Contents 4 0 R/Resources<</Font<</F1 5 0 R>>>>>>',
    `<</Length ${content.length}>>stream\n${content}\nendstream`,
    '<</Type/Font/Subtype/Type1/BaseFont/Helvetica>>',
  ];
  let file = '%PDF-1.4\n';
  const offsets = objects.map((object, index) => {
    const offset = file.length;
    file += `${index + 1} 0 obj\n${object}\nendobj\n`;
    return `${String(offset).padStart(10, '0')} 00000 n \n`;
  });
  const start = file.length;
  file += `xref\n0 6\n0000000000 65535 f \n${offsets.join('')}trailer<</Size 6/Root 1 0 R>>\nstartxref\n${start}\n%%EOF`;
  return { name: 'statement.pdf', mimeType: 'application/pdf', buffer: Buffer.from(file, 'latin1') };
}
