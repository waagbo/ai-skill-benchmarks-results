// The documentation at /: its navigation, its live examples, what it gives to copy, and that it names the whole API.
import { expect, test, type Page } from '@playwright/test';
import { existsSync, readFileSync } from 'node:fs';
import { expectFirstPageOfOrders } from './orders.ts';

const SECTIONS = [
  'Getting started',
  'Live example',
  'Columns',
  'Nested tables',
  'Rows from a server',
  'Colours and theme',
  'API',
];
const DEMOS = { 'Plain HTML': '/demo/html', React: '/demo/react', Blazor: '/demo/blazor' };

test('the side navigation leads by keyboard to every section, and on to the demos', async ({ page }) => {
  await page.goto('/');
  const navigation = page.getByRole('navigation');
  await page.keyboard.press('Tab');
  await expect(page.getByRole('link', { name: 'Skip to content' })).toBeFocused();
  await page.keyboard.press('Tab');
  await expect(navigation.getByRole('link', { name: SECTIONS[0] })).toBeFocused();

  for (const name of SECTIONS) {
    const link = navigation.getByRole('link', { name, exact: true });
    await link.focus();
    await page.keyboard.press('Enter');
    await expect(page.getByRole('heading', { level: 2, name, exact: true })).toBeInViewport();
    await expect(link).toHaveAttribute('aria-current', 'location');
  }
  for (const [name, address] of Object.entries(DEMOS)) {
    await expect(navigation.getByRole('link', { name, exact: true })).toHaveAttribute('href', address);
  }
});

test('the live examples work', async ({ page }) => {
  const errors: Error[] = [];
  page.on('pageerror', (error) => errors.push(error));
  await page.goto('/');

  await expectFirstPageOfOrders(page.locator('#live-example'));

  const columns = page.locator('#columns');
  await expect(columns.getByTestId('row').first().getByTestId('cell')).toHaveText([
    'Desk lamp',
    '1,240',
    '349.00',
    '18 Jul 2026',
    'Available',
  ]);
  await columns.locator('[data-field=state]').getByTestId('filter-button').click();
  await columns.locator('[data-testid=filter-option][data-value=gone]').check();
  await expect(columns.getByTestId('row')).toHaveCount(1);

  const nested = page.locator('#nested-tables');
  await nested.getByTestId('open-button').first().click();
  await nested.locator('[data-level="1"]').getByTestId('open-button').first().click();
  await expect(nested.locator('[data-testid=row][data-level="2"]').first()).toBeVisible();

  const server = page.locator('#rows-from-a-server');
  await expect(server.getByTestId('page-info')).toHaveText('1–25 of 10,000');
  await server.getByTestId('page-next').click();
  await expect(server.getByTestId('row').first()).toHaveAttribute('data-row-id', 'ORD-00026');

  const themed = page.locator('#colours-and-theme data-table');
  await expect(themed.getByTestId('row').first()).toBeVisible();
  // Dark although the page is light, with the application's accent and height.
  await expect(themed.locator('.frame')).toHaveCSS('background-color', 'rgb(21, 26, 34)');
  await expect(themed.locator('.scroll')).toHaveCSS('max-height', '192px');

  expect(errors).toEqual([]);
});

const copyable = (page: Page, name: string) => page.locator(`#sample-${name}`).textContent();

test('what there is to copy for plain HTML works as a page of its own', async ({ page }) => {
  await page.goto('/');
  // Getting started, then the code of each live example.
  const samples = await page.locator('#sample-html, code[data-example]').allTextContents();
  expect(samples).toHaveLength(5);

  let sample = '';
  await page.route('**/copied.html', (route) => route.fulfill({ contentType: 'text/html', body: sample }));
  for (sample of samples) {
    await page.goto('/copied.html');
    await expect(page.getByTestId('row').first(), sample).toBeVisible();
    if (sample === samples[0]) await expect(page.getByTestId('cell')).toHaveText(['Desk lamp', '349', 'Notebook', '49']);
  }
});

test('the installation steps point at what the build has made', async ({ page }) => {
  await page.goto('/');
  const react = await copyable(page, 'react-install');
  const blazor = await copyable(page, 'blazor-config');

  expect(existsSync(/npm install "(.+)"/.exec(react!)![1]!)).toBe(true);
  const source = /key="data-table"\s+value="([^"]+)"/.exec(blazor!)![1]!;
  const { version } = JSON.parse(readFileSync('packages/react/package.json', 'utf8')) as { version: string };
  expect(react).toContain(`data-table-react-${version}.tgz`);
  expect(await copyable(page, 'blazor-install')).toContain(`--version ${version}`);
  expect(existsSync(`${source}/DataTable.Blazor.${version}.nupkg`)).toBe(true);
});

/** The names of the members of a TypeScript interface, read from its source. */
function members(file: string, name: string): string[] {
  const body = new RegExp(`export interface ${name} \\{([\\s\\S]*?)\\n\\}`).exec(readFileSync(file, 'utf8'))![1]!;
  return [...body.matchAll(/^ {2}(\w+)\??:/gm)].map((match) => match[1]!);
}

/** Every name written as code in a part of the page. */
const namedIn = async (page: Page, part: string) =>
  (await page.locator(`${part} code`).allTextContents()).map((text) => text.replace(/\(\)$/, ''));

test('the API section names all that the element and the packages have', async ({ page }) => {
  await page.goto('/');
  // Asked of the element itself.
  const element = await page.evaluate(async () => {
    await customElements.whenDefined('data-table');
    const type = customElements.get('data-table') as CustomElementConstructor & { observedAttributes: string[] };
    const css = [...document.createElement('data-table').shadowRoot!.adoptedStyleSheets[0]!.cssRules]
      .map((rule) => rule.cssText)
      .join();
    const own = Object.getOwnPropertyNames(type.prototype).filter((name) => !/^constructor$|Callback$/.test(name));
    return [...own, ...type.observedAttributes, ...new Set(css.match(/--data-table-[a-z-]+/g))];
  });
  expect(element).toContain('reload');
  expect(element).toContain('--data-table-accent');
  const query = 'packages/element/src/query.ts';
  const types = 'packages/element/src/types.ts';
  const razor = readFileSync('packages/blazor/DataTable.Blazor/DataTable.razor', 'utf8');

  const parts: Record<string, string[]> = {
    '#api-element': [...element, 'theme', 'retry'],
    '#api-columns': ['Column', 'Choice', 'NestedTable'].flatMap((name) => members(types, name)),
    '#api-query': ['Query', 'Filter', 'SortedColumn', 'Page'].flatMap((name) => members(query, name)),
    '#api-react': members('packages/react/src/index.ts', 'DataTableProps'),
    '#api-blazor': [
      ...[...razor.matchAll(/\[Parameter[^\n]*\]\s*public .+ (\w+) \{ get; set; \}/g)].map((match) => match[1]!),
      'ReloadAsync',
    ],
  };
  for (const [part, names] of Object.entries(parts)) {
    const named = await namedIn(page, part);
    expect(names.filter((name) => !named.includes(name)), `missing from ${part}`).toEqual([]);
  }
});

test('the page follows light and dark', async ({ page }) => {
  for (const [colorScheme, background] of [
    ['light', 'rgb(255, 255, 255)'],
    ['dark', 'rgb(21, 26, 34)'],
  ] as const) {
    await page.emulateMedia({ colorScheme });
    await page.goto('/');
    await expect(page.locator('body')).toHaveCSS('background-color', background);
    await expect(page.locator('#live-example .frame')).toHaveCSS('background-color', background);
  }
});
