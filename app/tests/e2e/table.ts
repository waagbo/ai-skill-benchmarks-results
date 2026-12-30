/** How the tests find and use the parts of a table, by the `data-testid` of the contract. */
import { expect, type Page } from '@playwright/test';

export const demos = ['html', 'react', 'blazor'] as const;
export const sources = ['browser', 'server'] as const;
export type Demo = (typeof demos)[number];
export type DataSource = (typeof sources)[number];

export async function open(page: Page, demo: Demo, source: DataSource): Promise<void> {
  await page.goto(`/demo/${demo}?source=${source}`);
  // Blazor WebAssembly takes a moment to start.
  await expect(rows(page).first()).toBeVisible({ timeout: 30_000 });
}

export const rows = (page: Page, level = 0) => page.locator(`[data-testid="row"][data-level="${level}"]`);

export const row = (page: Page, id: string) => page.locator(`[data-testid="row"][data-row-id="${id}"]`);

export const header = (page: Page, field: string, level = 0) =>
  page.locator(`[data-testid="header"][data-field="${field}"][data-level="${level}"]`);

export const sortButton = (page: Page, field: string, level = 0) =>
  header(page, field, level).getByTestId('sort-button');

export const filterButton = (page: Page, field: string) => header(page, field).getByTestId('filter-button');

export const option = (page: Page, value: string) =>
  page.locator(`[data-testid="filter-option"][data-value="${value}"]`);

export const openButton = (page: Page, id: string) => row(page, id).getByTestId('open-button');

/** Waits until the table has exactly these rows, in this order. */
export async function expectRows(page: Page, ids: string[], level = 0): Promise<void> {
  await expect
    .poll(() => rows(page, level).evaluateAll((all) => all.map((one) => one.getAttribute('data-row-id'))))
    .toEqual(ids);
}

export async function expectTotal(page: Page, total: number): Promise<void> {
  await expect(page.getByTestId('page-info')).toHaveAttribute('data-total', String(total));
}

export const order = (number: number) => `ORD-${String(number).padStart(5, '0')}`;
export const orders = (...numbers: number[]) => numbers.map(order);
