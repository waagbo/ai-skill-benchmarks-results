# Task board

A task board for small teams: Blazor WebAssembly, ASP.NET Core and PostgreSQL, run by .NET Aspire.

## Start

With the .NET 10 SDK and Docker installed:

```bash
dotnet run --project src/TaskBoard.AppHost
```

Then open http://localhost:5080. In the `Development` environment an empty database is seeded with example users; sign in as `alice@example.test` with the password `Passw0rd!`.

`dotnet test` runs the tests, which need Docker too.

## Structure

| Project | Contents |
| --- | --- |
| `src/TaskBoard.AppHost` | Starts the database and the web application |
| `src/TaskBoard.Web` | HTTP API, sign-in, database and migrations; also serves the client |
| `src/TaskBoard.Client` | The user interface (Blazor WebAssembly with Fluent UI) |
| `src/TaskBoard.Domain` | Rules that need no database |
| `src/TaskBoard.Contracts` | What the client and the API send each other |
| `tests` | API tests against PostgreSQL, and tests of the domain rules |
