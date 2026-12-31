import type { Page } from '@playwright/test';
import { test, expect, addTransactions } from './support/customer';

const LIST = '**/api/backend/transactions?*';
const answerWith = (page: Page, status: number, body: unknown) =>
  page.route(LIST, (route) => route.fulfill({ status, contentType: 'application/json', body: JSON.stringify(body) }));

test('search and totals cover every page', async ({ page, customer }) => {
  void customer;
  await addTransactions(page, ['Needle', ...Array.from({ length: 51 }, (_, index) => `Item ${index}`)]);

  await page.goto('/dashboard/transactions');
  await expect(page.getByText('52 transactions, page 1 of 2')).toBeVisible();
  await expect(page.getByText('$52.00', { exact: true }).first()).toBeVisible();
  await page.getByRole('button', { name: 'Next page' }).click();
  await expect(page.getByText('page 2 of 2')).toBeVisible();

  await page.getByLabel('Search transactions').fill('needle');
  await expect(page.getByText('1 transaction, page 1 of 1')).toBeVisible();
  await expect(page.getByRole('cell', { name: 'Needle', exact: true })).toBeVisible();
});

test('the dashboard follows a new transaction without a reload', async ({ page, customer }) => {
  void customer;
  await page.goto('/dashboard/transactions?new=1');
  const dialog = page.getByRole('dialog');
  await dialog.getByLabel('Amount').fill('12.34');
  await dialog.getByLabel('Description').fill('Fresh');
  await dialog.getByLabel('Category').selectOption({ label: 'Groceries' });
  await dialog.getByRole('button', { name: 'Add transaction' }).click();
  await expect(dialog).toBeHidden();

  await page.getByRole('link', { name: 'Dashboard' }).first().click();
  await expect(page.getByText('$12.34', { exact: true }).first()).toBeVisible();
});

test('an outage is explained, and trying again recovers', async ({ page, customer }) => {
  void customer;
  await answerWith(page, 502, { code: 'Backend.Unreachable', message: 'SpendBear is not responding right now.' });
  await page.goto('/dashboard/transactions');
  await expect(page.getByText('SpendBear is not responding right now.')).toBeVisible();

  await page.unroute(LIST);
  await page.getByRole('button', { name: 'Try again' }).click();
  await expect(page.getByText('No transactions found')).toBeVisible();
});

test('an ended session offers to sign in', async ({ page, customer }) => {
  void customer;
  await answerWith(page, 401, { error: 'Unauthorized' });
  await page.goto('/dashboard/transactions');
  await expect(page.getByRole('link', { name: 'Sign in' })).toBeVisible();
});

test('an unexpected answer is caught and reported', async ({ page, customer }) => {
  void customer;
  await answerWith(page, 200, { items: [{ id: 1 }] });
  const report = page.waitForResponse('**/api/backend/client-errors');
  await page.goto('/dashboard/transactions');
  await expect(page.getByText('SpendBear was just updated. Reload the page.')).toBeVisible();
  expect((await report).status()).toBe(204);
});
