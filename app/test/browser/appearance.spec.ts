// Light, dark, the application's colours and the Format language, seen on the plain HTML demo.
import { expect, test, type Locator, type Page } from '@playwright/test';

async function openOrders(page: Page) {
  await page.goto('/demo/html');
  await expect(page.getByTestId('row')).toHaveCount(25);
}

const setTheme = (page: Page, theme: 'light' | 'dark' | undefined) =>
  page.locator('data-table').evaluate((table, theme) => {
    (table as HTMLElementTagNameMap['data-table']).theme = theme;
  }, theme);

const setLocale = (page: Page, locale: string | undefined) =>
  page.locator('data-table').evaluate((table, locale) => {
    (table as HTMLElementTagNameMap['data-table']).locale = locale;
  }, locale);

const colourOf = (locator: Locator) => locator.evaluate((element) => getComputedStyle(element).color);

/** The colour behind an element: its own, or else the nearest one around it. */
const backgroundOf = (locator: Locator) =>
  locator.evaluate((element) => {
    for (let around: Element | null = element; around; around = around.parentElement) {
      const colour = getComputedStyle(around).backgroundColor;
      if (colour !== 'rgba(0, 0, 0, 0)') return colour;
    }
    throw new Error('Nothing behind the element has a colour');
  });

/** The WCAG contrast ratio of two `rgb(…)` colours. */
function contrast(one: string, other: string): number {
  const luminance = (colour: string) => {
    const [red, green, blue] = colour.match(/[\d.]+/g)!.map((channel) => {
      const value = Number(channel) / 255;
      return value <= 0.04045 ? value / 12.92 : ((value + 0.055) / 1.055) ** 2.4;
    });
    return 0.2126 * red! + 0.7152 * green! + 0.0722 * blue!;
  };
  const [low, high] = [luminance(one), luminance(other)].sort((a, b) => a - b);
  return (high! + 0.05) / (low! + 0.05);
}

test('the table follows the operating system until a theme is chosen', async ({ page }) => {
  await page.emulateMedia({ colorScheme: 'light' });
  await openOrders(page);
  const cell = page.getByTestId('cell').first();
  const shade = async () => (contrast(await backgroundOf(cell), 'rgb(0, 0, 0)') > 10 ? 'light' : 'dark');

  expect(await shade()).toBe('light');
  await page.emulateMedia({ colorScheme: 'dark' });
  expect(await shade()).toBe('dark');

  await setTheme(page, 'light');
  expect(await shade()).toBe('light');
  await page.emulateMedia({ colorScheme: 'light' });
  await setTheme(page, 'dark');
  expect(await shade()).toBe('dark');
  await setTheme(page, undefined);
  expect(await shade()).toBe('light');
});

test('the demo pages follow a dark operating system too', async ({ page }) => {
  await page.emulateMedia({ colorScheme: 'dark' });
  for (const address of ['/', '/demo/html', '/demo/react', '/demo/blazor']) {
    await page.goto(address);
    const heading = page.getByRole('heading', { level: 1 });
    const background = await backgroundOf(heading);
    expect(contrast(background, 'rgb(0, 0, 0)')).toBeLessThan(2);
    expect(contrast(await colourOf(heading), background)).toBeGreaterThanOrEqual(4.5);
  }
});

for (const demo of ['html', 'react', 'blazor']) {
  for (const source of ['browser', 'server']) {
    test(`the whole table is in a 720 px window: ${demo} demo, ${source} source`, async ({ page }) => {
      await page.setViewportSize({ width: 1280, height: 720 });
      await page.goto(`/demo/${demo}?source=${source}`);
      await expect(page.getByTestId('row')).toHaveCount(25);
      await expect(page.getByTestId('page-next')).toBeInViewport({ ratio: 1 });
      expect(await page.evaluate(() => document.documentElement.scrollHeight)).toBeLessThanOrEqual(720);
    });
  }
}

