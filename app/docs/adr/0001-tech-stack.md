# Tech stack

The task board is built for local use first, without choices that would be unsafe in production. `TASK.md` fixes the main technologies, and its verification contract is followed exactly. Versions are those in `TASK.md`, packages are stable releases only, and current APIs are preferred over deprecated ones.

## Platform

- **C# on .NET 10, Blazor WebAssembly, Fluent UI Blazor 5.1, PostgreSQL, .NET Aspire 17**: required by `TASK.md`.
- **One server project serves both the Blazor app and its own API**, on the same address: one origin keeps sign-in by cookie simple. The preview package `Aspire.Hosting.Blazor` is not used.
- **No prerendering on the server**: it adds work that nothing asks for. The first visit waits while the .NET runtime downloads.
- **No live updates**: not needed now. Others' changes appear after a reload.
- **Local only, with no deployment and no CI pipeline**: not needed now.

## Sign-in

- **ASP.NET Core Identity, with email and password in our own database**: no external sign-in and no separate identity server, decided at setup.
- **The session is a cookie that page scripts cannot read, and the browser stores no tokens**: [Microsoft recommends cookies for browser apps](https://github.com/dotnet/AspNetCore.Docs/blob/main/aspnetcore/security/authentication/identity-api-authorization.md). The cookie is same-site, and requests that change data are protected against cross-site request forgery.
- **HTTPS everywhere except local development**, which answers on `http://localhost:5080` as `TASK.md` requires.
- **Lockout after 5 wrong passwords, for 5 minutes**, both settings: it slows password guessing. Anyone who knows an email address can lock that account on purpose.
- **No second factor**: the verification contract signs in with a password alone. A stolen password is enough to get in.
- **No self-registration, email sending or password reset**: not needed now. A board's owner adds a member by the email address of an existing user. Only the Development seed data creates users, so a deployment would first need a way to create them.

## Data

- **PostgreSQL 18**: installed here, and the [default image in Aspire 17](https://github.com/microsoft/aspire/blob/v17.0.2/src/Aspire.Hosting.PostgreSQL/PostgresContainerImageTags.cs) (18.6).
- **Entity Framework Core 10 with EF Core migrations**: decided at setup.
- **Migrations are applied automatically when the AppHost starts**, so no other step is needed. A deployment would apply them as a step of its own, because [applying them from the running application is risky in production](https://github.com/dotnet/EntityFramework.Docs/blob/main/entity-framework/core/managing-schemas/migrations/applying.md).
- **The database is kept in a Docker volume**: data has to survive a restart of the AppHost. There are no backups and no extra database tools.

## Tests

- **xUnit unit tests for the rules, and at least one integration test against a real PostgreSQL database.**
- **No browser tests**: a separate check covers that.
