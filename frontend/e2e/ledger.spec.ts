import fs from 'node:fs';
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

test('two quick filter changes both count, and pages open at the top', async ({ page, customer }) => {
  void customer;
  await addTransactions(page, Array.from({ length: 40 }, (_, index) => `Item ${index}`));
  await page.goto('/dashboard/transactions');
  await expect(page.getByText('40 transactions, page 1 of 1')).toBeVisible();

  // In one go, before the page can draw in between
  await page.evaluate(() => {
    const choose = (label: string, index: number) => {
      const select = document.querySelector<HTMLSelectElement>(`select[aria-label="${label}"]`)!;
      select.selectedIndex = index;
      select.dispatchEvent(new Event('change', { bubbles: true }));
    };
    choose('Category', 1);
    choose('Type', 2);
  });
  await expect(page).toHaveURL(/category=.+&type=Expense/);
  await expect(page.getByLabel('Category')).not.toHaveValue('all');
  await expect(page.getByLabel('Type')).toHaveValue('Expense');

  await page.locator('main').evaluate((main) => main.scrollTo(0, main.scrollHeight));
  await page.getByRole('link', { name: 'Settings' }).click();
  await expect(page.getByRole('heading', { name: 'Profile' })).toBeVisible();
  expect(await page.locator('main').evaluate((main) => main.scrollTop)).toBe(0);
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

test('analytics follow the chosen dates, and a category opens its transactions', async ({ page, customer }) => {
  void customer;
  await addTransactions(page, ['Yesterday one', 'Yesterday two'], 20);
  await page.goto('/dashboard/analytics?from=2020-01-01&to=2020-01-31');
  await expect(page.getByText('No spending in this period')).toBeVisible();

  await page.getByRole('button', { name: /^Dates/ }).click();
  await page.getByRole('button', { name: 'Last 30 days' }).click();
  await expect(page.getByText('$40.00', { exact: true }).first()).toBeVisible();
  await expect(page).toHaveURL(/from=\d{4}-\d{2}-\d{2}&to=/);

  await page.getByRole('button', { name: /100\.0%/ }).click();
  await expect(page.getByText('2 transactions, page 1 of 1')).toBeVisible();

  const download = page.waitForEvent('download');
  await page.getByRole('button', { name: 'CSV' }).click();
  const csv = fs.readFileSync(await (await download).path(), 'utf8');
  expect(csv.trim().split('\r\n')).toHaveLength(3);

  await page.getByRole('button', { name: /^Dates/ }).click();
  await page.getByLabel('From').fill('2020-01-01');
  await page.getByLabel('To', { exact: true }).fill('2020-01-31');
  await page.getByRole('button', { name: 'Show these dates' }).click();
  await expect(page.getByText('No transactions found')).toBeVisible();
});
