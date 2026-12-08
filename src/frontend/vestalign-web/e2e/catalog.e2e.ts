import { expect, signInAs, test } from './support';

test('lists the catalog, filters by asset class and opens a detail with external links', async ({
  page,
}) => {
  await signInAs(page, 'investor');
  await page.getByRole('link', { name: 'Catalog' }).click();
  await expect(page).toHaveURL(/\/catalog$/);
  await expect(page.getByRole('heading', { level: 1, name: 'Catalog' })).toBeVisible();

  const table = page.getByRole('table');
  await expect(table.getByRole('row')).toHaveCount(21); // header + one page of 20
  await expect(page.getByText(/Active instruments, \d+ in total/)).toBeVisible();

  await page.getByLabel('Asset class').selectOption({ label: 'Fixed income' });
  await expect(table.getByRole('link', { name: 'BSV', exact: true })).toBeVisible();
  for (const cell of await table.locator('tbody tr td:nth-child(4)').allTextContents()) {
    expect(cell.trim()).toBe('Fixed income');
  }
  await expect(table.getByRole('link', { name: 'VTI', exact: true })).toHaveCount(0);

  await page.getByLabel('Asset class').selectOption({ label: 'All' });
  await table.getByRole('link', { name: 'VBIAX', exact: true }).click();
  await expect(page).toHaveURL(/\/catalog\/VBIAX$/);
  await expect(page.getByRole('heading', { level: 1 })).toContainText('VBIAX');
  await expect(page.getByText('Mutual fund', { exact: true })).toBeVisible();

  const links = page.getByRole('region', { name: 'At Vanguard' }).getByRole('link');
  await expect(links).toHaveCount(3);
  for (const link of await links.all()) {
    await expect(link).toHaveAttribute('target', '_blank');
    await expect(link).toHaveAttribute('rel', 'noopener noreferrer');
    await expect(link).toContainText('opens in a new tab');
  }
  await expect(page.getByRole('region', { name: 'Prospectus' })).toBeVisible();
});

test('the catalog list and a detail page fit a 320 px wide screen', async ({ page }) => {
  await page.setViewportSize({ width: 320, height: 640 });
  await signInAs(page, 'investor');
  const overflow = () =>
    page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth);

  await page.goto('/catalog');
  await expect(page.getByRole('table')).toBeVisible();
  expect(await overflow()).toBeLessThanOrEqual(0);

  await page.goto('/catalog/VBIAX');
  await expect(page.getByRole('heading', { level: 1 })).toContainText('VBIAX');
  expect(await overflow()).toBeLessThanOrEqual(0);
});

test('the catalog can be used with the keyboard only', async ({ page }) => {
  await signInAs(page, 'investor');
  await page.goto('/catalog');
  await expect(page.getByRole('table')).toBeVisible();

  await page.getByLabel('Asset class').focus();
  await page.keyboard.press('Tab'); // maximum risk
  await page.keyboard.press('Tab'); // first sortable header (ticker)
  await expect(page.getByRole('button', { name: /Ticker/ })).toBeFocused();
  await page.keyboard.press('Tab'); // risk header
  await page.keyboard.press('Tab'); // expense ratio header
  await page.keyboard.press('Tab'); // first ticker link
  const first = page.getByRole('table').getByRole('link').first();
  await expect(first).toBeFocused();
  const ticker = (await first.textContent())!.trim();
  await page.keyboard.press('Enter');
  await expect(page).toHaveURL(new RegExp(`/catalog/${ticker}$`));
});

test('back from a detail page restores the filtered list', async ({ page }) => {
  await signInAs(page, 'investor');
  await page.goto('/catalog');
  const table = page.getByRole('table');
  await expect(table).toBeVisible();

  await page.getByLabel('Asset class').selectOption({ label: 'Fixed income' });
  await expect(page).toHaveURL(/\/catalog\?assetClass=FixedIncome$/);
  await table.getByRole('link', { name: 'BSV', exact: true }).click();
  await expect(page).toHaveURL(/\/catalog\/BSV$/);

  await page.goBack();
  await expect(page).toHaveURL(/\/catalog\?assetClass=FixedIncome$/);
  await expect(page.getByLabel('Asset class')).toHaveValue('FixedIncome');
  await expect(table.getByRole('link', { name: 'BSV', exact: true })).toBeVisible();
  await expect(table.getByRole('link', { name: 'VTI', exact: true })).toHaveCount(0);
});

test('"Back to the catalog" on a detail page restores the filtered list (VA-R-029)', async ({
  page,
}) => {
  await signInAs(page, 'investor');
  await page.goto('/catalog');
  const table = page.getByRole('table');
  await page.getByLabel('Asset class').selectOption({ label: 'Fixed income' });
  await expect(page).toHaveURL(/\/catalog\?assetClass=FixedIncome$/);
  await table.getByRole('link', { name: 'BSV', exact: true }).click();
  await expect(page).toHaveURL(/\/catalog\/BSV$/);

  await page.getByRole('link', { name: 'Back to the catalog' }).click();

  await expect(page).toHaveURL(/\/catalog\?assetClass=FixedIncome$/);
  await expect(page.getByLabel('Asset class')).toHaveValue('FixedIncome');
  await expect(table.getByRole('link', { name: 'VTI', exact: true })).toHaveCount(0);
});
