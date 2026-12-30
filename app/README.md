# Task board

A Trello-style task board for small teams. The requirements are in [TASK.md](TASK.md).

## Run

Needs the .NET 10 SDK and Docker.

```bash
dotnet run --project src/TaskBoard.AppHost
```

Open <http://localhost:5080>. The first start takes longer: it downloads packages, the Aspire tooling and the PostgreSQL image. The Aspire dashboard link, with logs and traces, is printed in the console.

In `Development` (the default) an empty database is filled with demo data. All demo users have the password `Passw0rd!`:

| User | Boards |
| --- | --- |
| `alice@example.test` | Owner of *Website relaunch* |
| `bob@example.test` | Member of *Website relaunch* |
| `carol@example.test` | None |

The data lives in a Docker volume named `taskboard.apphost-<hash>-postgres-data`. Its password is kept in your user profile (`~/.aspire/secrets`). To start over, stop the application and remove the volume. Due dates in the demo data are set relative to the day of seeding.

## Test

```bash
dotnet test tests/TaskBoard.Tests
```

The tests run the server against a throwaway PostgreSQL container. They cover access rules, moving cards, saving cards, sign-in and the demo data. They do not cover the browser.

## Layout

| Project | Content |
| --- | --- |
| `src/TaskBoard.AppHost` | Aspire: PostgreSQL and the web application |
| `src/TaskBoard.Web` | API, sign-in, database and migrations; serves the client |
| `src/TaskBoard.Client` | Blazor WebAssembly user interface |
| `src/TaskBoard.Shared` | Request and response types used by both |
| `src/TaskBoard.ServiceDefaults` | Telemetry for the Aspire dashboard |

A new migration:

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/TaskBoard.Web --output-dir Data/Migrations
```

## Rules

- Only members can see or change a board. Everyone else gets "not found".
- Only the owner adds or removes members, using the email address of an existing account. There is no self-registration.
- A new board starts with the labels Content, Design, Development, Marketing and Research. Any member can add more.
- A card is overdue from the day after its due date, whichever list it is in.
- If two people edit the same card, the second save is refused. Moving a card is not an edit.
- After ten wrong passwords an account is locked for five minutes.
- Other people's changes show up on your next action or reload. There is no live updating.

## Keyboard

Focus a card with Tab. **Enter** opens it. **Space** picks it up, the **arrow keys** move it within and between lists, **Space** drops it and **Escape** puts it back.

Lists are reordered and renamed from the **…** menu in their header.
