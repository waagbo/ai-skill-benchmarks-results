# Spec: Task board, V1

Status: implemented

Sources: `TASK.md`, the screenshots in `reference/`, and the product owner's answers and review comments of 2026-12-30.
`TASK.md` still applies in full, including its verification contract and seed data. This spec does
not repeat those tables. It adds the decisions `TASK.md` leaves open and says how the work is built.

This is one spec rather than a capability map: every feature works on the same board data and ships
as one application.

## 1. Objective

A Trello-style task board for small teams. People organise work as cards in lists on a board and move
the cards as the work progresses.

Success means that all eleven features in `TASK.md` work, the automated check against its
verification contract passes, and the board and card dialog look like the reference screenshots.

### Roles

| Action | Owner | Member | Non-member |
| --- | --- | --- | --- |
| See the board | yes | yes | no |
| Add, rename and reorder lists | yes | yes | no |
| Add, edit, move and archive cards | yes | yes | no |
| See and restore archived cards | yes | yes | no |
| Remove an empty list | yes | yes | no |
| Add and rename labels | yes | yes | no |
| See who the members are | yes | yes | no |
| Add and remove members | yes | no | no |
| Delete the board | yes | no | no |

The user who creates a board is its owner. A board has exactly one owner, who cannot be removed.

### Behaviour

**Sign-in and accounts**
- Sign-in with email and password. There is no self-registration, password reset or email sending.
- A wrong email and a wrong password give the same message. Repeated failures lock the account for a short time (ASP.NET Core Identity defaults).
- Every page except sign-in redirects to sign-in when not signed in. The server rejects unauthenticated API calls.

**Board overview**
- Shows a tile for each board where the user is owner or member, and a way to create a board.
- A new board has no lists and starts with the five reference labels.

**Members**
- The owner adds a member by typing the email address of an existing user. An unknown address or an existing member gives a clear message.
- Removing a member also removes their card assignments on that board. Their next request for the board is refused.
- A board the user cannot access answers "not found", so its existence is not revealed.

**Nothing is deleted permanently**
- Removed boards, lists, cards and checklist items are hidden and stay in the database.

**Deleting a board**
- Owner only, after a confirmation. The board disappears for everyone, with its lists, cards and labels kept in the database. V1 has no screen for restoring a board.

**Lists**
- Added at the right end. Renamed and reordered through the list's "…" menu ("Rename", "Move left", "Move right"), which works with mouse and keyboard.
- "Remove list" in the same menu works only when the list has no cards. Otherwise it is unavailable and says why. The server enforces this, also when a card was added in the meantime.
- Archived cards do not count, so a list whose cards are all archived can be removed. Cards hidden by a filter do count.
- The header shows the number of cards. While a filter is active it shows the number of visible cards.

**Cards**
- New cards go to the bottom of the list.
- Drag and drop moves a card within a list and between lists.
- Without a mouse: each card has a menu (shown on hover and focus) with "Move up", "Move down" and "Move to list". The dialog's List field also moves a card, to the bottom of the chosen list.
- Moves are saved immediately.

**Card dialog**
- Laid out as in `reference/card.png`.
- Changes to title, description, list, due date, labels, checklist and assignees are kept in the dialog until **Save**. **Cancel** and Escape discard them.
- Checklist items can be added, ticked, renamed and removed.
- Only members of the board can be assigned.
- **Remove card** archives the card and closes the dialog. There is no confirmation step, since the card can be restored. Unsaved changes in the dialog are discarded.
- A title is required.

**Archived cards**
- An "Archived cards" button in the board header opens the board's archived cards, newest first.
- Each entry shows the title, labels, due date, the list it came from and when it was archived, and has a **Restore** button.
- A restored card goes to the bottom of the list it came from, with all its fields. If that list has been removed, the user chooses another list. If the board has no lists, the user is told to add one first.
- Archived cards do not appear on the board, in list counts or in the filter, and cannot be edited until restored.

**Changed by someone else**
- A save, move, archive or restore based on an outdated version of a card is rejected. The other person's change is never overwritten.
- The user is told that the card has changed and is offered a reload. In the dialog, their unsaved input stays visible until they choose to reload, so they can copy it.
- If the card has been archived or the list removed, the user is told and offered a reload.
- Others see changes after reloading. There are no live updates.

