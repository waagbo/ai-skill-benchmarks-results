# Task board

A board of lists and cards for small teams: Blazor WebAssembly with Fluent UI, an ASP.NET Core API, PostgreSQL, started by .NET Aspire.

## Run

You need the .NET 10 SDK and Docker.

```sh
dotnet run --project src/TaskBoard.AppHost
```

Open <http://localhost:5080>. The first start downloads the Aspire tools and the PostgreSQL image, so it takes longer.

In the `Development` environment an empty database gets example data. All three users have the password `Passw0rd!`:

| User | Boards |
| ---- | ------ |
| `alice@example.test` | Owner of *Website relaunch* |
| `bob@example.test` | Member of *Website relaunch* |
| `carol@example.test` | None |

Boards are kept in a Docker volume. To start again from the example data, stop the application and remove the volume whose name ends in `-postgres-data` (`docker volume ls`).

## Documents

- [Architecture](docs/architecture.md)
- [Testing](docs/testing.md)

## Database changes

```sh
dotnet tool restore
dotnet ef migrations add <Name> --project src/TaskBoard.Web --output-dir Data/Migrations
```

The server applies new migrations when it starts.
