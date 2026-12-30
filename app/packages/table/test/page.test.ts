import { describe, expect, test } from 'vitest';
import { pageInfoText, paginate } from '../src/model/page.js';

describe('paginate', () => {
  test.each([
    [10000, 1, 25, { page: 1, pages: 400, start: 0, end: 25 }],
    [246, 10, 25, { page: 10, pages: 10, start: 225, end: 246 }],
    [246, 99, 100, { page: 3, pages: 3, start: 200, end: 246 }],
    [0, 5, 10, { page: 1, pages: 1, start: 0, end: 0 }],
    [10000, 3, 'all', { page: 1, pages: 1, start: 0, end: 10000 }],
  ] as const)('%i rows, page %i of size %s', (total, page, size, expected) => {
    expect(paginate(total, page, size)).toEqual(expected);
  });
});

describe('pageInfoText', () => {
  test('counts from one and separates thousands', () => {
    expect(pageInfoText(10000, 0, 25)).toBe('1–25 of 10,000');
    expect(pageInfoText(0, 0, 0)).toBe('0–0 of 0');
  });
});