**Labels**
- Each board has its own labels. Members add them (name and colour) and rename them in the card dialog's label picker.
- The colour is one of the five in the reference design: purple, orange, blue, pink and teal. No custom colours. Several labels may share a colour.
- Label names are required and unique within a board (ignoring case). The name is always shown, so colour is never the only difference.

**Due dates**
- A date without a time. A card is overdue when the date is before today in the browser's time zone.
- Overdue cards show a red outlined badge with the word "overdue". Cards show the date as in `30 Dec`, with the year added when it is not the current year.
- A complete checklist is shown in green. It does not change whether a card is overdue.

**Filter**
- Text matches title and description, ignoring case.
- With several labels selected, a card needs at least one of them. Text and labels must both match.
- Selected label buttons are marked by more than colour and expose a pressed state. The filter is not saved.

**Limits** (checked on the server): names and titles 200 characters, description 5 000, checklist item 500, label name 50.

## 2. Tech stack

| Area | Choice |
| --- | --- |
| Runtime | C# on .NET 10 (SDK 10.0.116 here) |
| Orchestration | Aspire 17.0.2 (`Aspire.Hosting.AppHost`, `Aspire.Hosting.Dotnet`, `Aspire.Hosting.PostgreSQL`; `Aspire.AppHost.Sdk` is obsolete in this version) |
| Frontend | Blazor WebAssembly, `Microsoft.FluentUI.AspNetCore.Components` 5.1.0 and its icons |
| Backend | ASP.NET Core minimal APIs, which also serve the WebAssembly client (one origin) |
| Auth | ASP.NET Core Identity with a cookie (`HttpOnly`, `SameSite=Strict`) |
| Data | PostgreSQL in a container with a data volume, EF Core 10, Npgsql, EF migrations applied at startup |
| Tests | xUnit v3 for unit and integration tests, Testcontainers for PostgreSQL. No browser tests |

Tested before building on it (task 2): `FluentDragContainer` and `FluentDropZone` place a card at a
chosen position within and between lists, and `data-testid` reaches the page on every control used. On
text inputs it is on the Fluent element, whose native input is inside its shadow root. Any deviation
from Fluent components is recorded here and in the final message with its reason.

Deviations:
- A card is a plain element that opens on click. The library has no clickable card; the title inside it is a
  Fluent button, which gives keyboard access.
- The "Reload" link in the crash banner of `index.html` is plain HTML, because it must work when the
  application itself has failed.
- A few lines of script (`wwwroot/js/escape.js`) make Escape close an open list or small form inside a dialog
  instead of the whole dialog.

## 3. Commands

```bash
# Run everything (app on http://localhost:5080; needs Docker)
dotnet run --project src/TaskBoard.AppHost

# Build, with warnings as errors
dotnet build TaskBoard.slnx

# Format check / fix
dotnet format TaskBoard.slnx --verify-no-changes
dotnet format TaskBoard.slnx

# All tests (integration tests need Docker)
dotnet test --solution TaskBoard.slnx

# Unit tests only
dotnet test --project tests/TaskBoard.UnitTests

# New migration
dotnet tool restore
dotnet ef migrations add <Name> --project src/TaskBoard.Server
```

Tests run on Microsoft.Testing.Platform (set in `global.json`).

## 4. Project structure

```
TaskBoard.slnx
src/
  TaskBoard.AppHost/          PostgreSQL and the web app, pinned to port 5080
  TaskBoard.ServiceDefaults/  Health checks, telemetry, resilience
  TaskBoard.Server/           API, auth, EF Core model, migrations, seed
    Features/<Area>/          Endpoints and logic for Auth, Boards, Lists, Cards, Labels, Members
    Data/                     DbContext, entities, migrations, seeder
  TaskBoard.Client/           Blazor WebAssembly: Pages/, Components/, Services/
  TaskBoard.Shared/           Contracts, limits and the rules that need no database or UI
tests/
  TaskBoard.UnitTests/        The rules
  TaskBoard.IntegrationTests/ The API against real PostgreSQL
tasks/                        Plan and task list
```

## 5. Code style

Standard .NET conventions, enforced by `.editorconfig` and `dotnet format`: file-scoped namespaces,
nullable reference types, `PascalCase` for types and members, `camelCase` for locals, `_camelCase` for
private fields, `Async` suffix on async methods. Records for contracts. Entities never leave the server.