for (const colorScheme of ['light', 'dark'] as const) {
  test(`text, status dots and focus outlines are readable in ${colorScheme}`, async ({ page }) => {
    await page.emulateMedia({ colorScheme });
    await openOrders(page);
    const cell = page.getByTestId('cell').first();
    const header = page.getByTestId('header').first();
    const background = await backgroundOf(cell);
    for (const text of [cell, header]) {
      expect(contrast(await colourOf(text), await backgroundOf(text))).toBeGreaterThanOrEqual(4.5);
    }

    await page.keyboard.press('Tab');
    const outline = await page.locator('data-table').evaluate((table) => {
      const { outlineStyle, outlineColor } = getComputedStyle(table.shadowRoot!.activeElement!);
      return { outlineStyle, outlineColor };
    });
    // `auto` is the browser's own ring, which ignores the theme.
    expect(outline.outlineStyle).toBe('solid');
    expect(contrast(outline.outlineColor, background)).toBeGreaterThanOrEqual(3);

    await page.locator('data-table').evaluate((table) => {
      const statuses = ['New', 'Packed', 'Shipped', 'Delivered', 'Returned'];
      (table as HTMLElementTagNameMap['data-table']).rows = statuses.map((status) => ({ id: status, status }));
    });
    const dots = page.locator('[data-testid=cell][data-field=status] [aria-hidden]');
    await expect(dots).toHaveCount(5);
    for (const dot of await dots.all()) {
      expect(contrast(await backgroundOf(dot), background)).toBeGreaterThanOrEqual(3);
    }

    await page.locator('data-table').evaluate((table) => {
      (table as HTMLElementTagNameMap['data-table']).rows = [];
    });
    const explanation = page.getByText('No rows match');
    expect(contrast(await colourOf(explanation), background)).toBeGreaterThanOrEqual(4.5);
  });
}

test('an application changes the colours with custom properties', async ({ page }) => {
  await page.emulateMedia({ colorScheme: 'light' });
  await openOrders(page);
  const cell = page.getByTestId('cell').first();
  await page.addStyleTag({
    content: `data-table {
      --data-table-background: rgb(10, 20, 30);
      --data-table-text: light-dark(rgb(1, 2, 3), rgb(4, 5, 6));
    }`,
  });

  expect(await backgroundOf(cell)).toBe('rgb(10, 20, 30)');
  expect(await colourOf(cell)).toBe('rgb(1, 2, 3)');
  await setTheme(page, 'dark');
  expect(await backgroundOf(cell)).toBe('rgb(10, 20, 30)');
  expect(await colourOf(cell)).toBe('rgb(4, 5, 6)');
});

test('the format language changes how numbers and dates are written, and nothing else', async ({ page }) => {
  await openOrders(page);
  const rows = page.getByTestId('row');
  const cells = rows.first().getByTestId('cell');
  const asInTheImages = ['ORD-00001', 'Berg Books', 'Poland', 'Packed', '18 Jul 2026', '–', '5,888.00'];

  await setLocale(page, 'de-DE');
  await expect(cells).toHaveText(['ORD-00001', 'Berg Books', 'Poland', 'Packed', '18. Juli 2026', '–', '5.888,00']);
  await expect(rows.last()).toHaveAttribute('data-row-id', 'ORD-00025');
  await expect(page.getByTestId('header').last()).toHaveText('Total');
  const pageInfo = page.getByTestId('page-info');
  await expect(pageInfo).toHaveText('1–25 of 10.000');

  // A language with digits of its own. The page sizes are written in them, and keep their values.
  await setLocale(page, 'ar-EG');
  const pageSize = page.getByTestId('page-size');
  await expect(pageSize.locator('option:checked')).toHaveText('٢٥');
  await expect(pageSize).toHaveValue('25');

  await setLocale(page, undefined);
  await expect(cells).toHaveText(asInTheImages);
  await expect(pageInfo).toHaveText('1–25 of 10,000');
  await expect(pageSize.locator('option:checked')).toHaveText('25');
});

test('theme and locale work as attributes, and as properties set before the element is defined', async ({ page }) => {
  await page.emulateMedia({ colorScheme: 'light' });
  await page.goto('/');
  await page.evaluate(() => {
    const early = document.createElement('data-table');
    Object.assign(early, {
      theme: 'dark',
      locale: 'de-DE',
      columns: [{ field: 'sent', header: 'Sent', type: 'date' }],
      rows: [{ sent: '2026-07-18' }],
    });
    document.body.replaceChildren(early);
  });
  await page.addScriptTag({ type: 'module', url: '/data-table.js' });
  const table = page.locator('data-table');
  const cell = page.getByTestId('cell');

  await expect(cell).toHaveText('18. Juli 2026');
  await expect(table).toHaveAttribute('theme', 'dark');
  expect(contrast(await backgroundOf(cell), 'rgb(0, 0, 0)')).toBeLessThan(2);

  await table.evaluate((element) => {
    element.setAttribute('theme', 'light');
    element.setAttribute('locale', 'en-US');
  });
  await expect(cell).toHaveText('Jul 18, 2026');
  expect(contrast(await backgroundOf(cell), 'rgb(0, 0, 0)')).toBeGreaterThan(10);
});
