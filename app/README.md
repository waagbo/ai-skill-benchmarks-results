# Task board

A Trello-style task board for small teams: Blazor WebAssembly with Fluent UI Blazor 5.1, an ASP.NET Core
API, PostgreSQL and .NET Aspire 17. The brief is in [TASK.md](TASK.md).

## Run

Needs the .NET 10 SDK and a running Docker.

```bash
dotnet run --project src/TaskBoard.AppHost
```

The application answers on <http://localhost:5080>. The first start takes longer, because NuGet packages,
the Aspire CLI and the PostgreSQL image are downloaded.

In the `Development` environment an empty database is seeded. All users have the password `Passw0rd!`:

| User | Boards |
| --- | --- |
| `alice@example.test` | Owner of *Website relaunch* |
| `bob@example.test` | Member of *Website relaunch* |
| `carol@example.test` | None |

The data lives in a Docker volume and survives restarts. To start again from the seed data, stop the
application, remove the PostgreSQL container and its volume (`docker volume ls` shows it as
`taskboard.apphost-…-postgres-data`), and start it again.

## Test

```bash
dotnet test
```

The tests run the real server against a throwaway PostgreSQL container, so Docker is needed. They cover
the API: access rules, the seed data, moving and ordering, saving, archiving and labels. They do not
drive a browser.

## Layout

| Path | Contents |
| --- | --- |
| `src/TaskBoard.AppHost` | Aspire orchestration |
| `src/TaskBoard.Web` | API, sign-in, database and migrations; also serves the client |
| `src/TaskBoard.Client` | Blazor WebAssembly frontend |
| `src/TaskBoard.Shared` | Request and response types used by both |
| `tests/TaskBoard.Tests` | Integration tests |

## How it behaves

- **Roles.** A board has one owner and any number of members. The owner adds members by the email address
  of an existing user, removes them, and can delete the board. Members can do everything else.
- **Nothing is deleted permanently.** *Remove card* archives the card; *Archived cards* in the board menu
  restores it. Deleted boards and removed checklist items stay in the database, but there is no screen
  that brings them back. A removed member's card assignments come back if the member is added again.
- **Labels** belong to a board. New boards start with the five in the reference design. Members can add
  and rename them, choosing from the same five colours.
- **Moving without a mouse.** Focus a card and hold Alt with an arrow key, or use the *List* and position
  fields in the card dialog. Lists are reordered from their `⋯` menu, or by dragging the header.
- **Editing at the same time.** If somebody else saved a card while you had it open, your save is refused
  instead of overwriting theirs. Other people's changes show up after your next action or a reload.

## Database changes

Migrations are applied when the server starts. After changing the entities:

```bash
dotnet tool restore
ConnectionStrings__taskboard="Host=localhost;Database=design" \
  dotnet ef migrations add <Name> --project src/TaskBoard.Web -o Data/Migrations
```

## Not included

There is no registration, password reset or email. Users exist only through the development seed, so
**outside `Development` there is no way to create a user yet**. That has to be added before the
application is deployed.
