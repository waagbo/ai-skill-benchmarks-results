# Spec: Task Board — V1

Status: revised after product owner review, 2026-12-28

`TASK.md` and `reference/` are inputs to this spec. The verification contract (run command, port,
`data-testid` table) and the seed data in `TASK.md` apply exactly as written and are not copied here.
This spec adds what `TASK.md` leaves open.

## Objective

A Trello-style task board for small teams. Members organise work as cards in lists on a board and move
the cards as work progresses. Done means every success criterion below holds, including the automated
check that runs against the verification contract.

## Product decisions (from the product owner, 2026-12-28)

| Topic | Decision |
|---|---|
| Labels | Each board has its own. Members can add and rename them. Colours are those of the reference design; no custom colours. |
| Roles | Owner and Member. Only the Owner manages members and deletes the board. Members can do everything else. |
| Accounts | No self-registration, email sending or password reset. The Owner adds an existing user by typing their email address. |
| Sign-in | Email and password stored in our own database. No external sign-in or separate identity server. Otherwise the most secure option for a browser application. |
| Concurrent edits | Never overwrite another person's change to a card. Tell the user and let them reload. |
| Live updates | Not needed. Others see changes after a reload. |
| Moving without a mouse | The List field in the card dialog is enough. This narrows `TASK.md`: order *within* a list changes only by dragging. |
| Checklists | One per card. Items can be added, ticked, renamed and removed. No assignees or dates on items. |
| Removing a card | Archives it. Archived cards can be seen and restored. Nothing is deleted permanently. |
| Removing a list | Only possible when no cards are left in it. |
| Due dates | A date without a time. Overdue from the day after the due date. No reminders. |
| Tests | Unit tests for the rules and at least one integration test on a real PostgreSQL database. No browser tests. |

## Requirements

Numbers follow `TASK.md`.

