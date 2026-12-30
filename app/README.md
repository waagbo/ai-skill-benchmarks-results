# Task board

A Trello-style task board for small teams. What it does is described in `SPEC.md`; `TASK.md` holds the
original brief, the test ids and the seed data.

## Run

You need the .NET 10 SDK and Docker.

```bash
dotnet run --project src/TaskBoard.AppHost
```

The app is at `http://localhost:5080`. The first run downloads the PostgreSQL image and the Aspire CLI
bundle, so it needs internet access and takes longer. The terminal shows the link to the Aspire dashboard.

In `Development`, an empty database is filled with the board *Website relaunch*. All three users have the
password `Passw0rd!`.

| Email | Boards |
| --- | --- |
| `alice@example.test` | owns *Website relaunch* |
| `bob@example.test` | member of it |
| `carol@example.test` | none |

Data is kept in a Docker volume named `taskboard.apphost-…-postgres-data`, and the database password in
the AppHost's user secrets. To start again from the seed data, stop the app and remove the volume
(`docker volume ls`, then `docker volume rm <name>`).

## Develop

```bash
dotnet build TaskBoard.slnx -warnaserror
dotnet test TaskBoard.slnx                        # all tests (needs Docker)
dotnet test tests/TaskBoard.UnitTests             # rules only
dotnet format TaskBoard.slnx --verify-no-changes
dotnet tool restore                               # once, before migration commands
dotnet ef migrations add <Name> --project src/TaskBoard.Web -o Data/Migrations
```

Migrations are applied when the app starts. Integration tests run their own PostgreSQL without a data
volume, so they never touch your data.

| Project | Holds |
| --- | --- |
| `src/TaskBoard.AppHost` | Aspire: PostgreSQL and the web app |
| `src/TaskBoard.ServiceDefaults` | Telemetry, service discovery, resilience |
| `src/TaskBoard.Web` | API, sign-in, data, and hosting of the client |
| `src/TaskBoard.Client` | Blazor WebAssembly client |
| `src/TaskBoard.Contracts` | Requests, responses, limits and the rules both sides use |

## Things to know

- **No health endpoints.** `/health` and `/alive` would answer signed-out callers. The AppHost watches the
  sign-in page instead.
- **Writes need the header `X-TaskBoard-Csrf`** (any value). This is the CSRF protection.
- **Every field of a request body is required**, so that a missing list is not read as an empty one.
- **`wwwroot/js/keys.js`** makes Esc close an open list or small form before the dialog around it, and makes
  Enter open a dropdown. Blazor cannot cancel a key conditionally.
- **Outside `Development` there is no way to create users.** Self-registration is out of scope.
