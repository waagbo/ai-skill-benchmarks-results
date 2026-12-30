# Development

Needs the .NET 10 SDK and Docker.

```bash
dotnet run --project src/TaskBoard.AppHost     # everything, on http://localhost:5080
dotnet test TaskBoard.slnx -v q --nologo       # all tests; the API tests start their own PostgreSQL container
```

Once per clone, turn on the pre-commit check (formatting, and a build without warnings):

```bash
git config core.hooksPath .githooks
```

The AppHost keeps the database in a Docker volume (`docker volume ls`, name ends in `postgres-data`). The seed runs
only on an empty database, so remove that volume after changing the seed. The one exception is Dave (`DaveSeed`), who
is also added to a database that lacks him.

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
| Seed data | `Server/Data/Seed/<Thing>Seed.cs` implementing `ISeedStep` (*found*). `UserSeed` is `Order` 100; a step can look up what earlier ones saved |
| Contracts, rules | `Shared/Contracts/<Area>.cs`, `Shared/Rules/<Rule>.cs` |
| Calls from the browser | `Client/Api/ApiClient.<Area>.cs` (a part of `ApiClient`, already registered); what areas share is in `ApiClient.cs` |
| Screens | `Client/Pages`, `Client/Components`. Pages require sign-in by default. The signed-in User is `SessionState.User` |
| Styles | `<Component>.razor.css` next to the component, not `app.css`. Reaching into a Fluent component needs `::deep` |
| Tests | `tests/TaskBoard.Api.Tests/<Area>Tests.cs`, `tests/TaskBoard.Rules.Tests/<Rule>Tests.cs` |

## On a Board

- **Endpoints** for anything on a Board go on `api.MapBoard()` (`Server/Api/BoardAccess.cs`), with paths relative to
  `/api/boards/{boardId}`. It answers 404 to non-Members and for Deleted boards; `http.GetBoardRole()` says which
  role the caller has. Check yourself that a List, Card or the like in the path is on that Board.
- **Viewers are refused in `MapBoard`** (`BoardAccess.cs`), with 403, for every request that is not a GET. So an
  endpoint does not check for them, and a GET changes nothing. What each role may do is in `BoardPermissions`
  (`Shared/Rules`), for the server and the browser app; ask it rather than comparing roles.
- **On screen,** a control that changes the Board is drawn only if `Board.MayChange`, asked on each draw: the role can
  change while the Board is open. In the card dialog a Viewer gets `CardViewText` (main column) and `CardViewDetails`
  (side column) in place of the fields, filled from the saved Card, not the draft. What everyone sees goes outside
  that `if`. A change refused with 403 does not throw in `ApiClient`.
- **Changes to one Board happen one at a time:** `MapBoard` makes every request other than a GET one transaction that
  holds the Board's lock from before the first read. It commits when the endpoint succeeds, and rolls back when it
  answers with a status of 400 or above, or throws. So an endpoint neither locks nor opens a transaction; it refuses
  with `Refuse` or `Results.NotFound()` (`Results.Forbid()` has no status, so what it wrote would be kept).
- **A change reaches open screens** by itself. Once it has committed, `MapBoard` signals the Board's Members, those
  it removed included (`Server/Live/BoardSignals.cs`), so an endpoint sends nothing. A signal is the Board's id over
  SignalR at `/api/live`, which carries nothing from the browser. `BoardPage` holds that connection
  (`Client/Api/LiveUpdates.cs`) and reads the Board again on each signal for it and on each (re)connection. The read
  goes to the same `OpenBoard`, which redraws the page, so what a component holds (typed text, an open form) stays
  as long as the component does: key it by id.
- **Typed text** is never lost to another User's doing. A field that can go that way (the User becomes a Viewer or
  loses the Board, its List is removed) hands what is typed in it to `KeptText`, which `KeptTextPanel` shows until it
  is dismissed. `Board.StillTakes` tells whether that is why the component is going, rather than the User leaving. So
  such a field is bound `Immediate`. In the card dialog the draft's fields are in `UnsavedText` (`Shared/Rules`): add a
  new text field there. A form's submit clears it only when the server made the change.
- **A dialog** is drawn outside the page, so nothing redraws it: put `<BoardRedraw>` in it. That redraws it after
  each read, lets it read its own data again (`OnRead`), and closes it when the User has lost the Board
  (`OpenBoard.IsLost`). `OpenBoard.Changed` is the event behind it.
- **The card dialog** follows the Board but keeps the Card's fields: `OpenCard.StateOf` says when to offer the new
  version, and loading it draws every field anew (`@key="draft"`). So what a field holds beyond the draft, and must
  outlast that or the User becoming a Viewer, is held by `CardDialog` (`LabelTyping`), and its text fields are bound
  `Immediate`. What can leave the Board while chosen (a List, an Assignee) comes from the dialog's own `lists` and
  `members`, which keep it (`Choices.Keeping`).
