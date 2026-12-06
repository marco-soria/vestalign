import { expect, test } from './support';

test('the methodology page is public and shows the caps table from the Api', async ({ page }) => {
  await page.goto('/');
  await expect(page.getByRole('link', { name: 'Sign in' })).toBeVisible();

  await page.getByRole('contentinfo').getByRole('link', { name: 'Methodology' }).click();

  await expect(page).toHaveURL(/\/methodology$/);
  await expect(page.getByRole('heading', { level: 1 })).toHaveText(
    'How VestAlign computes a risk profile',
  );
  const caps = page.getByRole('table', { name: 'Answers that limit the capacity level' });
  await expect(caps.getByRole('row')).toHaveCount(6);
  await expect(caps.getByRole('row').nth(2)).toContainText(
    'You need this money within 3 years, so your capacity is limited to Moderate.',
  );
  // Every code the live Api publishes has a sentence: no neutral fallback anywhere.
  await expect(page.getByText('An additional rule applied to your profile.')).toHaveCount(0);
  await expect(page.getByText('A profile this version cannot describe yet.')).toHaveCount(0);
});
