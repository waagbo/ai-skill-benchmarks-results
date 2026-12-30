# Spec: Task board — V1

Status: implemented

Sources: `TASK.md` (requirements and verification contract), `reference/` (design), and the product owner's answers and review of 2026-12-30. Where this spec and `TASK.md` disagree on the verification contract, `TASK.md` wins.

## Objective

A Trello-style task board for small teams. People organise work as cards in lists on a board and move the cards as work progresses. All changes are stored on the server and survive a reload and a restart.

This is specified as one capability, not split into modules: all features share one data model and one screen.

### Roles

| Role | Can do |
| --- | --- |
| Owner | Everything a member can, plus add and remove members and delete the board |
| Member | See the board and change its lists, cards and labels |
| Anyone else | Nothing. The board is not listed and cannot be read or changed |

The user who creates a board is its owner. A board has exactly one owner, who cannot be removed. There is no transfer of ownership.

### Features and behaviour

**Sign-in (11)**
- Email and password. A wrong email and a wrong password give the same error message.
- No self-registration, password reset or email sending.
- Without a session, every page leads to the sign-in page and every data endpoint answers 401. The static files of the Blazor application are public, because the sign-in page is part of it.
- "Sign out" ends the session.

**Board overview (10)**
- Shows the boards the user owns or is a member of, and an empty state if there are none.
- Creating a board takes a name. The new board has no lists and no labels.

**Lists (1)**
- Add, rename and reorder. Reordering uses "Move left" and "Move right" in the list's `…` menu, which works with mouse and keyboard.
- The header shows the number of cards.
- A list can be removed from its `…` menu only when it has no cards. While it has cards, the server refuses and the user is told why. A filter that hides the cards does not make the list empty.
- Archived cards do not count as cards in a list.

**Cards (2) and card dialog (9)**
- A new card needs a title and goes to the bottom of its list.
- The dialog has title, description, list, position, due date, labels, checklist and assignees, laid out as in `reference/card.png`.
- Checklist items can be added, ticked, renamed and removed. Items stay in the order they were added.
- Only board members can be assigned.
- Nothing is stored until **Save**. **Cancel** and Escape discard every change, including ticked items, labels and assignees.
- **Remove card** archives the card, at once. No confirmation step is needed because the card can be restored.
- One exception to "nothing until Save": creating or renaming a label changes the board and is stored at once. Putting the label on the card still waits for Save.

**Archived cards**
- An "Archived cards" button in the board header opens the board's archived cards, newest first, each with its title, the list it came from and the date it was archived. This is an addition to the reference design.
- An archived card can be opened read-only to see all its fields.
- **Restore** puts the card at the bottom of the list it came from, with all its fields. If that list has been removed, the user picks another list. If the board has no lists, the user is asked to add one first.
- Archived cards are not shown on the board, counted or matched by the filter.

**Nothing is deleted permanently**
- Removed cards, lists, checklist items and boards stay in the database, marked as removed. Only cards can be viewed and restored in the application.

**Changes made by someone else**
- Other users' changes are visible after a reload. There are no live updates.
- A change to a card is never written over a newer one. This covers Save, drag and drop and Remove card: if the card was changed, moved, archived or restored since the user loaded it, nothing is stored.
- The user is told that someone else changed the card and is offered **Reload**, which shows the current card. In the dialog, the user's unsaved input stays on screen until they reload, so it can be copied.
- Changes to other cards, including ones that shift this card's position, do not count.

**Moving cards (3)**
- Drag and drop within and between lists, with a drop placeholder as in `reference/board-annotated.png`.
- Without a mouse: open the card, then choose **List** and/or **Position**, and Save. The position field is an addition to the reference design.
- A card moved to another list without a chosen position goes to the bottom.

**Labels (4)**
- Each board has its own labels. Members add and rename them.
- A label has a name, unique on its board, and one of the five colours of the reference design (purple, amber, blue, pink, teal). No custom colours. Several labels may share a colour.
- Labels always show their name, so colour is never the only difference.
- Labels cannot be deleted or recoloured in V1.

