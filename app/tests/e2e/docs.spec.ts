/** The documentation page: live examples, and a mention of the whole API. */
import { readFileSync } from 'node:fs';
import { expect, test } from '@playwright/test';

const source = (file: string) =>
  readFileSync(new URL(`../../packages/data-table/src/${file}`, import.meta.url), 'utf8');

test('has live examples that work', async ({ page }) => {
  const problems: string[] = [];
  page.on('pageerror', (error) => problems.push(error.message));
  await page.goto('/');
  for (const example of ['orders', 'columns', 'nested', 'server', 'theme']) {
    await expect(page.locator(`#example-${example} [data-testid="row"]`).first()).toBeVisible();
  }
  await page.locator('#example-server [data-testid="page-next"]').click();
  await expect(page.locator('#example-server [data-testid="page-info"]')).toHaveText('26–50 of 10,000');
  await page.locator('#example-nested [data-testid="open-button"]').first().click();
  await expect(page.locator('#example-nested [data-level="1"][data-testid="row"]').first()).toBeVisible();
  expect(problems).toEqual([]);
});

test('links to the sections and the demos', async ({ page }) => {
  await page.goto('/');
  const links = await page.locator('nav a').evaluateAll((all) => all.map((link) => link.getAttribute('href')!));
  for (const link of links) {
    if (link.startsWith('#')) await expect(page.locator(link)).toBeAttached();
    else expect((await page.request.get(link)).status()).toBe(200);
  }
  expect(links).toEqual(expect.arrayContaining(['/demo/html', '/demo/react', '/demo/blazor']));
});

test('mentions every property, event, method and custom property', async ({ page }) => {
  await page.goto('/');
  const text = await page.locator('#api, #theme').evaluateAll((all) => all.map((part) => part.textContent).join());

  const element = source('element.ts');
  const members = [...element.matchAll(/^ {2}(?:get|set) (\w+)\(|^ {2}(reload)\(/gm)].map((m) => m[1] ?? m[2]!);
  expect(members.length).toBeGreaterThan(10);
  const properties = [...new Set(source('styles.ts').match(/--data-table-[a-z-]+[a-z]/g))];
  expect(properties.length).toBeGreaterThan(10);
  const events = [...source('types.ts').matchAll(/^ {2}'?([\w-]+)'?: CustomEvent/gm)].map((m) => m[1]!);
  expect(events).toEqual(['query-change', 'retry']);

  for (const name of [...members, ...properties, ...events]) expect(text, name).toContain(name);
});

test('serves the web component as one module that defines the element', async ({ page, request }) => {
  const script = await request.get('/data-table.js');
  expect(script.headers()['content-type']).toContain('javascript');
  expect(await script.text()).not.toMatch(/\bimport\s*["'{*]/);

  // The basic use of TASK.md, on a page that has nothing else.
  await page.route('**/basic.html', (route) =>
    route.fulfill({
      contentType: 'text/html',
      body: `<!doctype html><html lang="en"><title>Basic</title><data-table></data-table>
        <script type="module" src="/data-table.js"></script>
        <script type="module">
          const table = document.querySelector('data-table');
          table.columns = [
            { field: 'name', header: 'Name' },
            { field: 'price', header: 'Price', type: 'number' },
          ];
          table.rows = [
            { name: 'Desk lamp', price: 349 },
            { name: 'Notebook', price: 49 },
          ];
        </script>`,
    }),
  );
  await page.goto('/basic.html');
  await expect(page.locator('[data-testid="cell"]')).toHaveText(['Desk lamp', '349', 'Notebook', '49']);
  await expect(page.getByTestId('page-info')).toHaveText('1–2 of 2');
  await expect(page.getByTestId('open-button')).toHaveCount(0);
  await page.locator('[data-testid="header"][data-field="price"]').click();
  await expect(page.locator('[data-testid="cell"]').first()).toHaveText('Notebook');
});

test('takes properties that are set before the element is defined', async ({ page }) => {
  await page.route('**/early.html', (route) =>
    route.fulfill({
      contentType: 'text/html',
      body: `<!doctype html><html lang="en"><title>Early</title><data-table page-size="10"></data-table>
        <script>
          const table = document.querySelector('data-table');
          table.columns = [{ field: 'name', header: 'Name' }];
          table.rows = [{ name: 'Desk lamp' }];
        </script>
        <script type="module" src="/data-table.js"></script>`,
    }),
  );
  await page.goto('/early.html');
  await expect(page.locator('[data-testid="cell"]')).toHaveText('Desk lamp');
  await expect(page.getByTestId('page-size')).toHaveValue('10');
});
