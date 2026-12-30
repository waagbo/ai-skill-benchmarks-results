# Task board

A Trello-style task board for small teams. The requirements are in [TASK.md](TASK.md).

## Run

You need the .NET 10 SDK and Docker.

```sh
dotnet run --project src/TaskBoard.AppHost
```

Open <http://localhost:5080>. The first start downloads packages and the PostgreSQL image, so it takes longer.
The terminal shows a link to the Aspire dashboard with logs and traces.

In the `Development` environment an empty database is filled with demo data. All users have the password
`Passw0rd!`:

| User | Boards |
| --- | --- |
| `alice@example.test` | Owner of *Website relaunch* |
| `bob@example.test` | Member of *Website relaunch* |
| `carol@example.test` | None |

Data is kept in a Docker volume and survives restarts. To start over, stop the application and remove the
volume (`docker volume ls`, then `docker volume rm taskboard.apphost-…-postgres-data`).

## Using the board

- **Move a card:** drag it (on touch screens, press and hold first), or focus it and press `Alt` with an arrow
  key. The card dialog can also move it to another list.
- **Reorder or rename a list:** use the `…` menu of the list.
- **Filter:** type in the filter box, and/or select labels. A card is shown if it matches the text and has any
  of the selected labels.
- **Card dialog:** changes to the card are stored when you press *Save*; *Cancel* and `Escape` discard them.
  A new label created from the dialog is added to the board at once. *Remove card* takes effect immediately.
- **Members:** the owner of a board adds existing users by email address and removes them.

## Code

| Path | Contents |
| --- | --- |
| `src/TaskBoard.AppHost` | Aspire: PostgreSQL and the web application |
| `src/TaskBoard.Server` | API, sign-in, EF Core model and migrations, seed data; also serves the client |
| `src/TaskBoard.Client` | Blazor WebAssembly with Fluent UI; `wwwroot/js/board.js` handles dragging |
| `src/TaskBoard.Contracts` | Requests, responses and field limits shared by client and server |
| `src/TaskBoard.ServiceDefaults` | OpenTelemetry for the Aspire dashboard |
| `tests/TaskBoard.Tests` | API tests and browser tests against a real PostgreSQL |

How it fits together:

- Sign-in uses ASP.NET Core Identity with an HttpOnly, `SameSite=Strict` cookie. Every endpoint requires a
  signed-in user unless marked otherwise, and everything under `/api/boards/{id}` requires membership.
- Every change to a board takes a row lock on it before checking membership, so simultaneous changes cannot
  corrupt the order of cards or lists.
- A card has a version number, and saving an edit based on an old version is refused. The dialog then takes in
  the other person's changes, keeps yours, names any field you both changed, and lets you save again.

## Tests

The tests need Docker and a browser. Either install Playwright's Chromium once:

```sh
dotnet build tests/TaskBoard.Tests
pwsh tests/TaskBoard.Tests/bin/Debug/net10.0/playwright.ps1 install chromium
```

or use an installed Chrome or Edge by setting `TASKBOARD_TEST_BROWSER=chrome` (or `msedge`). Then:

```sh
dotnet test --project tests/TaskBoard.Tests
```

## Changing the database

```sh
dotnet tool restore
dotnet ef migrations add <Name> --project src/TaskBoard.Server --output-dir Data/Migrations
```

Migrations are applied when the server starts.

## Limits of this version

- A board does not update by itself when someone else changes it; it refreshes on your next action or reload.
- Boards, lists and labels cannot be deleted.
- Accounts cannot be created or changed in the application.
- It is set up for local use. A real deployment needs HTTPS and shared Data Protection keys.
