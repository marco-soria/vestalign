import { CONSERVATIVE_SHORT, expect, P10, recommend, signInAs, submit, test } from './support';

const cardTitle = (ticker: string) => new RegExp(`^${ticker} · `);

test('a Balanced 6-10 year profile gets VBIAX, the ordered shortlist, reasons, citations and the why-not view', async ({
  page,
}) => {
  await signInAs(page, 'investor');
  await recommend(page, P10);

  await expect(page.getByText('Profile: Balanced')).toBeVisible();
  const summary = page.getByRole('region', { name: 'Summary' });
  await expect(summary).toContainText(
    'Your risk profile is Balanced for a horizon of 6 to 10 years.',
  );
  await expect(summary).toContainText(
    /its stock share of 60% is the closest to your target of 60%\./,
  );
  // The reviewed context paragraph of the embedded catalog (ADR-0010): its text is the owner's, so only its presence.
  const label = summary.getByText(
    /^Context written offline by an AI model \(.+\) and reviewed, and where needed edited, by the author\./,
  );
  await expect(label).toBeVisible();
  await expect(summary.locator('p').nth(2)).toHaveText(/\S.{150,}/);
  const primary = page.getByRole('region', { name: 'Primary pick' });
  await expect(primary.getByRole('heading', { level: 3 })).toHaveText(cardTitle('VBIAX'));
  await expect(
    primary.getByText(/^About 60\.00% in stocks, closest to your target of 60\.00%\.$/),
  ).toBeVisible();

  const shortlist = page.getByRole('region', { name: 'Shortlist' });
  const titles = await shortlist.getByRole('heading', { level: 3 }).allTextContents();
  expect(titles.map((t) => t.split(' · ')[0].trim())).toEqual(['VOO', 'VTV', 'VUG', 'VT', 'VASGX']);
  await expect(shortlist.getByText('Broadly diversified.').first()).toBeVisible();

  // Two citation blocks per card; the state depends on what the development database has ingested.
  const cards = page.locator('app-instrument-card');
  await expect(cards).toHaveCount(6);
  for (const card of await cards.all()) {
    const citations = card.locator('.citation');
    await expect(citations).toHaveCount(2);
    await expect(citations.getByRole('heading', { level: 4 })).toHaveText([
      'Investment objective',
      'Principal risks',
    ]);
    for (const citation of await citations.all()) {
      const quoted = await citation.locator('blockquote').count();
      if (quoted === 0) {
        await expect(citation).toContainText('The prospectus has not been loaded yet.');
      } else {
        await expect(citation).toContainText('Summary prospectus, loaded');
      }
      await expect(citation.getByRole('link')).toHaveAttribute('rel', 'noopener noreferrer');
    }
  }

  const panel = page.getByRole('button', { name: 'Why not other funds?' });
  await expect(panel).toHaveAttribute('aria-expanded', 'false');
  await panel.click();
  await expect(
    page.getByText(/\d+ evaluated, \d+ eligible, \d+ inactive not evaluated/),
  ).toBeVisible();
  const vxus = page.getByRole('row').filter({ has: page.getByRole('rowheader', { name: 'VXUS' }) });
  await expect(vxus).toContainText('Not eligible');
  await expect(vxus).toContainText(/Risk level \d of 5 is above your maximum of 4\./);
  await expect(
    page.getByRole('row').filter({ has: page.getByRole('rowheader', { name: 'VBIAX' }) }),
  ).toHaveCount(0);
});

test('a Conservative 1-2 year profile shows that no all-in-one fund fits', async ({ page }) => {
  await signInAs(page, 'investor');
  await recommend(page, CONSERVATIVE_SHORT);

  await expect(
    page.getByRole('note').filter({ hasText: 'No single all-in-one fund fits' }),
  ).toHaveText(
    'No single all-in-one fund fits your horizon and risk level. The shortlist shows the funds that do.',
  );
  await expect(page.getByRole('region', { name: 'Primary pick' })).toHaveCount(0);
  await expect(page.getByRole('region', { name: 'Summary' })).toContainText(
    'Your risk profile is Conservative for a horizon of 1 to 2 years.',
  );
  await expect(
    page.getByRole('region', { name: 'Shortlist' }).getByRole('heading', { level: 3 }),
  ).not.toHaveCount(0);
});

