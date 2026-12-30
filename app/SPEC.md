# Spec: Task Board — V1

Status: approved by the product owner on 2026-12-29, with the review changes included

Sources, in order of precedence:

1. `TASK.md`. Its **Verification contract** and **Seed data** are binding as written and are not copied here.
2. Product owner decisions of 2026-12-29 (marked **PO** below).
3. `reference/*.png` for layout and look.

## Objective

A Trello-style task board for small teams. People organise work as cards in lists on a board and move the cards as work progresses. All changes are stored on the server and survive a reload and a restart.

## Roles and access (PO)

| Action | Owner | Member | Not on the board |
| --- | --- | --- | --- |
| See the board; change lists, cards and labels | yes | yes | no |
| Add and remove members | yes | no | no |
| Delete the board | yes | no | no |

- Any signed-in user can create a board and becomes its owner.
- A board has exactly one owner, who cannot be removed.
- The owner adds a member by typing the email of an existing user. An unknown email or an existing member gives a message. No email is sent.
- Removing a member also removes their card assignments on that board.
- The server enforces access on every request. A non-member gets the same "not found" answer as for a board that does not exist.

## Behaviour

Numbers match the features in `TASK.md`.

1. **Lists.** A new list goes last. Rename, reorder (**Move left**, **Move right**) and **Remove list** are in the list's `…` menu. Name: 1–100 characters. A list can be removed only when it has no cards left in it (**PO**). Cards hidden by the filter still count; archived cards do not.
2. **Cards.** A new card goes last in its list. Title: 1–200 characters. Description: up to 10,000. A card has one checklist (**PO**) of at most 200 items. Its items (1–200 characters) can be added, ticked, renamed and removed, and have no assignees or dates. Only board members can be assigned to a card.
3. **Moving.** Drag with a mouse within and between lists. A placeholder shows the drop position and the dragged card is tilted, as in the annotated reference. Without a mouse (**PO**): focus a card, open it with Enter or Space, and change the **List** field. The card goes last in the chosen list.
4. **Labels (PO).** Each board has its own labels. Members can add and rename them, from **Add a label** in the card dialog. The colour is one of the five in the reference (purple, amber, blue, pink, teal), with no custom colours. The name is always shown. Names are 1–30 characters and unique on the board, ignoring case. A new board starts with the five labels in the reference.
5. **Due dates.** A date without a time, shown as `30 Dec`. A card is overdue when the date is before today in the browser's time zone, whatever its list or checklist. Overdue shows an icon, red styling and the word "overdue".
6. **Progress and people.** `3 of 5`, in green when complete, and hidden when there are no items. Assignees show as initials, with the full name available to screen readers and on hover.
7. **Filter.** Text matches title or description, ignoring case (**PO**). Selecting several labels shows cards with any of them (**PO**). Text and labels combine. Hidden cards are not rendered, and list counts show visible cards. A selected label is marked by more than colour. The filter is not saved (**PO**).
8. **Members.** The **Members** button opens the member list with roles. The owner also gets add and remove there.
9. **Card dialog.** As `reference/card.png`. Edits are held until **Save**; **Cancel** and Esc discard them. Adding or renaming a label changes the board and is saved at once. **Remove card** archives the card at once, without confirmation; unsaved edits are dropped.
10. **Board overview.** One tile per board. Creating a board (name 1–100) adds a tile and stays on the overview. A new board has no lists.
11. **Sign-in.** Email and password. Every other page redirects to sign-in, and every other API call is refused. Five failed attempts lock the account for five minutes.

### Archive and removal

A board menu next to **Members** holds **Archived cards** (all members) and **Delete board** (owner only).

- **Archived cards (PO).** An archived card leaves the board, its list count and the filter. **Archived cards** lists each one with its title, labels and former list, and a **Restore** button.
- **Restore** puts the card, with all its fields, last in its former list. If that list has been removed, it goes last in the first list, and the user is told which. On a board with no lists, the user is asked to add one first.
- **Delete board (PO).** Asks for confirmation, then returns to the overview. The board disappears for everyone.
- **Nothing is deleted permanently (PO).** Archived cards, removed lists and deleted boards stay in the database. Only cards can be restored from the interface. Removing a checklist item, a label or person from a card, or a member from a board does take it away.

