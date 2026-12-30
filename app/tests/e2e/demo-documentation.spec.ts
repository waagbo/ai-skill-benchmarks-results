// The documentation page at `/`. The API section is checked against the code, so that a new
// property, event, custom property, prop or parameter cannot be left out of it.
import { readFileSync } from 'node:fs';
import { expect, test } from '@playwright/test';

const source = (path: string) => readFileSync(new URL(`../../${path}`, import.meta.url), 'utf8');
const all = (text: string, pattern: RegExp) => [...new Set([...text.matchAll(pattern)].map(m => m[1]!))];

const element = source('packages/data-table/src/element.ts');
const properties = all(element, /^ {2}set (\w+)\(/gm).concat('view');
const events = ['view-change', 'retry'];
const cssProperties = all(source('packages/data-table/src/styles.ts'), /var\((--data-table-[\w-]+)/g);
const reactProps = all(source('packages/data-table-react/src/index.ts').split('export interface DataTableProps')[1]!.split('\n}')[0]!, /^ {2}(\w+)\??:/gm);
const blazorParameters = all(source('blazor/DataTable.Blazor/DataTable.razor.cs'), /\[Parameter[^\]]*\]\s+public [^\n]*?(\w+) \{ get/g);

test('has the sections of reference/documentation.png and links to the three demos', async ({ page }) => {
  await page.goto('/');
  const sections = ['Getting started', 'Live example', 'Columns', 'Nested tables', 'Rows from a server', 'Colours and theme', 'API'];
  await expect(page.getByRole('heading', { level: 2 })).toHaveText(sections);
  const nav = page.getByRole('navigation');
  for (const name of sections) {
    const link = nav.getByRole('link', { name, exact: true });
    await expect(page.locator((await link.getAttribute('href'))!)).toBeVisible();
  }
  for (const [name, path] of [['Plain HTML', 'html'], ['React', 'react'], ['Blazor', 'blazor']]) {
    await expect(nav.getByRole('link', { name: name!, exact: true })).toHaveAttribute('href', `/demo/${path}`);
  }
  await expect(page.getByRole('heading', { level: 3, name: 'Plain HTML' }).first()).toBeVisible();
  for (const text of ["from 'data-table-react'", '@using DataTable.Blazor', '<DataTable TRow="Order"', 'src="/data-table.js"', 'npm install', 'dotnet add package DataTable.Blazor']) {
    await expect(page.getByText(text).first()).toBeVisible();
  }
});

test('the API section covers every property, event, custom property, prop and parameter', async ({ page }) => {
  expect(properties.length).toBeGreaterThan(10);
  expect(cssProperties.length).toBeGreaterThan(10);
  expect(reactProps.length).toBeGreaterThan(15);
  expect(blazorParameters.length).toBeGreaterThan(15);
  await page.goto('/');
  const names = (id: string) => page.locator(`#${id} tbody th code`).allTextContents();
  expect(await names('api-properties')).toEqual(expect.arrayContaining(properties));
  expect(await names('api-events')).toEqual(events);
  expect((await names('api-css')).sort()).toEqual([...cssProperties].sort());
  expect((await names('api-react')).sort()).toEqual(expect.arrayContaining([...reactProps].sort()));
  expect(await names('api-blazor')).toEqual(expect.arrayContaining(blazorParameters));
});

test('the API section describes every type, with its members', async ({ page }) => {
  const types = source('packages/data-table/src/types.ts');
  const model = source('blazor/DataTable.Blazor/Model.cs');
  const typeNames = all(types, /^export (?:interface|type) (\w+)/gm);
  const members = all(types, /^ {2}(\w+)\??:/gm);
  const blazorNames = all(model, /^public (?:sealed |readonly )?(?:record struct|record|enum) (\w+)/gm);
  const blazorMembers = [
    ...all(model, / (\w+) \{ get;/g),
    // Positional parameters of the records, and the values of the enums.
    ...all(model, /^public sealed record [^(\n]+\(([\s\S]*?)\)[;\n]/gm).flatMap(header =>
      // Without attributes and defaults, the name is the last word of each parameter.
      header.replace(/\[[^\]]*\]|= [^,]*/g, '').split(',').map(parameter => parameter.trim().split(/\s+/).pop()!),
    ),
    ...all(model, /JsonStringEnumMemberName\("\w+"\)\] (\w+)/g),
  ];
  expect(typeNames.length).toBeGreaterThan(10);
  expect(members.length).toBeGreaterThan(10);
  expect(blazorNames.length).toBeGreaterThan(10);
  expect(blazorMembers.length).toBeGreaterThan(30);

  await page.goto('/');
  const described = async (id: string) => ({
    names: await page.locator(`#${id} tbody th code`).allTextContents(),
    // Every word of code in the descriptions.
    words: (await page.locator(`#${id} tbody td code`).allTextContents()).join(' ').split(/\W+/),
  });
  const script = await described('api-types');
  expect(script.names).toEqual(expect.arrayContaining(typeNames));
  expect(script.words).toEqual(expect.arrayContaining(members));
  const blazor = await described('api-blazor-types');
  expect(blazor.names.map(name => name.replace(/<.*/, ''))).toEqual(expect.arrayContaining(blazorNames));
  expect(blazor.words).toEqual(expect.arrayContaining(blazorMembers));
});

test('its examples run on the page', async ({ page }) => {
  const errors: string[] = [];
  page.on('pageerror', error => errors.push(error.message));
  page.on('console', message => {
    if (message.type() === 'error') errors.push(message.text());
  });
  await page.goto('/');
  const tables = page.locator('data-table');
  await expect(tables).toHaveCount(5);
  await expect(page.locator('#live-example data-table').getByTestId('page-info')).toHaveText('1–25 of 10,000');
  await expect(page.locator('#columns data-table').getByTestId('row')).toHaveCount(2);
  const nested = page.locator('#nested-tables data-table');
  await nested.getByTestId('open-button').first().click();
  await expect(nested.locator('[data-testid="row"][data-level="1"]').first()).toBeVisible();
  const server = page.locator('#rows-from-a-server data-table');
  await server.getByTestId('page-next').click();
  await expect(server.getByTestId('page-info')).toHaveText('11–20 of 10,000');
  const themed = page.locator('#colours-and-theme data-table');
  await page.getByRole('button', { name: 'Dark', exact: true }).click();
  await expect(themed).toHaveAttribute('theme', 'dark');
  expect(errors).toEqual([]);
});

test('follows the setting of the operating system and does not scroll sideways on a phone', async ({ page }) => {
  const background = () => page.evaluate(() => getComputedStyle(document.body).backgroundColor);
  await page.emulateMedia({ colorScheme: 'light' });
  await page.goto('/');
  const light = await background();
  await page.emulateMedia({ colorScheme: 'dark' });
  expect(await background()).not.toBe(light);
  await page.setViewportSize({ width: 390, height: 800 });
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(390);
});
