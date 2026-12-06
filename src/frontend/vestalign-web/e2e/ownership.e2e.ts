import { expect, P03, signInAs, submit, test } from './support';

test("another user's assessment shows as not found", async ({ page, browser, baseURL }) => {
  await signInAs(page, 'investor');
  const url = await submit(page, P03);

  const admin = await browser.newPage({ baseURL });
  try {
    await signInAs(admin, 'admin');
    await admin.goto(url);

    await expect(admin.getByRole('heading', { level: 1 })).toHaveText('Assessment not found');
    await expect(admin.getByRole('alert')).toHaveText('We could not find this assessment.');
    await expect(admin.getByText('Moderate')).toHaveCount(0);
  } finally {
    await admin.close();
  }
});
