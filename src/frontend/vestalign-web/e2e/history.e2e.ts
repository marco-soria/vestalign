import { expect, LONG_HORIZON, P03, signInAs, submit, test } from './support';

test('two submissions show as the two newest rows; a row opens its result', async ({ page }) => {
  await signInAs(page, 'investor');
  const older = await submit(page, P03);
  const newer = await submit(page, LONG_HORIZON);

  await page.getByRole('link', { name: 'My assessments' }).first().click();
  await expect(page.getByRole('heading', { level: 1, name: 'My assessments' })).toBeVisible();
  const rows = page.getByRole('table').getByRole('row');
  // Header row, then newest first (the Api's default sort).
  await expect(rows.nth(1).getByRole('cell').nth(1)).toHaveText('Aggressive growth');
  await expect(rows.nth(2).getByRole('cell').nth(1)).toHaveText('Moderate');
  await expect(rows.nth(1).getByRole('link')).toHaveAttribute('href', new URL(newer).pathname);
  await expect(rows.nth(2).getByRole('link')).toHaveAttribute('href', new URL(older).pathname);

  await rows.nth(2).getByRole('link').click();

  await expect(page).toHaveURL(older);
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Your risk profile: Moderate');
});

test('home shows the current profile with a link to it', async ({ page }) => {
  await signInAs(page, 'investor');
  const latest = await submit(page, LONG_HORIZON);

  await page.goto('/');

  await expect(page.getByText('Your current profile: Aggressive growth')).toBeVisible();
  await page.getByRole('link', { name: 'View' }).click();
  await expect(page).toHaveURL(latest);
});
