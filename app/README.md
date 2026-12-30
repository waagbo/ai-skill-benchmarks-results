# Task board

A Trello-style task board for small teams: Blazor WebAssembly with Fluent UI, ASP.NET Core and
PostgreSQL, started by .NET Aspire. [TASK.md](TASK.md) is the task, [SPEC.md](SPEC.md) the decisions
made on top of it.

## Run

You need the .NET 10 SDK and Docker.

```bash
dotnet run --project src/TaskBoard.AppHost
```

The app is on <http://localhost:5080>. The first start downloads packages and the PostgreSQL image.

In `Development` an empty database is seeded. All users have the password `Passw0rd!`:

| User | Board *Website relaunch* |
| --- | --- |
| `alice@example.test` | Owner |
| `bob@example.test` | Member |
| `carol@example.test` | No access |

The data is in the Docker volume `taskboard-data`. To start over, stop the app and run
`docker volume rm taskboard-data`.

There is no way to create users outside `Development`, so this version is a development setup only.

## Develop

```bash
dotnet build TaskBoard.slnx                          # warnings are errors
dotnet test --solution TaskBoard.slnx                # integration tests need Docker
dotnet format TaskBoard.slnx --verify-no-changes

dotnet tool restore
dotnet ef migrations add <Name> --project src/TaskBoard.Server
```

| Project | Holds |
| --- | --- |
| `src/TaskBoard.AppHost` | PostgreSQL and the web app |
| `src/TaskBoard.Server` | API, sign-in, database, migrations, seed |
| `src/TaskBoard.Client` | Pages and components |
| `src/TaskBoard.Shared` | Contracts and the rules that need no database or UI |
| `tests/` | Unit tests for the rules; API tests against a real PostgreSQL |

There are no browser tests in the repository.
