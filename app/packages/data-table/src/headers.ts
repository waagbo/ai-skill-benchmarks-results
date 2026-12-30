// Column headings with their sort buttons, and in the main table their filter buttons.
import { h, icon } from './dom.ts';
import { knownSort } from './query.ts';
import type { Column, SortColumn } from './types.ts';

export interface HeaderActions {
  sort(field: string, add: boolean): void;
  /** Only the main table has filters. */
  filter?(field: string, button: HTMLButtonElement): void;
}

export function headerRow(columns: Column[], level: number, expander: boolean, actions: HeaderActions): HTMLTableRowElement {
  const tr = h('tr');
  if (expander) tr.append(h('td', { class: 'expander' }));
  for (const column of columns) {
    const sort = h(
      'button',
      { type: 'button', class: 'sort', 'data-testid': 'sort-button' },
      h('span', { class: 'name' }, column.header),
      h('span', { class: 'mark', 'aria-hidden': 'true' }),
      h('span', { class: 'place', 'aria-hidden': 'true' }),
    );
    sort.addEventListener('click', event => actions.sort(column.field, event.shiftKey));
    withShift(sort, () => actions.sort(column.field, true));
    const head = h('div', { class: 'head' }, sort);
    if (actions.filter) {
      const filter = h(
        'button',
        { type: 'button', class: 'filter', 'data-testid': 'filter-button', 'aria-label': `Filter ${column.header}`, 'aria-haspopup': 'dialog', 'aria-expanded': 'false' },
        icon('filter'),
      );
      filter.addEventListener('click', () => actions.filter!(column.field, filter));
      head.append(filter);
    }
    const th = h('th', { 'data-testid': 'header', 'data-field': column.field, 'data-level': level, scope: 'col', class: `type-${column.type ?? 'text'}` }, head);
    // The rest of the heading sorts too, apart from the buttons in it.
    th.addEventListener('click', event => {
      // The path is as it was at the click: the sort button swaps its icon before this runs.
      if (!event.composedPath().some(node => node instanceof HTMLButtonElement)) actions.sort(column.field, event.shiftKey);
    });
    tr.append(th);
  }
  return tr;
}

/** Shows the sort order in the headings of one table, without replacing any button. */
export function showSort(headings: HTMLTableRowElement, columns: Column[], sort: SortColumn[]): void {
  // A column that is gone may still be in the sort order, and has no place among those that show.
  const known = knownSort(sort, columns);
  headings.querySelectorAll<HTMLElement>(':scope > th').forEach((th, i) => {
    const column = columns[i]!;
    const place = known.findIndex(s => s.field === column.field);
    const direction = known[place]?.direction;
    const numbered = place >= 0 && known.length > 1;
    const said = numbered ? `, sort priority ${place + 1}` : '';
    if (direction) th.setAttribute('aria-sort', direction === 'asc' ? 'ascending' : 'descending');
    else th.removeAttribute('aria-sort');
    th.setAttribute('aria-label', column.header + said);
    const mark = th.querySelector('.mark')!;
    const name = direction ?? 'both';
    if (mark.getAttribute('data-mark') !== name) {
      mark.setAttribute('data-mark', name);
      mark.replaceChildren(icon(name));
    }
    th.querySelector('.place')!.textContent = numbered ? String(place + 1) : '';
    const button = th.querySelector('.sort')!;
    if (said) button.setAttribute('aria-label', column.header + said);
    else button.removeAttribute('aria-label');
  });
}

/**
 * Shift with Enter or Space does what Shift-click does. Not every browser says in the click of a
 * key that Shift was down, so these two keys are taken here, before they click.
 */
function withShift(button: HTMLButtonElement, press: () => void): void {
  let taken = false;
  button.addEventListener('keydown', event => {
    taken = event.shiftKey && (event.key === 'Enter' || event.key === ' ');
    if (!taken) return;
    event.preventDefault();
    if (!event.repeat) press();
  });
  // Space clicks when it is let go, whether or not Shift is still down by then.
  button.addEventListener('keyup', event => {
    if (taken && event.key === ' ') event.preventDefault();
  });
}
