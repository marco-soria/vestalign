import { join } from 'node:path';
import { expect, P03, signInAs, submit, switchTo, test } from './support';

// README screenshots (P03, development users only). Excluded from the default run; see playwright.config.ts.
const images = join(__dirname, '..', '..', '..', '..', 'docs', 'images');

test.use({ viewport: { width: 1280, height: 800 } });

test(
  'README screenshots of the questionnaire and a result',
  { tag: '@screenshots' },
  async ({ page }) => {
    await page.emulateMedia({ colorScheme: 'light' });
    await signInAs(page, 'investor');

    const shots: [string, () => Promise<unknown>][] = [
      ['questionnaire', () => page.goto('/assessment')],
      ['result', () => submit(page, P03)],
    ];
    for (const [name, open] of shots) {
      await open();
      for (const theme of ['light', 'dark'] as const) {
        await switchTo(page, theme);
        await page.mouse.move(0, 0);
        await expect(page.getByRole('tooltip')).toHaveCount(0);
        await page.screenshot({
          path: join(images, `${name}-${theme}.png`),
          fullPage: true,
          animations: 'disabled',
        });
      }
      await switchTo(page, 'light');
    }
  },
);