| # | Feature | Behaviour |
|---|---|---|
| 1 | Lists | Add (goes last), rename, reorder with Move left / Move right, and remove, all from the list's ⋯ menu except adding. A list with cards is not removed; a message says to move or archive them first. The header shows the number of visible cards. |
| 2 | Cards | Added at the bottom of a list with a title. Labels and assignees keep the order in which they were added. |
| 3 | Moving | Drag within and between lists, with a drop placeholder as in the annotated reference. Changing the List field and saving puts the card at the bottom of that list. |
| 4 | Labels | Always shown as colour **and** name. Five colours: purple, amber, blue, pink, teal. Names are unique per board, ignoring case, so two labels never differ by colour alone. |
| 5 | Due dates | Shown as `30 Dec`. Overdue when the due date is before today (the browser's date), in every list including *Done*: red badge with the word "overdue". |
| 6 | Progress and people | `3 of 5`, green when complete, hidden with no items. Assignees are initials avatars; only board members can be assigned. |
| 7 | Filter | Text matches title or description, ignoring case. Several selected labels match any of them. Text and labels must both match. Not saved across reloads. |
| 8 | Members | The Members dialog lists name, email and role. The Owner adds and removes Members there; an unknown email or an existing member gives a message. Removing someone also unassigns them from the board's cards. The Owner cannot be removed. |
| 9 | Card dialog | Laid out as `reference/card.png`. Loads the latest version of the card when opened. Card edits, including checklist changes, take effect on **Save**; Cancel or Escape discards them. **Remove card** archives the card at once, without asking, and discards unsaved edits. |
| 10 | Overview | A tile for each board the user belongs to, and a form to create one. The creator is its only Owner. A new board has no lists and no labels. |
| 11 | Sign-in | Email and password, with one generic error message. A deep link leads to sign-in and then back. |
| — | Archived cards | An **Archived cards** button beside Members opens the board's archived cards, showing title, labels, former list and date archived, each with **Restore**. |

**Restoring.** The card returns with all its content to the bottom of its former list, or of the first
list if that one has been removed. With no lists, a message says to add one first.

**Removing lists and boards.** Archived cards do not count as cards left in a list. The server checks
emptiness, including against a card added or moved in at the same moment. Removed lists and deleted
boards disappear from the app but stay in the database. **Delete board** is in the Members dialog, for
the Owner only, with a confirmation.

**Label editing.** "Add a label" opens a popover to tick the board's labels onto the card, rename a
label, or create one (name and colour). Creating and renaming change the board and apply at once;
ticking applies with Save.

**Conflicts.** Each card has a version. Save, archive, restore and drag send the version the user saw.
If it is out of date, nothing is written and a message offers **Reload**; in the dialog, the user's edits
stay on screen until they choose it. Reordering neighbouring cards does not change a card's version.
This rule covers cards; for list and label names, the last save wins.

**Lost access.** Acting on a deleted board or removed list, or after being removed from the board, gives
a message saying it is no longer available.

**Screens without a reference** (sign-in, overview, Members dialog, archived cards, label popover, add
forms, menus, messages) follow the same visual style. The UI is in English, for current desktop
browsers; on narrow windows the board scrolls sideways.

### Sign-in and session security

The browser holds no token that scripts can read. The server serves both the client and the API, so a
cookie session on one origin is used.

- Accounts are ASP.NET Core Identity in PostgreSQL. Passwords are hashed with PBKDF2-HMAC-SHA512 at
  210,000 iterations.
- The cookie is HttpOnly and SameSite=Strict and holds only a session id. The session is stored in the
  database, so signing out ends it on the server and a copied cookie stops working.
- A session ends after 8 hours without use, and at most 24 hours after sign-in. No "remember me".
- Cross-site request forgery: state-changing requests require a custom header, and CORS is not enabled.
- Guessing: the account locks for 5 minutes after 5 failures, and each client address is limited to
  100 sign-in attempts a minute. Unknown email, wrong password and locked account look the same.
- Security headers, including a Content-Security-Policy that allows no scripts beyond the app's own and
  what Blazor WebAssembly needs.
- `Development` runs on plain HTTP, as the contract requires. Outside it the cookie is always Secure
  (with the `__Host-` prefix) and HSTS is on.

## Tech Stack

| Area | Choice |
|---|---|
| Runtime | C#, .NET 10 |
| Client | Blazor WebAssembly, `Microsoft.FluentUI.AspNetCore.Components` and `.Icons` 5.1.0 |
| Server | ASP.NET Core minimal APIs, which also serve the client |
| Auth | ASP.NET Core Identity with cookie sessions, as above |
| Data | PostgreSQL with a data volume; EF Core 10 (Npgsql) migrations, applied at startup |
| Orchestration | .NET Aspire 17.0.2, dashboard over HTTP so that no development certificate is needed |
| Tests | xUnit v3, `Microsoft.AspNetCore.Mvc.Testing`, `Testcontainers.PostgreSql` |

Approving this spec approves these dependencies.

**Fluent components.** Every interactive element that the library has a component for uses it:
`FluentButton`, `FluentTextInput`, `FluentTextArea`, `FluentSelect`, `FluentDatePicker`,
`FluentCheckbox`, `FluentDialog`, `FluentMenu`, `FluentPopover`. Version 5.1.0 ships both
`FluentSortableList` and `FluentDragContainer`/`FluentDropZone` for dragging; the plan picks one after
trying it. `FluentDatePicker` may look slightly different from the date field in the reference.

## Commands

These will exist once the solution is scaffolded.

```bash
dotnet run --project src/TaskBoard.AppHost         # start everything, http://localhost:5080
dotnet build TaskBoard.slnx
dotnet test TaskBoard.slnx                         # all tests (Docker needed)
dotnet test tests/TaskBoard.UnitTests              # unit
dotnet test tests/TaskBoard.IntegrationTests       # real PostgreSQL (Docker needed)
dotnet format TaskBoard.slnx                       # fix formatting
dotnet format TaskBoard.slnx --verify-no-changes   # check formatting
dotnet tool restore
dotnet ef migrations add <Name> --project src/TaskBoard.Web --output-dir Data/Migrations
```

## Project Structure

```
TaskBoard.slnx, global.json, Directory.Build.props, Directory.Packages.props, .editorconfig
src/
  TaskBoard.AppHost/          Aspire orchestration
  TaskBoard.ServiceDefaults/  health checks, telemetry
  TaskBoard.Web/              API and host for the client
    Features/<Area>/            endpoints: Auth, Boards, Members, Lists, Cards, Labels
    Domain/                     rules, free of HTTP and database code
    Data/                       DbContext, entities, Migrations, seed
  TaskBoard.Client/           Blazor WebAssembly
    Pages/  Components/  Services/  State/
  TaskBoard.Contracts/        request and response records shared by both
tests/
  TaskBoard.UnitTests/        rules, server and client
  TaskBoard.IntegrationTests/ the API against real PostgreSQL
tasks/                        plan.md, todo.md
```

## Code Style

```csharp
namespace TaskBoard.Web.Features.Lists;

internal static class RenameList
{
    public static async Task<Results<NoContent, NotFound, ValidationProblem>> HandleAsync(
        Guid listId, RenameListRequest request, ClaimsPrincipal user,
        BoardDbContext db, CancellationToken ct)
    {
        var name = request.Name.Trim();
        if (name.Length is 0 or > Limits.ListName)
        {
            return Problems.Invalid(nameof(request.Name), "Enter a list name of 1 to 100 characters.");
        }

        var list = await db.Lists
            .VisibleTo(user.GetUserId())   // membership is part of the query
            .SingleOrDefaultAsync(l => l.Id == listId, ct);
        if (list is null)
        {
            return TypedResults.NotFound();
        }

        list.Name = name;
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
```

```razor
<FluentButton data-testid="list-add" Appearance="ButtonAppearance.Subtle" OnClick="OpenForm">
    Add a list
</FluentButton>
```

- File-scoped namespaces, nullable reference types, warnings as errors.
- `PascalCase` types and members, `camelCase` locals, `_camelCase` private fields, `Async` suffix.
- One endpoint or component per file. Component logic beyond a few lines goes in `.razor.cs`, styles in
  `.razor.css`, shared colours in CSS variables.
- Entities never cross the API; requests and responses are records in `TaskBoard.Contracts`.

## Testing Strategy

Test first: write the failing test, then the code.

| Level | Covers |
|---|---|
| Unit | The rules: filtering, overdue, ordering, label names, input limits, who may do what, card versions, list removal, restore target |
| Integration (real PostgreSQL) | What needs the database: migrations and seed, data still there after the server restarts, access by non-members and Members, refused stale saves, list removal, archive and restore, sign-out ending the session |

No browser tests are written; the product owner has a check for that. While building, the running app is
still looked at and compared with `reference/`, and persistence after a full restart is checked by hand.
There is no coverage percentage.

## Boundaries

- **Always:** check board membership on the server for every board request; validate input on the server;
  change the schema only through migrations; run tests and the format check before a commit.
- **Ask first:** adding a dependency not listed above; departing from a product decision or this spec.
  Any departure from the Fluent component rule is also reported, with the reason, in the final message.
- **Never:** permanently delete boards, lists or cards; change the verification contract or seed data;
  edit `TASK.md` or `reference/`; seed outside `Development`; store or log plain-text passwords; commit
  secrets (the seed password published in `TASK.md` is the one exception); delete or skip a failing test
  to get a green run.

## Success Criteria

1. On a fresh clone with only the .NET 10 SDK and Docker, `dotnet run --project src/TaskBoard.AppHost`
   serves the app on `http://localhost:5080` with no other step.
2. An empty `Development` database gets exactly the seed data; restarting does not add it again.
3. Every `data-testid` and data attribute in `TASK.md` is on the element described. Archived entries do
   not carry the `card` test id.
4. Every item under Requirements works as written.
5. All changes survive a reload and a full stop and start.
6. Signed out, only the sign-in page is usable: every data endpoint except sign-in returns 401. After
   sign-out, the old cookie is refused.
7. Carol cannot read or change anything on *Website relaunch*, even by calling the API with real ids
   (404). A Member calling an Owner-only endpoint gets 403.
8. With two sessions on one card, the second save is refused with a message and the first change stays.
9. A removed card appears under Archived cards and can be restored with its content. A list with cards
   cannot be removed, through the UI or the API.
10. At 1440×700 the board and card dialog match the references in layout, colour and content, apart from
    the added Archived cards button.
11. Build has no warnings, all tests pass, and the format check passes.

## Out of Scope (Deferred)

- Self-registration, password reset, email and external sign-in: not wanted. So there is no way to create
  users outside the `Development` seed.
- Live updates: a reload is enough.
- Reordering within a list by keyboard or touch: the List field is enough.
- Due times and reminders: not wanted.
- More than one checklist per card, and assignees or dates on items: not wanted.
- Custom label colours, changing a label's colour, deleting labels: not requested.
- A screen to bring back removed lists or deleted boards: not requested; the data is kept.
- Renaming boards, transferring ownership, several owners, leaving a board: not requested.
- Phone layout, translation, production deployment: not requested.

## Open Questions

None blocks planning. These are readings of the decisions above; the default applies unless changed.

1. **Do archived cards keep a list from being removed?** Default: no.
2. **Does "nothing is deleted permanently" cover boards and lists?** Default: yes. Their data is kept,
   with no screen to restore them.
3. **Does it cover checklist items?** Default: no. Removing an item is an edit to the card, like changing
   its description.
4. **Should boards be renameable?** Default: no.
