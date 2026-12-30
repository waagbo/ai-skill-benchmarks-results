import { renderToString } from 'react-dom/server';
import { expect, test } from 'vitest';

test('can be imported and rendered where there is no DOM', async () => {
  expect(typeof HTMLElement).toBe('undefined');
  const { DataTable } = await import('../src/index.js');

  expect(renderToString(<DataTable columns={[]} rows={[]} className="mine" />)).toContain('<data-table');
});
