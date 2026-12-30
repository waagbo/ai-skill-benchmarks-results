# data-table-react

The React 19 version of `<data-table>`. It contains the web component; React is its only peer dependency.

```tsx
import { DataTable, type Column } from 'data-table-react';

const columns: Column[] = [
  { field: 'name', header: 'Name' },
  { field: 'price', header: 'Price', type: 'number', decimals: 2 },
];

export function Products() {
  return <DataTable columns={columns} rows={[{ name: 'Desk lamp', price: 349 }]} />;
}
```

The documentation of the component describes every property and event.
