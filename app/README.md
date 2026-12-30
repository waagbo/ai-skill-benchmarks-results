# Task board

A Trello-style task board for small teams: Blazor WebAssembly with Fluent UI, ASP.NET Core, PostgreSQL and .NET Aspire.

## Run

Needs the .NET 10 SDK and Docker.

```sh
dotnet run --project src/TaskBoard.AppHost
```

Open <http://localhost:5080>. In `Development` an empty database is seeded with three users,
`alice@`, `bob@` and `carol@example.test`, all with the password `Passw0rd!`.

Data is kept in a Docker volume. To start over, stop the application, remove the volume
(`docker volume ls`, then `docker volume rm <name>`) and start again.

## Test

```sh
dotnet test
```

Integration tests start the application with a throw-away database. They need Docker.

## Layout

| Path | Contents |
| --- | --- |
| `src/TaskBoard.AppHost` | Aspire orchestration |
| `src/TaskBoard.Web` | API, sign-in, data model and migrations; also serves the client |
| `src/TaskBoard.Client` | Blazor WebAssembly frontend |
| `src/TaskBoard.Shared` | Contracts used by both |
| `src/TaskBoard.ServiceDefaults` | Aspire telemetry defaults |
| `tests/TaskBoard.Tests` | Integration tests |

After changing the model:

```sh
dotnet tool restore
dotnet ef migrations add <Name> --project src/TaskBoard.Web -o Data/Migrations
```

## Behaviour worth knowing

- A board has two roles. The owner adds and removes members and can delete the board. Members do everything else.
- Members are added by the email address of an existing user. There is no registration, email or password reset.
- Cards move by dragging, from the move button on the card, with Alt + arrow keys, or with the list field in the card dialog.
- Nothing is deleted permanently. "Remove card" archives the card; restore it from "Archived cards" on the board.
  The owner restores a deleted board from the boards page. Removed checklist items stay in the database.
- Changes by other users appear after the next change you make or a reload. If someone else changed a card
  while you had it open, saving is refused and you are offered a reload.

## Before any deployment

The application is meant to run locally. Deploying it would need at least:

- HTTPS, and `AllowedHosts` set to the real host name.
- A way to create users. Only `Development` seeds any.
- Encryption at rest for the data protection keys, which are stored in the database.
