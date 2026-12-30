---
status: accepted
---

# Technology stack

`TASK.md` fixes the main technologies. The agent recommended the rest. The user reviewed a summary and changed the choices on testing and delivery. No code has been built or run against these choices yet.

## Fixed by `TASK.md`

`TASK.md` gives no reasons, so the reasons here are assumptions.

- **C# on .NET 10** (SDK 10.0.116 on the setup machine): a long-term support release, supported until 14 November 2028.
- **Blazor WebAssembly with Fluent UI Blazor 5.1**: one language for client and server, with ready-made components.
- **PostgreSQL, with the schema managed by migrations**: related data that must survive restarts.
- **.NET Aspire 17**: one command starts the application and its database.

## Chosen

- **One ASP.NET Core server** serves the WebAssembly client and its JSON API on `http://localhost:5080`. One origin needs no CORS. Not a Blazor Web App with prerendering: components would then also run on the server, which no requirement asks for.
- **ASP.NET Core Identity with cookie sign-in.** Identity handles password hashing, and scripts in the browser cannot read an HttpOnly cookie. Not bearer tokens or an external identity provider: both add parts that one origin does not need.
- **EF Core 10 with the Npgsql provider and EF migrations.** Identity has a ready store for it. The server applies migrations at startup in Development only. A production release would apply them as a separate step, so that the running application needs no right to change the schema.
- **PostgreSQL 18.6, pinned, with a data volume.** It is the default image of Aspire 17.0.2 and was already on the setup machine. The pin stops an Aspire upgrade from changing the version under an existing volume.
- **Unit tests for the rules, and at least one integration test against a real PostgreSQL database**, with xUnit v3 and `Aspire.Hosting.Testing`, run locally with `dotnet test`. No browser tests: the user has their own check for that.
- **Local only for now.** No deployment and no CI pipeline. No choice may be unsafe in production.

## Safe in production

- Outside Development the server requires HTTPS and marks the sign-in cookie Secure. Development serves `http://localhost:5080`, as `TASK.md` requires.
- Requests that change data are protected against cross-site request forgery.
- Five failed sign-ins lock the account for 5 minutes. These are Identity's default numbers, kept as settings.
- The seeded users and their published password exist only in Development.
- No password or other secret is committed to the repository.

## Consequences

- The client's files download without signing in, because the sign-in page is part of the client. The API enforces sign-in and board membership.
- Aspire 17 C# AppHosts require the Aspire CLI bundle. When no CLI is on the `PATH`, the build fetches the matching one from NuGet with `dnx`, part of the .NET 10 SDK. The first slice must prove that `dotnet run --project src/TaskBoard.AppHost` works on a machine with only the SDK and Docker.
- `Aspire.AppHost.Sdk` is obsolete in Aspire 17. The AppHost uses `Microsoft.NET.Sdk` with the `Aspire.Hosting.AppHost` and `Aspire.Hosting.Dotnet` packages, and adds projects with `AddDotnetProject`.

## Sources

- [.NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)
- The build files and READMEs of the Aspire 17.0.2 packages on NuGet (`Aspire.AppHost.Sdk`, `Aspire.Hosting.AppHost`, `Aspire.Hosting.PostgreSQL`)
