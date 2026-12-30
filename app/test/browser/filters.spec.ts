// The Column filters and the Active filters. The expected orders were worked out from data/orders.json apart from
// the table.
import { expect, test, type Page } from '@playwright/test';

/** The parts of the table that the filters are about. */
function parts(page: Page) {
  const header = (field: string) => page.locator(`[data-testid=header][data-level="0"][data-field=${field}]`);
  return {
    header,
    button: (field: string) => header(field).getByTestId('filter-button'),
    panel: page.getByTestId('filter-panel'),
    text: page.getByTestId('filter-text'),
    from: page.getByTestId('filter-from'),
    to: page.getByTestId('filter-to'),
    option: (value: string) => page.locator(`[data-testid=filter-option][data-value=${value}]`),
    chips: page.getByRole('list', { name: 'Active filters' }).getByRole('listitem'),
    clear: page.getByTestId('filter-clear'),
    info: page.getByTestId('page-info'),
    rows: page.getByTestId('row'),
    search: page.getByTestId('search'),
  };
}

for (const demo of ['html', 'react', 'blazor']) {
  test(`the ${demo} demo filters by text and by status together with the search, with both sources`, async ({ page }) => {
    const { button, text, option, chips, clear, info, rows, search } = parts(page);
    for (const source of ['browser', 'server']) {
      await page.goto(`/demo/${demo}?source=${source}`);
      await expect(info).toHaveText('1–25 of 10,000');
      await expect(clear).toHaveCount(0);

      await button('customer').click();
      await text.pressSequentially('BeRg');
      await expect(info).toHaveText('1–25 of 1,293');
      await expect(rows.first()).toHaveAttribute('data-row-id', 'ORD-00001');
      await expect(chips).toHaveText(['Customer: “BeRg”×']);

      await button('status').click();
      await option('Delivered').click();
      await option('Shipped').click();
      await expect(info).toHaveText('1–25 of 515');
      await expect(info).toHaveAttribute('data-total', '515');
      await expect(rows.first()).toHaveAttribute('data-row-id', 'ORD-00052');
      // In the order of the Choices, whatever the order they were chosen in.
      await expect(chips).toHaveText(['Customer: “BeRg”×', 'Status: Shipped, Delivered×']);

      await search.fill('desk lamp');
      await expect(info).toHaveText('1–25 of 188');

      await clear.click();
      await expect(info).toHaveText('1–25 of 10,000');
      await expect(chips).toHaveCount(0);
      await expect(clear).toHaveCount(0);
      await expect(search).toHaveValue('');
    }
  });
}

test('every column has a filter, and one panel is open at a time', async ({ page }) => {
  const { button, panel, text, option, info } = parts(page);
  await page.goto('/demo/html');
  await expect(info).toHaveText('1–25 of 10,000');
  for (const field of ['id', 'customer', 'country', 'status', 'ordered', 'delivered', 'total']) {
    await expect(button(field)).toHaveCount(1);
  }
  await expect(panel).toHaveCount(0);

  await button('customer').click();
  await expect(panel).toHaveCount(1);
  await expect(panel).toHaveAccessibleName('Filter Customer');
  await expect(text).toBeFocused();
  await expect(button('customer')).toHaveAttribute('aria-expanded', 'true');

  await button('status').click();
  await expect(panel).toHaveCount(1);
  await expect(panel).toHaveAccessibleName('Filter Status');
  await expect(text).toHaveCount(0);
  await expect(button('customer')).toHaveAttribute('aria-expanded', 'false');
  await expect(page.getByTestId('filter-option')).toHaveCount(5);
  await expect(option('New')).toBeFocused();

  // Its button closes it too.
  await button('status').click();
  await expect(panel).toHaveCount(0);
  await expect(button('status')).toBeFocused();

  // Nested tables have no filters.
  await page.locator('[data-testid=row][data-row-id=ORD-00005]').getByTestId('open-button').click();
  await expect(page.locator('[data-testid=header][data-level="1"]').getByTestId('filter-button')).toHaveCount(0);
});