### When two people change the same card (PO)

- Each card has a version. Saving, dragging, removing and restoring send the version they started from.
- If the card has changed or been archived since, the server changes nothing. The user is told, and gets a **Reload** button. Unsaved text stays visible until they use it.
- A drag also changes nothing if the card it was dropped in front of has since left that list.
- Any change to a card counts, including moving it.
- List and label renames are last-write-wins. Others see changes after a reload; there are no live updates.

### Layout, browsers, accessibility

- Desktop first (**PO**). Everything works from 1024 px wide. The header wraps, and only the list area scrolls sideways.
- Current Chrome, Edge and Firefox (**PO**).
- Keyboard operable with visible focus, named icon buttons and WCAG AA text contrast. The one exception is reordering cards inside a list, which needs a mouse (**PO**: the List field is enough).
- The interface is in English.

## Tech stack

| Area | Choice |
| --- | --- |
| Runtime | C#, .NET 10 |
| Orchestration | Aspire 17.0.2, with `Aspire.Hosting.PostgreSQL` |
| Server | ASP.NET Core minimal APIs; also serves the client, so there is one origin on port 5080 |
| Client | Blazor WebAssembly, `Microsoft.FluentUI.AspNetCore.Components` and icons 5.1.0 |
| Data | PostgreSQL, EF Core 10 with Npgsql; migrations applied at startup |
| Auth | ASP.NET Core Identity, HttpOnly SameSite cookie, CSRF protection on writes |
| Tests | xUnit v3, `Aspire.Hosting.Testing` |

Startup requirements:

- The database has a data volume, and its password is kept between runs (AppHost user secrets). Without both, data would not survive a restart.
- `dotnet run` starts in `Development`, on plain HTTP, without needing a trusted certificate.
- Seeding runs only in `Development` and only into an empty database.

### Fluent UI components

| Element | Component |
| --- | --- |
| Buttons; label filter chips | `FluentButton`; `FluentToggleButton` |
| Text fields; description | `FluentTextInput`; `FluentTextArea` |
| Due date | `FluentDatePicker`, native render style |
| List field | `FluentSelect` |
| Checklist | `FluentCheckbox`, `FluentProgressBar` |
| List and board menus | `FluentMenuButton` |
| Dialogs; label and member pickers | `FluentDialog`; `FluentPopover` |
| Avatars; messages | `FluentAvatar`; `FluentMessageBar` |
| Cards, board tiles | `FluentCard`, if it can be made keyboard operable |
| Drag and drop | `FluentDragContainer` or `FluentSortableList` |

The last two rows are settled by a short trial early in the plan. Any deviation is recorded with its reason and reported in the final message, as `TASK.md` requires.

## Commands

```bash
dotnet run --project src/TaskBoard.AppHost          # start everything on http://localhost:5080
dotnet build TaskBoard.slnx -warnaserror            # build
dotnet test TaskBoard.slnx                          # all tests (needs Docker)
dotnet test tests/TaskBoard.UnitTests               # fast tests only
dotnet format TaskBoard.slnx --verify-no-changes    # lint and format check
dotnet tool restore                                 # once, before migration commands
dotnet ef migrations add <Name> --project src/TaskBoard.Web
```

## Project structure

```
src/
  TaskBoard.AppHost/          Aspire: PostgreSQL and the web app
  TaskBoard.ServiceDefaults/  Health checks, telemetry, resilience
  TaskBoard.Web/              API, Identity, hosts the client
    Features/                 Auth, Boards, Lists, Cards, Labels, Members
    Data/                     DbContext, entities, Migrations, Seed
  TaskBoard.Client/           Blazor WebAssembly: Pages, Components, Services, wwwroot
  TaskBoard.Contracts/        Request and response types, field limits
tests/
  TaskBoard.UnitTests/        Rules
  TaskBoard.IntegrationTests/ API against a real PostgreSQL
tasks/                        plan.md and todo.md (next phase)
```

Core data: User, Board (deleted at), BoardMember (role), List (position, removed at), Card (list, position, title, description, due date, version, archived at), ChecklistItem, Label (board, name, colour), card–label and card–assignee links.

## Code style

