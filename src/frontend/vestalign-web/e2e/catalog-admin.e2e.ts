import { Page } from '@playwright/test';
import { expect, signInAs, test } from './support';
import { syntheticProspectusPdf } from './synthetic-pdf';

// One instrument no other flow looks at; the development database keeps its state between runs.
const TICKER = 'VHT';

const status = (page: Page) => page.getByText(/^Status: (Active|Inactive)$/);

async function confirmStateChange(page: Page, action: 'Activate' | 'Deactivate') {
  const admin = page.getByRole('region', { name: 'Catalog admin' });
  await admin.getByRole('button', { name: action, exact: true }).click();
  const dialog = page.getByRole('dialog');
  await expect(dialog).toContainText(`${action} ${TICKER}?`);
  await dialog.getByRole('button', { name: action, exact: true }).click();
  await expect(admin.getByRole('status').filter({ hasText: `${TICKER} is now` })).toBeVisible();
}

test('an admin deactivates and re-activates an instrument', async ({ page }) => {
  await signInAs(page, 'admin');
  await page.goto(`/catalog/${TICKER}`);
  await expect(status(page)).toBeVisible();
  if ((await status(page).textContent()) === 'Status: Inactive') {
    await confirmStateChange(page, 'Activate'); // a failed earlier run left it inactive
  }

  await confirmStateChange(page, 'Deactivate');
  await expect(status(page)).toHaveText('Status: Inactive');
  await page.goto('/catalog');
  await expect(page.getByRole('table')).toBeVisible();
  await page.getByLabel('Asset class').selectOption({ label: 'Equity' }); // every equity fund fits one page
  await expect(page.getByRole('link', { name: 'VTI', exact: true })).toBeVisible();
  await expect(page.getByRole('link', { name: TICKER, exact: true })).toHaveCount(0);
  await page.getByRole('switch', { name: 'Inactive only' }).click();
  await expect(page.getByRole('link', { name: TICKER, exact: true })).toBeVisible();

  await page.getByRole('link', { name: TICKER, exact: true }).click();
  await confirmStateChange(page, 'Activate');
  await expect(status(page)).toHaveText('Status: Active');
});

test('a cancelled confirmation changes nothing', async ({ page }) => {
  await signInAs(page, 'admin');
  await page.goto(`/catalog/${TICKER}`);
  await expect(status(page)).toHaveText('Status: Active');

  await page
    .getByRole('region', { name: 'Catalog admin' })
    .getByRole('button', { name: 'Deactivate', exact: true })
    .click();
  await page.getByRole('dialog').getByRole('button', { name: 'Cancel' }).click();
  await expect(page.getByRole('dialog')).toHaveCount(0);
  await page.reload();
  await expect(status(page)).toHaveText('Status: Active');
});

test('an investor sees no admin panel', async ({ page }) => {
  await signInAs(page, 'investor');
  await page.goto(`/catalog/${TICKER}`);
  await expect(status(page)).toBeVisible();

  await expect(page.getByRole('region', { name: 'Catalog admin' })).toHaveCount(0);
  await expect(page.getByRole('button', { name: 'Deactivate' })).toHaveCount(0);
});

test('an admin uploads a synthetic PDF: Created, then Unchanged', async ({ page }) => {
  await signInAs(page, 'admin');
  await page.goto(`/catalog/${TICKER}`);
  const admin = page.getByRole('region', { name: 'Catalog admin' });
  await expect(admin).toBeVisible();
  const file = {
    name: 'synthetic-prospectus.pdf',
    mimeType: 'application/pdf',
    buffer: syntheticProspectusPdf(`${Date.now()}`),
  };

  await admin.getByLabel('Prospectus PDF (at most 10 MB)').setInputFiles(file);
  await admin.getByRole('button', { name: 'Upload PDF' }).click();
  await expect(admin.getByText('Created: this file is now the current prospectus.')).toBeVisible();
  await expect(admin.getByRole('list', { name: 'Sections found' })).toContainText(
    'Principal risks',
  );
  await expect(
    page.getByRole('region', { name: 'Prospectus' }).getByText(/Ingested \d/),
  ).toBeVisible();

  await admin.getByRole('button', { name: 'Upload PDF' }).click();
  await expect(
    admin.getByText('Unchanged: this file is already the current prospectus.'),
  ).toBeVisible();
});

test('the admin panel works with the keyboard only', async ({ page }) => {
  await signInAs(page, 'admin');
  await page.goto(`/catalog/${TICKER}`);
  const admin = page.getByRole('region', { name: 'Catalog admin' });
  const deactivate = admin.getByRole('button', { name: 'Deactivate', exact: true });
  await expect(deactivate).toBeVisible();

  await deactivate.focus();
  await page.keyboard.press('Enter');
  await expect(page.getByRole('dialog')).toBeVisible();
  await page.keyboard.press('Escape');
  await expect(page.getByRole('dialog')).toHaveCount(0);
  await expect(deactivate).toBeFocused(); // focus returns to the button
  await page.keyboard.press('Tab');
  await expect(admin.getByRole('button', { name: 'Fetch prospectus' })).toBeFocused();
});
