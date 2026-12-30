# Task board

A Trello-style task board for small teams. The requirements are in [TASK.md](TASK.md).

## Run

Needs the .NET 10 SDK and Docker.

```bash
dotnet run --project src/TaskBoard.AppHost
```

The application is at <http://localhost:5080>. The console also prints the address of the Aspire dashboard.

On an empty database in `Development`, the users `alice@example.test`, `bob@example.test` and `carol@example.test`
are created with the password `Passw0rd!`.

The data lives in a Docker volume named `taskboard.apphost-…-postgres-data`. Aspire generates the database
password on the first run and keeps it under `~/.aspire/secrets`. To start over with fresh seed data, stop the
application and remove the volume.

## Projects

| Project | What it is |
| --- | --- |
| `src/TaskBoard.AppHost` | Aspire: PostgreSQL and the web application |
| `src/TaskBoard.Web` | ASP.NET Core: JSON API, sign-in (ASP.NET Core Identity, cookie), EF Core migrations; serves the client |
| `src/TaskBoard.Client` | Blazor WebAssembly with Fluent UI Blazor |
| `src/TaskBoard.Shared` | Request and response types used by both |
| `src/TaskBoard.ServiceDefaults` | Health checks and telemetry |

## Rules

- A board has one **owner** and any number of **members**. The owner adds and removes members and can delete the
  board. Members can do everything else. To anyone else the board does not exist (404).
- Accounts cannot be created in the application, and no email is sent. The owner adds a member by the email address
  of an existing user.
- Each board has its own labels in the five colours of the design. New boards start with Content, Design,
  Development, Marketing and Research. Members can add and rename labels.
- The card dialog saves everything at once. If someone else saved the card in the meantime, the save is refused
  rather than overwriting their work. Creating and renaming a label takes effect immediately.
- Other people's changes appear the next time the board is read: after your own next change, or on reload.

## Moving cards without a mouse

Tab to a card, then to the **Move card** button that appears in its corner: it offers *Move up*, *Move down* and
*Move to …*. The list can also be changed in the card dialog. On touch screens, hold a card to drag it.

## Test

API tests, against a throw-away PostgreSQL in Docker:

```bash
dotnet test tests/TaskBoard.Tests
```

Browser tests, against the running application (start it first). They work on boards they create themselves:

```bash
dotnet test tests/TaskBoard.E2E
```

The first run downloads Chromium. Set `PLAYWRIGHT_CHANNEL=chrome` to use an installed Chrome instead.

## Changing the database

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/TaskBoard.Web -o Data/Migrations
```

The design-time tool needs a connection string, any well-formed one will do:
`ConnectionStrings__taskboard="Host=localhost;Database=x;Username=x;Password=x"`.

Migrations are applied when the application starts.

## Before using it for real

- Only the `Development` seed creates users. Elsewhere there is no way to create the first account yet.
- The AppHost serves plain HTTP on localhost. A deployment needs HTTPS.
