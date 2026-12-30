# Task board

A task board in the style of Trello for small teams: ASP.NET Core, Blazor WebAssembly with Fluent UI, PostgreSQL and .NET Aspire.

## Run

You need the .NET 10 SDK and Docker.

```bash
dotnet run --project src/TaskBoard.AppHost
```

Open <http://localhost:5080>. In Development, an empty database gets demonstration data. All users have the password `Passw0rd!`.

| User | Role on "Website relaunch" |
| ---- | -------------------------- |
| `alice@example.test` | Owner |
| `bob@example.test` | Member |
| `carol@example.test` | None |

The data stays in a Docker volume. To start again with new data, stop the application and remove the volume `taskboard.apphost-…-postgres-data` with `docker volume rm`.

## Test

```bash
dotnet test
```

## Before production

The application is made to run locally. A deployment still needs these:

- **Database**: apply the migrations as a separate step, for example with an EF Core migration bundle. The server does this itself only in Development.
- **Users**: there is no way to create a user outside Development.
- **Cookie keys**: keep the ASP.NET Core data protection keys in a protected store that survives a new server.
- **Reverse proxy**: set up forwarded headers. Without them the sign-in rate limit counts all visitors as one.
- **Audit log**: the application does not record who changed what.

## Documentation

- [Architecture](docs/architecture.md)
- [Testing](docs/testing.md)
