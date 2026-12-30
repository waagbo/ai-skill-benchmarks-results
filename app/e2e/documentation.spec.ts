import { expect, test } from '@playwright/test';
import { readdirSync, readFileSync } from 'node:fs';
import { violations } from './support/axe.js';

const source = (path: string) => readFileSync(new URL(`../${path}`, import.meta.url), 'utf8');
const matches = (text: string, pattern: RegExp) => [
  ...new Set([...text.matchAll(pattern)].map((match) => match[1])),
];
const views = readdirSync(new URL('../packages/table/src/view', import.meta.url))
  .map((file) => source(`packages/table/src/view/${file}`))
  .concat(source('packages/table/src/data-table.ts'))
  .join();

const reactProps = matches(
  source('packages/react/src/index.tsx').split('export interface DataTableProps {')[1]?.split('\n}')[0] ?? '',
  /^ {2}(\w+)\??:/gm,
);
const blazor = source('dotnet/DataTable.Blazor/DataTable.razor');
const blazorMembers = [
  ...matches(blazor, /\[Parameter[^\]]*\] public [^;{]+? (\w+) \{ get; set; \}/g),
  ...matches(blazor, /public async Task (\w+Async)\(\)/g).filter((name) => name !== 'DisposeAsync'),
];
const properties = matches(views, /(--data-table-[a-z-]+)/g);
const parts = matches(views, /(?:part: |'part': )'([a-z-]+)'/g);

test('has the sidebar, the sections and the demo links of the reference', async ({ page }) => {
  await page.goto('/');
  const nav = page.getByRole('navigation');

  await expect(nav.getByRole('link')).toHaveText([
    'Getting started',
    'Live example',
    'Columns',
    'Nested tables',
    'Rows from a server',
    'Colours and theme',
    'API',
    'Plain HTML',
    'React',
    'Blazor',
  ]);
  for (const link of await nav.getByRole('link').all()) {
    const target = (await link.getAttribute('href')) as string;
    if (target.startsWith('#')) await expect(page.locator(target)).toBeVisible();
    else expect((await page.request.get(target)).ok(), target).toBe(true);
  }
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Data table');
  await expect(page.getByRole('link', { name: 'Open the demo' })).toHaveCount(3);
});

test('has live examples', async ({ page }) => {
  await page.goto('/');
  const example = (label: string) =>
    page.locator('data-table').filter({ has: page.getByRole('table', { name: label }) });

  await expect(example('Orders').getByTestId('row').first()).toHaveAttribute('data-row-id', 'ORD-00001');
  await expect(example('Products').getByTestId('row')).toHaveCount(3);
  await expect(example('Orders from the server').getByTestId('page-info')).toHaveText('1–10 of 10,000');
  await page.getByRole('button', { name: 'Dark', exact: true }).click();
  await expect(example('Products').locator('[part="frame"]')).toHaveCSS(
    'background-color',
    'rgb(22, 27, 34)',
  );
});

test('names every public member of the element, React and Blazor', async ({ page }) => {
  await page.goto('/');
  await expect(page.getByTestId('row').first()).toBeVisible();
  const elementMembers = await page.evaluate(() =>
    Object.getOwnPropertyNames(customElements.get('data-table')?.prototype).filter(
      (name) => name !== 'constructor' && !name.endsWith('Callback'),
    ),
  );
  const documented = async (section: string) =>
    (await page.locator(`#${section} code`).allTextContents()).join(' ');
  const missing = async (section: string, names: (string | undefined)[]) => {
    const text = await documented(section);
    return names.filter((name) => !new RegExp(`(^|[^\\w-])${name}($|[^\\w-])`).test(text));
  };

  // Guards against a pattern above that finds nothing.
  expect([
    elementMembers.length,
    reactProps.length,
    blazorMembers.length,
    properties.length,
    parts.length,
  ]).toEqual([13, 17, 16, 11, 20]);
  expect(
    await missing('api-element', [...elementMembers, 'data-table-query-change', 'data-table-retry']),
  ).toEqual([]);
  expect(await missing('api-react', reactProps)).toEqual([]);
  expect(await missing('api-blazor', blazorMembers)).toEqual([]);
  expect(await missing('theme', [...properties, ...parts])).toEqual([]);
});

for (const colorScheme of ['light', 'dark'] as const) {
  test(`has no accessibility violations in ${colorScheme}`, async ({ page }) => {
    await page.emulateMedia({ colorScheme });
    await page.goto('/');
    await expect(page.getByTestId('row').first()).toBeVisible();

    expect(await violations(page)).toEqual([]);
  });
}
