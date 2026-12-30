# Task board

A Trello-style task board for small teams. The app uses Blazor WebAssembly, Fluent UI, ASP.NET Core, PostgreSQL, and .NET Aspire.

## Run

Install the .NET 10 SDK and Docker. The first run needs network access to restore NuGet packages, acquire the matching Aspire CLI, and pull the PostgreSQL image.

```bash
dotnet run --project src/TaskBoard.AppHost
```

Open <http://localhost:5080>. No manual Aspire CLI or EF Core setup is needed. The AppHost starts PostgreSQL and the web server, waits for the database, applies migrations, and seeds an empty Development database.

The PostgreSQL data volume keeps changes across reloads and restarts.

### Development accounts

All seeded accounts use password `Passw0rd!`.

| Email | Name | Access |
| --- | --- | --- |
| `alice@example.test` | Alice Berg | Owner of Website relaunch |
| `bob@example.test` | Bob Lind | Member of Website relaunch |
| `carol@example.test` | Carol Dahl | No seeded boards |

## Test

```bash
dotnet test TaskBoard.slnx
```

Docker is required for the PostgreSQL integration tests. See [the testing guide](docs/testing.md) for test-type commands, coverage, and manual browser checks.

## Documentation

- [Architecture](docs/architecture.md)
- [Testing](docs/testing.md)
- [User stories](docs/user-stories.md)
- [Glossary](GLOSSARY.md)