```csharp
namespace TaskBoard.Web.Features.Cards;

internal static class MoveCard
{
    public static async Task<Results<Ok<CardResponse>, NotFound, Conflict>> HandleAsync(
        Guid cardId, MoveCardRequest request, ClaimsPrincipal user,
        BoardDbContext db, CancellationToken cancellationToken)
    {
        var card = await db.Cards.VisibleTo(user)
            .SingleOrDefaultAsync(c => c.Id == cardId, cancellationToken);

        if (card is null) return TypedResults.NotFound();
        if (card.Version != request.Version) return TypedResults.Conflict();

        await db.MoveAsync(card, request.ListId, request.Index, cancellationToken);
        return TypedResults.Ok(card.ToResponse());
    }
}
```

```razor
<FluentButton Appearance="ButtonAppearance.Primary" OnClick="SaveAsync"
              data-testid="card-dialog-save">Save</FluentButton>
```

- Nullable reference types on, warnings as errors, file-scoped namespaces, rules in `.editorconfig`.
- Organise by feature. `record` types for contracts. `Async` suffix on async methods.
- `TimeProvider` for anything that depends on today's date.
- Input is validated on the server; client checks are only for convenience.

## Testing strategy

Write the test first for rules and bug fixes. **No browser tests (PO):** the product owner has their own check.

| Level | Covers |
| --- | --- |
| Unit | The rules: filter, overdue, progress, ordering, labels, access, version conflicts, list removal, archive and restore |
| Integration (at least one, **PO**) | The API against a real PostgreSQL: access, version conflicts, archive and restore, seed |
| Manual | Run the app and check test ids and main flows, 1024 px layout, data after a restart, and the look against the reference at 1440×700 |

- Rules live in plain classes, so unit tests need no browser, server or database.
- Integration tests use their own throwaway database, never the development data volume.
- There is no coverage percentage. Each success criterion has at least one test or a named manual check.
- The manual check is a one-off before handover, not a test suite. Only Chromium-based browsers are installed on this machine, so the final report will say whether Firefox and Edge were checked.

## Boundaries

- **Always:** build without warnings, run tests and the format check before calling a task done; commit locally in sensible steps and leave the finished work on `main`, the branch checked out at the start (**PO**); keep test ids and seed data exactly as `TASK.md` has them; change the schema only through migrations.
- **Ask first:** adding a dependency not listed here; changing scope or a decision in this spec.
- **Never:** push anything (**PO**); permanently delete a card, list or board; commit real secrets; seed outside `Development`; edit `TASK.md` or `reference/`; delete or skip a failing test to get a green run.

## Success criteria

1. With only the .NET 10 SDK and Docker, `dotnet run --project src/TaskBoard.AppHost` serves the app on `http://localhost:5080`.
2. An empty development database is seeded exactly as in `TASK.md`: Alice and Bob see *Website relaunch*, Carol sees no boards.
3. Every `data-testid`, `data-list-name` and `data-card-title` in `TASK.md` is present and behaves as described.
4. Signed out, only the sign-in page and the sign-in request work.
5. The access table above holds when the API is called directly.
6. Card and list order survive a reload and a restart.
7. Using only the keyboard, a user can sign in, open a card, move it to another list and save.
8. A save, drag, removal or restore based on an old version changes nothing and offers a reload.
9. A removed card appears under **Archived cards** and can be restored with all its fields.
10. A list with cards in it cannot be removed, also when the API is called directly.
11. At 1024 px and 1440 px every control is reachable.
12. Board and card dialog match the reference in layout and colour.
13. The behaviour described above is met, and build, tests and format check pass.

## Out of scope (deferred)

- Self-registration, user administration, password reset, email (**PO**: not for now). Outside `Development` there is therefore no way to create users.
- Live updates (**PO**).
- Touch dragging and widths below 1024 px (**PO**: desktop first).
- Custom label colours (**PO**); deleting labels or changing a label's colour (only add and rename were asked for).
- Dragging lists; renaming boards.
- Restoring removed lists or deleted boards; permanent deletion (**PO**).
- More than one checklist per card; assignees or dates on checklist items (**PO**).
- Browser tests (**PO**).
- Transferring ownership; members leaving a board.
- Comments, attachments, activity history, archive.
- Production deployment.

## Open questions

None.
