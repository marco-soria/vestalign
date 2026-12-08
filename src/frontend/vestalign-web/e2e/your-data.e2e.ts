import { expect, P10, recommend, signInAs, test } from './support';

// Deletes the development investor's data (VA-R-039): later tests create what they need.
test('a user deletes their data, signs in again and starts with an empty history', async ({
  page,
}) => {
  await signInAs(page, 'investor');
  await recommend(page, P10);

  await page.getByRole('link', { name: 'Your data' }).click();
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Your data');
  await page.getByRole('button', { name: 'Delete my data' }).click();
  const dialog = page.getByRole('dialog', { name: 'Delete your data?' });
  const confirm = dialog.getByRole('button', { name: 'Delete permanently' });
  await expect(confirm).toHaveAttribute('aria-disabled', 'true');
  await dialog.getByLabel('Type DELETE').fill('DELETE');
  await confirm.click();

  await expect(page.getByRole('status')).toHaveText('Your data has been deleted.');
  await expect(page.getByRole('button', { name: `Sign in as investor` })).toBeVisible();

  await page.getByRole('button', { name: 'Sign in as investor' }).click();
  await expect(page.getByRole('button', { name: 'Sign out' })).toBeVisible();
  await page.getByRole('link', { name: 'My assessments' }).first().click();
  await expect(page.getByText('You have not completed an assessment yet.')).toBeVisible();
});