```csharp
namespace TaskBoard.Server.Features.Lists;

public static class RenameList
{
    public static async Task<Results<NoContent, NotFound, ValidationProblem>> HandleAsync(
        Guid listId, RenameListRequest request, BoardAccess access, AppDbContext db, CancellationToken ct)
    {
        if (request.Name.Trim() is not { Length: > 0 and <= Limits.Name } name)
            return Validation.Problem(nameof(request.Name), "Enter a name of at most 200 characters.");

        var list = await access.FindListAsync(listId, ct); // null unless the user is a member
        if (list is null)
            return TypedResults.NotFound();

        list.Name = name;
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
```

Access to board data goes through one membership check, so no endpoint can skip it by accident.
User-facing text is in English. Components stay small and get their data from a client service.

## 6. Testing strategy

| Level | Covers |
| --- | --- |
| Unit tests | The rules: permissions per role, validation and limits, ordering after moves, outdated card versions, archive and restore, when a list can be removed, filter, overdue and date format, checklist progress |
| Integration tests (at least one, against real PostgreSQL) | Start the API on an empty database: migrations and seed, sign-in, a change that is still there when read again, a non-member being refused |
| Manual | Running the app to compare it with `reference/`, to try drag and keyboard-only use, and to check that data survives a restart |

- There are no browser tests in the repository. The product owner has a separate check for the verification contract.
- I still open the app in a browser while building, to check that it works and matches the design. No test code for this is kept.
- Rules are written test first. They live in plain classes so that they can be tested without a database or browser.
- There is no coverage percentage target. Every row of the roles table and every rule listed for unit tests has at least one test.
- Accessibility target is WCAG 2.2 AA: keyboard operation, visible focus, labelled controls, contrast and announced errors.
- The target is desktop browsers, checked in Chromium. Narrower windows scroll horizontally and stay usable.

## 7. Boundaries

**Always**
- Build and run the relevant tests before each commit, and commit in small working steps.
- Check membership and validate input on the server.
- Change the schema only through a migration.
- Hide what users remove; never delete it from the database.
- Keep the `data-testid` values exactly as in `TASK.md`.

**Ask first**
- Anything that changes behaviour in this spec, or adds a feature it does not list.
- Adding a runtime dependency beyond the stack above.
- Replacing a Fluent UI component where the library has one, unless it cannot meet a requirement (then record why).

**Never**
- Commit secrets. The seed password applies only to the `Development` environment.
- Seed data outside `Development`.
- Change `TASK.md` or `reference/`.
- Delete or skip a failing test to get a green run.

## Success criteria

1. On a clean machine with the .NET 10 SDK and Docker, `dotnet run --project src/TaskBoard.AppHost` serves the app on `http://localhost:5080` with no other step.
2. On an empty database in `Development`, the seed matches `TASK.md` exactly. A second start adds nothing.
3. Every `data-testid` and `data-*` attribute in the contract is present and works.
4. Alice and Bob see *Website relaunch*. Carol sees no boards and cannot reach it by URL or API.
5. A card can be moved within and between lists by dragging and by keyboard only, and stays there after a reload and a restart.
6. A removed card appears under "Archived cards" and can be restored with all its fields.
7. A list with cards cannot be removed, in the UI or through the API.
8. Two sessions editing the same card: the second save is rejected with a message, and the first change remains.
9. The permissions match the roles table when the API is called directly.
10. Board and card dialog match the reference screenshots in layout, colour and content.
11. Build has no warnings, and formatting and all tests pass.

## Out of scope (deferred)

- Self-registration, password reset, email sending and invitations.
- Live updates between users.
- Custom label colours, changing a label's colour, deleting labels.
- Restoring removed lists, boards or checklist items.
- Permanent deletion of anything.
- Renaming boards, transferring ownership, leaving a board.
- Dragging lists to reorder them (the list menu does this).
- Comments, attachments, activity history, search across boards.
- Production deployment and a way to create users outside `Development`.

## Open questions

None block planning. These are my own choices where neither `TASK.md` nor the answers decide. Change any that are wrong:

1. A new board starts with no lists and the five reference labels.
2. A label's colour is chosen when it is created. Only its name can be changed afterwards.
3. "Nothing is deleted permanently" applies to deleting a board too, which therefore only hides it.
4. Removing a member, or taking a label or assignee off a card, is an ordinary change and keeps no history. A member who is added again does not get their old assignments back.
5. Archived cards do not block removing a list; restoring one of them then asks for another list.
6. Outside `Development` there are no users, so V1 is only usable as a development setup.
