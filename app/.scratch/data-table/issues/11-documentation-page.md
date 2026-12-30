# 11: Documentation page

Part of the [Data table spec](../spec.md).

**What to build:** The page at `/` explains how to install and use the component in plain HTML, React and Blazor, describes the whole API and has live examples, laid out as `reference/documentation.png`.

**Blocked by:** 09, 10

**Status:** resolved

- [x] Side navigation leads to Getting started, Live example, Columns, Nested tables, Rows from a server, Colours and theme, API, and the three demos.
- [x] The installation steps and code samples for all three work when copied.
- [x] The API section covers every property, attribute, event, method and CSS custom property, the column settings, the query and result, the React props and the Blazor parameters.
- [x] The rules for search, filters and sorting are described, so that a server can give the same rows in the same order.
- [x] The live examples work.
- [x] The page follows light and dark and can be used from the keyboard.

## Comments

- The installation steps name the packages at the absolute path of `artifacts/` on the machine that built the site (`scripts/build.mjs` fills it in), as nothing is published. A site served from elsewhere would show the build machine's path.
- The Blazor steps use a `nuget.config` with package source mapping, so `DataTable.Blazor` can only come from the build.
- The React and Blazor samples, for both sources, were run as copied from the page in a new Vite project and a new `dotnet new blazorwasm` project. That check is not in the tests; the plain HTML samples are.
