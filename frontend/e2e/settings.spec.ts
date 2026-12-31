import { test, expect } from './support/customer';
import { STAND_IN_URL } from './support/environment';

test('the name, theme and alerts are kept', async ({ page, customer }) => {
  void customer;
  await page.getByLabel('First name').fill('Beatriz');
  await page.getByLabel('Last name').fill('Soto');
  await page.getByRole('button', { name: 'Save name' }).click();
  await expect(page.getByText('Beatriz Soto')).toBeVisible(); // In the sidebar
  await expect(page.getByText('BS', { exact: true })).toBeVisible();

  const background = () => page.evaluate(() => getComputedStyle(document.body).backgroundColor);
  expect(await background()).toBe('rgb(250, 250, 248)');
  await page.getByRole('button', { name: 'Dark' }).click();
  expect(await background()).toBe('rgb(18, 19, 17)');

  const saved = page.waitForResponse((response) => response.url().endsWith('/preferences') && response.request().method() === 'PUT');
  await page.getByRole('switch', { name: 'Near a limit' }).click();
  await saved;
  await page.getByLabel('Warn me at').selectOption('90');
  await expect(page.getByRole('switch', { name: 'Near a limit' })).not.toBeChecked();
  await page.waitForLoadState('networkidle');

  await page.reload();
  await expect(page.getByRole('switch', { name: 'Near a limit' })).not.toBeChecked();
  await expect(page.getByRole('switch', { name: 'Over a limit' })).toBeChecked();
  expect(await background()).toBe('rgb(18, 19, 17)');

  await page.getByRole('link', { name: 'Budgets' }).click();
  await page.getByRole('button', { name: /(Add|New) budget/ }).first().click();
  await expect(page.getByRole('checkbox', { name: '90%' })).toBeChecked();
  await expect(page.getByRole('checkbox', { name: '50%' })).not.toBeChecked();
});

test('own categories can be added, changed and deleted, and nothing is lost', async ({ page, customer }) => {
  void customer;
  const dialog = page.getByRole('dialog');
  await page.getByRole('button', { name: 'Add category' }).click();
  await dialog.getByLabel('Name').fill('groceries');
  await dialog.getByRole('button', { name: 'Add category' }).click();
  await expect(page.getByText("There is already a category named 'groceries'.")).toBeVisible();
  await dialog.getByLabel('Name').fill('Beekeeping');
  await dialog.getByTitle('pets').click();
  await dialog.getByTitle('olive').click();
  await dialog.getByRole('button', { name: 'Add category' }).click();
  await expect(dialog).toBeHidden();

  await page.getByRole('button', { name: 'Edit Beekeeping' }).click();
  await expect(dialog.getByRole('radio', { name: 'pets' })).toBeChecked();
  await expect(dialog.getByRole('radio', { name: 'olive' })).toBeChecked();
  await dialog.getByLabel('Name').fill('Bees');
  await dialog.getByRole('button', { name: 'Save changes' }).click();
  await expect(dialog).toBeHidden();

  await page.goto('/dashboard/transactions?new=1');
  await dialog.getByLabel('Amount').fill('8');
  await dialog.getByLabel('Description').fill('Smoker');
  await dialog.getByLabel('Category').selectOption({ label: 'Bees' });
  await dialog.getByLabel('Notes').fill('For the second hive');
  await dialog.getByRole('button', { name: 'Add transaction' }).click();
  await expect(page.getByText('For the second hive')).toBeVisible();
  await expect(page.getByRole('cell', { name: 'Bees', exact: true })).toBeVisible();

  await page.getByLabel('Search transactions').fill('second hive'); // Also looks in notes
  await expect(page.getByText('1 transaction, page 1 of 1')).toBeVisible();

  await page.goto('/dashboard/settings');
  await page.getByRole('button', { name: 'Delete Bees' }).click();
  await expect(dialog.getByRole('button', { name: 'Move and delete' })).toBeDisabled();
  await dialog.getByLabel('Move them to').selectOption({ label: 'Hobbies' });
  await dialog.getByRole('button', { name: 'Move and delete' }).click();
  await expect(page.getByText('No categories of your own')).toBeVisible();

  await page.getByRole('link', { name: 'Transactions' }).first().click();
  await expect(page.getByRole('cell', { name: 'Hobbies', exact: true })).toBeVisible();
});

test('a customer with a password can ask for a new one', async ({ page, customer, request }) => {
  await page.getByRole('button', { name: 'Send reset email' }).click();
  await expect(page.getByText(`We sent an email to ${customer}@example.com`)).toBeVisible();

  const calls = await (await request.get(`${STAND_IN_URL}/calls`, { ignoreHTTPSErrors: true })).json();
  expect(calls).toContain(`password reset for ${customer}@example.com`);
});
