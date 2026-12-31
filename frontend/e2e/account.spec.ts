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

test('an unverified email address has to be confirmed first', async ({ page, request }) => {
  await signIn(page, request, 'unverified');
  await page.goto('/dashboard');
  await page.getByRole('button', { name: 'Create account' }).click();
  await expect(page.getByText(/Confirm your email address/)).toBeVisible();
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
