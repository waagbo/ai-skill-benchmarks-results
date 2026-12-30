# Development

Needs the .NET 10 SDK and Docker.

```bash
dotnet run --project src/TaskBoard.AppHost     # everything, on http://localhost:5080
dotnet test TaskBoard.slnx -v q --nologo       # all tests; the API tests start their own PostgreSQL container
```

The AppHost keeps the database in a Docker volume (`docker volume ls`, name ends in `postgres-data`). The seed runs
only on an empty database (except `DaveSeed`, which also adds Dave to one that has data if he is missing), so remove
that volume after changing the seed.

## Where things live

| Path | Holds |
| --- | --- |
| `src/TaskBoard.AppHost` | Aspire: PostgreSQL and the server |
| `src/TaskBoard.Server` | The API, the database, and the host of the browser app |
| `src/TaskBoard.Client` | Blazor WebAssembly app |
| `src/TaskBoard.Shared` | `Contracts/` (request and response types) and `Rules/` (plain functions; the current date is passed in) |
| `tests/TaskBoard.Api.Tests` | The HTTP API against a real PostgreSQL |
| `tests/TaskBoard.Rules.Tests` | The rules, without a database |

## Adding to an area

Give each area its own files. Everything marked *found* needs no registration, so parallel work does not collide.

| What | Where |
| --- | --- |
| Endpoints | `Server/Api/<Area>Endpoints.cs` implementing `IApiArea` (*found*). Paths are relative to `/api`, sign-in is already required, `User.GetUserId()` says who |
| Entity | `Server/Data/<Entity>.cs`: the class, its `IEntityTypeConfiguration<T>` (*found*) and `public sealed partial class AppDbContext { public DbSet<T> Ts => Set<T>(); }`. Ids are `Guid`, like Users' |
| Seed data | `Server/Data/Seed/<Thing>Seed.cs` implementing `ISeedStep` (*found*, run on an empty database). `UserSeed` is `Order` 100; a step can look up what earlier ones saved |
| Contracts, rules | `Shared/Contracts/<Area>.cs`, `Shared/Rules/<Rule>.cs` |
| Calls from the browser | `Client/Api/ApiClient.<Area>.cs` (a part of `ApiClient`, already registered); what areas share is in `ApiClient.cs` |
| Screens | `Client/Pages`, `Client/Components`. Pages require sign-in by default. The signed-in User is `SessionState.User` |
| Styles | `<Component>.razor.css` next to the component, not `app.css`. Reaching into a Fluent component needs `::deep` |
| Tests | `tests/TaskBoard.Api.Tests/<Area>Tests.cs`, `tests/TaskBoard.Rules.Tests/<Rule>Tests.cs` |

## On a Board

- **Endpoints** for anything on a Board go on `api.MapBoard()` (`Server/Api/BoardAccess.cs`), with paths relative to
  `/api/boards/{boardId}`. It answers 404 to non-Members and for Deleted boards; `http.GetBoardRole()` says which
  role the caller has. Check yourself that a List, Card or the like in the path is on that Board.
- **Roles** (Owner, Editor, Viewer): `BoardPermissions` says what each may do, to the server and the browser alike.
  `MapBoard` refuses a Viewer whatever is not a GET, so a new endpoint is covered; an Owner-only one checks the role
  itself. In the browser, show a control that changes the Board only while `Board.CanChange`.
- **Changes** to one Board happen one at a time: around every request that is not a GET, `MapBoard` holds the Board's
  lock in a transaction, reads the role under it, commits unless the answer is a refusal (which undoes what was
  written), and then tells the Members. An endpoint starts no transaction of its own. A test of requests that overlap
  sends them with `SendWhileBusyAsync`.
- **Refusing:** `Refuse.BadRequest`, `Refuse.Conflict` and so on (`Server/Api/Refusals.cs`); `Names.Check` for a name
  or title.
- **What a Board holds** is one property each on `BoardDto` (`Shared/Contracts/Boards.cs`), filled in `GetBoard`
  (`Server/Api/BoardEndpoints.cs`).
- **Lists:** `db.ListsOf(boardId)` gives them in order (the entity is `BoardList`). What is in a List on screen goes
  in `ListPanel`, below its `ListHeader`, which holds the "⋯" menu. Tests make one with `AddListAsync`.
- **Cards:** `db.CardsOf(boardId)` (in order within each List), `db.BottomOfAsync(listId)` for a Card put into a
  List, `Board.CardsIn(listId)` for what a List shows, which leaves out those the filter hides (`Board.Data.Cards`
  has them all). Tests make one with `AddCardAsync` and change one with
  `SaveCardAsync(..., SaveCardRequest.From(card) with { ... })`.
