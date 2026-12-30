import { expect, test } from '@playwright/test';
import { DEMOS, header, open, row, rowIds, rows, total } from './helpers';

for (const demo of DEMOS) {
  test(`${demo}: a server that cannot be reached, and trying again`, async ({ page }) => {
    await open(page, demo, 'server');
    await page.route('**/api/orders', route => route.abort('connectionrefused'));
    await page.getByTestId('page-next').click();
    await expect(page.getByTestId('table-error')).toBeVisible();
    await expect(rows(page)).toHaveCount(0);
    await expect(page.getByTestId('page-info')).toHaveText('26–50 of 10,000');

    // With other filters the number of rows is not known.
    await page.getByTestId('search').fill('berg');
    await expect(page.getByTestId('table-error')).toBeVisible();
    await expect(page.getByTestId('page-info')).toHaveText('');

    await page.unroute('**/api/orders');
    await page.getByTestId('table-retry').click();
    await expect(page.getByTestId('table-error')).toHaveCount(0);
    await expect(rows(page)).toHaveCount(25);
    await expect(page.getByTestId('search')).toHaveValue('berg');
  });

  test(`${demo}: an error status of the server`, async ({ page }) => {
    await page.route('**/api/orders', route => route.fulfill({ status: 500, body: 'broken' }));
    await page.goto(`/demo/${demo}?source=server`);
    await expect(page.getByTestId('table-error')).toBeVisible({ timeout: 30_000 });
  });

  test(`${demo}: orders that cannot be fetched into the browser`, async ({ page }) => {
    await page.route('**/data/orders*.json', route => route.abort());
    await page.goto(`/demo/${demo}?source=browser`);
    await expect(page.getByTestId('table-error')).toBeVisible({ timeout: 30_000 });
    await expect(page.getByTestId('table-empty')).toHaveCount(0);
    await page.unroute('**/data/orders*.json');
    await page.getByTestId('table-retry').click();
    await expect(rows(page)).toHaveCount(25);
  });

  for (const source of ['browser', 'server']) {
    test(`${demo}, ${source}: only loading until the rows are there`, async ({ page }) => {
      // Note every state that is ever shown.
      await page.addInitScript(() => {
        const seen = new Set<string>();
        (window as never as { seen: Set<string> }).seen = seen;
        const look = () => {
          const root = document.querySelector('data-table')?.shadowRoot;
          root?.querySelectorAll('[data-testid^=table-], [data-testid=row]').forEach(node => seen.add((node as HTMLElement).dataset['testid']!));
          if (root?.querySelector('[data-total="0"]')) seen.add('total-0');
          requestAnimationFrame(look);
        };
        look();
      });
      await page.route(source === 'server' ? '**/api/orders' : '**/data/orders*.json', async route => {
        await new Promise(resolve => setTimeout(resolve, 700));
        await route.continue();
      });
      await page.goto(`/demo/${demo}?source=${source}`);
      await expect(page.getByTestId('table-loading')).toBeVisible({ timeout: 30_000 });
      await expect(rows(page)).toHaveCount(25, { timeout: 30_000 });
      await expect(page.getByTestId('table-loading')).toHaveCount(0);
      expect(await page.evaluate(() => [...(window as never as { seen: Set<string> }).seen].sort())).toEqual(['row', 'table-loading']);
    });
  }

  test(`${demo}: an answer that comes late is ignored`, async ({ page }) => {
    await open(page, demo, 'server');
    await page.route('**/api/orders', async route => {
      const search = route.request().postDataJSON().search as string;
      if (search === 'berg') await new Promise(resolve => setTimeout(resolve, 1500));
      await route.continue().catch(() => {}); // the table has given up on it
    });
    const slow = page.waitForRequest(request => request.postDataJSON()?.search === 'berg');
    await page.getByTestId('search').fill('berg');
    await slow;
    await page.getByTestId('search').fill('nordby');
    // Rows of an earlier search are never shown.
    await expect(rows(page)).toHaveCount(25);
    await page.waitForTimeout(1800);
    const names = await rows(page).locator('[data-field=customer]').allTextContents();
    expect(names.every(name => name.startsWith('Nordby'))).toBe(true);
  });

  test(`${demo}: rows from before a change are not shown while the next are on their way`, async ({ page }) => {
    await open(page, demo, 'server');
    await page.route('**/api/orders', async route => {
      await new Promise(resolve => setTimeout(resolve, 600));
      await route.continue();
    });
    await header(page, 'total').getByTestId('sort-button').click();
    await expect(rows(page)).toHaveCount(0);
    await expect(page.getByTestId('table-loading')).toBeVisible();
    await expect(rows(page)).toHaveCount(25);
    await total(page, 10000);
    expect((await rowIds(page))[0]).not.toBe('ORD-00001');
    await expect(row(page, 'ORD-00001')).toHaveCount(0);
  });
}
