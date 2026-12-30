# Spec: Task Board — V1

Status: approved by the product owner on 2026-12-30, with their corrections applied.

Sources: `TASK.md` (requirements and verification contract), `reference/*.png` (design), and product owner answers and corrections of 2026-12-30. `TASK.md` wins over this file if they disagree, except where a product owner answer extends it.

## Objective

A Trello-style task board for small teams. People organise work as cards in lists on a board and move the cards as the work progresses.

**Success:** an automated check passes against the running application, the screens match the reference design, and every acceptance criterion below holds after a reload and after a restart.

## Tech Stack

| Area | Choice |
| --- | --- |
| Language and runtime | C#, .NET 10 |
| Orchestration | Aspire 17.0.x (`Aspire.Hosting.AppHost`, `Aspire.Hosting.Dotnet`, `Aspire.Hosting.PostgreSQL`; `Aspire.AppHost.Sdk`, named in an earlier draft, is obsolete in 17) |
| Server | ASP.NET Core minimal APIs. Serves the Blazor WebAssembly client and the API from one origin |
| Frontend | Blazor WebAssembly, `Microsoft.FluentUI.AspNetCore.Components` 5.1.0 and its Icons package |
| Database | PostgreSQL in a container started by Aspire, with a persistent data volume |
| Data access | EF Core 10 with Npgsql, EF Core migrations applied at startup |
| Auth | ASP.NET Core Identity with an HttpOnly, SameSite cookie |
| Tests | xUnit, `Aspire.Hosting.Testing` |

## Commands

```bash
dotnet run --project src/TaskBoard.AppHost            # start everything; app on http://localhost:5080
dotnet build TaskBoard.slnx -warnaserror              # build
dotnet test --solution TaskBoard.slnx                 # all tests (needs Docker)
dotnet test --project tests/TaskBoard.UnitTests       # unit tests only
dotnet format TaskBoard.slnx --verify-no-changes      # formatting check
dotnet ef migrations add <Name> --project src/TaskBoard.Web
```

The exact `dotnet test` syntax depends on the test platform chosen in planning. Update this section once the solution exists.

## Project Structure

```
src/TaskBoard.AppHost/          Aspire AppHost: PostgreSQL + web app, fixed port 5080
src/TaskBoard.ServiceDefaults/  Telemetry, health and resilience defaults
src/TaskBoard.Web/              API, auth, EF Core model, migrations, seed data; hosts the client
  Features/<Area>/              Endpoints and logic per area (Auth, Boards, Lists, Cards, Labels, Members)
  Data/                         DbContext, entities, Migrations/, seeder
src/TaskBoard.Client/           Blazor WebAssembly: Pages/, Components/, Services/ (typed API client)
src/TaskBoard.Shared/           Request and response contracts, shared validation rules
tests/TaskBoard.UnitTests/         Rules
tests/TaskBoard.IntegrationTests/  API against real PostgreSQL
```

## Code Style

Standard .NET conventions, enforced by `.editorconfig` and `dotnet format`. Nullable reference types on, warnings are errors, file-scoped namespaces, `PascalCase` for types and members, `camelCase` for locals, `_camelCase` for private fields, `Async` suffix on async methods. Contracts are records. Entities never leave the server.

```csharp
public static async Task<Results<Ok<CardDto>, NotFound, Conflict>> UpdateCard(
    Guid cardId, UpdateCardRequest request, BoardAccess access, AppDbContext db, CancellationToken ct)
{
    var card = await access.FindCardAsync(cardId, ct); // null for non-members
    if (card is null)
    {
        return TypedResults.NotFound();
    }

    if (card.Version != request.Version)
    {
        return TypedResults.Conflict();
    }

    card.Apply(request);
    await db.SaveChangesAsync(ct); // Version is a concurrency token
    return TypedResults.Ok(card.ToDto());
}
```

UI text is English. Dates use a fixed `en-GB` format (`30 Dec`, `30/12/2026`), as in the reference.

## Features and Acceptance Criteria

### Sign-in and accounts (11)
- Email and password sign-in. A wrong email and a wrong password give the same error.
- Without a session, every page redirects to sign-in and every API call except sign-in returns 401. The client's static files are public, because the sign-in page needs them.
- Signing out ends the session.
- No registration, no password reset, no email sending.
- Accounts are in the application's own database. No external sign-in, no separate identity server.

