import type { Page } from '@playwright/test';
import { test, expect } from './support/customer';

const localToday = (page: Page) =>
  page.evaluate(() => new Date(Date.now() - new Date().getTimezoneOffset() * 60_000).toISOString().slice(0, 10));

/** A day in the month that is `back` months before this one. */
const dayInMonth = (today: string, back: number, day: number) => {
  const [year, month] = today.split('-').map(Number);
  return new Date(Date.UTC(year, month - 1 - back, day)).toISOString().slice(0, 10);
};

async function post(page: Page, path: string, body: object) {
  const status = await page.evaluate(
    async ([path, body]) =>
      (
        await fetch(`/api/backend/${path}`, {
          method: 'POST',
          headers: { 'content-type': 'application/json' },
          body: JSON.stringify(body),
        })
      ).status,
    [path, body] as const
  );
  expect(status).toBe(201);
}

test('a budget can cover all categories, also after having one', async ({ page, customer }) => {
  void customer;
  await page.goto('/dashboard/budgets');
  await page.getByRole('button', { name: 'Add budget' }).click();
  const dialog = page.getByRole('dialog');
  await dialog.getByLabel('Name').fill('Everything');
  await dialog.getByLabel('Amount', { exact: true }).fill('50');
  await dialog.getByLabel('Category').focus();
  await page.keyboard.press('Tab'); // Leaving the field unchanged used to make it invalid
  await dialog.getByRole('button', { name: 'Add budget' }).click();
  await expect(dialog).toBeHidden();
  await expect(page.getByText('All Categories, monthly')).toBeVisible();

  await page.getByRole('button', { name: 'Edit Everything budget' }).click();
  await dialog.getByLabel('Category').selectOption({ label: 'Groceries' });
  await dialog.getByRole('button', { name: 'Save changes' }).click();
  await expect(dialog).toBeHidden();
  await expect(page.getByText('Groceries, monthly')).toBeVisible();

  await page.getByRole('button', { name: 'Edit Everything budget' }).click();
  await dialog.getByLabel('Category').selectOption({ label: 'All categories' });
  await dialog.getByRole('button', { name: 'Save changes' }).click();
  await expect(dialog).toBeHidden();
  await expect(page.getByText('All Categories, monthly')).toBeVisible();
});

test('the budget form explains what is wrong, and suggests a start date', async ({ page, customer }) => {
  void customer;
  await page.goto('/dashboard/budgets');
  const today = await localToday(page);
  await page.getByRole('button', { name: 'Add budget' }).click();
  const dialog = page.getByRole('dialog');
  const submit = dialog.getByRole('button', { name: 'Add budget' });

  await dialog.getByLabel('Name').fill('   ');
  await dialog.getByLabel('Amount', { exact: true }).fill('');
  await submit.click();
  await expect(dialog.getByText('Name is required')).toBeVisible();
  await expect(dialog.getByText('Enter an amount', { exact: true })).toBeVisible();

  await dialog.getByLabel('Name').fill('x'.repeat(51));
  await dialog.getByLabel('Amount', { exact: true }).fill('99999999999999999');
  await expect(dialog.getByText('Use up to 50 characters')).toBeVisible();
  await expect(dialog.getByText('Enter at most 999,999,999.99')).toBeVisible();

  const start = dialog.getByLabel('Start date');
  await expect(start).toHaveValue(`${today.slice(0, 7)}-01`);
  await dialog.getByLabel('Period').selectOption('Yearly');
  await expect(start).toHaveValue(`${today.slice(0, 4)}-01-01`);
  await dialog.getByLabel('Period').selectOption('Weekly');
  await expect(start).toHaveValue(today);
  await start.fill('2026-01-15');
  await dialog.getByLabel('Period').selectOption('Monthly');
  await expect(start).toHaveValue('2026-01-15'); // The customer's own date stays

  await dialog.getByLabel('Name').fill('Rent');
  await dialog.getByLabel('Amount', { exact: true }).fill('900');
  await submit.click();
  await expect(dialog).toBeHidden();
  // Starts long ago, and the current period is there at once
  await expect(page.getByText('$900.00 left').filter({ visible: true })).toBeVisible();
});

test('a month shows every period in it, and deleting from a past month stops the budget', async ({ page, customer }) => {
  void customer;
  await page.goto('/dashboard/budgets');
  const today = await localToday(page);
  const categoryId = await page.evaluate(async () => (await (await fetch('/api/backend/categories')).json())[0].id);
  await post(page, 'transactions', {
    amount: 71.93, currency: 'USD', type: 'Expense', description: 'Dinner', categoryId,
    date: `${dayInMonth(today, 2, 12)}T12:00:00Z`,
  });
  await post(page, 'budgets', {
    name: 'Dining', amount: 50, currency: 'USD', period: 'Monthly', categoryId, alertLevels: [80],
    startDate: `${dayInMonth(today, 2, 10)}T00:00:00Z`,
  });

  // Last month: the period from its 10th leads, the overspent one before it is not hidden
  await page.goto('/dashboard/budgets');
  await page.getByRole('button', { name: 'Previous month' }).click();
  const others = page.getByText('1 other period this month');
  await expect(others).toContainText('(1 over)');
  await expect(page.getByText('Over by $21.93')).toBeHidden();
  await others.click();
  await expect(page.getByText('Over by $21.93')).toBeVisible();

  // Editing the old one says what it does, and does only that
  await page.getByRole('button', { name: /^Edit Dining budget, / }).click();
  const dialog = page.getByRole('dialog');
  await expect(dialog.getByText(/Changes apply only to it/)).toBeVisible();
  await dialog.getByLabel('Amount', { exact: true }).fill('60');
  await dialog.getByRole('button', { name: 'Save changes' }).click();
  await expect(dialog).toBeHidden();
  await expect(page.getByText('Over by $11.93')).toBeVisible();
  await expect(page.getByText('$50.00 left')).toBeVisible();

  await page.getByRole('button', { name: /^Delete Dining budget, / }).click();
  await dialog.getByRole('button', { name: 'Delete' }).click();
  await expect(dialog).toBeHidden();
  await expect(others).toHaveCount(0);

  await page.getByRole('button', { name: 'Next month' }).click();
  await expect(page.getByText('No budgets set')).toBeVisible();
});
