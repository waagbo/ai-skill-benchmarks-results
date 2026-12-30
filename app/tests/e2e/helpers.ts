import { expect, type Page } from '@playwright/test';

export const DEMOS = ['html', 'react', 'blazor'] as const;
export const SOURCES = ['browser', 'server'] as const;

export const rows = (page: Page, level = 0) => page.locator(`[data-testid=row][data-level="${level}"]`);
export const row = (page: Page, id: string) => page.locator(`[data-testid=row][data-row-id="${id}"]`);
export const header = (page: Page, field: string, level = 0) =>
  page.locator(`[data-testid=header][data-field="${field}"][data-level="${level}"]`);
export const sortButton = (page: Page, field: string, level = 0) => header(page, field, level).getByTestId('sort-button');
export const filterButton = (page: Page, field: string) => header(page, field).getByTestId('filter-button');
export const option = (page: Page, value: string) => page.locator(`[data-testid=filter-option][data-value="${value}"]`);

export const rowIds = (page: Page, level = 0) =>
  rows(page, level).evaluateAll((elements) => elements.map((element) => element.getAttribute('data-row-id')!));

export const column = (page: Page, field: string, level = 0) =>
  page.locator(`[data-testid=row][data-level="${level}"] [data-testid=cell][data-field="${field}"]`).allTextContents();

export async function expectTotal(page: Page, total: number, text?: string): Promise<void> {
  await expect(page.getByTestId('page-info')).toHaveAttribute('data-total', String(total));
  if (text) await expect(page.getByTestId('page-info')).toHaveText(text);
}

export async function open(page: Page, demo: string, source: string): Promise<string[]> {
  const problems: string[] = [];
  page.on('console', (message) => {
    if (message.type() === 'error' || message.type() === 'warning') problems.push(message.text());
  });
  page.on('pageerror', (error) => problems.push(String(error)));
  await page.goto(`/demo/${demo}?source=${source}`);
  await expect(rows(page).first()).toBeVisible();
  return problems;
}
