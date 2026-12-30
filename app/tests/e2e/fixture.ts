// A page with nothing but the built component on it, for tests of the component itself.
import { fileURLToPath } from 'node:url';
import type { Page } from '@playwright/test';
import type { Column, NestedTable, View } from '../../packages/data-table/src/types.ts';
import { columns, nested } from '../../demo/shared/columns.ts';
// @ts-expect-error The data generator is plain JavaScript.
import { orders } from '../../data/generate.mjs';

export const ORIGIN = 'http://table.test';
const module_ = fileURLToPath(new URL('../../packages/data-table/dist/data-table.js', import.meta.url));

export const allOrders = orders() as { id: string }[];

export interface Setup {
  columns?: Column[];
  nested?: NestedTable | null;
  rows?: object[];
  label?: string;
  view?: Partial<View>;
  /** Extra CSS of the page. */
  css?: string;
}

export async function open(page: Page, head = '') {
  await page.route(`${ORIGIN}/**`, route => {
    const path = new URL(route.request().url()).pathname;
    if (path === '/data-table.js') return route.fulfill({ path: module_, contentType: 'text/javascript' });
    return route.fulfill({
      contentType: 'text/html; charset=utf-8',
      headers: { 'content-security-policy': "default-src 'self'" },
      body: `<!doctype html><html lang="en"><meta charset="utf-8"><title>Table</title>${head}<script type="module" src="/data-table.js"></script><body></body></html>`,
    });
  });
  await page.goto(`${ORIGIN}/`);
  await page.evaluate(() => customElements.whenDefined('data-table'));
}

/** Puts a table with the orders, or with the given columns and rows, on an empty page. */
export async function mount(page: Page, setup: Setup = {}) {
  await open(page);
  const full = {
    columns,
    nested: setup.columns ? null : nested,
    rows: allOrders.slice(0, 60),
    label: 'Orders',
    ...setup,
  };
  await page.evaluate(({ columns, nested, rows, label, view, css }) => {
    if (css) {
      const sheet = new CSSStyleSheet();
      sheet.replaceSync(css);
      document.adoptedStyleSheets = [sheet];
    }
    const table = document.createElement('data-table') as unknown as HTMLElement & Record<string, unknown>;
    table.label = label;
    table.columns = columns;
    if (nested) table.nested = nested;
    table.rows = rows;
    Object.assign(table, view ?? {});
    document.body.append(table);
  }, full);
}

export const main = (page: Page) => page.locator('[data-testid="row"][data-level="0"]');
export const ids = (page: Page, level = 0) =>
  page.locator(`[data-testid="row"][data-level="${level}"]`).evaluateAll(rows => rows.map(r => r.getAttribute('data-row-id')));
export const header = (page: Page, field: string, level = 0) =>
  page.locator(`[data-testid="header"][data-field="${field}"][data-level="${level}"]`);
export const sortBy = (page: Page, field: string, options: { modifiers?: 'Shift'[] } = {}, level = 0) =>
  header(page, field, level).first().getByTestId('sort-button').click(options);
