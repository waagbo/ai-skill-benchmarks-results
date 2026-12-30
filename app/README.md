# Task board

A Trello-style board for small teams. The requirements are in [TASK.md](TASK.md).

## Run

Needs the .NET 10 SDK and a running Docker.

```bash
dotnet run --project src/TaskBoard.AppHost
```

Then open <http://localhost:5080>. The first start downloads packages and the PostgreSQL image.

In Development an empty database is seeded with the data from TASK.md. All seeded users have the
password `Passw0rd!`: `alice@example.test` (owner), `bob@example.test` (member), `carol@example.test` (no boards).

The data lives in a Docker volume named `taskboard.apphost-<hash>-postgres-data`. Remove that volume to start over.

## Test

```bash
dotnet test tests/TaskBoard.Tests
```

The tests start their own PostgreSQL container, separate from the application's data.

## Layout

| Project | Content |
| --- | --- |
| `src/TaskBoard.AppHost` | Aspire host: PostgreSQL and the web application |
| `src/TaskBoard.Api` | HTTP API, sign-in, database and migrations. Also serves the client |
| `src/TaskBoard.Web` | Blazor WebAssembly client |
| `src/TaskBoard.Shared` | Contracts used by both |
| `src/TaskBoard.ServiceDefaults` | Aspire defaults (telemetry, resilience) |

Migrations are applied when the API starts. To add one:

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/TaskBoard.Api -o Data/Migrations
```

## Rules

- A board has an owner and members. The owner adds members (existing users, by email), removes them and can delete the board. Members can do everything else.
- Nothing is deleted from the database: removed cards are archived and can be restored, and deleted boards and checklist items are only hidden.
- Each board has its own labels, starting with five. Members add and rename them, choosing from the five colours of the design. Names are unique on a board.
- There is no self-registration, email or password reset. Outside Development nothing creates users yet.
- Five wrong passwords lock an account for five minutes.

## Moving cards without a mouse

Focus a card and press Alt with an arrow key, or open it and use the **List** and **Position** fields.
