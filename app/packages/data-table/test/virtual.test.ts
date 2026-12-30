import { test } from 'node:test';
import assert from 'node:assert/strict';
import { windowOf } from '../src/virtual.ts';

const base = { count: 10_000, rowHeight: 40, open: [], scrollTop: 0, height: 400, overscan: 5 };

test('draws the rows in view and a few around them', () => {
  assert.deepEqual(windowOf(base), { start: 0, end: 16, before: 0, after: (10_000 - 16) * 40 });
  assert.deepEqual(windowOf({ ...base, scrollTop: 4000 }), { start: 95, end: 116, before: 95 * 40, after: (10_000 - 116) * 40 });
});

test('the last position shows the last row', () => {
  const window = windowOf({ ...base, scrollTop: 10_000 * 40 - 400 });
  assert.equal(window.end, 10_000);
  assert.equal(window.after, 0);
});

test('counts the height of open rows', () => {
  // Row 10 is open with 1,000 px below it: at 800 px one is still inside it.
  const open: [number, number][] = [[10, 1000]];
  assert.equal(windowOf({ ...base, open, overscan: 0, scrollTop: 800, height: 100 }).start, 10);
  const after = windowOf({ ...base, open, overscan: 0, scrollTop: 1000 + 100 * 40, height: 400 });
  assert.equal(after.start, 100);
  assert.equal(after.before, 100 * 40 + 1000);
});

test('no rows is an empty window', () => {
  assert.deepEqual(windowOf({ ...base, count: 0 }), { start: 0, end: 0, before: 0, after: 0 });
});
