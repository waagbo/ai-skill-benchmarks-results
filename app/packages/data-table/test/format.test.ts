import { test } from 'node:test';
import assert from 'node:assert/strict';
import { formatValue, formatCount } from '../src/format.ts';
import type { Column } from '../src/types.ts';

const date: Column = { field: 'd', header: 'D', type: 'date' };
const money: Column = { field: 'n', header: 'N', type: 'number', decimals: 2 };

test('dates read 13 Mar 2026, and September is Sep', () => {
  assert.equal(formatValue('2026-03-13', date), '13 Mar 2026');
  assert.equal(formatValue('2026-09-01', date), '1 Sep 2026');
  assert.equal(formatValue('2026-09-01T00:00:00', date), '1 Sep 2026');
});

test('a date shows the same day in every time zone', () => {
  const before = process.env.TZ;
  try {
    for (const zone of ['Pacific/Kiritimati', 'Pacific/Pago_Pago', 'Europe/Copenhagen']) {
      process.env.TZ = zone;
      assert.equal(formatValue('2026-03-13', date), '13 Mar 2026', zone);
      assert.equal(formatValue('2026-03-13', date, 'en-US'), 'Mar 13, 2026', zone);
    }
  } finally {
    process.env.TZ = before;
  }
});

test('numbers have the decimals of their column', () => {
  assert.equal(formatValue(5000, money), '5,000.00');
  assert.equal(formatValue(5.9, { ...money, decimals: 1 }), '5.9');
  assert.equal(formatValue(12, { ...money, decimals: 1 }), '12.0');
  assert.equal(formatValue(8, { ...money, decimals: 0 }), '8');
  assert.equal(formatValue(349, { field: 'n', header: 'N', type: 'number' }), '349');
  assert.equal(formatValue(0.1, { field: 'n', header: 'N', type: 'number' }), '0.1');
});

test('a locale set by the application formats numbers and dates', () => {
  assert.equal(formatValue(5000, money, 'da-DK'), '5.000,00');
  assert.equal(formatValue('2026-03-13', date, 'de-DE'), '13. März 2026');
  assert.equal(formatCount(10000, 'da-DK'), '10.000');
  assert.equal(formatCount(10000), '10,000');
});

test('a locale the browser does not know falls back to the default formats', () => {
  assert.equal(formatValue(5000, money, 'not a locale!'), '5,000.00');
  assert.equal(formatValue('2026-03-13', date, 'not a locale!'), '13 Mar 2026');
});

test('a missing or unreadable value shows as a dash', () => {
  for (const value of [null, undefined, '']) assert.equal(formatValue(value, date), '–');
  assert.equal(formatValue('soon', date), '–');
  assert.equal(formatValue('abc', money), '–');
  assert.equal(formatValue(0, money), '0.00');
});

test('a status shows the label of its choice', () => {
  const status: Column = { field: 's', header: 'S', type: 'status', choices: [{ value: 'new', label: 'New' }] };
  assert.equal(formatValue('new', status), 'New');
  assert.equal(formatValue('Unknown', status), 'Unknown');
});

test('a day that is not in the calendar is no day', () => {
  for (const value of ['0000-00-00', '2026-13-01', '2026-02-30', '2025-02-29']) assert.equal(formatValue(value, date), '–', value);
  assert.equal(formatValue('2028-02-29', date), '29 Feb 2028');
});

test('a Date made at midnight, here or in UTC, shows the day it was made with', () => {
  const before = process.env.TZ;
  try {
    for (const zone of ['Pacific/Kiritimati', 'Pacific/Pago_Pago', 'Europe/Copenhagen']) {
      process.env.TZ = zone;
      assert.equal(formatValue(new Date(2026, 2, 13), date), '13 Mar 2026', zone);
      assert.equal(formatValue(new Date('2026-03-13'), date), '13 Mar 2026', zone);
    }
  } finally {
    process.env.TZ = before;
  }
});
