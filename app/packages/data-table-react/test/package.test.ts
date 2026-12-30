// The built package, so run `npm run build` first.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { createElement } from 'react';
import { renderToString } from 'react-dom/server';

test('renders on a server, where there are no custom elements', async () => {
  const { DataTable } = await import('data-table-react');
  const html = renderToString(createElement(DataTable, { columns: [], rows: [], className: 'orders' }));
  assert.equal(html, '<data-table class="orders"></data-table>');
});
