# Spec: Task board — V1

Status: implemented. Approved by the product owner on 2026-12-29, then revised with their final answers
(card archive, testing). Section 12 records what was settled when the plan was approved and while
building.

Sources: `TASK.md`, the screenshots in `reference/`, and the product owner's answers. `TASK.md` stays
binding, except where the product owner has since decided otherwise. In particular its
**Verification contract** (start command, port, `data-testid` table, seed data) must be matched exactly
and is not repeated in full here.

**(A)** marks an assumption added after approval, which the product owner has not yet confirmed.

## 1. Objective

A Trello-style task board for small teams. People organise work as cards in lists on a board and move
the cards as the work progresses. Version 1 is done when the features in section 4 work, the
verification contract passes, and all changes survive a reload and a restart.

Users:

| Role | Can do |
|---|---|
| Signed-out visitor | Sign in. Nothing else |
| Board member | Everything on the board except what only the owner can do |
| Board owner (the creator) | Also adds and removes members, and deletes the board |

A signed-in user can see and change only the boards they belong to.

## 2. Tech stack

| Area | Choice |
|---|---|
| Language, runtime | C# on .NET 10 |
| Orchestration | Aspire 17.0.2. The AppHost starts the database and the web app |
| Database | PostgreSQL 18.6 (the image Aspire pins), with a named data volume |
| Data access | EF Core 10 with Npgsql, schema managed by EF migrations applied at startup |
| Server | ASP.NET Core 10 minimal APIs. Also serves the client, so there is one origin |
| Sign-in | ASP.NET Core Identity with an HTTP-only, SameSite cookie |
| Client | Blazor WebAssembly, Fluent UI Blazor 5.1.0 and its Icons package |
| Tests | xUnit v3, Testcontainers, `Microsoft.AspNetCore.Mvc.Testing` |

## 3. Commands

```bash
dotnet run --project src/TaskBoard.AppHost          # everything; web app on http://localhost:5080
dotnet tool restore                                 # once, for dotnet-ef
dotnet build TaskBoard.slnx -warnaserror
dotnet test TaskBoard.slnx                          # needs Docker
dotnet test tests/TaskBoard.UnitTests               # fast loop, no Docker
dotnet format TaskBoard.slnx --verify-no-changes
dotnet ef migrations add <Name> --project src/TaskBoard.Web
docker volume rm taskboard-postgres-data            # reset local development data (app stopped)
```

Only the first command is needed to run the application.

## 4. Behaviour

### Sign-in and overview
- Email and password. No self-registration, password reset or email sending.
- Signed out, every page leads to the sign-in page and every API call except sign-in is refused.
- 10 failed attempts lock an account for 5 minutes.
- After signing in, users see a tile for each of their boards and can create one with a name. The
  creator is the owner.
- A new board has no lists and starts with the five labels from the design.

### Members
- "Members" on the board shows who belongs to it, and their role.
- Only the owner adds or removes members. Adding is by typing the email address of someone who already
  has a user. An unknown address or an existing member gives a clear message.
- The owner cannot be removed, ownership cannot be transferred, and members cannot remove themselves.
- Removing a member also unassigns them from that board's cards, **(A)** archived cards included.
- Non-members get "not found" for the board and everything on it, so its existence is not revealed.

### Boards and lists
- **(A)** A "…" menu in the board header has "Archived cards" for all members and "Delete board" for the
  owner.
- The owner can delete a board, after a confirmation. **(A)** It disappears for everyone, but its data
  stays in the database. The app has no way to restore it.
- Members add lists (at the end), rename them and reorder them.
- A list can be removed only when it has no cards on the board, including cards hidden by the filter.
  The server enforces this. **(A)** Archived cards do not prevent removal. A removed list is hidden, not
  deleted.
- Rename, "Move left", "Move right" and "Remove" are in the list's "…" menu. Lists are not dragged.

### Cards and the card dialog
- Members add a card to any list, at the end. A card has a title (required), description, labels, due
  date, checklist and assignees.
- Opening a card shows the dialog in `reference/card.png`: title, description, checklist with progress,
  list, due date, labels, assignees.
- Dialog edits are applied together by **Save**. **Cancel** and Escape discard them.
- Checklist items can be added, ticked, reworded and removed.
- Only board members can be assigned.

### Archive
- "Remove card" in the dialog **archives** the card at once, without a confirmation. It leaves the board,
  the list counts and the filter results.
- Members can see a board's archived cards and restore them. Nothing lets a user delete a card
  permanently.
- **(A)** "Archived cards" lists them newest first, each showing what its card tile shows, the list it
  came from and a **Restore** button. An archived card cannot be opened or edited until restored.
- **(A)** A restored card keeps its content and goes to the end of the list it came from. If that list
  has been removed, the user picks another. If the board has no lists, they add one first.
