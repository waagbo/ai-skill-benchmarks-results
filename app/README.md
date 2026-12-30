# Task board

A Trello-style task board for small teams: .NET 10, Aspire 17, Blazor WebAssembly with Fluent UI, PostgreSQL.

## Run

Needs the .NET 10 SDK and Docker.

```bash
dotnet run --project src/TaskBoard.AppHost
```

The app is on http://localhost:5080. In `Development` an empty database is seeded with test users, all with the
password `Passw0rd!`:

| User | Seeded board |
| --- | --- |
| `alice@example.test` | Owner of *Website relaunch* |
| `bob@example.test` | Member of *Website relaunch* |
| `carol@example.test` | None |

Data is kept in the Docker volume `taskboard-pgdata`. The database password is generated once and kept in the
AppHost's user secrets. To start over, stop the app and run `docker volume rm taskboard-pgdata`.

## Develop

```bash
dotnet build TaskBoard.slnx -warnaserror
dotnet test --solution TaskBoard.slnx              # needs Docker; uses a throwaway database
dotnet test --project tests/TaskBoard.UnitTests    # no Docker needed
dotnet format TaskBoard.slnx --verify-no-changes
dotnet tool restore && dotnet ef migrations add <Name> --project src/TaskBoard.Web
```

Requirements are in `TASK.md` and `SPEC.md`; the implementation plan is in `tasks/`.

## Before using it for real

- Outside `Development` there are no accounts, and there is no registration. Accounts have to be created first.
- Serve it over HTTPS only. The session cookie is then `Secure` with the `__Host-` prefix.
- Behind a reverse proxy, configure forwarded headers. Otherwise every user shares one client address for the
  limit on failed sign-ins.
- Anyone who knows an email address can lock that account for 15 minutes with five wrong passwords.
- There is no second sign-in factor.
- Set `AllowedHosts` to the public host name. Only `Development` restricts it.
- A user who owns any board can learn whether an email has an account, by trying to add it as a member.

## Where it differs from the Fluent UI rule

- Dragging uses `FluentDragContainer`, not `FluentSortableList`: the latter loads its script from `unpkg.com`,
  which the Content-Security-Policy blocks on purpose.
- A card is a clickable `div` around a Fluent button, because it holds other controls. The label chips and
  initials are plain, non-interactive elements.
- The "Reload" link shown if the app itself crashes is plain HTML, since Fluent is not available then.
