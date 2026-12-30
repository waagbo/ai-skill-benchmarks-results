# Task board

A Trello-style task board for small teams. The requirements are in [TASK.md](TASK.md).

## Run

You need the .NET 10 SDK and Docker.

```sh
dotnet run --project src/TaskBoard.AppHost
```

The application is at <http://localhost:5080>. The terminal also prints a link to the Aspire dashboard,
with logs and traces.

The first start takes longer: .NET downloads the Aspire CLI bundle and Docker pulls PostgreSQL.

In development, an empty database gets the demo data from TASK.md. All demo users have the password
`Passw0rd!`: `alice@example.test` (owner of *Website relaunch*), `bob@example.test` (member) and
`carol@example.test` (no boards).

### Starting over

Data is kept in a Docker volume. To get the demo data back, stop the application and remove it:

```sh
docker volume rm $(docker volume ls -q --filter name=taskboard)
```

Aspire generates the database password on the first start and keeps it under `~/.aspire/secrets`. If that
is deleted while the volume remains, the application cannot connect; removing the volume fixes that.

## Who can do what

| | Owner | Member | Others |
| --- | --- | --- | --- |
| See and change the board: lists, cards, labels | yes | yes | no |
| Add and remove members, delete the board | yes | no | no |

Whoever creates a board owns it. The owner adds members by the email address of an existing user. There is
no registration, invitation email or password reset.

Every new board starts with the five labels of the design. Members can add and rename labels, choosing
from those five colours.

A card is overdue from the day after its due date, judged by the date in the reader's browser.

## Moving cards

- **Mouse:** drag a card within a list or to another list.
- **Keyboard, drag-style:** focus a card (Tab), press Space, move it with the arrow keys, press Space.
  Left and right put it at the top of the neighbouring list.
- **Keyboard or touch, from the card:** open it and choose another list under *List*.

## Code

| Project | Contents |
| --- | --- |
| `src/TaskBoard.AppHost` | Aspire: PostgreSQL and the web application |
| `src/TaskBoard.Web` | ASP.NET Core: the API, sign-in, EF Core model and migrations. Also serves the client |
| `src/TaskBoard.Client` | Blazor WebAssembly with Fluent UI Blazor |
| `src/TaskBoard.Shared` | Request and response types, and the rules both sides use |
| `src/TaskBoard.ServiceDefaults` | Health checks and telemetry |
| `tests/TaskBoard.Tests` | Unit tests, and API tests against a real PostgreSQL |

Every change to a board locks that board for the length of its transaction, so simultaneous changes
cannot leave cards sharing a position. Saving a card fails, rather than overwriting, if someone else saved
it after you opened it.

Changes made by others appear when you reload, open a card or change something yourself. They are not
pushed live.

### Workarounds for third-party behaviour

`src/TaskBoard.Client/wwwroot/js/app.js` holds small fixes for how SortableJS and the Fluent web
components handle dragging and the Escape and Enter keys. Each has a comment saying why. Check whether
they are still needed when upgrading `Microsoft.FluentUI.AspNetCore.Components`.

SortableJS 1.15.6 is included in `wwwroot/lib`. Without it, `FluentSortableList` would load it from the
unpkg CDN.

## Test

Docker must be running.

```sh
dotnet test tests/TaskBoard.Tests
```

## Change the database schema

Edit the entities in `src/TaskBoard.Web/Data`, then add a migration. It is applied at the next start.

```sh
dotnet tool restore
dotnet ef migrations add <Name> --project src/TaskBoard.Web --output-dir Data/Migrations
```

## Before using it for real

This is set up to run on one machine for development.

- Users only come from the demo data, which is added in development only.
- It serves plain HTTP. Put it behind HTTPS, so that the sign-in cookie and passwords are protected.
