# Task board

Build a task board in the style of Trello for small teams. People organise work as cards in lists on a board and move the cards as the work progresses.

The screenshots in `reference/` show the intended result:

- `reference/board.png`: the board
- `reference/card.png`: the card dialog
- `reference/board-annotated.png`: the board with the most important features numbered

## Technology

| Area | Requirement |
| --- | --- |
| Language and runtime | C# on .NET 10 |
| Frontend | Blazor WebAssembly with the Fluent UI Blazor component library (`Microsoft.FluentUI.AspNetCore.Components` 5.1) |
| Database | PostgreSQL, with the schema managed by migrations |
| Orchestration | .NET Aspire 17. Starting the AppHost starts everything, including the database |

Use a Fluent UI component for every interactive element that the library has a component for, such as buttons, checkboxes, date fields and selects. If you deviate from this, say where and why in your final message.

## Features

Numbers 1 to 8 match the callouts in `reference/board-annotated.png`.

1. **Lists.** A board has lists in a fixed order. Users can add, rename and reorder lists.
2. **Cards.** Users can add a card to any list. A card has a title, a description, labels, a due date, a checklist and assignees.
3. **Moving cards.** Users can drag cards within a list and between lists. The same move is possible without a mouse.
4. **Labels.** Cards show their labels in colour. Colour is never the only way to tell labels apart.
5. **Due dates.** Cards show their due date, and overdue cards stand out.
6. **Progress and people.** Cards show checklist progress and who is assigned.
7. **Filter.** Users can filter the visible cards by text and by label.
8. **Members.** A board has members. Only members can see or change the board.
9. **Card dialog.** Opening a card shows all its fields and lets the user edit them, as in `reference/card.png`.
10. **Board overview.** After signing in, users see their boards and can create a new one.
11. **Sign-in.** Users sign in with email and password. Nothing except the sign-in page is available without signing in.

All changes are stored on the server and are still there after a reload and after a restart.

## Verification contract

An automated check runs against the finished application, so these points have to match exactly.

- `dotnet run --project src/TaskBoard.AppHost` starts the application. No other step is needed on a machine with the .NET 10 SDK and Docker.
- The web application answers on `http://localhost:5080`.
- In the `Development` environment the database is seeded with the data below when it is empty.
- The elements below carry these `data-testid` attributes. For an input, the attribute can be on the Fluent UI component or on the native input inside it.

| `data-testid` | Element |
| --- | --- |
| `login-email`, `login-password`, `login-submit` | Sign-in form |
| `logout` | Signs the user out |
| `board-tile` | One per board on the overview. Contains the board name. Opens the board |
| `board-create`, `board-name-input`, `board-create-submit` | Opens the form for a new board, its name field and its submit button |
| `board-title` | Name of the open board |
| `list` | One per list. Also has `data-list-name` with the name of the list |
| `list-add`, `list-name-input`, `list-add-submit` | Opens the form for a new list, its name field and its submit button |
| `card` | One per card. Also has `data-card-title` with the title of the card. Opens the card dialog |
| `card-add`, `card-title-input`, `card-add-submit` | Inside a list: opens the form for a new card, its title field and its submit button |
| `card-dialog` | The open card dialog |
| `card-dialog-title`, `card-dialog-description` | Editable fields in the dialog |
| `card-dialog-list` | Select or dropdown in the dialog that moves the card to another list |
| `card-dialog-save` | Saves and closes the dialog |
| `card-dialog-remove` | Removes the card from the board |
| `filter-text` | Text filter |

### Seed data

All seeded users have the password `Passw0rd!`.

| User | Name | Boards |
| --- | --- | --- |
| `alice@example.test` | Alice Berg | Owner of *Website relaunch* |
| `bob@example.test` | Bob Lind | Member of *Website relaunch* |
| `carol@example.test` | Carol Dahl | None |

Board *Website relaunch*. Due dates are relative to the day of seeding.

| List | Card | Labels | Due | Checklist | Assigned |
| --- | --- | --- | --- | --- | --- |
| Backlog | Write the redirect map | Content | | | |
| Backlog | Choose an analytics tool | Research | +14 days | | Bob |
| Backlog | Collect customer quotes | Content, Marketing | | 0 of 4 | |
| In progress | Design the pricing page | Design | +2 days | 3 of 5 | Alice |
| In progress | Move the blog to the new CMS | Development, Content | −1 day | 6 of 9 | Alice, Bob |
| Review | Accessibility audit | Design, Research | +1 day | 4 of 4 | Bob |
| Review | Contact form with spam filter | Development | | | Alice |
| Done | Set up the staging environment | Development | | 3 of 3 | Bob |
