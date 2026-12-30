// The controls under the table: which rows are shown, the page size and the buttons for paging.
import { firstNumber, lastPage, type PageSize, type Query } from './query.ts';

const PAGE_SIZES: readonly PageSize[] = [10, 25, 50, 100, 'all'];

/** Test id, accessible name, sign and the page it leads to. */
const BUTTONS: readonly [string, string, string, (page: number, last: number) => number][] = [
  ['page-first', 'First page', '«', () => 1],
  ['page-previous', 'Previous page', '‹', (page) => Math.max(1, page - 1)],
  ['page-next', 'Next page', '›', (page, last) => Math.min(last, page + 1)],
  ['page-last', 'Last page', '»', (_, last) => last],
];

/** `choose` is called with what the user asks for. Nothing changes until `draw` is called. */
export function createPager(choose: (query: Query) => void) {
  const element = document.createElement('div');
  element.className = 'pager';
  element.innerHTML =
    '<div data-testid="page-info" aria-live="polite" aria-atomic="true"></div>' +
    '<label>Rows per page <select data-testid="page-size"></select></label><div class="page-buttons"></div>';
  const info = element.querySelector<HTMLElement>('[data-testid=page-info]')!;
  const size = element.querySelector('select')!;
  // The value is given too, so that it stays when the text is written in the Format language.
  size.append(...PAGE_SIZES.map((pageSize) => new Option(pageSize === 'all' ? 'All' : String(pageSize), String(pageSize))));

  let shown: Query = { search: '', filters: [], sort: [], page: 1, pageSize: 10 };
  let last = 1;
  size.addEventListener('change', () => {
    choose({ ...shown, page: 1, pageSize: size.value === 'all' ? 'all' : Number(size.value) });
  });
  const buttons = BUTTONS.map(([testId, name, sign, target]) => {
    const button = document.createElement('button');
    button.type = 'button';
    button.dataset.testid = testId;
    button.ariaLabel = name;
    button.textContent = sign;
    button.addEventListener('click', () => choose({ ...shown, page: target(shown.page, last) }));
    return { button, target };
  });
  element.querySelector('.page-buttons')!.append(...buttons.map(({ button }) => button));

  return {
    element,
    /** Without a total, as while loading, no position is shown and no button leads anywhere. */
    draw(query: Query, total: number | undefined, format: (count: number) => string): void {
      shown = query;
      for (const option of size.options) {
        const text = option.value === 'all' ? 'All' : format(Number(option.value));
        if (option.text !== text) option.text = text;
      }
      size.value = String(query.pageSize);
      if (total === undefined) {
        info.textContent = '';
        delete info.dataset.total;
      } else {
        const first = firstNumber(query);
        // Without rows there is no first one.
        const from = Math.min(first, total);
        const to = query.pageSize === 'all' ? total : Math.min(first + query.pageSize - 1, total);
        const text = `${format(from)}–${format(to)} of ${format(total)}`;
        // Writing the same text again could announce it again.
        if (info.textContent !== text) info.textContent = text;
        info.dataset.total = String(total);
      }

      last = total === undefined ? query.page : lastPage(total, query.pageSize);
      const root = element.getRootNode() as ShadowRoot | Element;
      const focused = buttons.findIndex(({ button }) => 'activeElement' in root && button === root.activeElement);
      for (const { button, target } of buttons) {
        button.disabled = total === undefined || target(query.page, last) === query.page;
      }
      // A disabled button loses focus. Hand it to the button that leads the other way, or else to the page size.
      if (focused >= 0 && buttons[focused]!.button.disabled) {
        const opposite = buttons[focused < 2 ? 2 : 1]!.button;
        (opposite.disabled ? size : opposite).focus();
      }
    },
  };
}
