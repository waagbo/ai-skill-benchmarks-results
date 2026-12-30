import { describe, expect, test } from 'vitest';
import { createFormatter, isEmpty } from '../src/model/format.js';
import type { Column } from '../src/types.js';

const column = (part: Partial<Column>): Column => ({ field: 'f', header: 'F', ...part });

describe('createFormatter', () => {
  test.each([null, undefined, ''])('shows %o as a dash in every type', (value) => {
    for (const type of ['text', 'number', 'date', 'status'] as const) {
      expect(createFormatter(column({ type }))(value)).toBe('–');
    }
  });

  test('gives numbers the decimals of the column, with thousands separated', () => {
    const format = createFormatter(column({ type: 'number', decimals: 2 }));

    expect([format(19974), format(19909.5), format(0)]).toEqual(['19,974.00', '19,909.50', '0.00']);
  });

  test('keeps the decimals of the value, at most three, when the column names none', () => {
    const format = createFormatter(column({ type: 'number' }));

    expect([format(349), format(5.9), format(1.23456)]).toEqual(['349', '5.9', '1.235']);
  });

  test('writes dates as in the reference, with three-letter months', () => {
    const format = createFormatter(column({ type: 'date' }));

    expect([format('2026-03-13'), format('2026-09-01')]).toEqual(['13 Mar 2026', '1 Sep 2026']);
  });

  test('shows what is not a date as it is', () => {
    expect(createFormatter(column({ type: 'date' }))('soon')).toBe('soon');
  });

  test('follows the locale when one is given', () => {
    expect(createFormatter(column({ type: 'number', decimals: 1 }), 'de-DE')(1234.5)).toBe('1.234,5');
    expect(createFormatter(column({ type: 'date' }), 'de-DE')('2026-03-13')).toBe('13. März 2026');
  });

  test('writes a status with its label, or else its value', () => {
    const format = createFormatter(
      column({ type: 'status', choices: [{ value: 'a', label: 'Alpha' }, { value: 'b' }] }),
    );

    expect([format('a'), format('b'), format('c')]).toEqual(['Alpha', 'b', 'c']);
  });

  test('counts null, undefined and the empty text as empty, not zero', () => {
    expect([null, undefined, '', 0, false].map(isEmpty)).toEqual([true, true, true, false, false]);
  });
});

test.each(['2026-03-13T00:00:00', '2026-03-13T23:59:59.5+02:00', '2026-03-13 08:00'])(
  'shows a date with a time, %s, as its date',
  (value) => {
    expect(createFormatter(column({ type: 'date' }))(value)).toBe('13 Mar 2026');
  },
);
