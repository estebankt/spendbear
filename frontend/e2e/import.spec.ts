import type { Page } from '@playwright/test';
import { test, expect, pdf } from './support/customer';

const daysAgo = (days: number) => new Date(Date.now() - days * 86_400_000).toISOString().slice(0, 10);
const row = (days: number, description: string, amount: string, currency = 'USD') =>
  `ROW ${daysAgo(days)}|${description}|${amount}|${currency}`;

async function choose(page: Page, file: ReturnType<typeof pdf>) {
  await page.getByRole('button', { name: 'Import PDF' }).click();
  await page.locator('input[type=file]').setInputFiles(file);
}

test('a statement is reviewed, corrected and imported once', async ({ page, customer }) => {
  void customer;
  await page.goto('/dashboard/transactions');
  const statement = pdf([row(5, 'Coffee Shop', '4.50'), row(6, 'Markt', '52.10'), row(7, 'Paris Cafe', '9.00', 'EUR')]);
  await choose(page, statement);

  await expect(page.getByText(/^[12] transactions? found so far, about \d+% through$/)).toBeVisible();

  // Closing the window doesn't stop it, and every page says when it is ready
  await page.getByRole('button', { name: 'Close and continue later' }).click();
  await page.getByRole('link', { name: 'Budgets' }).click();
  await expect(page.getByText('Reading statement.pdf')).toBeVisible();
  await expect(page.getByText('statement.pdf is ready to review')).toBeVisible();
  await page.getByRole('button', { name: 'Review' }).click();

  await expect(page.getByText('1 more line could not be used')).toBeVisible();
  await page.getByLabel('Description of Markt').fill('Market');
  await page.getByRole('button', { name: 'Import 2 transactions' }).click();
  await expect(page.getByText('2 transactions imported')).toBeVisible();
  await page.getByRole('button', { name: 'Done' }).click();
  await page.getByRole('link', { name: 'Transactions' }).click();
  await expect(page.getByRole('cell', { name: 'Market', exact: true })).toBeVisible();

  // An unfinished import can also be opened from the import window
  await choose(page, statement);
  await page.getByRole('button', { name: 'Close and continue later' }).click();
  await page.getByRole('button', { name: 'Import PDF' }).click();
  await page.getByRole('button', { name: 'Open', exact: true }).click();
  await expect(page.getByLabel('Import Coffee Shop')).not.toBeChecked();
  // Also the one that was worded differently before importing
  await expect(page.getByLabel('Import Markt')).not.toBeChecked();
  await expect(page.getByRole('button', { name: 'Import 0 transactions' })).toBeDisabled();
});

test('a statement that failed can be tried again', async ({ page, customer }) => {
  await page.goto('/dashboard/transactions');
  await choose(page, pdf([`FAIL-ONCE ${customer}`, row(5, 'Coffee Shop', '4.50')]));

  await expect(page.getByText("Statement import isn't working right now.")).toBeVisible();
  await page.getByRole('button', { name: 'Try again' }).click();
  await expect(page.getByRole('button', { name: 'Import 1 transaction' })).toBeVisible();
});

test('a scan and a large file say what is wrong', async ({ page, customer }) => {
  void customer;
  await page.goto('/dashboard/transactions');
  await choose(page, pdf([]));
  await expect(page.getByText(/no text to read/)).toBeVisible();

  await page.locator('input[type=file]').setInputFiles({ ...pdf([]), buffer: Buffer.alloc(5 * 1024 * 1024) });
  await expect(page.getByText('The file is larger than 4 MB')).toBeVisible();
});
