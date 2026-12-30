# data-table-react

`<DataTable>` for React 19. It renders the `<data-table>` web component, which is part of this package.

```tsx
import { DataTable, type Column } from 'data-table-react';

const columns: Column[] = [
  { field: 'name', header: 'Name' },
  { field: 'price', header: 'Price', type: 'number' },
];

export function Products({ products }: { products: { name: string; price: number }[] }) {
  return <DataTable label="Products" columns={columns} rows={products} />;
}
```

Keep `columns`, `nested` and `source` the same between renders, with module constants,
`useMemo` or `useCallback`. A new `source` function asks the server again.

The documentation page of the demo site describes the whole API.