- **(A)** Archived cards do not carry the `card` test id, which belongs to cards on the board.
- **(A)** "Nothing is deleted permanently" covers cards, lists and boards. Edits inside a card (removing
  a checklist item, label or assignee) and removing a member are ordinary changes, not archived.

### Moving cards
- Drag within a list and between lists. A move is saved immediately; if saving fails, the board shows
  the server's state and says why.
- Without a mouse: Shift+↑/↓ moves the focused card within its list, Shift+←/→ to the neighbouring list.
  The result is announced to screen readers and focus stays on the card.
- The dialog's list select also moves a card, to the end of the chosen list.

### Labels
- Each board has its own labels. Members add them (name and colour) and rename them, from "Add a label"
  in the card dialog. These two changes apply at once; putting a label on a card applies on Save.
- No deleting or recolouring labels. Names are required and unique on the board, ignoring case.
- The name is always shown, so colour is never the only difference. No custom colours. The colours are
  those of the five labels in the design:

| Colour | Background | Text | Seed label |
|---|---|---|---|
| Purple | `#e7e4f8` | `#3c2f91` | Content |
| Amber | `#fdeed3` | `#6b3d00` | Design |
| Blue | `#dcebf9` | `#0c4a80` | Development |
| Pink | `#fbe3ee` | `#8c0a4d` | Marketing |
| Teal | `#d9f0ee` | `#02494c` | Research |

### Due dates, progress and people
- A due date is a calendar date, shown as on the design ("30 Dec").
- Overdue means before today in the browser's time zone, in any list, including Done. An overdue card
  shows red styling and the word "overdue".
- A card with a checklist shows "3 of 5", in green when complete.
- Assignees show as initial avatars with the full name available to assistive technology.

### Filter
- By text and by label. Both together must match.
- Text matches title or description, ignoring case. With several labels selected, a card needs any one
  of them. List counts show visible cards. The filter is not remembered after a reload.

### Changes by other people
- No live updates. Others see changes after a reload.
- **A save never overwrites someone else's change to a card.** If the card changed after the user loaded
  it, nothing is written, the user is told, and a reload action fetches the current card. Their typed
  text stays visible until they reload, so it can be copied.
- The same applies to moving and archiving a card. Saving a card that someone else archived in the
  meantime writes nothing and says it was archived.
- Another card moving around it, or a label being renamed, does not count as a change.
- For board, list and label names, the last write wins.

### Look
- Follow the screenshots. Screens without one (sign-in, overview, members, archived cards, label editing,
  messages) use the same header, spacing and Fluent styling.
- Every interactive element uses a Fluent UI component where the library has one. Any deviation is
  recorded with its reason and reported in the final message.
- Desktop first, with horizontal scrolling on narrow screens. English only, light theme only.
- Controls are keyboard operable, have accessible names, and text contrast is at least 4.5:1.

### Seed data
In `Development`, an empty database gets the users, board and cards in `TASK.md`, plus the description
and five checklist items for "Design the pricing page" shown in `reference/card.png`. Other checklist
items get plausible made-up text with the stated counts.

## 5. Project structure

```
TaskBoard.slnx
src/
  TaskBoard.AppHost/           Aspire: PostgreSQL and the web app
  TaskBoard.ServiceDefaults/   health checks, telemetry
  TaskBoard.Web/               API, Identity, EF Core, migrations, seed; serves the client
  TaskBoard.Client/            Blazor WebAssembly UI
  TaskBoard.Shared/            request/response contracts and pure rules (ordering, due dates, filter)
tests/
  TaskBoard.UnitTests/
  TaskBoard.IntegrationTests/
reference/                     design screenshots, read-only
tasks/                         plan.md and todo.md, written in the next phase
```

Inside `Web` and `Client`, folders follow features: Auth, Boards, Lists, Cards, Labels, Members.

## 6. Code style

```csharp
namespace TaskBoard.Web.Cards;

internal static class ArchiveCard
{
    public static async Task<Results<NoContent, NotFound, ProblemHttpResult>> HandleAsync(
        Guid boardId, Guid cardId, int version,
        ClaimsPrincipal user, BoardDbContext db, TimeProvider clock, CancellationToken ct)
    {
        if (!await db.IsMemberAsync(boardId, user.GetUserId(), ct))
            return TypedResults.NotFound();   // do not reveal that the board exists

        var card = await db.Cards.SingleOrDefaultAsync(c => c.Id == cardId && c.BoardId == boardId, ct);
        if (card is null)
            return TypedResults.NotFound();

        if (card.Version != version)
            return TypedResults.Problem(statusCode: 409, title: "Someone else changed this card.");

        card.ArchivedAt = clock.GetUtcNow();  // archived, never deleted
        card.Version++;                       // concurrency token, so a racing save fails
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
```

