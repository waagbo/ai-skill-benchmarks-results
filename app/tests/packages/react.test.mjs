// The React package as an app gets it: installed from the file that `npm run build` made.
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { after, before, test } from 'node:test';
import { expect } from '@playwright/test';
import * as esbuild from 'esbuild';
import { createFolder, openSite, repository, run } from './fresh-app.mjs';

const app = createFolder({
  'package.json': '{ "name": "consumer", "private": true, "type": "module" }',
  'tsconfig.json': JSON.stringify({
    compilerOptions: {
      target: 'es2023', strict: true, noEmit: true, jsx: 'react-jsx',
      module: 'preserve', lib: ['es2023', 'dom'],
    },
    include: ['app.tsx'],
  }),
  'index.html': '<!doctype html><div id="root"></div><script type="module" src="/bundle.js"></script>',
  'app.tsx': `
import { DataTable, type Column, type DataTableElement, type Query, type Source } from 'data-table-react';
import { StrictMode, useCallback, useRef, useState } from 'react';
import { createRoot } from 'react-dom/client';

interface Product { id: number; name: string; price: number }

const columns: Column[] = [
  { field: 'name', header: 'Name' },
  { field: 'price', header: 'Price', type: 'number' },
];
const products: Product[] = Array.from({ length: 30 }, (_, i) => ({ id: i + 1, name: 'Product ' + (i + 1), price: i }));

function App() {
  const [rows, setRows] = useState(products);
  const [query, setQuery] = useState<Query>();
  const [server, setServer] = useState(false);
  const [state, setState] = useState<'ready' | 'loading' | 'error'>('ready');
  const [shown, setShown] = useState(true);
  const [calls, setCalls] = useState(0);
  const table = useRef<DataTableElement>(null);
  const failures = useRef(1);
  const source = useCallback<Source<Product>>(async () => {
    setCalls((before) => before + 1);
    if (failures.current-- > 0) throw new Error('No connection');
    return { rows: [{ id: 1, name: 'From the server', price: 1 }], total: 1 };
  }, []);

  return (
    <>
      <button onClick={() => setRows([{ id: 99, name: 'New row', price: 9 }])}>rows</button>
      <button onClick={() => setState('loading')}>loading</button>
      <button onClick={() => setState('error')}>error</button>
      <button onClick={() => setServer(true)}>server</button>
      <button onClick={() => table.current?.reload()}>reload</button>
      <button onClick={() => setShown(false)}>remove</button>
      <output id="query">{JSON.stringify(query)}</output>
      <output id="calls">{calls}</output>
      {shown && (
        <DataTable<Product>
          ref={table}
          className="mine"
          style={{ maxWidth: 600 }}
          label="Products"
          columns={columns}
          rows={rows}
          source={server ? source : undefined}
          pageSize={10}
          loading={state === 'loading'}
          error={state === 'error'}
          onQueryChange={setQuery}
          onRetry={() => setState('ready')}
        />
      )}
    </>
  );
}

createRoot(document.getElementById('root')!).render(<StrictMode><App /></StrictMode>);
`,
  'server-render.mjs': `
import { createElement } from 'react';
import { renderToString } from 'react-dom/server';
import { DataTable } from 'data-table-react';
process.stdout.write(renderToString(createElement(DataTable, { columns: [], className: 'mine' })));
`,
});

before(() => {
  const packageFile = join(repository, 'dist/packages/data-table-react-1.0.0.tgz');
  run(app.folder, 'npm', [
    'install', '--no-audit', '--no-fund', packageFile,
    'react@19', 'react-dom@19', '@types/react@19', '@types/react-dom@19',
  ]);
});
after(() => app.remove());

test('has types that a strict app accepts', () => {
  run(app.folder, process.execPath, [join(repository, 'node_modules/typescript/bin/tsc'), '-p', '.']);
});

test('can be rendered on a server', () => {
  assert.match(run(app.folder, process.execPath, ['server-render.mjs']), /^<data-table class="mine"/);
});

test('passes every prop on to the table', async () => {
  await esbuild.build({
    absWorkingDir: app.folder,
    entryPoints: ['app.tsx'],
    outfile: 'bundle.js',
    bundle: true,
    format: 'esm',
    jsx: 'automatic',
    define: { 'process.env.NODE_ENV': '"development"' },
  });
  const { page, problems, close } = await openSite(app.folder);
  try {
    const rows = page.getByTestId('row');
    const info = page.getByTestId('page-info');
    await expect(info).toHaveText('1–10 of 30');
    await expect(page.locator('data-table')).toHaveClass('mine');
    await expect(page.getByRole('table', { name: 'Products' })).toBeVisible();

    await page.getByTestId('page-next').click();
    await expect(page.locator('#query')).toContainText('"page":2');

    await page.getByRole('button', { name: 'rows', exact: true }).click();
    await expect(rows).toHaveCount(1);
    await expect(rows).toContainText('New row');

    await page.getByRole('button', { name: 'loading' }).click();
    await expect(page.getByTestId('table-loading')).toBeVisible();
    await page.getByRole('button', { name: 'error' }).click();
    await page.getByTestId('table-retry').click();
    await expect(rows).toContainText('New row');

    // A source that stays the same is asked once, also in strict mode.
    await page.getByRole('button', { name: 'server' }).click();
    await expect(page.getByTestId('table-error')).toBeVisible();
    await page.getByTestId('table-retry').click();
    await expect(rows).toContainText('From the server');
    await expect(page.locator('#calls')).toHaveText('2');
    await page.getByRole('button', { name: 'reload' }).click();
    await expect(page.locator('#calls')).toHaveText('3');

    await page.getByRole('button', { name: 'remove' }).click();
    await expect(page.locator('data-table')).toHaveCount(0);
    assert.deepEqual(problems, []);
  } finally {
    await close();
  }
});
