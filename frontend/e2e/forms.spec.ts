import { test, expect, addTransactions } from './support/customer';

test('a transaction can be added, edited and deleted', async ({ page, customer }) => {
  void customer;
  await page.goto('/dashboard/transactions');
  await page.getByRole('button', { name: 'Add transaction' }).click();
  const dialog = page.getByRole('dialog');
  await expect(dialog.getByLabel('Date')).not.toHaveValue('');
  await dialog.getByLabel('Amount').fill('12.34');
  await dialog.getByLabel('Description').fill('Lunch');
  await dialog.getByLabel('Category').selectOption({ label: 'Groceries' });
  await dialog.getByRole('button', { name: 'Add transaction' }).click();
  await expect(dialog).toBeHidden();

  await page.getByRole('button', { name: 'Edit Lunch' }).click();
  await expect(dialog.getByLabel('Amount')).toHaveValue('12.34');
  await dialog.getByLabel('Description').fill('Dinner');
  await dialog.getByRole('button', { name: 'Save changes' }).click();
  await expect(dialog).toBeHidden();
  await expect(page.getByRole('cell', { name: 'Dinner', exact: true })).toBeVisible();

  await page.getByRole('button', { name: 'Add transaction' }).click();
  await expect(dialog.getByLabel('Description')).toHaveValue('');
  await dialog.getByRole('button', { name: 'Cancel' }).click();

  page.on('dialog', (question) => question.accept());
  await page.getByRole('button', { name: 'Delete Dinner' }).click();
  await expect(page.getByText('No transactions found')).toBeVisible();
});

test('a budget follows the spending, and alerts when it is exceeded', async ({ page, customer }) => {
  void customer;
  await page.goto('/dashboard/budgets');
  await page.getByRole('button', { name: 'Add budget' }).click();
  const dialog = page.getByRole('dialog');
  await dialog.getByLabel('Name').fill('Everything');
  await dialog.getByLabel('Amount', { exact: true }).fill('50');
  // The spending below is dated yesterday, which can be in the month before
  const yesterday = new Date(Date.now() - 86_400_000).toISOString().slice(0, 10);
  await dialog.getByLabel('Start date').fill(yesterday);
  await dialog.getByRole('button', { name: 'Add budget' }).click();
  await expect(dialog).toBeHidden();

  await page.getByRole('button', { name: /^Edit/ }).first().click();
  await expect(dialog.getByLabel('Name')).toHaveValue('Everything');
  await dialog.getByLabel('Amount', { exact: true }).fill('75');
  await dialog.getByRole('button', { name: 'Save changes' }).click();
  await expect(dialog).toBeHidden();

  await addTransactions(page, ['Shopping'], 80);
  await expect(async () => {
    await page.goto('/dashboard/budgets');
    await expect(page.getByText('Over by $5.00')).toBeVisible({ timeout: 2000 });
  }).toPass();
  await expect(async () => {
    await page.goto('/dashboard');
    await page.getByRole('button', { name: /unread/ }).click({ timeout: 2000 });
  }).toPass();
  await expect(page.getByText(/Budget Exceeded/i).first()).toBeVisible();
});
