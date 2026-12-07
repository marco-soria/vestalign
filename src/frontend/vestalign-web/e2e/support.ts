import { test as base, expect, Page } from '@playwright/test';

export { expect };

/**
 * Every flow imports `test` from here. Two automatic fixtures:
 * - every request stays on the app's origin (no third-party hosts; CSP, Brief #7);
 * - nothing is written to the browser console, so answers can never leak there (Brief #10).
 */
export const test = base.extend<{ sameOriginOnly: void; quietConsole: void }>({
  sameOriginOnly: [
    async ({ page, baseURL }, use) => {
      const origin = new URL(baseURL!).origin;
      const foreign: string[] = [];
      page.on('request', (request) => {
        const url = request.url();
        if (
          !url.startsWith('data:') &&
          !url.startsWith('blob:') &&
          new URL(url).origin !== origin
        ) {
          foreign.push(url);
        }
      });
      await use();
      expect(foreign, `Requests outside ${origin}`).toEqual([]);
    },
    { auto: true },
  ],
  quietConsole: [
    async ({ page }, use) => {
      const messages: string[] = [];
      page.on('console', (message) => {
        const text = message.text();
        // Not the app: ng serve's banner and Vite client, and the browser's own line for an expected 4xx
        // (for example 404 Assessment.NoneCompleted on home).
        const tooling =
          text.startsWith('Angular is running in development mode') ||
          text.startsWith('[vite]') ||
          text.startsWith('Failed to load resource: the server responded with a status of 4');
        if (!tooling) {
          messages.push(`${message.type()}: ${text}`);
        }
      });
      await use();
      expect(messages, 'Browser console output').toEqual([]);
    },
    { auto: true },
  ],
});

export type DevUser = 'investor' | 'admin';

/** Development sign-in (ADR-0006). From a protected URL the app comes back to it (returnUrl). */
export async function signInAs(page: Page, user: DevUser, from = '/'): Promise<void> {
  await page.goto(from);
  if (from === '/') {
    await page.getByRole('link', { name: 'Sign in' }).click();
  }
  await page.getByRole('button', { name: `Sign in as ${user}` }).click();
  await expect(page.getByRole('button', { name: 'Sign out' })).toBeVisible();
}

/** Golden persona P03 (Brief #8): Moderate, capped by a 1–2 year horizon, with the tolerance notice. */
export const P03: Readonly<Record<string, string>> = {
  C1_HORIZON: 'Y1_2',
  C2_EMERGENCY_FUND: 'GT6',
  C3_SHARE_OF_ASSETS: 'LT25',
  C4_INCOME_STABILITY: 'VERY_STABLE',
  C5_LIQUIDITY_NEED: 'NO',
  T1_DRAWDOWN_REACTION: 'BUY_MORE',
  T2_PRIMARY_GOAL: 'LONG_TERM_GROWTH',
  T3_RANGE_CHOICE: 'D',
  T4_LOSS_EXPERIENCE: 'YES_HELD',
  T5_KNOWLEDGE: 'ADVANCED',
};

/** P03 with a horizon over 20 years: nothing caps capacity, so the profile is Aggressive growth. */
export const LONG_HORIZON: Readonly<Record<string, string>> = { ...P03, C1_HORIZON: 'GT20' };

/** Picks the options by code on `/assessment` (the radio's value). */
export async function answer(page: Page, answers: Readonly<Record<string, string>>): Promise<void> {
  for (const [question, option] of Object.entries(answers)) {
    await page.locator(`#q-${question} input[type="radio"][value="${option}"]`).check();
  }
}

/** Answers and submits; resolves on the result page and returns its URL. */
export async function submit(
  page: Page,
  answers: Readonly<Record<string, string>>,
): Promise<string> {
  await page.goto('/assessment');
  await answer(page, answers);
  await page.getByRole('button', { name: 'See my profile' }).click();
  await expect(page).toHaveURL(/\/assessments\/[0-9a-f-]{36}$/);
  await expect(page.getByRole('heading', { level: 1 })).toContainText('Your risk profile:');
  return page.url();
}

/** "P10 tolerance at 50" of the Brief #8 persona table: Balanced, 6 to 10 years, no caps. */
export const P10: Readonly<Record<string, string>> = {
  C1_HORIZON: 'Y6_10',
  C2_EMERGENCY_FUND: 'M3_6',
  C3_SHARE_OF_ASSETS: 'P25_50',
  C4_INCOME_STABILITY: 'VARIABLE',
  C5_LIQUIDITY_NEED: 'NO',
  T1_DRAWDOWN_REACTION: 'HOLD',
  T2_PRIMARY_GOAL: 'GROWTH_AND_INCOME',
  T3_RANGE_CHOICE: 'C',
  T4_LOSS_EXPERIENCE: 'NO_SUCH_FALL',
  T5_KNOWLEDGE: 'NONE',
};

/** P03 with the lowest tolerance: Conservative, 1 to 2 years, so no all-in-one fund fits. */
export const CONSERVATIVE_SHORT: Readonly<Record<string, string>> = {
  ...P03,
  T1_DRAWDOWN_REACTION: 'SELL_ALL',
  T2_PRIMARY_GOAL: 'PRESERVE',
  T3_RANGE_CHOICE: 'A',
  T4_LOSS_EXPERIENCE: 'NEVER_INVESTED',
  T5_KNOWLEDGE: 'NONE',
};

/** Submits, asks for matching funds on the result page and resolves on the recommendation page. */
export async function recommend(page: Page, answers: Readonly<Record<string, string>>) {
  const result = await submit(page, answers);
  await page.getByRole('button', { name: 'See matching funds' }).click();
  await expect(page).toHaveURL(`${result}/recommendation`);
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Funds that match your profile');
  return page.url();
}

/** Switches the theme with the header toggle unless it is already on. */
export async function switchTo(page: Page, theme: 'light' | 'dark'): Promise<void> {
  const toggle = page.getByRole('button', { name: `Switch to ${theme} theme` });
  if (await toggle.isVisible()) {
    await toggle.click();
  }
  const other = theme === 'dark' ? 'light' : 'dark';
  await expect(page.getByRole('button', { name: `Switch to ${other} theme` })).toBeVisible();
  // Move away and drop focus so the toggle's tooltip is not part of a check or a screenshot.
  await page.mouse.move(0, 0);
  await page.locator('body').evaluate(() => (document.activeElement as HTMLElement | null)?.blur());
  await expect(page.getByRole('tooltip')).toHaveCount(0);
  // Colour transitions (form-field labels) must finish before a contrast check or a screenshot.
  await page.waitForFunction(() =>
    document.getAnimations().every((animation) => animation.playState !== 'running'),
  );
}
