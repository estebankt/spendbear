import { randomUUID } from 'node:crypto';
import fs from 'node:fs';
import { test, expect, addTransactions, signIn } from './support/customer';
import { STAND_IN_URL } from './support/environment';

test('a customer can download and delete their data', async ({ page, customer, request }) => {
  await addTransactions(page, ['Lunch', 'Dinner']);

  const download = page.waitForEvent('download');
  await page.getByRole('button', { name: 'Download' }).click();
  const data = JSON.parse(fs.readFileSync(await (await download).path(), 'utf8'));
  expect(data.profile.email).toBe(`${customer}@example.com`);
  expect(data.transactions).toHaveLength(2);

  await page.getByRole('button', { name: 'Delete account' }).click();
  const confirm = page.getByRole('button', { name: 'Delete everything' });
  await expect(confirm).toBeDisabled();
  await page.getByLabel(/Type DELETE/).fill('DELETE');
  const deleted = page.waitForResponse((response) => response.request().method() === 'DELETE');
  await confirm.click();
  expect((await deleted).status()).toBe(204);
  await page.waitForURL(/logout/);
  const calls = await (await request.get(`${STAND_IN_URL}/calls`, { ignoreHTTPSErrors: true })).json();
  expect(calls).toContain(`removed auth0|${customer}`);

  // A login that still works doesn't bring the account back by itself
  await signIn(page, request, customer);
  await page.goto('/dashboard');
  await expect(page.getByText(`There is no account for ${customer}@example.com yet.`)).toBeVisible();
});

test('a new customer confirms their email address, and the app opens by itself', async ({ page, request }) => {
  const name = `unverified-${randomUUID()}`;
  await signIn(page, request, name, false);
  await page.goto('/dashboard/settings');
  await expect(page.getByRole('heading', { name: 'Check your email' })).toBeVisible();
  await expect(page.getByText(`${name}@example.com`)).toBeVisible();
  await expect(page.getByRole('navigation')).toHaveCount(0);

  await page.getByRole('button', { name: 'I opened the link' }).click();
  await expect(page.getByText('Not confirmed yet.')).toBeVisible();

  await request.get(`${STAND_IN_URL}/confirm-for-tests`, { params: { sub: `auth0|${name}` }, ignoreHTTPSErrors: true });
  await expect(page.getByRole('heading', { name: 'Profile' })).toBeVisible({ timeout: 30_000 });
});

test('an old login whose address is not confirmed is asked to do that', async ({ page, request }) => {
  await signIn(page, request, 'unverified'); // Says confirmed, but Auth0 disagrees
  await page.goto('/dashboard');
  await page.getByRole('button', { name: 'Create account' }).click();
  await expect(page.getByRole('heading', { name: 'Check your email' })).toBeVisible();
});

test('every page loads, and an unknown address has its own page', async ({ page, customer }) => {
  void customer;
  for (const path of ['', '/transactions', '/budgets', '/analytics', '/settings']) {
    await page.goto(`/dashboard${path}`);
    await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
    await page.waitForLoadState('networkidle');
    await expect(page.getByText('could not be loaded')).toHaveCount(0);
  }
  for (const name of ['Privacy', 'Terms']) {
    await page.goto('/home');
    await page.getByRole('contentinfo').getByRole('link', { name }).click();
    await expect(page.getByRole('heading', { level: 1, name })).toBeVisible();
  }
  await page.goto('/no-such-page');
  await expect(page.getByText('This page does not exist')).toBeVisible();
});
