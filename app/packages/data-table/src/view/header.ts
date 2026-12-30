/** The row of column headings, for the main table and for nested tables. */
import type { Column, Sort } from '../types.ts';
import { h, icon } from './dom.ts';

export interface HeaderOptions {
  level: number;
  /** Whether rows have a place for the button that opens a nested table. */
  expander: boolean;
  onSort: (field: string) => void;
  /** Without it, the headings have no filter button. */
  onFilter?: (field: string, button: HTMLButtonElement) => void;
}

export interface Header {
  row: HTMLTableRowElement;
  update: (sort: Sort | null, filtered?: ReadonlySet<string>) => void;
}

export function createHeader(columns: readonly Column[], options: HeaderOptions): Header {
  const row = h('tr');
  if (options.expander) {
    row.append(h('th', { class: 'expander', scope: 'col' }, h('span', { class: 'sr-only' }, 'Details')));
  }

  const headings = columns.map((column) => {
    const sortButton = h(
      'button',
      { type: 'button', class: 'sort', 'data-testid': 'sort-button' },
      h('span', {}, column.header),
      icon('sort'),
    );
    const head = h('div', { class: 'head' }, sortButton);

    let filterButton: HTMLButtonElement | undefined;
    const { onFilter } = options;
    if (onFilter) {
      filterButton = h(
        'button',
        {
          type: 'button',
          class: 'filter',
          'data-testid': 'filter-button',
          'aria-label': `Filter ${column.header}`,
          'aria-haspopup': 'dialog',
          'aria-expanded': 'false',
        },
        icon('filter'),
      );
      head.append(filterButton);
      const button = filterButton;
      button.addEventListener('click', () => onFilter(column.field, button));
    }

    const cell = h(
      'th',
      {
        scope: 'col',
        class: column.type === 'number' ? 'number' : undefined,
        'data-testid': 'header',
        'data-field': column.field,
        'data-level': options.level,
        // The name of the column, without the names of the buttons in it.
        'aria-label': column.header,
      },
      head,
    );
    // A click anywhere on the heading sorts, except on the filter button.
    cell.addEventListener('click', (event) => {
      if (filterButton && event.composedPath().includes(filterButton)) return;
      options.onSort(column.field);
    });
    row.append(cell);
    return { column, cell, sortButton, filterButton };
  });

  return {
    row,
    update(sort, filtered) {
      for (const { column, cell, sortButton, filterButton } of headings) {
        const direction = sort?.field === column.field ? sort.direction : null;
        if (direction) cell.setAttribute('aria-sort', direction === 'asc' ? 'ascending' : 'descending');
        else cell.removeAttribute('aria-sort');
        sortButton.lastElementChild!.replaceWith(icon(direction ?? 'sort'));
        filterButton?.classList.toggle('active', filtered?.has(column.field) ?? false);
      }
    },
  };
}
