# Task board

A Trello-style task board for small teams: Blazor WebAssembly, ASP.NET Core, PostgreSQL, started by .NET Aspire.
Requirements are in `TASK.md`, behaviour in `SPEC.md`.

## Run

Needs the .NET 10 SDK and Docker.

```bash
dotnet run --project src/TaskBoard.AppHost
```

Open http://localhost:5080. On an empty database the development data is seeded; all users have the password `Passw0rd!`.

| User | Board access |
| --- | --- |
| `alice@example.test` | Owner of *Website relaunch* |
| `bob@example.test` | Member of *Website relaunch* |
| `carol@example.test` | None |

## Develop

```bash
dotnet build TaskBoard.slnx -warnaserror
dotnet test TaskBoard.slnx                        # needs Docker
dotnet format TaskBoard.slnx --verify-no-changes
dotnet tool restore                               # once, before adding a migration
dotnet ef migrations add <Name> --project src/TaskBoard.Web
```

## Data

The database lives in a Docker volume named `taskboard.apphost-<hash of the path>-postgres-data`.
Its password is generated on first start and kept in the AppHost's user secrets.

- To start again from the seed data, stop the application and remove that volume.
- If the user secrets are lost but the volume remains, the database refuses the new password
  and the web app never starts. Remove the volume.

## Known limits

- Production has no users: there is no sign-up or admin tool (out of scope).
- Sign-in has no lockout or rate limit.
- Checked in desktop Chrome only. Firefox, Safari and touch screens are untested.
- UI behaviour has no automated tests; server behaviour and client rules do.
