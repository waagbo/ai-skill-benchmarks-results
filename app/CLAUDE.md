# Task board

`TASK.md` is the specification. Its verification contract has to match exactly. The product owner answers below add to it.

## How we work

The product owner builds this in five steps, each in a fresh session. Do the current step only.

1. Project setup: done
2. Data layer: done
3. Backend: done
4. Frontend: done
5. Review and documentation: done

The product owner is available for questions. Record each answer under "Product owner answers", so that later sessions have it.

## Projects (`src/`)

| Project | Holds |
| --- | --- |
| `TaskBoard.AppHost` | Aspire orchestration: PostgreSQL and the server |
| `TaskBoard.Server` | API. Also serves the client, so there is one origin (port 5080, set in its `launchSettings.json`). Migrates the database at startup, and seeds it in `Development` |
| `TaskBoard.Client` | Blazor WebAssembly UI with Fluent UI |
| `TaskBoard.Shared` | Contracts used by both server and client, including roles, label colours and field length limits |
| `TaskBoard.Data` | EF Core model, migrations and seed data |
| `TaskBoard.ServiceDefaults` | Aspire template code |

A change comes with its tests. How the system is tested: `docs/testing.md`. Its parts, and who may do what: `docs/architecture.md`.

## Data rules

The database enforces little of this, so the code that reads and writes has to:

- What users make is kept. Removing it means setting `Board.DeletedAt`, `Card.ArchivedAt`, `ChecklistItem.RemovedAt` or `BoardMember.RemovedAt`. Only the link rows `CardLabel` and `CardAssignee` are deleted, when a label or person is taken off a card.
- There are no query filters, so each query leaves out those rows itself. Access to a board takes a membership without `RemovedAt`, on a board without `DeletedAt`.
- A removed member's `CardAssignee` rows stay, hidden. Saving a card's assignees leaves them in place.
- Adding a removed member again clears `RemovedAt` on the existing row.
- Order by `Position`. Positions can repeat and have gaps.
- `Card.Version` goes up with each change to what the card dialog shows, so that an older dialog cannot save over it. A new order within a list does not count.
- Timestamps are UTC: Npgsql rejects a `DateTimeOffset` with another offset.

## API

Endpoints are in `src/TaskBoard.Server/Endpoints/`, requests and responses in `TaskBoard.Shared/*Contracts.cs`.

- An endpoint about one board goes in the `board` group of `BoardEndpoints`, which lets members in only.
- The sign-in cookie travels by itself, as there is one origin. 401: not signed in. 404 on a board: no access. 409: show the `detail` of the problem details and let the user reload.
- The card dialog saves all its fields, the list and the checklist included, with one `PUT` that carries the `Version` it loaded. A new label is created at once, by its own `POST`.
- The client filters the cards. The board response has each card's title and description.
- What the screenshots do not show is in the client here: archived cards and board deletion in the board actions menu, members in the Members dialog, new and renamed labels in the card dialog.

## Things that will surprise you

- Aspire 17 and Fluent UI 5.1 may be newer than your training data. Check APIs against the `README.md` and `lib/**/*.xml` in `~/.nuget/packages/<id>/<version>/`.
- Aspire 17 adds projects by path (`AddDotnetProject`). The AppHost has no `Aspire.AppHost.Sdk` and no project references, and `dotnet run` hands over to the Aspire CLI, fetched through `dnx`.
- Every unmatched path returns the client's `index.html`, except under `/api`.
- Aspire turns on EF's retries in the server, so an explicit transaction there throws unless it runs in `Database.CreateExecutionStrategy()`. One `SaveChanges` is a transaction already.
- To stop an AppHost that you started in the background, send `SIGTERM` to its process group. Background jobs ignore `SIGINT`.
- The database password is in `~/.aspire/secrets` and the data is in a Docker volume. If PostgreSQL rejects the password, the two are out of step: remove the volume.
- To add a migration: `dotnet tool restore`, then `dotnet ef migrations add <Name> --project src/TaskBoard.Data`. It needs no database.
- `IX_Labels_BoardId_LowerName` is raw SQL in a migration, so the EF model does not know it.
- Keep `IdentityOptions.Stores.SchemaVersion` at its default when you register Identity. Another version changes the EF model, and the server then fails at startup with `PendingModelChangesWarning`. `User.UserName` is the email address.
- Fluent UI in the client:
  - A parameter that a component does not have still compiles. It ends up as an HTML attribute and does nothing.
  - `FluentSortableList` loads its script from a public CDN, so drag and drop uses `FluentDragContainer`.
  - Message boxes read their text as HTML. Keep text that users typed out of them.
  - Most components give their role through `ElementInternals`, which Playwright's `GetByRole` does not see. The browser tests find them by element or label. `ToBeDisabledAsync` does not see a disabled button either: assert the `disabled` attribute.
  - Name a text box with `AriaLabel`. `aria-label` stays on the outer element, and the box inside has no name.
  - `FocusAsync` on a `FluentButton` crashes the app if the button has no `Id`, or is no longer on the page. After an `await`, focus from `OnAfterRenderAsync`.
  - A text input of type date erases a date that is typed in part, unless `keepPartialDates` in `dialog.js` holds back its events.

## Product owner answers

Asked in step 2. Quoted text is the product owner's.

- **Labels:** "Each board has its own labels, and members can add and rename them. Offer the colours from the reference design. No custom colours."
- **Roles:** "Two roles. The owner manages the members and can delete the board. Members can do everything else."
- **Users:** "No self-registration for now. The owner adds a member by typing the email address of someone who already has a user. No email sending and no password reset."
- **Removing cards:** "Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently."
- **Checklists:** "One checklist per card. Items can be added, ticked, renamed and removed. No assignees or dates on items."
- **Assignments of a removed member** (no preference, so the recommendation applies): kept but hidden, and shown again if the owner adds the member again.
- **Labels of a new board** (no preference, so the recommendation applies): the five of the design, from `Label.CreateDefaults()`.

Asked in step 3.

- **Restoring deleted boards and removed checklist items:** "Not part of this version. Please build only what is in TASK.md." The same answer repeats that archived cards can be seen and restored.
- **Two people save the same card:** "If someone else changed the card in the meantime, do not overwrite their change. Tell the user and let them reload."
- **Lists of a new board** (no preference, so the recommendation applies): none.
- **Filter:** "Text searches title and description. With several labels selected, show cards that have any of them. The filter does not need to be saved."

Asked in step 4.

- **Moving cards without a mouse:** "The list field in the card dialog is enough for moving a card without a mouse." The product owner was told what follows: the List field puts a card at the end of the other list, and a keyboard user cannot change the order within a list, although TASK.md says "the same move".
- **Reordering lists** (no preference, so the recommendation applies): Move left and Move right in the menu of the list. No dragging of lists.
- **Unsaved changes in the card dialog** (no preference, so the recommendation applies): ask before discarding them.