- **Reading again** what others can change: answers can come out of order, so take a `NewestRead`. A GET that may
  answer 404 goes through `ApiClient.GetOrNullAsync`.
- **While the Board must not change on screen**, as during a drag, take `OpenBoard.Hold()`; reads wait until it is
  disposed. Release it before calling `ReloadAsync`, which waits too.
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
  A collection on `CardDto` is a `ValueList<T>`, so that two of them still compare by what they hold. A test of a
  bad request starts from a good one, or a `required` property it leaves out is refused instead.
- **A field that is rows of its own** (like `Card.Labels`): `Include` them in `SaveCard`'s first query and change
  what was read, so that the change tracker sees it.
- **Labels:** `Board.Data.Labels` are in alphabetical order, `Board.LabelsOf(ids)` looks up a Card's, `LabelChip`
  shows one and `LabelChip.ColorsOf` has the colours.
- **Assignees:** `CardDto.AssigneeIds` holds User ids; `Board.MembersOf(ids)` looks them up. Only the Owner and
  Editors can be one. An `Assignee` row points at the Membership, so whatever ends one, or makes its Member a Viewer,
  calls `db.UnassignAsync` first, in the same transaction.
- **Comments** are read on their own (`db.CommentsOf`, which leaves out Deleted ones); a Card carries only their
  number. They are no part of the draft or of `Card.Version`. In the dialog, `CardDialogComments.ReadAsync()` reads them
  again. What is typed and not submitted is in `UnsentComments`, by Card, and so is a send that is on its way, which
  can outlast the dialog. Tests write one with `AddCommentAsync` and delete one with `DeleteCommentAsync`.
- **Its place on screen** is a component of its own in `Client/Components/Cards`: `CardDialog<Field>` in the dialog
  and `CardFace<Field>` on the Card. `ListCards` lays out a List's `CardTile`s. The dialog cascades
  `OpenBoard` to its fields. `wwwroot/escape.js` keeps Escape on an open dropdown, or on a question asked over the
  dialog, from closing the dialog.
- **The Board page** is made of the components in `Client/Components/Boards`: `BoardHeader` holds `MembersButton`,
  `ArchivedCardsButton`, `DeleteBoardButton` and `BoardFilter`, and below it is `BoardLists`. Change the component,
  not the page or the header. Each gets the Board with `[CascadingParameter] private OpenBoard Board { get; set; }`
  (that is also what redraws it) and calls `Board.ReloadAsync()` after a change.
- **Tests:** `Infrastructure/BoardTestData.cs` signs in new Users, creates Boards and adds Members, in any role.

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
- Any call under `/api/boards/{boardId}/` can answer 404: the thing is gone, or the whole Board is for this User
  (removed as a Member, or deleted). `ApiClient` must not throw on it. The page is not reloaded: reading the Board
  again shows "Board not found".
- Moving an element takes its focus. Blazor gives it back with a plain `focus()`, which selects all the text of a
  Fluent field, so that the next key replaces it. `wwwroot/focus.js` puts the caret and the scrolling back after a
  read. It finds an element that was drawn anew by its `id`, and the button in a dropdown (a `FluentSelect`, whose ids
  are new each time) by the dropdown's `data-testid`: give a focusable thing that can move a stable one of these.
- Blazor looks a JavaScript function up once, so replacing it from a test script does nothing.
- A field with `Autofocus` would take the focus again whenever it is moved while nothing has it, as when a List moves.
  `wwwroot/focus.js` takes the attribute off once the field has had the focus.
- A Fluent dropdown closes by `listbox.hidePopover()` (see `wwwroot/escape.js`). Setting `open` alone leaves its options
  showing, and the next click only clears them away.
- A call to `ApiClient` throws when the server cannot be reached, answers with an error or takes too long. Clear a
  form's `busy` flag in a `finally` and call `StateHasChanged` there: Blazor does not redraw after a handler that
  throws, so its button would stay disabled on screen.
- EF Core retries are off, so `db.Database.BeginTransactionAsync()` works as usual.
- `AccessTests` calls every `/api` route signed out, `BoardLockTests` every change on a Board while another holds it,
  and `RoleTests` every such change as a Viewer and as an Editor, so new endpoints are covered without a new test. A
  new one that is the Owner's alone goes on the list of what an Editor is refused (`RoleTests`).
- A test of who is signalled connects a real client with `Listener` (`Infrastructure/LiveTestData.cs`), whose
  `HeardAsync` needs no waiting out to show that nothing came.
- A JSON body that cannot be read as the request type gets its 400 before any endpoint filter, `MapBoard`'s included.
  A test that calls routes from the route list sends a body that can be read, as `app.BoardChanges()` does
  (`Infrastructure/BoardRoutes.cs`).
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
