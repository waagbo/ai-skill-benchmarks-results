# Technology stack

TaskBoard is built to `TASK.md`, whose verification contract is followed exactly. It only has to run locally for now, with no deployment and no CI pipeline, but no choice may be unsafe in production. `TASK.md` fixes the language, frontend, database and orchestration without giving reasons, so the reasons for those are assumed.

## Fixed by TASK.md

- **C# on .NET 10**: one language in browser and server.
- **Blazor WebAssembly with Fluent UI Blazor 5.1**: ready-made, accessible controls with one consistent look.
- **PostgreSQL**: the data is highly relational, and it is free to run.
- **.NET Aspire 17**: one command starts the app and the database.

Only stable packages are used, and current APIs are preferred over deprecated ones.

## Application and data

- **One ASP.NET Core server** serves both the WebAssembly client and its own JSON API from the same address, so a sign-in cookie works without cross-origin rules.
- **PostgreSQL 16**, the server version installed on the development machine. Aspire 17.0.2 defaults to 18.6, so the image tag is pinned.
- **A Docker volume** holds the data, so it survives a restart of the AppHost. No extra database tools are added.
- **EF Core with EF Core migrations** for data access and the schema.
- **Outdated saves are refused.** If someone else changed a card in the meantime, their change is kept, and the user is told and can reload.
- **Live updates by polling.** Each change raises a revision number on the board. An open board asks for that number every 2 seconds with an ordinary API request, and loads the board only when the number is higher. The next check waits until the last one is answered or given up. There is no push connection and no added library. The price is a small request from each open board every 2 seconds.

## User interface

- The screens follow the layout and information in `reference/`, not pixel for pixel. Where a Fluent UI component and a screenshot differ, the component wins.
- **Framework and component library first**: no extra JavaScript libraries if they can be avoided. One script of our own, `wwwroot/js/page.js`, reports typing, clicking and a tab that comes back. It also keeps the focus and the field values right when an update is drawn: Fluent UI fields do not show a new value once someone has typed in them.
- **Dragging uses `FluentDragContainer` and `FluentDropZone`**, which ship with Fluent UI and use the browser's own drag and drop. `FluentSortableList` is not used: version 5.1.0 downloads SortableJS from unpkg.com at run time.
- **Without a mouse**, a card is moved with the list field in the card dialog. No other control is added for this, so reordering within a list needs dragging.

## Security

- **Sign-in** is email and password with ASP.NET Core Identity, stored in our own database. There is no external sign-in or identity server.
- **No second factor**: `TASK.md` and its automated check sign in with email and password alone.
- **The session is a cookie** that scripts cannot read (HttpOnly, SameSite=Strict, Secure outside Development), not a token in browser storage, as [Microsoft recommends](https://learn.microsoft.com/aspnet/core/security/authentication/identity-api-authorization) for browser apps.
- **Anti-forgery tokens** are checked on every request that changes something, including sign-in.
- **Only a person keeps a session alive.** A session ends after 15 minutes without typing or clicking. The client marks the requests that it sends by itself, and those do not renew. On typing or clicking it renews at most once a minute.
- **Roles** are owner, editor and viewer. The server reads the role under the lock of the board, so a change of role applies to the next change at once.
- **Lockout**: 5 wrong passwords lock an account for 5 minutes. Both numbers are settings. The price is that someone guessing can lock the real user out.
- **No open registration**: the server offers only its own sign-in and sign-out, not `MapIdentityApi`, which would also expose registration.
- **The server enforces access.** The WebAssembly client only decides what to show.
- **A Content Security Policy** limits scripts to the app's own, as far as Blazor and Fluent UI allow.
- **HTTPS with HSTS** is required outside Development. In Development the app answers on `http://localhost:5080`.
- **Only in Development** are migrations applied automatically and the users with the known password seeded. Elsewhere, migrating is a deliberate step.
- **Secrets**, such as the database password, stay out of the repository.

## Testing

xUnit v3, with unit tests for the rules, component tests of the screens with bUnit, and integration tests against a real PostgreSQL database, started with Aspire's testing package. There are no browser tests, because a separate automated check covers the running application.

## Consequences

- In the AppHost, call `WithImageTag` before `WithDataVolume`. Aspire [picks the mount path from the tag at that moment](https://github.com/microsoft/aspire/blob/v17.0.2/src/Aspire.Hosting.PostgreSQL/PostgresBuilderExtensions.cs); the default tag gives the PostgreSQL 18 path, where version 16 data would not be kept.
