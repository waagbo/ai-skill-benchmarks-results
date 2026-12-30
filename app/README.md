# Task board

A task board for small teams: cards in lists on a board, moved as the work progresses. The specification is in [TASK.md](TASK.md).

## Run

You need the .NET 10 SDK and Docker.

```sh
dotnet run --project src/TaskBoard.AppHost
```

Then open <http://localhost:5080>. The console also shows how to open the Aspire dashboard.

In `Development` an empty database is filled with sample data:

| User | Password | Board *Website relaunch* |
| ---- | -------- | ------------------------ |
| `alice@example.test` | `Passw0rd!` | owner |
| `bob@example.test` | `Passw0rd!` | member |
| `carol@example.test` | `Passw0rd!` | no access |

There is no sign-up. Outside `Development` the database starts without users.

## Data

The database keeps its data in a Docker volume, so it is still there after a restart. To start over, stop the application and remove the volume:

```sh
docker volume ls --filter name=taskboard
docker volume rm <the name from the list>
```

## Moving cards without a mouse

Tab to the **…** button of a card, press Enter and choose **Move up**, **Move down** or **Move to …**. The card dialog also has a **List** field.

## More

- [Architecture](docs/architecture.md)
- [Testing](docs/testing.md)

A new migration: `dotnet tool restore`, then

```sh
ConnectionStrings__taskboard="Host=localhost" dotnet ef migrations add <Name> --project src/TaskBoard.Server --output-dir Data/Migrations
```