test('Escape or a click elsewhere closes the panel, keeps what was entered and returns focus', async ({ page }) => {
  const { button, panel, text, option, info, search, header } = parts(page);
  await page.goto('/demo/html');
  const colour = (field: string) => button(field).evaluate((element) => getComputedStyle(element).color);
  const plain = await colour('customer');

  await button('customer').click();
  await text.pressSequentially('berg');
  await page.keyboard.press('Escape');
  await expect(panel).toHaveCount(0);
  await expect(button('customer')).toBeFocused();
  await expect(info).toHaveText('1–25 of 1,293');
  // A filtered column's button stands out, to the eye and by name.
  expect(await colour('customer')).not.toBe(plain);
  expect(await colour('country')).toBe(plain);
  await expect(button('customer')).toHaveAccessibleName('Filter Customer (active)');
  await expect(button('country')).toHaveAccessibleName('Filter Country');
  // The heading keeps its own name.
  await expect(header('customer')).toHaveAccessibleName('Customer');

  await button('customer').click();
  await expect(text).toHaveValue('berg');
  // A click in the panel leaves it open.
  await panel.getByText('Customer', { exact: true }).click();
  await expect(panel).toHaveCount(1);
  // And focus with it, so that Tab leads on to the field.
  await page.keyboard.press('Tab');
  await expect(text).toBeFocused();
  // On a cell, on the page information and outside the table.
  for (const elsewhere of [page.getByTestId('cell').nth(30), info, page.getByRole('heading', { level: 1 })]) {
    await elsewhere.click();
    await expect(panel).toHaveCount(0);
    await expect(button('customer')).toBeFocused();
    await button('customer').click();
  }
  // A click on a control does what it is for, and focus stays there.
  await search.click();
  await expect(panel).toHaveCount(0);
  await expect(search).toBeFocused();

  await button('status').click();
  await option('Packed').click();
  await page.keyboard.press('Escape');
  await expect(button('status')).toBeFocused();
  await button('status').click();
  await expect(option('Packed')).toBeChecked();
  await option('Packed').click();
  await expect(option('Packed')).not.toBeChecked();
  // Nothing chosen means no filter.
  await expect(info).toHaveText('1–25 of 1,293');
  await expect(button('status')).toHaveAccessibleName('Filter Status');
});

test('the filters work from the keyboard, and Tab out of a panel closes it', async ({ page }) => {
  const { button, panel, text, option, info, header } = parts(page);
  await page.goto('/demo/html');
  await button('status').focus();
  await page.keyboard.press('Enter');
  await expect(option('New')).toBeFocused();
  await page.keyboard.press('Tab');
  await page.keyboard.press('Tab');
  await expect(option('Shipped')).toBeFocused();
  await page.keyboard.press('Space');
  await expect(info).toHaveText('1–25 of 2,056');
  for (let i = 0; i < 3; i++) await page.keyboard.press('Tab');
  await expect(panel).toHaveCount(0);
  await expect(header('ordered').getByTestId('sort-button')).toBeFocused();

  await button('customer').focus();
  await page.keyboard.press('Space');
  await expect(text).toBeFocused();
  // Back to the button, which is still the panel's own.
  await page.keyboard.press('Shift+Tab');
  await expect(button('customer')).toBeFocused();
  await expect(panel).toHaveCount(1);
  await page.keyboard.press('Shift+Tab');
  await expect(panel).toHaveCount(0);
  await expect(header('customer').getByTestId('sort-button')).toBeFocused();
});

test('Active filters are removed one by one or all at once, showing the first page and keeping the Sort order', async ({
  page,
}) => {
  const { button, panel, text, option, chips, clear, info, search, header } = parts(page);
  await page.goto('/demo/html');
  const total = header('total');
  await total.getByTestId('sort-button').click();
  const next = page.getByTestId('page-next');

  // A search alone can be cleared too.
  await search.fill('desk lamp');
  await expect(clear).toHaveText('Clear all');
  await expect(chips).toHaveCount(0);

  await next.click();
  await button('customer').click();
  await text.fill('berg');
  await expect(info).toHaveText(/^1–25 of /);
  await button('status').click();
  await option('Shipped').click();
  await option('Delivered').click();
  await next.click();
  await expect(info).toHaveText('26–50 of 188');

  await page.getByRole('button', { name: 'Remove filter Customer: “berg”' }).focus();
  await page.keyboard.press('Enter');
  await expect(chips).toHaveText(['Status: Shipped, Delivered×']);
  await expect(info).toHaveText('1–25 of 1,540');
  // Focus moves on to the next filter, and from the last one to the search.
  const last = page.getByRole('button', { name: 'Remove filter Status: Shipped, Delivered' });
  await expect(last).toBeFocused();
  await page.keyboard.press('Enter');
  await expect(chips).toHaveCount(0);
  await expect(search).toBeFocused();
  await expect(info).toHaveText('1–25 of 2,319');
  await button('status').click();
  await expect(option('Shipped')).not.toBeChecked();
  await option('Shipped').click();

  await next.click();
  await clear.focus();
  await page.keyboard.press('Enter');
  await expect(panel).toHaveCount(0);
  await expect(info).toHaveText('1–25 of 10,000');
  await expect(search).toBeFocused();
  await expect(search).toHaveValue('');
  await expect(total).toHaveAttribute('aria-sort', 'ascending');
});

