import { answer, expect, P03, signInAs, submit, test } from './support';

test('P03 gets Moderate with the horizon cap and the tolerance notice', async ({ page }) => {
  await signInAs(page, 'investor', '/assessment');
  await expect(page).toHaveURL(/\/assessment$/);

  await submit(page, P03);

  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Your risk profile: Moderate');
  await expect(page.getByText('Moderate: some growth, with limited ups and downs.')).toBeVisible();
  await expect(
    page.getByText('You need this money within 3 years, so your capacity is limited to Moderate.'),
  ).toBeVisible();
  await expect(
    page.getByText(
      'Your attitude to risk is well above what your situation can support. Your profile follows your situation.',
    ),
  ).toBeVisible();
  await expect(page.getByText('85 of 100 · Aggressive growth')).toBeVisible();
  await expect(page.getByText('Highest fund risk level: 3 of 5')).toBeVisible();
  await expect(page.getByText('Target share in stocks: 40%')).toBeVisible();
});

test('one unanswered question shows the error summary and sends nothing', async ({ page }) => {
  await signInAs(page, 'investor', '/assessment');
  const rest = Object.fromEntries(Object.entries(P03).filter(([code]) => code !== 'T5_KNOWLEDGE'));
  await answer(page, rest);
  let posted = false;
  page.on(
    'request',
    (r) => (posted ||= r.method() === 'POST' && r.url().endsWith('/api/v1/assessments')),
  );

  await page.getByRole('button', { name: 'See my profile' }).click();

  const summary = page.getByRole('alert');
  await expect(summary.getByRole('heading', { name: 'Answer every question' })).toBeVisible();
  await expect(summary.getByRole('link')).toHaveText([
    'Which statement best describes your investing knowledge?',
  ]);
  await expect(summary).toBeFocused();
  expect(posted).toBe(false);
});

test('keyboard only: the error summary link moves focus to the question, which can be answered', async ({
  page,
}) => {
  await signInAs(page, 'investor', '/assessment');
  await answer(
    page,
    Object.fromEntries(Object.entries(P03).filter(([code]) => code !== 'C1_HORIZON')),
  );

  await page.getByRole('button', { name: 'See my profile' }).focus();
  await page.keyboard.press('Enter');
  await expect(page.getByRole('alert')).toBeFocused();
  await page.keyboard.press('Tab');
  await expect(page.getByRole('alert').getByRole('link')).toBeFocused();
  await page.keyboard.press('Enter');

  const first = page.locator('#q-C1_HORIZON input[type="radio"]').first();
  await expect(first).toBeFocused();
  await page.keyboard.press('ArrowDown');
  await expect(page.locator('#q-C1_HORIZON input[value="Y1_2"]')).toBeChecked();
  await page.getByRole('button', { name: 'See my profile' }).focus();
  await page.keyboard.press('Enter');

  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Your risk profile: Moderate');
  // The result reads by headings.
  await expect(page.getByRole('heading', { level: 2 })).toHaveText([
    'How your profile was set',
    'What your profile allows',
    'Funds for your profile',
  ]);
});
