import { describe, expect, test } from 'vitest';
import { createPositions } from '../src/model/virtual.js';

describe('createPositions', () => {
  test('places rows of one height', () => {
    const positions = createPositions(10000, 40, new Map());

    expect(positions.offset(0)).toBe(0);
    expect(positions.offset(250)).toBe(10000);
    expect(positions.total).toBe(400000);
    expect([
      positions.indexAt(0),
      positions.indexAt(39),
      positions.indexAt(40),
      positions.indexAt(1e9),
    ]).toEqual([0, 0, 1, 9999]);
  });

  test('makes room under open rows', () => {
    const positions = createPositions(
      5,
      10,
      new Map([
        [3, 7],
        [1, 100],
      ]),
    );

    expect([0, 1, 2, 3, 4, 5].map((index) => positions.offset(index))).toEqual([0, 10, 120, 130, 147, 157]);
    expect([positions.indexAt(119), positions.indexAt(120), positions.indexAt(146)]).toEqual([1, 2, 3]);
    expect([0, 2, 4].map((index) => positions.openBefore(index))).toEqual([0, 1, 2]);
  });

  test('copes with no rows', () => {
    const positions = createPositions(0, 40, new Map());

    expect([positions.total, positions.indexAt(100)]).toEqual([0, 0]);
  });
});