- Nullable enabled, warnings as errors, file-scoped namespaces, `.editorconfig` with `dotnet format`.
- Records for contracts. Async methods end in `Async` and take a `CancellationToken`.
- Authorization and input validation happen on the server. The client only mirrors them.
- Components are `PascalCase.razor`, with `.razor.cs` for non-trivial logic and isolated CSS.

## 7. Testing strategy

| Level | Covers |
|---|---|
| Unit | The rules: ordering and moving, overdue, filtering, input limits, where a restored card goes |
| Integration | The API against a real PostgreSQL database. At least one such test is required. Planned: access by role, stale card saves, archive and restore, removing lists, migrations and seed on an empty database |

- Write the failing test first for logic and bug fixes. No coverage percentage target.
- **No browser tests.** The product owner has their own check for that.
- **(A)** While building, I still open the app in Chrome and check the screens, moving cards and
  persistence by hand. No browser test code goes into the repository.

## 8. Boundaries

**Always**
- Build and run the tests before a commit.
- Check membership on the server for every board request.
- Keep `data-testid` names and attributes exactly as in `TASK.md`.
- Change the schema only through migrations.
- Update this spec when a decision changes.

**Ask first**
- Adding a package or service not listed in section 2.
- Changing behaviour described here, or adding anything from section 10.

**Never**
- Permanently delete a card, list or board from the application.
- Add browser tests.
- Commit real secrets (the development seed password published in `TASK.md` is not one).
- Edit `TASK.md` or `reference/`.
- Delete, skip or weaken a test to make it pass.
- Seed users outside `Development`, or store passwords other than as Identity hashes.

## 9. Success criteria

1. On a clean checkout with the .NET 10 SDK and Docker, the one run command serves the app on
   `http://localhost:5080`.
2. An empty development database is seeded as described; restarting does not duplicate anything.
3. Every element in the `TASK.md` `data-testid` table is present and works.
4. Signed out, no board data is reachable through any page or API call.
5. Carol sees no boards and cannot open *Website relaunch* by address or API.
6. Bob can do everything on it except manage members and delete it.
7. Cards move by drag and by keyboard, within and between lists, and the order survives reload and
   restart.
8. Labels can be added and renamed, and every label shows its name.
9. "Move the blog to the new CMS" shows as overdue on the day of seeding; "Accessibility audit" does not.
10. Text and label filters show exactly the matching cards.
11. With two sessions editing one card, the second save changes nothing and offers a reload.
12. A list with cards on it cannot be removed; an empty one can.
13. A removed card appears under archived cards and can be restored with its content intact, also after
    a restart.
14. Board and card dialog visibly match the screenshots at the same window size.
15. Build has no warnings, unit tests and at least one PostgreSQL integration test pass, and the format
    check is clean.

## 10. Out of scope (deferred)

- Self-registration, password reset, email sending: excluded by the product owner for now.
- Live updates: not needed now.
- Custom label colours: excluded by the product owner.
- Browser tests: the product owner has their own check.
- Permanent deletion, including emptying the archive: excluded by the product owner.
- Restoring deleted boards or removed lists: not requested.
- Deleting or recolouring labels; renaming boards: not requested.
- Ownership transfer and leaving a board: not requested.
- Dragging lists, multiple checklists, reordering checklist items: not needed for the features asked.
- Comments, attachments, activity log, notifications, undo: not requested.
- Mobile layout, translations, dark theme: the design shows a desktop, English, light interface.
- Production deployment and user administration: not requested. Outside `Development` there is therefore
  no way to create a user in V1.

## 11. Open questions

None. Items marked **(A)** apply unless the product owner changes them.

## 12. Settled at planning and while building

Approved by the product owner with the plan:

- **Text limits (characters):** board and list name 100, label name 50, card title 200, description
  10,000, checklist item 200, and at most 100 items per checklist. Text is trimmed; names, titles and
  items must not be blank.
- **Names and order:** boards and lists may share a name. Board tiles and labels show in order of
  creation; labels and assignees on a card in the order they were added.
- **Moving while filtered:** the card lands next to the visible card it was dropped on or stepped past.
  Hidden cards keep their order.
- **Supporting packages** counted as part of section 2: WebAssembly hosting, Identity with EF Core, the
  Aspire PostgreSQL integrations, EF design tools, the Testcontainers PostgreSQL module, the test SDK
  and runner, and the service defaults' OpenTelemetry packages.

Settled while building:

- **Drag and drop** uses `FluentDragContainer`/`FluentDropZone`. `FluentSortableList` was rejected
  because it downloads SortableJS from `unpkg.com` when the page runs.
- **`YamlDotNet` is pinned to 18.1.2** in the AppHost: Aspire 17.0.2 brings in 18.1.0, which has a known
  high-severity advisory (GHSA-r5w3-c3gf-w53h).
- **Sign-in attempts on one address take turns in memory**, so that simultaneous guesses are all counted.
  This assumes a single server process.
- **Every interactive element uses a Fluent UI component.** There are no deviations to report.
