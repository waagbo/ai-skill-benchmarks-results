# 01: Orders in all three demos

Part of the [Data table spec](../spec.md).

**What to build:** Opening the plain HTML, React or Blazor demo shows the orders in a `<data-table>`: the first 25, formatted by **Column type**, looking like the images in `reference/`. One web component serves all three, through the React and Blazor packages. This is the first path through every layer: build, component, packages, demo site and tests.

**Blocked by:** None (can start immediately)

**Status:** resolved

- [x] `npm ci` and `npm run build` build everything, including the .NET projects, the npm package `data-table-react` and the NuGet package `DataTable.Blazor`. `npm start` serves `http://localhost:5090`. Only Node.js 22 and the .NET 10 SDK are needed, with no extra .NET workload.
- [x] The build generates the orders with the unchanged generator, and no build output is committed.
- [x] `/data-table.js` is one ES module that defines `<data-table>`, and the basic use in `TASK.md` works exactly as written.
- [x] `/demo/html`, `/demo/react` and `/demo/blazor` (WebAssembly) show the same first 25 orders from a **Browser source**, with and without `?source=browser`.
- [x] The React and Blazor packages use the web component and draw no table of their own. Installing the one package is enough.
- [x] Loading the component twice on a page is harmless, and importing the React package outside a browser does not fail.
- [x] Cells look as in the images: grouped, right-aligned numbers with the set decimals, dates like "18 Jul 2026" ("Sep", not "Sept"), a status as a coloured dot with its name, "–" for an **Empty value**. No time zone shifts a date.
- [x] Values and headings are shown as text, never as markup.
- [x] `table-loading` shows while `rows` was never set, and `table-empty` for an empty list.
- [x] The Blazor component is generic over the row type, `nameof` works for fields, enum values arrive as their names, and re-rendering does not send the rows again.
- [x] Headings stay visible while the rows scroll inside the table, a narrow window scrolls sideways, and every colour is a CSS custom property.
- [x] `header`, `row` and `cell` carry the test ids and data attributes of the contract, and a shadow root, if used, is open.
- [x] TypeScript is strict, and the component follows the rules on libraries and dependencies in `TASK.md`.
- [x] One browser test each for plain HTML, React and Blazor runs against the demo site, and there is a command for unit tests.

## Comments

- Layout and commands for later tickets are in the implementer notes. Unit tests (`npm test`) import the built React package, so build first. Browser tests: `npm run test:browser:install` once, then `npm run test:browser` (another port: `PORT=5101`).
- Re-rendering in Blazor was checked by hand with a temporary button; no committed test covers it. Sticky headings, sideways scrolling and the look were checked from screenshots in Chromium.
- The Blazor demo is published on its own and copied into the server's `wwwroot`, so that its `_content/` files sit under `/demo/blazor/`.
- A Choice's colour is `grey`, `purple`, `blue`, `green`, `orange` (themed by `--data-table-<name>`) or any CSS colour.
