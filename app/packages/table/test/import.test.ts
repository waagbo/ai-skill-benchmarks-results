import { expect, test } from 'vitest';

test('can be imported where there is no DOM, as in server rendering', async () => {
  expect(typeof HTMLElement).toBe('undefined');
  await expect(import('../src/index.js')).resolves.toHaveProperty('DataTableElement');
});
