// Keeps column widths from shifting as rows come and go: the widest values of each column are always in the table,
// out of sight, so that the browser makes room for them.
import { formatValue } from './format.ts';
import type { Column, Row } from './types.ts';
import { valueOf } from './values.ts';

/** How many values are kept for each column. Their widths are estimates, so the widest may not come first. */
const KEPT = 3;

/**
 * Keeps what the cells of a row hold from widening their columns, so that it wraps instead. For rows drawn after the
 * widths have been settled.
 */
export function holdWidths(row: HTMLTableRowElement): void {
  for (const cell of row.querySelectorAll(':scope > [data-testid=cell]')) {
    const value = document.createElement('div');
    value.className = 'value';
    value.append(...cell.childNodes);
    cell.append(value);
  }
}

export function createColumnWidths(table: HTMLTableElement, cellOf: (row: Row, column: Column) => HTMLTableCellElement) {
  const group = document.createElement('tbody');
  group.className = 'widths';
  group.setAttribute('aria-hidden', 'true');
  table.append(group);
  const context = document.createElement('canvas').getContext('2d')!;
  let fittedRows: readonly Row[] | undefined;
  let fittedTo = '';
  /** Whether the widths are settled: the rows of a Server source have been made room for. */
  let settled = false;
  /** For each column, the rows with the widest values met. */
  let widest: Row[][] = [];

  /** The sum of the characters' widths, which is near enough to rank texts by and quick for thousands of them. */
  function estimator(): (text: string) => number {
    context.font = getComputedStyle(table).font || '14px sans-serif';
    const known = new Map<string, number>();
    return (text) => {
      let sum = 0;
      for (const character of text) {
        // The table's digits are all equally wide.
        const measured = character >= '0' && character <= '9' ? '0' : character;
        let width = known.get(measured);
        if (width === undefined) known.set(measured, (width = context.measureText(measured).width));
        sum += width;
      }
      return sum;
    };
  }

  function widestRows(rows: Iterable<Row>, column: Column, locale: string | undefined, widthOf: (text: string) => number) {
    const best: { row: Row; width: number }[] = [];
    const seen = new Set<unknown>();
    for (const row of rows) {
      const value = valueOf(row, column.field);
      if (seen.has(value)) continue;
      seen.add(value);
      const width = widthOf(formatValue(value, column, locale));
      if (best.length === KEPT && width <= best[KEPT - 1]!.width) continue;
      best.push({ row, width });
      best.sort((a, b) => b.width - a.width);
      best.length = Math.min(best.length, KEPT);
    }
    return best.map(({ row }) => row);
  }

  /**
   * Rows that stand for values a Server source may send later, as far as the column tells: each Choice, a date in each
   * month, and a number with a digit more than any of these.
   */
  function roomFor(column: Column, rows: readonly Row[]): Row[] {
    const of = (values: readonly unknown[]) => values.map((value) => ({ [column.field]: value }));
    if (column.type === 'status') return of((column.choices ?? []).map((choice) => choice.value));
    if (column.type === 'date') return of(Array.from({ length: 12 }, (_, i) => `2000-${String(i + 1).padStart(2, '0')}-28`));
    if (column.type !== 'number') return [];
    const numbers = rows.map((row) => valueOf(row, column.field)).filter((value) => typeof value === 'number');
    if (!numbers.length) return [];
    const largest = numbers.reduce((largest, value) => Math.max(largest, Math.abs(value)), 0);
    return of([(numbers.some((value) => value < 0) ? -10 : 10) * largest]);
  }

  /** A cell that takes the width of the row's value without showing it or holding its text. */
  function hiddenCell(row: Row, column: Column): HTMLTableCellElement {
    const cell = cellOf(row, column);
    delete cell.dataset.testid;
    delete cell.dataset.field;
    const content = document.createElement('div');
    content.dataset.text = cell.textContent ?? '';
    content.append(...cell.children);
    cell.replaceChildren(content);
    return cell;
  }

  return {
    /** The rows may have changed in place: the next `fit` looks through them again. No column gets narrower by it. */
    refit(): void {
      fittedRows = undefined;
      settled = false;
    },

    /**
     * Makes room for these rows, besides those made room for before with the same columns and Format language. With
     * `settle`, for a Server source, the first rows decide: the widths then stay, whatever rows come later.
     */
    fit(rows: readonly Row[], columns: readonly Column[], locale: string | undefined, openers: boolean, settle: boolean): void {
      const fitting = JSON.stringify([columns, locale, openers, settle]);
      if (fitting === fittedTo && (settled || rows === fittedRows)) return;
      const before = fitting === fittedTo ? widest : [];
      fittedRows = rows;
      fittedTo = fitting;
      settled = settle && rows.length > 0;
      const widthOf = estimator();
      widest = columns.map((column, i) => {
        const room = settled ? roomFor(column, rows) : [];
        return widestRows([...(before[i] ?? []), ...rows, ...room], column, locale, widthOf);
      });
      group.replaceChildren();
      for (let rank = 0; rank < KEPT; rank++) {
        if (!widest.some((rowsOfColumn) => rowsOfColumn[rank])) break;
        const line = group.insertRow();
        line.append(...columns.map((column, i) => hiddenCell(widest[i]![rank] ?? widest[i]![0] ?? {}, column)));
        // The column of open buttons has its width from the style sheet. Here it only keeps the others in place.
        if (openers) line.insertCell(0).className = 'opener';
      }
    },
  };
}
