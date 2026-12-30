// The React component with properties that change, as applications have them.
import { expect, test } from '@playwright/test';
import { build } from 'esbuild';
import { fileURLToPath } from 'node:url';
import { rows, sortButton } from './helpers.ts';

const harness = `
  import { StrictMode, useState } from 'react';
  import { createRoot } from 'react-dom/client';
  import { DataTable } from 'data-table-react';

  const data = { a: [{ id: '1', name: 'Anna' }, { id: '2', name: 'Berit' }] };
  const first = async (query) => ({ rows: [{ id: 'f' + query.page, name: 'first ' + query.page }], total: 100 });
  const second = async () => ({ rows: [{ id: 's', name: 'second' }], total: 1 });

  function App() {
    const [key, setKey] = useState('a');
    const [source, setSource] = useState();
    const [changes, setChanges] = useState([]);
    return (
      <>
        <button onClick={() => setKey('missing')}>missing</button>
        <button onClick={() => setSource(() => first)}>first source</button>
        <button onClick={() => setSource(() => second)}>second source</button>
        <output>{changes.join(' ')}</output>
        {/* New arrays and functions on every render, as is easily written. */}
        <DataTable label="People" columns={[{ field: 'name', header: 'Name' }]} rows={data[key]} source={source}
          onQueryChange={(query) => setChanges([...changes, query.sort?.direction ?? 'page ' + query.page])} />
      </>
    );
  }
  createRoot(document.getElementById('root')).render(<StrictMode><App /></StrictMode>);
`;

test('follows its properties', async ({ page }) => {
  const root = fileURLToPath(new URL('../../demo/react', import.meta.url));
  const bundle = await build({
    stdin: { contents: harness, resolveDir: root, loader: 'jsx' },
    bundle: true,
    write: false,
    format: 'esm',
    jsx: 'automatic',
    define: { 'process.env.NODE_ENV': '"development"' },
  });
  const problems: string[] = [];
  page.on('console', (message) => ['error', 'warning'].includes(message.type()) && problems.push(message.text()));
  page.on('pageerror', (error) => problems.push(String(error)));
  await page.route('**/harness.js', (route) => route.fulfill({ contentType: 'text/javascript', body: bundle.outputFiles[0]!.text }));
  await page.route('**/harness', (route) =>
    route.fulfill({
      contentType: 'text/html',
      body: '<!doctype html><link rel="icon" href="data:,"><div id="root"></div><script type="module" src="/harness.js"></script>',
    }),
  );
  await page.goto('/harness');

  const names = page.getByTestId('cell');
  await expect(names).toHaveText(['Anna', 'Berit']);
  await sortButton(page, 'name').click();
  await sortButton(page, 'name').click();
  // The events arrive, and rendering again does not disturb the sort order.
  await expect(page.locator('output')).toHaveText('asc desc');
  await expect(names).toHaveText(['Berit', 'Anna']);

  await page.getByRole('button', { name: 'missing' }).click();
  await expect(rows(page)).toHaveCount(0);
  await expect(page.getByTestId('table-empty')).toBeVisible();

  await page.getByRole('button', { name: 'first source' }).click();
  await expect(names).toHaveText(['first 1']);
  await page.getByTestId('page-next').click();
  await expect(names).toHaveText(['first 2']);
  await page.getByRole('button', { name: 'second source' }).click();
  await expect(names).toHaveText(['second']);
  await expect(page.getByTestId('page-info')).toHaveText('1–1 of 1');
  expect(problems).toEqual([]);
});
