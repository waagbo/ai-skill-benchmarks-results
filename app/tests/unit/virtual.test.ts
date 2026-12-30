import assert from 'node:assert/strict';
import { test } from 'node:test';
import { indexAt, offsetOf } from '../../packages/data-table/src/virtual.ts';
import { spreadWidths } from '../../packages/data-table/src/widths.ts';

test('offsets count the nested tables above a row', () => {
  const extras = [{ index: 1, height: 100 }, { index: 3, height: 50 }];
  assert.equal(offsetOf(0, 40, extras), 0);
  assert.equal(offsetOf(1, 40, extras), 40);
  assert.equal(offsetOf(2, 40, extras), 180);
  assert.equal(offsetOf(4, 40, extras), 310);
});

test('the row at a distance from the top', () => {
  const extras = [{ index: 1, height: 100 }];
  assert.equal(indexAt(0, 10, 40, extras), 0);
  assert.equal(indexAt(40, 10, 40, extras), 1);
  assert.equal(indexAt(179, 10, 40, extras), 1);
  assert.equal(indexAt(180, 10, 40, extras), 2);
  assert.equal(indexAt(9999, 10, 40, extras), 9);
  assert.equal(indexAt(-5, 10, 40, []), 0);
});

test('left over width is shared in proportion, and narrow space is not squeezed', () => {
  assert.deepEqual(spreadWidths([100, 300], 800), [200, 600]);
  assert.deepEqual(spreadWidths([100, 300], 200), [100, 300]);
  assert.equal(spreadWidths([1, 1, 1], 100).reduce((a, b) => a + b), 100);
});
