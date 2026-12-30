/** Which rows are shown, the number of rows per page, and the buttons for paging. */
import { lastPage } from '../engine.ts';
import { formatPageInfo } from '../format.ts';
import { PAGE_SIZES, parsePageSize } from '../query.ts';
import type { PageSize } from '../types.ts';
import { focusedIn, h } from './dom.ts';

export interface PagerActions {
  onPage: (page: number) => void;
  onPageSize: (pageSize: PageSize) => void;
}

export interface Pager {
  element: HTMLDivElement;
  /** `total` is `null` while the number of matching rows is not known. */
  update: (page: number, pageSize: PageSize, total: number | null) => void;
}

export function createPager(actions: PagerActions): Pager {
  const info = h('span', { class: 'page-info', 'data-testid': 'page-info' });

  const select = h('select', { 'data-testid': 'page-size' });
  const option = (size: PageSize) => h('option', { value: size }, size === 'all' ? 'All' : String(size));
  select.append(...PAGE_SIZES.map(option));
  select.addEventListener('change', () => actions.onPageSize(parsePageSize(select.value)!));

  let current = 1;
  let last = 1;
  const button = (testId: string, label: string, sign: string, target: () => number) => {
    const element = h(
      'button',
      { type: 'button', class: 'step', 'data-testid': testId, 'aria-label': label },
      sign,
    );
    element.addEventListener('click', () => actions.onPage(target()));
    return element;
  };
  const first = button('page-first', 'First page', '«', () => 1);
  const previous = button('page-previous', 'Previous page', '‹', () => current - 1);
  const next = button('page-next', 'Next page', '›', () => current + 1);
  const end = button('page-last', 'Last page', '»', () => last);
  const buttons = h('div', { class: 'steps' }, first, previous, next, end);

  const element = h(
    'div',
    { class: 'footer' },
    info,
    h('label', { class: 'page-size' }, 'Rows per page', select),
    buttons,
  );

  return {
    element,
    update(page, pageSize, total) {
      current = page;
      last = total === null ? page : lastPage(total, pageSize);
      info.textContent = total === null ? '' : formatPageInfo(page, pageSize, total);
      if (total === null) info.removeAttribute('data-total');
      else info.setAttribute('data-total', String(total));

      // A page size that was set from code may not be one of the usual ones.
      if (![...select.options].some((entry) => entry.value === String(pageSize))) {
        select.prepend(option(pageSize));
      }
      select.value = String(pageSize);

      const focused = focusedIn(element);
      first.disabled = previous.disabled = total === null || page <= 1;
      next.disabled = end.disabled = total === null || page >= last;
      // A button that is disabled loses the focus: give it to the nearest one that works.
      if (focused instanceof HTMLButtonElement && focused.disabled) {
        const forward = focused === next || focused === end;
        const order = forward ? [previous, first] : [next, end];
        (order.find((candidate) => !candidate.disabled) ?? select).focus();
      }
    },
  };
}
