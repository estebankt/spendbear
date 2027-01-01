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

  await page.getByRole('button', { name: 'Delete Dinner' }).click();
  await dialog.getByRole('button', { name: 'Cancel' }).click();
  await expect(page.getByRole('cell', { name: 'Dinner', exact: true })).toBeVisible();
  await page.getByRole('button', { name: 'Delete Dinner' }).click();
  await dialog.getByRole('button', { name: 'Delete' }).click();
  await expect(page.getByText('No transactions found')).toBeVisible();
});

test('the keyboard stays inside an open dialog', async ({ page, customer }) => {
  void customer;
  await page.goto('/dashboard/transactions');
  await page.getByRole('button', { name: 'Add transaction' }).click();
  const dialog = page.getByRole('dialog');
  await expect(dialog.getByLabel('Amount')).toBeFocused();

  const submit = dialog.getByRole('button', { name: 'Add transaction' });
  await dialog.getByRole('heading').click(); // Not a control, so the dialog itself has the focus
  await page.keyboard.press('Shift+Tab');
  await expect(submit).toBeFocused();
  await page.keyboard.press('Tab');
  await expect(dialog.getByRole('button', { name: 'Close' })).toBeFocused();
  await page.keyboard.press('Shift+Tab');
  await expect(submit).toBeFocused();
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
  await dialog.getByText('50%').click();
  await dialog.getByRole('button', { name: 'Save changes' }).click();
  await expect(dialog).toBeHidden();

  await addTransactions(page, ['Shopping'], 80);
  await expect(async () => {
    await page.goto('/dashboard/budgets');
    await expect(page.getByText('Over by $5.00')).toBeVisible({ timeout: 2000 });
  }).toPass();
  await expect(async () => {
    await page.goto('/dashboard/settings');
    await page.getByRole('button', { name: /unread/ }).click({ timeout: 2000 });
  }).toPass();
  await expect(page.getByText(/Budget Exceeded/i).first()).toBeVisible();
  await page.getByRole('button', { name: 'Mark all as read' }).click();
  await expect(page.getByRole('button', { name: 'Notifications', exact: true })).toBeVisible();
  await expect(page.getByRole('button', { name: /as read$/ })).toHaveCount(0);
});

test('budget totals keep periods apart and count nothing twice', async ({ page, customer }) => {
  void customer;
  await page.evaluate(async () => {
    const [category] = await (await fetch('/api/backend/categories')).json();
    // The month here, like the page. In UTC the next one can have started already
    const today = new Date();
    const startDate = new Date(Date.UTC(today.getFullYear(), today.getMonth(), 1)).toISOString();
    for (const [name, amount, period, categoryId] of [
      ['Everything', 2000, 'Monthly', null],
      ['One category', 300, 'Monthly', category.id],
      ['Whole year', 9000, 'Yearly', category.id],
    ]) {
      const response = await fetch('/api/backend/budgets', {
        method: 'POST',
        headers: { 'content-type': 'application/json' },
        body: JSON.stringify({ name, amount, period, categoryId, startDate, currency: 'USD', warningThreshold: 80 }),
      });
      if (!response.ok) throw new Error(`Adding failed with ${response.status}`);
    }
  });

  await page.goto('/dashboard/budgets');
  await expect(page.getByText('of $2,000.00', { exact: true }).first()).toBeVisible();
  await expect(page.getByText('of $9,000.00', { exact: true }).first()).toBeVisible();
  await expect(page.getByText('$11,300.00')).toHaveCount(0);
  await expect(page.getByText('One category', { exact: true })).toBeVisible();

  await page.getByRole('button', { name: 'Pause Everything budget' }).click();
  await expect(page.getByText(/^Paused,/)).toBeVisible();
  await expect(page.getByText('of $300.00', { exact: true }).first()).toBeVisible(); // The total without it
  await page.getByRole('button', { name: 'Resume Everything budget' }).click();
  await expect(page.getByText('of $2,000.00', { exact: true }).first()).toBeVisible();
});