- **Archived cards and Removed lists** are left out by `db.CardsOf` and `db.ListsOf`. A change that must reach
  Archived cards too (such as unassigning a removed Member) queries `db.Cards`; `db.ArchivedCardsOf(boardId)` gives
  those alone. Tests archive with `ArchiveCardAsync`.
- **Dragging:** `CardDragArea` moves a dropped Card; `ListPanel` and `ListCards` are the drop zones. Where a drop
  lands is `CardDrag.AboveIfDroppedOn`, both for the landing place shown and for the move. A move names the Card to
  go above (`MoveCardRequest.AboveCardId`, null for the bottom), so it stays right when some Cards are not shown.
  With a filter on, that is always the Card dropped on (`CardPlacement.AboveWhenDroppedOn`). The Card is shown there
  at once (`OpenBoard.MoveAhead`).
  `wwwroot/drag.js` draws the dragged Card. Use `dragTo` to drive it.
- **A new field of a Card:** one property on `CardDto` (filled in `CardDtos.ToDtos`), one on `SaveCardRequest` (make
  it `required`, and set it in `From`), and apply it in `CardEndpoints.SaveCard`. Change only tracked entities there,
  not `ExecuteUpdate`: the version goes up when the change tracker sees a change, and all is written at once. A change
  made elsewhere that a dialog must not overwrite raises `Card.Version` itself.
  **Then two places that nothing else reminds you of, or a Viewer is silently shown the old value:** carry it in
  `CardDialogRule.AsTyped` and show it in `CardDialogForViewer`. A test of `CardDialogRule` fails until the field is
  typed in there and carried; no test sees the Viewer's dialog.
  A collection on `CardDto` is a `ValueList<T>`, so that two of them still compare by what they hold. A test of a
  bad request starts from a good one, or a `required` property it leaves out is refused instead.
- **Others' changes to an open card dialog:** `CardDialogRule.Decide` says what happens, counting anything that differs
  in `SaveCardRequest` as typed. A field that is typed into needs `Immediate="true" ImmediateDelay="0"`, or an update
  can overwrite it before the field is left.
- **A field that is rows of its own** (like `Card.Labels`): `Include` them in `SaveCard`'s first query and change
  what was read, so that the change tracker sees it.
- **Labels:** `Board.Data.Labels` are in alphabetical order, `Board.LabelsOf(ids)` looks up a Card's, `LabelChip`
  shows one and `LabelChip.ColorsOf` has the colours.
- **Assignees:** `CardDto.AssigneeIds` holds User ids; `Board.MembersOf(ids)` looks them up. An `Assignee` row points
  at the Membership, so whatever ends one calls `db.UnassignAsync` first, in the same transaction.
- **Comments:** `db.CommentsOf(cardId)` gives them oldest first, without Deleted ones; `CardDto.CommentCount` counts
  the same. `CardDialogComments` reads, adds and deletes them. Neither adding nor deleting one raises `Card.Version`.
- **Its place on screen** is a component of its own in `Client/Components/Cards`: `CardDialog<Field>` in the dialog
  and `CardFace<Field>` on the Card. `ListCards` lays out a List's `CardTile`s. The dialog cascades
  `OpenBoard` to its fields. `wwwroot/escape.js` keeps Escape on an open dropdown, or on a confirmation asked over
  the dialog, from closing the dialog.
- **The Board page** is made of the components in `Client/Components/Boards`: `BoardHeader` holds `MembersButton`,
  `ArchivedCardsButton`, `DeleteBoardButton` and `BoardFilter`, and below it is `BoardLists`. Change the component,
  not the page or the header. Each gets the Board with `[CascadingParameter] private OpenBoard Board { get; set; }`
  (that is also what redraws it) and calls `Board.ReloadAsync()` after a change.
- **Tests:** `Infrastructure/BoardTestData.cs` signs in new Users, creates Boards and adds Members.

## Live updates

- **Server:** after a successful change, `MapBoard` sends the Board's Members its id (`Server/Api/LiveUpdates.cs`). A
  new endpoint there has nothing to do, unless it takes a Member off the Board: it says so with `http.TellAsRemoved`.
  Refuse with `Refuse.*` or another status from 400 up (`Results.Forbid()` would not be seen as a refusal). A change
  made outside `MapBoard` tells nobody.
