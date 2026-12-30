// Measures the speed limits of TASK.md in Chromium against the running demo: `npm start`, then `npm run measure`.
// DATA_TABLE_PORT says where the demo is. Fails when a limit is exceeded.
import { chromium } from '@playwright/test';

const address = `http://localhost:${process.env.DATA_TABLE_PORT ?? '5090'}`;
const LIMITS = {
  'change to all rows': 500,
  'rows after a jump': 200,
  'sort with all rows': 300,
  'sort with 25 rows': 300,
  'search with all rows': 300,
  'search with 25 rows': 300,
  'filter with all rows': 300,
  'filter with 25 rows': 300,
};
/** Each column sorted ascending and descending, then by a second column too, which is a Shift-click. */
const SORTS = [
  ...['id', 'customer', 'country', 'status', 'ordered', 'delivered', 'total'].flatMap((field) => [{ sort: field }, { sort: field }]),
  { sort: 'country' },
  { sort: 'customer', shift: true },
];
/**
 * What the search field then holds, and how many orders match it: in their own values or in their items, none, and all
 * of them. They are searched in the Sort order that SORTS leaves, so each search is followed by sorting its matches.
 */
const SEARCHES = [
  ['b', 7566],
  ['be', 1293],
  ['berg bikes', 196],
  ['desk lamp', 2319],
  ['zzz', 0],
  ['o', 10000],
  ['a', 9697],
  ['', 10000],
].map(([search, total]) => ({ search, total }));
/**
 * Changes to the Column filters in turn, text or an end of a range typed or a Choice clicked, and how many orders match
 * after each. They end without filters.
 */
const FILTERS = [
  { filter: 'customer', text: 'b', total: 4474 },
  { filter: 'customer', text: 'berg', total: 1293 },
  { filter: 'status', option: 'Shipped', total: 290 },
  { filter: 'status', option: 'Delivered', total: 515 },
  { filter: 'customer', text: '', total: 3994 },
  { filter: 'status', option: 'Shipped', total: 1938 },
  { filter: 'status', option: 'Delivered', total: 10000 },
  { filter: 'customer', text: 'zzz', total: 0 },
  { filter: 'customer', text: '', total: 10000 },
  { filter: 'country', text: 'land', total: 4973 },
  { filter: 'country', text: '', total: 10000 },
  { filter: 'total', end: 'from', text: '5000', total: 6819 },
  { filter: 'total', end: 'to', text: '20000', total: 4608 },
  { filter: 'total', end: 'from', text: '', total: 7789 },
  { filter: 'total', end: 'to', text: '', total: 10000 },
  { filter: 'ordered', end: 'from', text: '2026-03-01', total: 8252 },
  { filter: 'ordered', end: 'to', text: '2026-03-31', total: 906 },
  { filter: 'ordered', end: 'from', text: '', total: 2654 },
  { filter: 'ordered', end: 'to', text: '', total: 10000 },
];
/** Shares of the way down: both ends, then positions spread over the whole length. */
const JUMPS = [1, 0, ...Array.from({ length: 30 }, (_, i) => ((i + 1) * 0.618) % 1)];

