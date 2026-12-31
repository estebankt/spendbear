import { test, expect } from './support/customer';
import { STAND_IN_URL } from './support/environment';

test('the name, theme and alerts are kept', async ({ page, customer }) => {
  void customer;
  await page.getByLabel('First name').fill('Beatriz');
  await page.getByLabel('Last name').fill('Soto');
  await page.getByRole('button', { name: 'Save name' }).click();
  await expect(page.getByText('Beatriz Soto')).toBeVisible(); // In the sidebar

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
  await expect(page.getByLabel(/Warn me at/)).toHaveValue('90');
});

test('a customer with a password can ask for a new one', async ({ page, customer, request }) => {
  await page.getByRole('button', { name: 'Send reset email' }).click();
  await expect(page.getByText(`We sent an email to ${customer}@example.com`)).toBeVisible();

  const calls = await (await request.get(`${STAND_IN_URL}/calls`, { ignoreHTTPSErrors: true })).json();
  expect(calls).toContain(`password reset for ${customer}@example.com`);
});
