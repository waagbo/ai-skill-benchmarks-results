# Tech stack

`TASK.md` fixes most of the stack and leaves the build and test tools open. This records both, with the reasons confirmed when the repository was set up.

## Set by `TASK.md`

- **`<data-table>` is a custom element in strict TypeScript, on standard browser APIs, without runtime dependencies or any table, grid, web component, component or CSS library.** One implementation then serves plain HTML, React and Blazor.
- **The React version is an npm package for React 19, with types.** React 19 assigns a prop as a property when the custom element has a matching one ([React 19](https://react.dev/blog/2024/12/05/react-19)), so the package can stay a thin wrapper.
- **The Blazor version is a Razor class library on .NET 10, shipped as a NuGet package, that works in Blazor WebAssembly. The demo site is ASP.NET Core on .NET 10.** .NET 10 has long-term support until 14 November 2028 ([.NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)).
- **Node.js 22 with npm builds and starts everything.** Its support ends on 30 April 2027 ([release schedule](https://raw.githubusercontent.com/nodejs/Release/main/schedule.json)).

Installed at setup: Node 22.24.0, npm 10.9.9, .NET SDK 10.0.116.

## Chosen

- **Browsers: current Chrome, Edge, Firefox and Safari, without polyfills.**
- **No database.** The orders are generated and only read, so the demo server holds them in memory.
- **No deployment and no publishing.** The demo runs at `localhost:5090`, and both packages are built but not released to a registry.
- **One repository with npm workspaces, and `npm run build` also builds .NET**, because one command has to build everything.
- **esbuild bundles the JavaScript; `tsc` checks types and writes declarations**, which esbuild does not do.
- **Tests: Node's built-in runner for TypeScript (no added dependency), xUnit for C#, and Playwright in Chromium, Firefox and WebKit.**
- **No CI until there is a remote to run it.**

## Consequences

- Search, filtering and sorting are written twice: in TypeScript for rows in the browser, and in C# for the server. Both have to give the same rows in the same order, so the same test cases run against both.
- Text comparison therefore needs one rule that both follow. The data has names with `Å` and `Ö`, and lower-case prefixes such as `de Vries`.
- Safari itself is not tested, only its engine through Playwright's WebKit.
- Node 22 needs an upgrade soon.
