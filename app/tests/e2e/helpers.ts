import { expect, type Page } from '@playwright/test';

export const DEMOS = ['html', 'react', 'blazor'] as const;
export const SOURCES = ['browser', 'server'] as const;

export async function open(page: Page, demo: string, source: string): Promise<void> {
  await page.goto(`/demo/${demo}?source=${source}`);
  await expect(rows(page).first()).toBeVisible({ timeout: 30_000 });
}

export const rows = (page: Page, level = 0) => page.locator(`[data-testid=row][data-level="${level}"]`);
export const header = (page: Page, field: string, level = 0) => page.locator(`[data-testid=header][data-field=${field}][data-level="${level}"]`);
export const row = (page: Page, id: string) => page.locator(`[data-testid=row][data-row-id="${id}"]`);

export const rowIds = (page: Page, level = 0) => rows(page, level).evaluateAll(list => list.map(node => (node as HTMLElement).dataset['rowId']));

export const column = (page: Page, field: string, level = 0) =>
  rows(page, level).locator(`[data-testid=cell][data-field=${field}]`).allTextContents();

export async function total(page: Page, expected: number): Promise<void> {
  await expect(page.getByTestId('page-info')).toHaveAttribute('data-total', String(expected));
}

export async function openFilter(page: Page, field: string): Promise<void> {
  await header(page, field).getByTestId('filter-button').click();
  await expect(page.getByTestId('filter-panel')).toBeVisible();
}

/** Errors in the console and uncaught exceptions. */
export function watchErrors(page: Page): string[] {
  const errors: string[] = [];
  page.on('console', message => message.type() === 'error' && errors.push(message.text()));
  page.on('pageerror', error => errors.push(String(error)));
  return errors;
}