- **Browser:** `LiveConnection` hears it and `BoardPage` reads the whole Board again, one read at a time, into
  `OpenBoard.Read`. Components of the page redraw by themselves and keep their state while they stay on it (key
  repeated ones by id). What is drawn elsewhere, such as a dialog, subscribes to `OpenBoard.Updated`, calls
  `StateHasChanged`, and unsubscribes when disposed. `Updated` is raised before the page is redrawn. What it reads
  besides the Board goes through `LatestRead`, in `Unprompted.ReadAsync`.
- **Holding updates off:** `OpenBoard.Hold(holder)` and `Release(holder)`, as a drag does. Never await
  `ReloadAsync` while holding: it waits for the release.
- **Typed text that can no longer be saved** (the role, or a removed List) stays to be copied: `NameForm.CannotSave`
  (or `KeptNameForm`, the form itself) with `Unsaveable.Why`, `OpenBoard.KeepList` for a field that belongs to a List, and for the card dialog
  `CardDialogRule`'s `KeepToCopy`, shown by `CardDialogForViewer`. State that must outlive that switch is held by
  `CardDialog`, not by its fields.
- **Focus** is kept over a redraw by `wwwroot/focus.js`. Something focusable that may be made anew needs a `data-card-id`
  or an `id` that stays the same. An update takes `autofocus` off the fields on the page.
- **Tests:** `LiveClient` (`Infrastructure/LiveTestData.cs`), then `NextAsync()`. To show that nothing was heard, make a
  change that is heard afterwards and check that it comes next.

## Upgrading a database

The server applies new migrations when it starts. Comments, Viewers and live updates added two: `Comments` (the
table) and `MembersBecomeEditors` (the stored role Member becomes Editor). Live updates store nothing. Leave existing
migrations as they are. `UpgradeTests` fills a database as the version before would and opens it with the new server.
An empty `Development` database is also seeded with two Comments (`CommentSeed`).

Migrations (no database needed):

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/TaskBoard.Server
```

Things to know:

- A request body with a missing field, or `null` for a non-nullable one, gets a 400. No need to check for that.
- A request that changes data needs the anti-forgery header (`ApiHeaders`). The browser app's `HttpClient` and
  the tests' `CreateBrowser()` / `SignInAsync()` send it already.
- A 401 on any other than the session requests reloads the browser app at sign-in; callers do not handle it.
- The library names no dialog for assistive technology. `wwwroot/dialogs.js` names each after its header title, or
  after `data-dialog-name` on its body for one without a title.
- A re-made or disabled button loses the keyboard's focus. `ListHeader` puts it back on the "⋯" button, and
  `OpenBoard.Focus` on a Card, which may by then have another tile.
- A `FluentMenu` stops opening once its element has been moved, as when a keyed list is reordered. Give the menu a
  new `@key` when its place changes (see `ListHeader`).
- A 404 under `/api/boards/{boardId}/` once the whole Board is gone for the User (removed as a Member, or deleted)
  reloads the page, which says so; callers do not handle that. A 404 for one thing on a Board that is still there
  does reach the caller.
- EF Core retries are off, so `db.Database.BeginTransactionAsync()` works as usual.
- `AccessTests` calls every `/api` route signed out, so new endpoints are covered without a new test.
- API tests: use `IClassFixture<TaskBoardApp>` and make your own data (`CreateUserAsync`, `SignInAsync`); nothing
  is seeded there. `SeededTaskBoardApp` is for tests of the seed.

## The server alone, on another port

For trying a change by hand without the shared port 5080 and volume. `NN` is your ticket number.

```bash
docker run -d --name tb-tNN -e POSTGRES_PASSWORD=postgres -p 127.0.0.1:554NN:5432 postgres:18.6
until docker exec tb-tNN pg_isready -h 127.0.0.1 -U postgres -q; do sleep 1; done

dotnet build src/TaskBoard.Server -v q --nologo
cd src/TaskBoard.Server          # the server reads its settings from the current directory
export ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS=http://localhost:51NN
export ConnectionStrings__taskboard="Host=127.0.0.1;Port=554NN;Database=taskboard;Username=postgres;Password=postgres"
bin/Debug/net10.0/TaskBoard.Server > /tmp/tb-tNN.log 2>&1 &
echo $! > /tmp/tb-tNN.pid
until curl -fs http://localhost:51NN/health > /dev/null; do sleep 1; done
```

Rebuild and restart after a change. When done:

```bash
kill $(cat /tmp/tb-tNN.pid); docker rm -fv tb-tNN
```