test('new columns from the application leave an open panel and what is typed in it', async ({ page }) => {
  const { button, panel, text, chips, info } = parts(page);
  await page.goto('/demo/html');
  const rewrite = (header: string) =>
    page.locator('data-table').evaluate((element, header) => {
      const table = element as HTMLElementTagNameMap['data-table'];
      table.columns = table.columns.map((column) => (column.field === 'customer' ? { ...column, header } : column));
    }, header);

  await button('customer').click();
  await text.pressSequentially('be');
  await rewrite('Customer');
  await expect(text).toBeFocused();
  await rewrite('Buyer');
  await expect(panel).toHaveAccessibleName('Filter Buyer');
  await expect(text).toBeFocused();
  await page.keyboard.type('rg');
  await expect(info).toHaveText('1–25 of 1,293');
  await expect(chips).toHaveText(['Buyer: “berg”×']);
  await expect(button('customer')).toHaveAttribute('aria-expanded', 'true');

  // A column that is gone takes its filter with it.
  await page.locator('data-table').evaluate((element) => {
    const table = element as HTMLElementTagNameMap['data-table'];
    table.columns = table.columns.filter((column) => column.field !== 'customer');
  });
  await expect(panel).toHaveCount(0);
  await expect(chips).toHaveCount(0);
  await expect(info).toHaveText('1–25 of 10,000');
});

test('a table in a shadow root of the application gets focus back from a click on nothing', async ({ page }) => {
  await page.goto('/');
  await page.addScriptTag({ type: 'module', url: '/data-table.js' });
  await page.evaluate(() => {
    const table = document.createElement('data-table');
    table.columns = [{ field: 'name', header: 'Name' }];
    table.rows = [{ name: 'Desk lamp' }];
    const host = document.createElement('div');
    const text = document.createElement('p');
    text.textContent = 'Elsewhere';
    host.attachShadow({ mode: 'open' }).append(text, table);
    document.body.replaceChildren(host);
  });
  const { panel } = parts(page);
  const button = page.getByTestId('filter-button');
  await button.click();
  await page.getByText('Elsewhere').click();
  await expect(panel).toHaveCount(0);
  await expect(button).toBeFocused();
});

for (const demo of ['html', 'react', 'blazor']) {
  test(`the ${demo} demo narrows numbers and dates with a range, with both sources`, async ({ page }) => {
    const { button, header, option, from, to, chips, clear, info, rows, search } = parts(page);
    for (const source of ['browser', 'server']) {
      await page.goto(`/demo/${demo}?source=${source}`);
      await expect(info).toHaveText('1–25 of 10,000');

      // The case of the images.
      await search.fill('berg');
      await button('status').click();
      await option('Shipped').click();
      await option('Delivered').click();
      await button('total').click();
      await from.pressSequentially('5000');
      await to.pressSequentially('20000');
      await header('total').getByTestId('sort-button').click();
      await header('total').getByTestId('sort-button').click();
      await expect(info).toHaveText('1–25 of 246');
      for (const [i, id] of ['ORD-06499', 'ORD-06340', 'ORD-01086', 'ORD-00749'].entries()) {
        await expect(rows.nth(i)).toHaveAttribute('data-row-id', id);
      }
      await expect(chips).toHaveText(['Status: Shipped, Delivered×', 'Total: 5,000.00 – 20,000.00×']);
      await expect(button('total')).toHaveAccessibleName('Filter Total (active)');
      await clear.click();
      await expect(info).toHaveText('1–25 of 10,000');
      await expect(chips).toHaveCount(0);

      await button('ordered').click();
      await from.fill('2026-03-01');
      await to.fill('2026-03-31');
      await expect(info).toHaveText('1–25 of 906');
      await expect(chips).toHaveText(['Ordered: 1 Mar 2026 – 31 Mar 2026×']);
    }
  });
}