**Due dates (5)**
- A date without a time, shown as `30 Dec`. The year is added if it is more than 11 months from today.
- A card is overdue when the date is before today in the user's local time. It shows the red style of the reference and the word "overdue". A card due today is not overdue. A finished checklist does not change this.

**Progress and people (6)**
- `3 of 5` on cards with a checklist, green when complete.
- Assignees as initials avatars with the full name available to screen readers and on hover.

**Filter (7)**
- Text matches title and description, ignoring case, and applies while typing.
- Label toggles in the board header. Several selected labels show cards having **any** of them.
- Text and labels combine with **and**. Non-matching cards are not rendered. List counts show the visible cards.
- A selected toggle is marked by more than colour and exposes its pressed state.
- The filter is not stored.
- Dragging works while filtered: the card lands before the visible card it is dropped on, and hidden cards keep their relative order.

**Members (8)**
- The "Members" dialog lists the members and marks the owner. Members see it read-only.
- The owner adds an existing user by typing their email address. An unknown address or an existing member gives a clear message.
- Removing a member also removes them from the assignees of the board's cards, archived ones included. Their next request for the board is refused.

**Delete board**
- Owner only, from the board page, with a confirmation that names the board. The board and its contents disappear for everyone, but are kept in the database. There is no restore in the application.

## Tech Stack

| Area | Choice |
| --- | --- |
| Language and runtime | C#, .NET 10 (SDK 10.0.116 here) |
| Frontend | Blazor WebAssembly, `Microsoft.FluentUI.AspNetCore.Components` 5.1.0 and its icons package |
| Backend | ASP.NET Core minimal APIs, which also host the WebAssembly app on the same origin |
| Authentication | ASP.NET Core Identity with an HttpOnly, SameSite cookie |
| Data access | EF Core 10 with `Npgsql.EntityFrameworkCore.PostgreSQL` 10.x, EF Core migrations applied at startup |
| Database | PostgreSQL in a container, with a persistent data volume |
| Orchestration | Aspire 17.0.x |
| Tests | xUnit, `Testcontainers.PostgreSql` |

Every interactive element uses a Fluent UI component where one exists. The 5.1.0 package contains the ones this design needs, including `FluentDatePicker`, `FluentSelect`, `FluentMenu`, `FluentDialog`, `FluentCheckbox`, `FluentDragContainer` and `FluentDropZone`. Whether they behave as needed (notably drag and drop and `data-testid` placement) is not yet tested. Any deviation is reported with its reason.

## Commands

```bash
dotnet run --project src/TaskBoard.AppHost        # start everything; app on http://localhost:5080
dotnet build TaskBoard.slnx -warnaserror          # build
dotnet test TaskBoard.slnx                        # all tests (needs Docker)
dotnet format TaskBoard.slnx --verify-no-changes  # style check
dotnet tool restore                               # once, before adding a migration
dotnet ef migrations add <Name> --project src/TaskBoard.Web
```

Running the application needs only the .NET 10 SDK and Docker.

## Project Structure

```
src/
  TaskBoard.AppHost/          Aspire orchestration: PostgreSQL and the web app
  TaskBoard.ServiceDefaults/  Telemetry, health checks
  TaskBoard.Web/              API, authentication, hosting of the client
    Data/                     DbContext, entities, migrations, seeding
    Features/<Area>/          Endpoints and logic per area (Auth, Boards, Lists, Cards, Labels, Members)
  TaskBoard.Client/           Blazor WebAssembly: pages, components, API client
  TaskBoard.Contracts/        Request and response records shared by Web and Client
tests/
  TaskBoard.UnitTests/        Rules without I/O: ordering, overdue, filter, list removal, conflicts
  TaskBoard.IntegrationTests/ API against a real PostgreSQL
```

## Code Style

```csharp
namespace TaskBoard.Web.Features.Lists;

public static class RenameList
{
    public static async Task<Results<NoContent, NotFound, ValidationProblem>> Handle(
        Guid listId, RenameListRequest request, BoardAccess access, AppDbContext db, CancellationToken ct)
    {
        var list = await access.FindListForMemberAsync(listId, ct);
        if (list is null)
            return TypedResults.NotFound(); // same answer for "missing" and "not yours"

        var name = request.Name.Trim();
        if (name.Length is 0 or > 100)
            return Validation.Problem(nameof(request.Name), "Enter a name of 1 to 100 characters.");

        list.Name = name;
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
```

