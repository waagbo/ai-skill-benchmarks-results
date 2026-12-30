import { isEmpty, valueOf } from '../model/format.js';
import type { Row } from '../types.js';
import type { ViewColumn } from './columns.js';
import { el } from './dom.js';

export function createRow(
  row: Row,
  columns: readonly ViewColumn[],
  level: number,
  rowKey: string,
): HTMLTableRowElement {
  const id = valueOf(row, rowKey);
  const tr = el('tr', {
    'data-testid': 'row',
    'data-level': level,
    'data-row-id': isEmpty(id) ? null : String(id),
    part: 'row',
  });
  for (const { column, format, colors } of columns) {
    const value = valueOf(row, column.field);
    const td = el('td', { 'data-testid': 'cell', 'data-field': column.field, part: 'cell' });
    if (column.type === 'number') td.className = 'number';
    const text = format(value);
    if (column.type === 'status' && !isEmpty(value)) {
      // The dot is decoration: the status is always written out.
      const dot = el('span', { class: 'dot', 'aria-hidden': 'true' });
      const color = colors.get(String(value));
      if (color) dot.style.backgroundColor = color;
      td.append(dot, text);
    } else {
      td.textContent = text;
    }
    tr.append(td);
  }
  return tr;
}