test('a range works at once, with one end or two, and an Empty value is in none', async ({ page }) => {
  const { button, panel, from, to, chips, info } = parts(page);
  await page.goto('/demo/html');

  await button('total').click();
  await expect(from).toBeFocused();
  await expect(from).toHaveAccessibleName('From');
  await expect(from).toHaveAttribute('type', 'number');
  await expect(to).toHaveAccessibleName('To');
  await from.pressSequentially('5000');
  await expect(info).toHaveText('1–25 of 6,819');
  await expect(chips).toHaveText(['Total: from 5,000.00×']);
  await to.pressSequentially('20000');
  await expect(info).toHaveText('1–25 of 4,608');
  await from.fill('');
  await expect(info).toHaveText('1–25 of 7,789');
  await expect(chips).toHaveText(['Total: up to 20,000.00×']);
  // A from above the to matches nothing.
  await from.fill('30000');
  await expect(page.getByTestId('table-empty')).toBeVisible();
  await expect(info).toHaveAttribute('data-total', '0');

  // Closing keeps what was entered.
  await page.keyboard.press('Escape');
  await button('total').click();
  await expect(from).toHaveValue('30000');
  await expect(to).toHaveValue('20000');
  await from.fill('5000');
  await page.locator('data-table').evaluate((element) => element.setAttribute('locale', 'nb-NO'));
  await expect(chips).toHaveText(['Total: 5 000,00 – 20 000,00×']);
  await page.locator('data-table').evaluate((element) => element.removeAttribute('locale'));
  await page.getByRole('button', { name: 'Remove filter Total: 5,000.00 – 20,000.00' }).click();
  await expect(info).toHaveText('1–25 of 10,000');
  await button('total').click();
  await expect(from).toHaveValue('');
  await expect(to).toHaveValue('');

  // 6,043 orders have no Delivered date.
  await button('delivered').click();
  await expect(panel).toHaveCount(1);
  await expect(from).toHaveAttribute('type', 'date');
  await to.fill('2026-12-31');
  await expect(info).toHaveText('1–25 of 3,957');
  await expect(chips).toHaveText(['Delivered: up to 31 Dec 2026×']);
  await to.fill('');
  await from.fill('2026-12-01');
  await expect(info).toHaveText('1–25 of 245');
  await expect(chips).toHaveText(['Delivered: from 1 Dec 2026×']);
  // A year not yet typed to the end is that year, not one of the last century.
  await from.fill('0002-12-01');
  await expect(chips).toHaveText(['Delivered: from 1 Dec 2×']);
});

test('the ends of a range are typed and left from the keyboard', async ({ page, browserName }) => {
  // It shows the parts of a date typed into it, and gives no value: on a page with a bare date field too.
  test.skip(browserName === 'webkit', 'The WebKit that Playwright builds for Linux takes no date from the keyboard');
  const { button, panel, from, to, info } = parts(page);
  await page.goto('/demo/html');
  await button('ordered').focus();
  await page.keyboard.press('Enter');
  await expect(from).toBeFocused();
  // Month, day and year, as this browser writes a date. A year has no more than four digits.
  await page.keyboard.type('03012026');
  await expect(from).toHaveValue('2026-03-01');
  await expect(info).toHaveText('1–25 of 8,252');
  // Through the parts of the one field into the other.
  for (let i = 0; i < 6 && !(await to.evaluate((input) => input.matches(':focus'))); i++) {
    await page.keyboard.press('Tab');
  }
  await expect(to).toBeFocused();
  await page.keyboard.type('03312026');
  await expect(info).toHaveText('1–25 of 906');
  for (let i = 0; i < 6 && (await panel.count()); i++) await page.keyboard.press('Tab');
  await expect(panel).toHaveCount(0);
});

for (const [change, header] of [
  ['equal to before', 'Order'],
  ['with another column changed', 'No.'],
]) {
  test(`columns written anew, ${change}, do not disturb a half-typed date`, async ({ page, browserName }) => {
    test.skip(browserName === 'webkit', 'The WebKit that Playwright builds for Linux takes no date from the keyboard');
    const { button, from, header: heading } = parts(page);
    await page.goto('/demo/html');
    await button('ordered').click();
    // Month and day, then the application renders and writes its columns again, then the year.
    await page.keyboard.type('0718');
    await page.locator('data-table').evaluate((element, header) => {
      const table = element as HTMLElementTagNameMap['data-table'];
      table.columns = table.columns.map((column) => (column.field === 'id' ? { ...column, header: header! } : { ...column }));
    }, header);
    await expect(heading('id')).toHaveText(header!);
    await page.keyboard.type('2026');

    await expect(from).toHaveValue('2026-07-18');
    const fields = await page.getByTestId('header').evaluateAll((all) => all.map((cell) => cell.getAttribute('data-field')));
    expect(fields).toEqual(['id', 'customer', 'country', 'status', 'ordered', 'delivered', 'total']);
  });
}