- File-scoped namespaces, nullable reference types on, warnings as errors, `dotnet format` with an `.editorconfig`.
- Standard .NET naming: PascalCase types and members, camelCase locals, `Async` suffix on async helpers.
- DTOs are records in `Contracts`. Entities never leave the server.
- Every board-scoped endpoint checks membership through one shared component.
- Razor components stay small: one component per visible part (list column, card tile, card dialog).

## Testing Strategy

Tests are written before the logic they cover.

| Level | Covers |
| --- | --- |
| Unit | The rules: card and list ordering, overdue, filter matching, initials, when a list may be removed, restoring a card, detecting a conflicting change |
| Integration | At least one test against a real PostgreSQL database. Planned: migrations and seeding, refusal for non-members, archive and restore, and a conflicting save |

There are no browser tests: the product owner has a separate automated check for that. Behaviour that only shows in the browser, such as drag and drop, is checked by hand and reported. There is no coverage percentage.

## Seed Data

Seeded in `Development` when the database is empty, exactly as in the table in `TASK.md`. Due dates are relative to the day of seeding.

Additions needed to match the reference design:
- Labels of *Website relaunch*: Content (purple), Design (amber), Development (blue), Marketing (pink), Research (teal).
- *Design the pricing page* gets the description and five checklist items shown in `reference/card.png`. Other checklists get plausible invented item texts with the required counts.

## Boundaries

**Always**
- Check membership on the server for every board-scoped request. Hiding something in the UI is not access control.
- Validate input on the server.
- Run build, tests and format check before a commit.
- Keep the `data-testid` attributes exactly as in `TASK.md`.

**Ask first**
- Adding a dependency not listed under Tech Stack.
- Changing behaviour described in this spec, or adding features.

**Never**
- Commit secrets. The seed password is a documented development value and is only used in `Development`.
- Seed users outside `Development`.
- Change `TASK.md` or `reference/`.
- Remove or weaken a failing test to get a green run.

## Success Criteria

1. On a machine with only the .NET 10 SDK and Docker, `dotnet run --project src/TaskBoard.AppHost` serves the app on `http://localhost:5080` with no other step.
2. Alice sees *Website relaunch* with the lists, cards, labels, dates, progress and assignees of the seed table. Bob sees the same board. Carol sees no board and gets no data from it by direct requests.
3. Features 1 to 11, archived cards and list removal behave as described above.
4. Every `data-testid` in `TASK.md` is present on the named element, including `data-list-name` and `data-card-title`.
5. A card can be moved within and between lists by drag and drop, and by keyboard alone.
6. Changes are still there after a reload and after stopping and restarting the AppHost. Restarting does not seed again.
7. Bob cannot add or remove members or delete the board, in the UI or through the API.
8. A removed card appears among the archived cards and can be restored with all its fields.
9. A list with cards cannot be removed, in the UI or through the API. An empty one can.
10. When two users change the same card, the second change is refused with a message and a Reload action, and the first change stays.
11. Board and card dialog are visually close to the reference at 1440 px wide.

## Out of Scope (Deferred)

- Self-registration, password reset, email: not wanted for now.
- Live updates between users: a reload is enough.
- Custom label colours: not wanted.
- Deleting or recolouring labels: only adding and renaming were requested.
- Renaming boards; transferring ownership; leaving a board: not requested.
- Viewing or restoring removed lists, boards and checklist items: only cards were requested. Their data is kept.
- Creating users outside `Development` (no admin tool or sign-up, so a production installation has no users): not requested.
- Mobile layout: the reference is desktop only. The board scrolls horizontally on narrow screens.

## Open Questions

None block planning. These are my own choices, not your answers, so please check them:

1. A **new board** starts with no lists and no labels.
2. Keyboard moving uses an added **Position** field in the card dialog.
3. **Labels cannot be deleted** in V1.
4. The **label filter** matches any selected label, not all of them.
5. A list holding only **archived cards** counts as empty and can be removed.
6. **Removed boards, lists and checklist items** are kept in the database but cannot be restored in the application.
