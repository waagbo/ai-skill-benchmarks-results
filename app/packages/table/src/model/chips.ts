import type { Column, Filter } from '../types.js';
import type { Formatter } from './format.js';

/** How an active filter reads above the table, e.g. 'Total: 5,000.00 – 20,000.00'. */
export function chipText(filter: Filter, column: Column, format: Formatter): string {
  return `${column.header}: ${value(filter, column, format)}`;
}

function value(filter: Filter, column: Column, format: Formatter): string {
  if (filter.type === 'text') return `“${filter.text.trim()}”`;
  if (filter.type === 'choices') {
    const order = column.choices?.map((choice) => choice.value) ?? [];
    return [...filter.values]
      .sort((a, b) => order.indexOf(a) - order.indexOf(b))
      .map(format)
      .join(', ');
  }
  const { from, to } = filter;
  if (from === null) return `to ${format(to)}`;
  if (to === null) return `from ${format(from)}`;
  return `${format(from)} – ${format(to)}`;
}
