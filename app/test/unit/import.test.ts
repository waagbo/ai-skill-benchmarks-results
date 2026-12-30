import assert from 'node:assert/strict';
import { test } from 'node:test';

// Imports the built package, as server rendering would. Run `npm run build` first.
test('the React package can be imported outside a browser', async () => {
  const name = 'data-table-react';
  const module = await import(name);

  assert.equal(typeof module.DataTable, 'function');
});
