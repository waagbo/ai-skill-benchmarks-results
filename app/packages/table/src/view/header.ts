import type { Column, SortEntry } from '../types.js';
import type { ViewColumn } from './columns.js';
import { el, setAttributes } from './dom.js';
import { icon, setIcon } from './icons.js';

export interface HeaderHandlers {
  sort(field: string, adding: boolean): void;
  /** Without it, columns have no filter, as in nested tables. */
  filter?(column: Column, button: HTMLButtonElement): void;
}

export interface Header {
  row: HTMLTableRowElement;
  update(sort: readonly SortEntry[], filtered?: ReadonlySet<string>): void;
}

/** The row of headings. Its elements stay when the sort changes, so that focus stays too. */
export function createHeader(
  columns: readonly ViewColumn[],
  level: number,
  openColumn: boolean,
  handlers: HeaderHandlers,
): Header {
  const row = el('tr');
  // A cell, not a heading: the column of open buttons has no name of its own.
  if (openColumn) row.append(el('td', { class: 'open-cell' }));

  const updates = columns.map(({ column }) => {
    const sortIcon = icon('sort');
    const order = el('span', { class: 'order', 'aria-hidden': 'true' });
    const button = el(
      'button',
      { type: 'button', class: 'sort', 'data-testid': 'sort-button', part: 'sort-button' },
      el('span', { class: 'heading' }, column.header),
      sortIcon,
      order,
    );
    // Firefox leaves Shift out of the click that Enter or Space makes, so the keys are asked too.
    let shiftKey = false;
    const note = (event: KeyboardEvent) => (shiftKey = event.shiftKey);
    button.addEventListener('keydown', note);
    button.addEventListener('keyup', note);
    button.addEventListener('click', (event) => {
      // A click from the keyboard counts no presses of a mouse button.
      handlers.sort(column.field, event.shiftKey || (event.detail === 0 && shiftKey));
    });
    const th = el(
      'th',
      {
        scope: 'col',
        'data-testid': 'header',
        'data-field': column.field,
        'data-level': level,
        class: column.type === 'number' ? 'number' : null,
        part: 'header',
      },
      el('div', { class: 'head' }, button),
    );
    row.append(th);

    let filterButton: HTMLButtonElement | undefined;
    if (handlers.filter) {
      const opener = el(
        'button',
        {
          type: 'button',
          class: 'filter',
          'data-testid': 'filter-button',
          'aria-haspopup': 'dialog',
          'aria-expanded': 'false',
          part: 'filter-button',
        },
        icon('filter'),
      );
      opener.addEventListener('click', () => handlers.filter?.(column, opener));
      th.firstElementChild?.append(opener);
      filterButton = opener;
    }

    return (sort: readonly SortEntry[], filtered?: ReadonlySet<string>) => {
      if (filterButton) {
        const active = filtered?.has(column.field) ?? false;
        setAttributes(filterButton, {
          'data-active': active,
          'aria-label': `Filter ${column.header}${active ? ' (active)' : ''}`,
        });
      }
      const index = sort.findIndex((entry) => entry.field === column.field);
      const direction = sort[index]?.direction;
      setAttributes(th, { 'aria-sort': direction });
      setIcon(sortIcon, direction ?? 'sort');
      // With several sorted columns, each says which comes first.
      const priority = index >= 0 && sort.length > 1 ? index + 1 : undefined;
      setAttributes(order, { 'data-order': priority });
      const name = priority ? `${column.header}, sort order ${priority} of ${sort.length}` : null;
      setAttributes(button, { 'aria-label': name });
      // Without this the column would also be named after its filter button, at every cell.
      setAttributes(th, { 'aria-label': name ?? column.header });
    };
  });

  return { row, update: (sort, filtered) => updates.forEach((update) => update(sort, filtered)) };
}
