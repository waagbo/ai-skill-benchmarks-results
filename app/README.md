# Task board

Run: `dotnet run --project src/TaskBoard.AppHost`, then open http://localhost:5080.
Test: `dotnet test TaskBoard.slnx` (needs Docker; uses its own container, databases and no ports).
Requirements are in `TASK.md`.

Sign in as `alice@example.test` (Owner of the seeded Board), `bob@example.test` (Member) or
`carol@example.test` (no Boards), all with the password `Passw0rd!`. Data is kept in the Docker volume
`taskboard-pgdata`; with the application stopped, `docker volume rm taskboard-pgdata` starts it over.

Without a mouse, a Card is moved to another List with the List field in its dialog. Reordering a Card
within its List needs a mouse or touch.

## Layout

| Project | Holds |
| --- | --- |
| `TaskBoard.AppHost` | Aspire: PostgreSQL and the web host |
| `TaskBoard.Server` | The one web host: JSON API, serves the client |
| `TaskBoard.Client` | Blazor WebAssembly |
| `TaskBoard.Shared` | API contracts and domain rules. No UI or database dependency |

Code is split by feature (`Features/<Feature>/` in Server and Client, `<Feature>/` in Shared).

## Adding to it

- **API**: a `Map<Feature>Endpoints` method, one line in the server's `Program.cs`. Endpoints need a signed-in
  User by default, and changes need the anti-forgery header (both are automatic for the client's `HttpClient`).
  Map everything on one Board on `routes.MapBoardGroup()`, which lets only Members through, and check there
  that a List or Card it is given belongs to that Board.
  What only the Owner may do adds `.RequireOwner()`. A deleted Board (`Board.IsDeleted`) is kept: the group
  answers 404 for it, and a query over Boards outside the group has to leave it out.
- **Board page**: `BoardsPage` is the overview; `BoardPage` composes `BoardHeader` and `BoardLists`.
  `GET /api/boards/{id}` is assembled from each feature's read (`ListsOfAsync`, `CardsOfAsync`, `LabelsOfAsync`),
  so a new field on a Card goes in `CardSummary` and `CardReads`. After a change, a component calls
  `ReloadAsync` on the cascaded `BoardState`.
- **Order**: Lists and Cards sort by a string rank, then by Id. `Rank.Between` (Shared) makes the rank for
  a new or moved item; it refuses two equal neighbours, which simultaneous additions can produce.
- **Data**: entity plus `IEntityTypeConfiguration` in the feature folder, query with `db.Set<T>()`.
  Then `dotnet tool restore` and
  `dotnet ef migrations add <Name> -p src/TaskBoard.Server -o Data/Migrations`.
  Two branches that each add a migration conflict in `AppDbContextModelSnapshot.cs`: after merging, remove your
  migration, take the other branch's snapshot and add yours again.
- **Seed**: add to `Data/DevelopmentSeed.cs`. It only fills an empty database, so after changing it run
  `docker volume rm taskboard-pgdata`.
- **Pages**: components under `Client/Features/` require sign-in. Styles go in `.razor.css` files.
- **API tests**: `IClassFixture<TaskBoardApp>` gives the class its own seeded database; `SignInAsync()` gives a client.

## Filtering

`CardFilter` (Shared) holds the rules and `BoardPage` the filter in force, cascaded to the Lists. It is applied
where Cards are shown and counted: `ListInfo.Cards` always has all of them.

## Cards and the card dialog

Opening a Card `GET`s a `CardFields` (Shared), the dialog edits it, and Save `PUT`s the whole of it back to
`/api/boards/{boardId}/cards/{cardId}`. A new field of the dialog has its own place at each step:

| Step | Where |
| --- | --- |
| Request and response field | under its comment in `Shared/Cards/CardFields.cs` |
| Server read and save | `Server/Features/Cards/{DueDate,Labels,Checklist,Assignees}Section.cs`, already registered |
| Dialog component | `Client/Features/Cards/CardDialog{DueDate,Labels,Checklist,Assignees}.razor`, already placed |
| On the Board | a property in `CardSummary`, filled in `CardReads`, shown under its comment in `CardTile.razor` |

- A section implements `ReadAsync` and `SaveAsync` of `ICardSection` with exactly those signatures; both
  have empty defaults, so a mistyped one is silently never called. `SaveAsync` only changes tracked
  entities and returns a `CardError` to refuse the whole Save. Version check, transaction and
  `SaveChanges` are the endpoint's.
- A part of the dialog that changes the Board at once (a new Label) calls `ReloadAsync` on the cascaded
  `BoardState`; `State.Board` is then the new one.
- **Membership locks**: whatever assigns or removes a Member takes the lock in `MemberData` before it locks
  a Card, so that the two cannot deadlock.
- **Version**: whatever edits, moves, archives, restores or unassigns a Card outside a Save calls
  `card.Changed()` before `SaveChanges` (drag, archive, removing a Member). It then throws
  `DbUpdateConcurrencyException` if the Card was changed in the meantime. Only the Card that is acted on:
  one that just gets a new rank to make room for it (`MoveCard`) has not moved in the order, so it gets no
  new version.
- **Remove card**: `CardDialogRemove.razor`, in the dialog's buttons.
- **Archived Cards**: `Card.IsArchived`. `CardsOfAsync` leaves them out; `FindCardAsync` still finds them, so
  whatever changes a Card must refuse an archived one. Archiving and restoring are in `ArchiveEndpoints`.
- **Removed Lists**: `BoardList.IsRemoved`. Read a Board's Lists with `db.ListsOn(boardId)`, which leaves them
  out. Before putting a Card into a List, call `db.HoldListAsync` inside a transaction. Archived Cards may
  still be in a removed List, so `FindCardAsync` and joins on all `BoardList`s still find them.
- **Placing a Card**: `db.BottomRankAsync(listId)` puts it at the bottom; `db.FindCardAsync(boardId, cardId)`
  finds it only on its own Board.
- **Dragging**: `Client/Features/Dragging/` and `POST .../cards/{cardId}/move` (`MoveCard`). A drag is refused
  by comparing the List and rank the Card was seen with, not its version. Whatever hides a Card or a List
  (archive, removing a List) must also make `MoveCard` refuse it.
