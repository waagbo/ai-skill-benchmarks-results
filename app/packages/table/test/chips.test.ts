import { describe, expect, test } from 'vitest';
import { chipText } from '../src/model/chips.js';
import { createFormatter } from '../src/model/format.js';
import type { Column, Filter } from '../src/types.js';

const text = (column: Column, filter: Filter) => chipText(filter, column, createFormatter(column));
const total: Column = { field: 't', header: 'Total', type: 'number', decimals: 2 };
const range = (from: number | null, to: number | null): Filter => ({ field: 't', type: 'range', from, to });

describe('chipText', () => {
  test('quotes a text', () => {
    const filter: Filter = { field: 'c', type: 'text', text: 'berg' };

    expect(text({ field: 'c', header: 'Customer' }, filter)).toBe('Customer: “berg”');
  });

  test('lists the chosen values by label, in the order of the choices', () => {
    const column: Column = {
      field: 's',
      header: 'Status',
      type: 'status',
      choices: [{ value: 'a', label: 'Shipped' }, { value: 'Delivered' }],
    };
    const filter: Filter = { field: 's', type: 'choices', values: ['Delivered', 'a'] };

    expect(text(column, filter)).toBe('Status: Shipped, Delivered');
  });

  test('writes a range as the column writes its values', () => {
    expect(text(total, range(5000, 20000))).toBe('Total: 5,000.00 – 20,000.00');
    expect(text(total, range(5000, null))).toBe('Total: from 5,000.00');
    expect(text(total, range(null, 0))).toBe('Total: to 0.00');
  });
});
