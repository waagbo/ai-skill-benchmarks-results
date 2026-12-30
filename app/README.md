# Data table

A table with search, sorting, filters, paging and nested tables: one web component, `<data-table>`,
with a package for React 19 and a library for Blazor on .NET 10. [TASK.md](TASK.md) is the specification.

## Build and start

You need Node.js 22 or later and the .NET 10 SDK.

```sh
npm ci
npm run build
npm start          # http://localhost:5090
```

The build writes the npm and NuGet packages to `dist/packages`, and the demo site to `dist/site`.

| Address | Content |
| ------- | ------- |
| `/` | How to install and use the table, the whole API and live examples |
| `/demo/html`, `/demo/react`, `/demo/blazor` | The orders table. Add `?source=server` to get one page at a time from the server |

## More

- [Architecture](docs/architecture.md)
- [Testing](docs/testing.md)