Hardening (added by the product owner's approval of the plan, 2026-12-30):

- Passwords are stored only as salted PBKDF2-HMAC-SHA512 hashes with at least 210,000 iterations.
- Five failed attempts in a row lock the account for 15 minutes. Failed attempts are also limited per client address (20 in 5 minutes, then 429). A locked account gives the same error as a wrong password, and an unknown email takes the same hashing work.
- Sessions are held on the server. The cookie carries only a random reference, so signing out revokes it even if it was copied. A session ends after 30 minutes without use and at the latest 8 hours after sign-in.
- The cookie is HttpOnly and SameSite=Strict; outside `Development` it is also `Secure` with the `__Host-` prefix, and HSTS is on.
- State-changing requests need a custom header and, when the browser sends `Origin`, the same origin.
- A new sign-in gets a new session and ends the one the browser had. Changing a user's security stamp ends their sessions at once.
- Access is checked again at the moment of writing. In `Development` only `localhost` host names are accepted.
- Responses carry a Content-Security-Policy, `nosniff`, no framing and no referrer. API responses are not cached.

### Board overview (10)
- After sign-in, users see only the boards they own or are a member of.
- Creating a board requires a name. The creator becomes its owner.
- A new board has no lists and starts with the five reference labels.

### Members and roles (8)
| Action | Owner | Member | Others |
| --- | --- | --- | --- |
| See, change and remove lists; see and change cards and labels; archive and restore cards; see members | yes | yes | no |
| Add and remove members | yes | no | no |
| Delete the board | yes | no | no |

- The owner adds a member by typing the email address of an existing user. An unknown address or an existing member gives a clear message.
- Each board has exactly one owner, who cannot be removed.
- Removing a member also removes their card assignments on that board.
- Deleting a board asks for confirmation. The board and everything on it disappears for all users, but stays in the database. V1 has no screen for restoring a board.
- Non-members get 404 for the board and everything on it. The server checks this on every request; hiding buttons is not enough.

### Lists (1)
- Add and rename lists. New lists go last.
- Reorder with "Move left" and "Move right" in the list's "…" menu, which works by keyboard.
- The list header shows its name and card count.
- "Remove list" in the "…" menu works only when the list has no cards. Otherwise it is unavailable and says why. Cards hidden by the filter count; archived cards do not.
- A removed list disappears from the board and from the dialog's list choices, but stays in the database. No confirmation step.
- The server checks that the list is empty at the moment of removal. Adding, moving or saving a card into a removed list is rejected with a message, and the board refreshes.

### Cards and card dialog (2, 9)
- "Add a card" in a list creates a card at the bottom from a title.
- A card has a title (required), description, labels, optional due date, checklist and assignees. Only board members can be assigned.
- The dialog matches `card.png`: checklist items can be added, ticked, edited and removed, with a progress bar.
- **Save** stores all card changes at once and closes. **Cancel** and Escape discard them.
- Choosing another list in the dialog moves the card to the bottom of that list on Save.
- **Remove card** archives the card, without a confirmation step. It can be restored.

### Archived cards
- An "Archived cards" button in the board header lists the board's archived cards, newest first, each with its title, labels, list and a **Restore** button.
- Restoring puts the card at the bottom of the list it was in, with its description, labels, due date, checklist and assignees intact.
- If that list has since been removed, restoring the card also brings the list back, as the last list.
- Archived cards do not appear on the board, in list counts or in filter results. Their entries in the archive do not use the `card` test id or `data-card-title`.

### Moving cards (3)
- Drag within a list and between lists, including into an empty list, with a drop placeholder.
- Without a mouse: each card has a keyboard-reachable "Move" menu (up, down, to another list), shown on hover and focus so the card looks as in the reference. The result is announced to screen readers and focus stays on the card.

### Concurrent changes
- If someone else changed or archived a card after the dialog was opened, Save and Remove do not overwrite or archive it. The dialog says so and offers to reload the card. Reloading discards the unsaved edits.
- "Changed" means any field, label, assignee or checklist item, or a move to another list. Reordering within a list does not count.
- Moving a card that someone else has meanwhile moved to another list, or archived, is rejected with a message, and the board refreshes.
- Other people's changes otherwise show up on reload. No live updates.

### Labels (4)
- Each board has its own labels. Members can add and rename them from "Add a label" in the card dialog. These two actions take effect immediately, not on Save.
- A label has a name (unique on the board, ignoring case) and one of the five reference colours. No custom colours. Several labels may share a colour.
- Labels always show their name, so colour is never the only difference.

### Due dates and progress (5, 6)
- A due date is a date without a time. It is overdue when it is before today in the browser's time zone, even if the checklist is complete.
- Overdue cards show a red badge with a calendar icon and the word "overdue".
- Cards show "n of m" checklist progress (green when complete) and the assignees' initials, with full names available to screen readers and on hover.

### Filter (7)
- Text matches title or description, ignoring case.
- With several labels selected, a card needs at least one of them. Text and labels combine with AND.
- Label toggles expose their pressed state by more than colour. The filter is not saved.

### Persistence
- All changes are stored on the server and survive a reload and an application restart. The database password and data volume are stable across restarts.

### Seed data
- In `Development`, when the database is empty, seed exactly the users, board, lists, cards, labels, due dates (relative to the seeding day), checklist counts and assignees in `TASK.md`.
- Checklist item texts not given in `TASK.md` or the reference are invented. The "Design the pricing page" description and items match `card.png`.

## UI and Accessibility

- Layout, spacing and colours follow the reference at 1440 px wide. Narrower screens scroll horizontally. No separate mobile design.
- Use a Fluent UI component for every interactive element the library has one for (for example `FluentButton`, `FluentTextInput`, `FluentTextArea`, `FluentSelect`, `FluentDatePicker`, `FluentCheckbox`, `FluentMenu`, `FluentDialog`). Planning checks whether `FluentSortableList` or `FluentDragContainer` can do card dragging before anything custom is written. Every deviation is listed, with the reason, in the final message.
- Target WCAG 2.2 AA: keyboard operable, visible focus, labelled inputs, sufficient contrast.
- Every `data-testid`, `data-list-name` and `data-card-title` in the `TASK.md` table is implemented exactly.

## Testing Strategy

| Level | Covers |
| --- | --- |
| Unit | The rules: card and list ordering, overdue, filter matching, validation, role permissions, conflict detection, list removal, archive and restore |
| Integration (real PostgreSQL) | At least one test. It runs the API against a real database: a card is saved, archived and restored, and a non-member is refused |

- Test-first for the rules.
- No automated browser tests. The product owner has a separate check for that.
- No numeric coverage target.
- Before handover, the running app is checked by hand: persistence across an AppHost restart, the `data-testid` contract, and the look against the reference screenshots.

## Boundaries

**Always**
- Check board membership and role on the server.
- Validate input on the server, with length limits.
- Run build, tests and format check before calling a task done.
- Change the schema only through migrations.
- Keep removed cards, lists and boards in the database. No feature deletes them permanently.

**Ask first**
- Adding a dependency not named under Tech Stack.
- Adding or changing a feature beyond this spec.
- Deviating from `TASK.md`.

**Never**
- Change the verification contract (port, start command, `data-testid` names, seed data).
- Require a setup step beyond the .NET 10 SDK and Docker to run the app.
- Commit real secrets. The seeded password is public test data and is seeded in `Development` only.
- Remove or weaken a failing test to get a passing run.

## Success Criteria

1. On a clean machine with the .NET 10 SDK and Docker, `dotnet run --project src/TaskBoard.AppHost` serves the app on `http://localhost:5080` with no other step.
2. The seeded board looks like `board.png` and the card dialog like `card.png`.
3. All acceptance criteria above are met, and the tests in Testing Strategy exist.
4. Data survives an AppHost restart, and the database is not seeded again.
5. Build has no warnings; all tests and the format check pass.

## Out of Scope (Deferred)

- Self-registration, password reset, email: excluded by the product owner for now.
- Creating users outside `Development`: nothing asks for it yet. A non-development install therefore has no accounts.
- Live updates: not needed; reload is enough.
- Custom label colours: excluded by the product owner.
- Deleting labels, renaming boards: not requested.
- A screen for restoring removed lists: not requested. A list returns only when one of its archived cards is restored.
- Transferring ownership, leaving a board: not requested.
- Dragging lists: the menu covers reordering.
- Restoring a deleted board, undo, comments, attachments, activity history, mobile layout: not requested.

## Open Questions

None blocking. These are choices I made that you did not specify; please correct any that are wrong:

1. New boards start with the five reference labels.
2. Labels can be added and renamed, not deleted.
3. "Nothing is deleted permanently" also covers boards and lists: removing one hides it and keeps its data. It does not cover edits to a card or board, such as removing a checklist item, a label from a card, an assignee or a member; these are not archived.
4. Removing a member unassigns them from the board's cards.
5. Conflict protection covers cards. For list, label and board member changes, the last write wins (duplicates are still rejected).
6. A completed card with a past due date still shows as overdue.
7. A list holding only archived cards can be removed, and restoring one of those cards brings the list back.