/** The milliseconds from a user's action until rows fill the visible area and have been painted. */
const time = (page, action) =>
  page.locator('data-table').evaluate(async (table, { all, share, sort, shift, search, filter, end = 'text', text, option, total }) => {
    const root = table.shadowRoot;
    const area = root.querySelector('[role=region]');
    const info = root.querySelector('[data-testid=page-info]');
    const size = root.querySelector('[data-testid=page-size]');
    const frame = () => new Promise(requestAnimationFrame);
    const filled = () => {
      if (total === 0) return root.querySelector('[data-testid=table-empty]');
      const box = area.getBoundingClientRect();
      const top = root.querySelector('th').getBoundingClientRect().bottom;
      return [0, 0.25, 0.5, 0.75, 1].every((part) => {
        const at = root.elementFromPoint(box.left + 30, top + 2 + part * (box.bottom - top - 4));
        // A Nested table counts as rows too.
        return at?.closest('[data-testid=row], .detail');
      });
    };

    // Opening a filter is not part of its change.
    if (filter) {
      const button = root.querySelector(`th[data-field=${filter}] [data-testid=filter-button]`);
      if (button.getAttribute('aria-expanded') !== 'true') button.click();
    }

    const start = performance.now();
    if (option) {
      root.querySelector(`[data-testid=filter-option][data-value=${option}]`).click();
    } else if (filter) {
      const field = root.querySelector(`[data-testid=filter-${end}]`);
      field.value = text;
      field.dispatchEvent(new Event('input'));
    } else if (sort) {
      const button = root.querySelector(`th[data-field=${sort}] [data-testid=sort-button]`);
      button.dispatchEvent(new MouseEvent('click', { bubbles: true, shiftKey: shift }));
    } else if (search !== undefined) {
      // As typing does it, so any delay of the table's is included.
      const field = root.querySelector('[data-testid=search]');
      field.value = search;
      field.dispatchEvent(new Event('input'));
    } else if (all) {
      size.value = 'all';
      size.dispatchEvent(new Event('change'));
    } else area.scrollTop = share * (area.scrollHeight - area.clientHeight);
    const shown = () =>
      (!all || info.textContent === '1–10,000 of 10,000') &&
      (total === undefined || info.dataset.total === String(total));
    while (!(shown() && filled())) {
      if (performance.now() - start > 10_000) throw new Error('The rows never appeared.');
      await frame();
    }
    // A frame's callbacks run before it is painted, and a task queued from one runs after.
    await frame();
    await new Promise((resolve) => setTimeout(resolve));
    return performance.now() - start;
  }, action);

const browser = await chromium.launch();
let failed = false;
try {
  for (const demo of ['html', 'react', 'blazor']) {
    const page = await browser.newPage({ viewport: { width: 1280, height: 800 } });
    await page.goto(`${address}/demo/${demo}`);
    await page.getByTestId('page-info').filter({ hasText: 'of 10,000' }).waitFor({ timeout: 60_000 });
    // Some rows open, one to both levels, so that the long page has rows of very different heights.
    const openers = page.locator('[data-testid=row][data-level="0"] > td > [data-testid=open-button]');
    for (let i = 0; i < 8; i++) await openers.nth(i).click();
    await page.locator('[data-testid=row][data-level="1"] [data-testid=open-button]').first().click();

    const changes = [];
    for (let i = 0; i < 3; i++) {
      await page.getByTestId('page-size').selectOption('25');
      changes.push(await time(page, { all: true }));
    }
    const jumps = [];
    for (const share of JUMPS) jumps.push(await time(page, { share }));
    const sortsOfAll = [];
    for (const action of SORTS) sortsOfAll.push(await time(page, action));
    const searchesOfAll = [];
    for (const action of SEARCHES) searchesOfAll.push(await time(page, action));
    const filtersOfAll = [];
    for (const action of FILTERS) filtersOfAll.push(await time(page, action));
    await page.getByTestId('page-size').selectOption('25');
    const sortsOfPage = [];
    for (const action of SORTS) sortsOfPage.push(await time(page, action));
    const searchesOfPage = [];
    for (const action of SEARCHES) searchesOfPage.push(await time(page, action));
    const filtersOfPage = [];
    for (const action of FILTERS) filtersOfPage.push(await time(page, action));
    await page.close();

    const measured = [
      ['change to all rows', changes],
      ['rows after a jump', jumps],
      ['sort with all rows', sortsOfAll],
      ['sort with 25 rows', sortsOfPage],
      ['search with all rows', searchesOfAll],
      ['search with 25 rows', searchesOfPage],
      ['filter with all rows', filtersOfAll],
      ['filter with 25 rows', filtersOfPage],
    ];
    for (const [name, times] of measured) {
      const worst = Math.max(...times);
      const over = worst > LIMITS[name];
      failed ||= over;
      console.log(`${demo.padEnd(7)} ${name.padEnd(20)} worst ${worst.toFixed(0).padStart(4)} ms of ${LIMITS[name]} ms${over ? '  TOO SLOW' : ''}`);
    }
  }
} finally {
  await browser.close();
}
process.exitCode = failed ? 1 : 0;
