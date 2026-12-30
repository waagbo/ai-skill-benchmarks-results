import { test } from 'node:test';
import assert from 'node:assert/strict';
import { lower, sortKey } from '../src/text.ts';

const order = (names: string[]) => [...names].sort((a, b) => (sortKey(a) < sortKey(b) ? -1 : sortKey(a) > sortKey(b) ? 1 : 0));

test('text sorts without case, with Å beside A, and Ö and Ø beside O', () => {
  const expected = ['Aalto', 'Åsgård', 'Bakker', 'Berg', 'de Vries', 'Møller', 'Nordby', 'Östberg', 'Schäfer'];
  assert.deepEqual(order([...expected].reverse()), expected);
});

test('lower-casing ignores case but keeps accents', () => {
  assert.equal(lower('ÖSTBERG'), 'östberg');
  assert.equal(lower('Ostberg').includes(lower('östberg')), false);
});

test('lower-casing does not depend on the position of a letter or on the language', () => {
  // The server lower-cases one character at a time: no Greek final sigma, and İ is an i.
  assert.equal(lower('ΟΔΟΣ'), 'οδοσ');
  assert.equal(lower('İstanbul'), 'istanbul');
});
