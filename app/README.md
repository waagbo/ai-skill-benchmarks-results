# Task board

A Trello-style task board for small teams: .NET 10, Blazor WebAssembly with Fluent UI, PostgreSQL, .NET Aspire.

## Run

Requires the .NET 10 SDK and Docker.

```sh
dotnet run --project src/TaskBoard.AppHost
```

Open <http://localhost:5080>. In `Development` an empty database is seeded with a sample board; sign in as
`alice@example.test`, `bob@example.test` or `carol@example.test`, password `Passw0rd!`.

The data is kept in a Docker volume (`taskboard.apphost-…-postgres-data`). Remove the volume to start over.

## Test

```sh
dotnet test
```

The tests start their own PostgreSQL container.

## Layout

| Project | Content |
| --- | --- |
| `src/TaskBoard.AppHost` | Aspire orchestration |
| `src/TaskBoard.Server` | API, sign-in, EF Core model and migrations; also serves the client |
| `src/TaskBoard.Client` | Blazor WebAssembly frontend |
| `src/TaskBoard.Shared` | Request and response types |
| `tests/TaskBoard.Tests` | Server tests against a real database |

A new migration: `dotnet tool restore`, then
`ConnectionStrings__taskboard="Host=localhost" dotnet ef migrations add <Name> --project src/TaskBoard.Server -o Data/Migrations`.

## Rules the screenshots do not show

- The owner of a board adds (by email, existing users only) and removes members. Members can do everything else.
- Every board has the same five labels.
- A new board starts without lists.
- The card dialog stores nothing until **Save**. Saving over someone else's newer edit is refused.
- **Remove card** removes immediately.
- A board shows other people's changes after a reload or your own next change.
- The label filter shows cards with any of the selected labels, combined with the text filter (title and description).
