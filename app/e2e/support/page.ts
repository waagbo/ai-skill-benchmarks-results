import { readFileSync } from 'node:fs';
import type { Page } from '@playwright/test';

const moduleSource = () => readFileSync(new URL('../../dist/data-table.js', import.meta.url), 'utf8');

/** An empty page with the built component loaded from a real URL, so that it behaves as in an application. */
export async function openBlankPage(page: Page, body = '<data-table></data-table>'): Promise<void> {
  await page.route('http://table.test/**', (route) =>
    route.request().url().includes('/data-table.js')
      ? route.fulfill({ contentType: 'text/javascript', body: moduleSource() })
      : route.fulfill({
          contentType: 'text/html',
          body: `<!doctype html><html lang="en"><head><title>Test</title></head><body><main>${body}</main></body></html>`,
        }),
  );
  await page.goto('http://table.test/');
}

export async function loadComponent(page: Page): Promise<void> {
  await page.addScriptTag({ url: '/data-table.js', type: 'module' });
  await page.evaluate(() => customElements.whenDefined('data-table'));
}

/** A blank page with a table that has the given properties. */
export async function openTable(page: Page, properties: Record<string, unknown>): Promise<void> {
  await openBlankPage(page);
  await loadComponent(page);
  await setProperties(page, properties);
}

export async function setProperties(page: Page, properties: Record<string, unknown>): Promise<void> {
  await page.evaluate((values) => {
    Object.assign(document.querySelector('data-table') as object, values);
  }, properties);
}

export async function readQuery(page: Page): Promise<unknown> {
  return page.evaluate(() => (document.querySelector('data-table') as unknown as { query: unknown }).query);
}
