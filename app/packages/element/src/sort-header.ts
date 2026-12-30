// The sort buttons in the headings: what a click leads to, and how the Sort order is shown and said.
import type { SortedColumn } from './query.ts';
import type { Column } from './types.ts';

const ARROWS =
  '<svg class="sort-mark" aria-hidden="true" viewBox="0 0 8 12" width="8" height="12">' +
  '<path class="up" d="M4 0l4 5H0z"/><path class="down" d="M4 12L0 7h8z"/></svg>';

/** A column's heading, of the table at a level, with its sort button. */
export function headingCell(column: Column, level: number): HTMLTableCellElement {
  const cell = document.createElement('th');
  cell.scope = 'col';
  cell.dataset.testid = 'header';
  cell.dataset.field = column.field;
  cell.dataset.level = String(level);
  if (column.type === 'number') cell.className = 'number';
  cell.append(sortButton(column));
  return cell;
}

/** The column's name with its arrows. Which column it sorts is its heading's `data-field`. */
function sortButton(column: Column): HTMLButtonElement {
  const button = document.createElement('button');
  button.type = 'button';
  button.className = 'sort';
  button.dataset.testid = 'sort-button';
  button.append(column.header);
  button.insertAdjacentHTML('beforeend', `${ARROWS}<span class="sort-place" aria-hidden="true"></span>`);
  return button;
}

/**
 * The Sort order after a click on a column's sort button. Without `add` (Shift) the rows are sorted by that column
 * alone: ascending, unless it already was alone, which moves it on to descending and then to the Original order.
 * With `add` only that column changes: added last, then turned to descending where it is, then taken out.
 */
export function nextSortOrder(sort: readonly SortedColumn[], field: string, add: boolean): readonly SortedColumn[] {
  const sorted = sort.find((column) => column.field === field);
  const next: SortedColumn | undefined =
    !sorted || (!add && sort.length > 1)
      ? { field, direction: 'ascending' }
      : sorted.direction === 'ascending'
        ? { field, direction: 'descending' }
        : undefined;
  if (!add) return next ? [next] : [];
  if (!sorted) return [...sort, next!];
  return sort.flatMap((column) => (column !== sorted ? [column] : next ? [next] : []));
}

/** Marks the sorted headings. With several sorted columns, each also gets its place in the Sort order. */
export function showSortOrder(
  headings: HTMLTableRowElement,
  columns: readonly Column[],
  sort: readonly SortedColumn[],
  format: (count: number) => string,
): void {
  for (const heading of headings.cells) {
    const column = columns.find((column) => column.field === heading.dataset.field);
    const button = heading.querySelector('[data-testid=sort-button]');
    if (!column || !button) continue;
    const at = sort.findIndex((sorted) => sorted.field === column.field);
    const place = at >= 0 && sort.length > 1 ? format(at + 1) : '';
    button.querySelector('.sort-place')!.textContent = place;
    if (at < 0) {
      heading.removeAttribute('aria-sort');
      button.removeAttribute('aria-label');
    } else {
      const { direction } = sort[at]!;
      const of = place && `, ${place} of ${format(sort.length)} in the sort order`;
      heading.setAttribute('aria-sort', direction);
      button.setAttribute('aria-label', `${column.header}, sorted ${direction}${of}`);
    }
  }
}

/** The Sort order in words, to announce a change of it. */
export function describeSortOrder(sort: readonly SortedColumn[], columns: readonly Column[]): string {
  if (!sort.length) return 'Rows in original order';
  const parts = sort.map(
    ({ field, direction }) => `${columns.find((column) => column.field === field)?.header} ${direction}`,
  );
  return `Sorted by ${parts.join(', then ')}`;
}