test("another user's recommendation shows as not found", async ({ page, browser, baseURL }) => {
  await signInAs(page, 'investor');
  const url = await recommend(page, P10);

  const admin = await browser.newPage({ baseURL });
  try {
    await signInAs(admin, 'admin');
    await admin.goto(url);
    await expect(admin.getByRole('heading', { level: 1 })).toHaveText('No recommendation found');
    await expect(admin.getByText('VBIAX')).toHaveCount(0);
  } finally {
    await admin.close();
  }
});

test('opening the recommendation URL before asking offers "See matching funds"', async ({
  page,
}) => {
  await signInAs(page, 'investor');
  const result = await submit(page, P10);

  await page.goto(`${result}/recommendation`);
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('No recommendation found');
  await page.getByRole('button', { name: 'See matching funds' }).click();
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Funds that match your profile');
});

test('the recommendation page can be used with the keyboard only', async ({ page }) => {
  await signInAs(page, 'investor');
  const result = await submit(page, P10);

  const button = page.getByRole('button', { name: 'See matching funds' });
  await button.focus();
  await page.keyboard.press('Enter');
  await expect(page).toHaveURL(`${result}/recommendation`);

  const firstCitationLink = page
    .getByRole('region', { name: 'Primary pick' })
    .locator('.citation a')
    .first();
  await firstCitationLink.focus();
  await expect(firstCitationLink).toBeFocused();
  const panel = page.getByRole('button', { name: 'Why not other funds?' });
  await panel.focus();
  await page.keyboard.press('Enter');
  await expect(panel).toHaveAttribute('aria-expanded', 'true');
  await page.keyboard.press('Tab');
  await expect(page.getByRole('button', { name: /Ticker/ })).toBeFocused();
});

test('exploration: similar funds of the primary pick and a risk topic, by rank with excerpts @exploration', async ({
  page,
}) => {
  await signInAs(page, 'investor');
  await recommend(page, P10);

  const explore = page.getByRole('region', { name: 'Explore further' });
  await expect(explore.getByRole('note')).toContainText('Exploration only.');

  const similar = page
    .getByRole('region', { name: 'Primary pick' })
    .getByRole('button', { name: 'Similar funds' });
  await expect(similar).toHaveAttribute('aria-expanded', 'false');
  await similar.click();
  await expect(similar).toHaveAttribute('aria-expanded', 'true');
  const similarPanel = page.getByRole('region', {
    name: 'Eligible funds whose prospectus reads most like VBIAX',
  });
  await expect(similarPanel.getByRole('status')).toHaveCount(0);
  const similarItems = similarPanel.getByRole('listitem');
  expect(await similarItems.count()).toBeLessThanOrEqual(3);
  expect(await similarItems.count()).toBeGreaterThan(0);
  for (const item of await similarItems.all()) {
    await expect(item.locator('blockquote')).not.toBeEmpty();
    await expect(item).not.toContainText('VBIAX ·');
  }

  const chip = explore.getByRole('button', { name: 'Interest rate risk' });
  await chip.click();
  await expect(chip).toHaveAttribute('aria-pressed', 'true');
  const topicPanel = page.getByRole('region', {
    name: 'Eligible funds whose prospectus discusses Interest rate risk most closely',
  });
  await expect(topicPanel.getByRole('status')).toHaveCount(0);
  const topicItems = topicPanel.getByRole('listitem');
  expect(await topicItems.count()).toBeLessThanOrEqual(5);
  expect(await topicItems.count()).toBeGreaterThan(0);
  for (const item of await topicItems.all()) {
    await expect(item.locator('blockquote')).not.toBeEmpty();
  }
});
