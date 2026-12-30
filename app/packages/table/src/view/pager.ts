import { PAGE_SIZES, parsePageSize } from '../model/query.js';
import { pageInfoText, type Page } from '../model/page.js';
import type { PageSize } from '../types.js';
import { el, setAttributes } from './dom.js';

export interface PagerHandlers {
  page(page: number): void;
  pageSize(size: PageSize): void;
}

export interface PagerState {
  /** Undefined while it is not known. */
  total: number | undefined;
  page: Page;
  pageSize: PageSize;
  locale: string | undefined;
}

const BUTTONS = [
  { name: 'first', label: 'First page', text: '«' },
  { name: 'previous', label: 'Previous page', text: '‹' },
  { name: 'next', label: 'Next page', text: '›' },
  { name: 'last', label: 'Last page', text: '»' },
] as const;

/** The footer: which rows are shown, the page size and the buttons. */
export function createPager(handlers: PagerHandlers) {
  const info = el('span', { class: 'page-info', 'data-testid': 'page-info', part: 'page-info' });
  const select = el(
    'select',
    { 'data-testid': 'page-size', part: 'page-size' },
    ...PAGE_SIZES.map((size) => el('option', { value: size }, size === 'all' ? 'All' : String(size))),
  );
  select.addEventListener('change', () => handlers.pageSize(parsePageSize(select.value) ?? 25));

  let current = { page: 1, pages: 1 };
  const [first, previous, next, last] = BUTTONS.map(({ name, label, text }) => {
    const button = el(
      'button',
      {
        type: 'button',
        class: 'page',
        'data-testid': `page-${name}`,
        'aria-label': label,
        part: 'page-button',
      },
      text,
    );
    button.addEventListener('click', () => {
      const target = { first: 1, previous: current.page - 1, next: current.page + 1, last: current.pages };
      handlers.page(target[name]);
    });
    return button;
  }) as [HTMLButtonElement, HTMLButtonElement, HTMLButtonElement, HTMLButtonElement];

  const element = el(
    'div',
    { class: 'footer', part: 'footer' },
    info,
    el('label', { class: 'size' }, 'Rows per page', select),
    el('div', { class: 'pages', role: 'group', 'aria-label': 'Pages' }, first, previous, next, last),
  );

  function update({ total, page, pageSize, locale }: PagerState): void {
    current = page;
    info.textContent = total === undefined ? '' : pageInfoText(total, page.start, page.end, locale);
    setAttributes(info, { 'data-total': total });
    select.value = String(pageSize);

    const back = page.page > 1;
    const forward = page.page < page.pages;
    const enabled = new Map([
      [first, back],
      [previous, back],
      [next, forward],
      [last, forward],
    ]);
    // A button that loses focus by being disabled would leave the keyboard nowhere.
    const focused = (element.getRootNode() as ShadowRoot).activeElement as HTMLButtonElement | null;
    for (const [button, on] of enabled) if (on) button.disabled = false;
    if (focused && enabled.get(focused) === false) {
      const neighbours = focused === first || focused === previous ? [next, last] : [previous, first];
      (neighbours.find((button) => enabled.get(button)) ?? select).focus();
    }
    for (const [button, on] of enabled) button.disabled = !on;
  }

  return { element, update };
}
