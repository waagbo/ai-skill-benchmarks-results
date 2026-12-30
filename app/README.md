# Task board

A Trello-style task board for a small team. People organise work as cards in lists on a board and move the cards as the work progresses.

The app is C# on .NET 10. The client is Blazor WebAssembly with Fluent UI Blazor. The API is ASP.NET Core with EF Core. PostgreSQL stores the data. .NET Aspire starts the app and the database together.

## Run

You need the .NET 10 SDK and Docker.

```bash
dotnet run --project src/TaskBoard.AppHost
```

Open `http://localhost:5080`.

The first start creates the PostgreSQL container and applies the migrations. In the `Development` environment the API seeds an empty database with a small demo workspace.

## Demo accounts

All accounts have the password `Passw0rd!`.

| Email | Name | Boards |
| ----- | ---- | ------ |
| `alice@example.test` | Alice Berg | Owner of *Website relaunch* |
| `bob@example.test` | Bob Lind | Member of *Website relaunch* |
| `carol@example.test` | Carol Dahl | None until a board owner adds her |

## Features

- Boards, with an overview after sign-in and a form to create a board.
- Lists in a fixed order. Add, rename and move lists from the list menu.
- Cards with a title, description, labels, due date, checklist and assignees.
- Drag cards within a list and between lists. A keyboard alternative uses Ctrl and the arrow keys.
- Coloured labels with the label name always visible.
- Due dates, with overdue cards marked in red.
- Checklist progress and member avatars on each card.
- Filters by text and by label.
- Email and password sign-in. Only board members can open a board.
- Every change is stored in PostgreSQL and survives a reload and a restart.

## Tests

```bash
dotnet test
```

The integration tests start PostgreSQL in a Docker container with Testcontainers, start the API in process, and check sign-in, board membership, the seed data, and board, list and card changes. See [docs/testing.md](docs/testing.md).

## Design

The architecture and the security boundaries are in [docs/architecture.md](docs/architecture.md). The domain terms are in [GLOSSARY.md](GLOSSARY.md).

To start again with an empty database, stop the app and remove the Docker volume:

```bash
docker volume rm taskboard-postgres
```
