import AxeBuilder from '@axe-core/playwright';
import { Page } from '@playwright/test';
import { expect, P03, signInAs, submit, switchTo, test } from './support';

/** No serious or critical axe violations (WCAG 2.2 A and AA rules), in both themes. */
async function expectAccessible(page: Page, name: string): Promise<void> {
  for (const theme of ['light', 'dark'] as const) {
    await switchTo(page, theme);
    const results = await new AxeBuilder({ page })
      .withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'])
      .analyze();
    const blocking = results.violations.filter(
      (v) => v.impact === 'serious' || v.impact === 'critical',
    );
    expect(
      blocking.map((v) => `${v.id}: ${v.nodes.map((n) => n.target.join(' ')).join(', ')}`),
      `${name} (${theme})`,
    ).toEqual([]);
  }
}

test('home, questionnaire, result and methodology have no serious or critical violations', async ({
  page,
}) => {
  await page.goto('/methodology');
  await expect(page.getByRole('table').first()).toBeVisible();
  await expectAccessible(page, 'methodology');

  await signInAs(page, 'investor');
  await expectAccessible(page, 'home');

  await page.goto('/assessment');
  await expect(page.getByRole('button', { name: 'See my profile' })).toBeVisible();
  await expectAccessible(page, 'questionnaire');

  await page.getByRole('button', { name: 'See my profile' }).click();
  await expect(page.getByRole('alert')).toBeVisible();
  await expectAccessible(page, 'questionnaire with errors');

  await submit(page, P03);
  await expectAccessible(page, 'result');
});

test('the catalog list, a detail page and the admin panel have no serious or critical violations', async ({
  page,
}) => {
  await signInAs(page, 'investor');
  await page.goto('/catalog');
  await expect(page.getByRole('table')).toBeVisible();
  await expectAccessible(page, 'catalog');

  await page.goto('/catalog/VBIAX');
  await expect(page.getByRole('region', { name: 'Prospectus' })).toBeVisible();
  await expectAccessible(page, 'instrument');

  await page.getByRole('button', { name: 'Sign out' }).click();
  await signInAs(page, 'admin');
  await page.goto('/catalog/VBIAX');
  await expect(page.getByRole('region', { name: 'Catalog admin' })).toBeVisible();
  await expectAccessible(page, 'instrument with admin panel');
});

test('the questionnaire and the result fit a 320 px wide screen', async ({ page }) => {
  await page.setViewportSize({ width: 320, height: 640 });
  await signInAs(page, 'investor');
  await page.goto('/assessment');
  await expect(page.getByRole('button', { name: 'See my profile' })).toBeVisible();
  const overflow = () =>
    page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth);
  expect(await overflow()).toBeLessThanOrEqual(0);

  await submit(page, P03);
  expect(await overflow()).toBeLessThanOrEqual(0);
  await expect(page.getByRole('note').first()).toBeVisible();
});
