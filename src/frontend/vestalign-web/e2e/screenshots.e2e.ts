import { join } from 'node:path';
import { Locator, Page } from '@playwright/test';
import { expect, P03, P10, recommend, signInAs, submit, switchTo, test } from './support';

// README screenshots (P03, development users only). Excluded from the default run; see playwright.config.ts.
const images = join(__dirname, '..', '..', '..', '..', 'docs', 'images');

test.use({ viewport: { width: 1280, height: 800 } });

test(
  'README screenshots of the questionnaire and a result',
  { tag: '@screenshots' },
  async ({ page }) => {
    await page.emulateMedia({ colorScheme: 'light' });
    await signInAs(page, 'investor');

    await capture(page, [
      ['questionnaire', () => page.goto('/assessment')],
      ['result', () => submit(page, P03)],
    ]);
  },
);

test(
  'README screenshots of the catalog list and a detail',
  { tag: '@screenshots' },
  async ({ page }) => {
    await page.emulateMedia({ colorScheme: 'light' });
    await signInAs(page, 'investor');

    await capture(page, [
      [
        'catalog',
        async () => {
          await page.goto('/catalog');
          await expect(page.getByRole('table')).toBeVisible();
        },
      ],
      [
        'instrument',
        async () => {
          await page.goto('/catalog/VBIAX');
          await expect(page.getByRole('region', { name: 'Prospectus' })).not.toContainText(
            'Loading',
          );
        },
      ],
    ]);
  },
);

test('README screenshots of the recommendation page', { tag: '@screenshots' }, async ({ page }) => {
  await page.emulateMedia({ colorScheme: 'light' });
  await signInAs(page, 'investor');

  const summary = page.getByRole('region', { name: 'Summary' });
  const explore = page.getByRole('region', { name: 'Explore further' });
  await capture(page, [
    ['recommendation', () => recommend(page, P10)],
    [
      'summary',
      () => expect(summary.getByText(/Context written offline by an AI model/)).toBeVisible(),
      summary,
    ],
    [
      'explore',
      async () => {
        await explore.getByRole('button', { name: 'Interest rate risk' }).click();
        await expect(
          page
            .getByRole('region', {
              name: 'Eligible funds whose prospectus discusses Interest rate risk most closely',
            })
            .getByRole('listitem')
            .first(),
        ).toBeVisible();
      },
      explore,
    ],
  ]);
});

/**
 * Opens each view and saves it in both themes as docs/images/{name}-{theme}.png: the full page, or only the given
 * section.
 */
async function capture(
  page: Page,
  shots: [string, () => Promise<unknown>, Locator?][],
): Promise<void> {
  for (const [name, open, section] of shots) {
    await open();
    for (const theme of ['light', 'dark'] as const) {
      await switchTo(page, theme);
      await page.mouse.move(0, 0);
      await expect(page.getByRole('tooltip')).toHaveCount(0);
      const path = join(images, `${name}-${theme}.png`);
      await (section
        ? section.screenshot({ path, animations: 'disabled' })
        : page.screenshot({ path, fullPage: true, animations: 'disabled' }));
    }
    await switchTo(page, 'light');
  }
}
