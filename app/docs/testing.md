# Testing

Before a merge, run `dotnet test`. All tests must pass. The tests need the .NET 10 SDK and Docker. No CI service runs them.

![Testing](testing/testing.drawio.svg)

## Test types

| Type | Command | Runs | Catches | Fakes |
| ---- | ------- | ---- | ------- | ----- |
| Unit | `dotnet test --project tests/TaskBoard.Tests --filter-class TaskBoard.Tests.RuleTests` | by hand | wrong rules | nothing |
| Integration | `dotnet test --project tests/TaskBoard.Tests --filter-class TaskBoard.Tests.ApiTests` | by hand | wrong access, saves, order and seed data | the web server runs in the test process, PostgreSQL is real |

The repository has no browser tests. The product owner has a separate automated check for the finished application.

## Coverage

| Part | Unit | Integration | By hand | Not covered |
| ---- | ---- | ----------- | ------- | ----------- |
| Client | | | screens, drag, keyboard, dialogs, sign-out | Firefox, Safari, screen readers, a real touch device, sign-in that ends while a dialog is open |
| Api | | access, roles, lockout, headers, moves, save conflicts, restore, labels, lists, invalid input | | Database that stops or does not answer, high load |
| Shared | overdue, text and label filter, initials | | | |
| AppHost | | | start, data after a restart | |
| Database | | migrations, seed data, data after an Api restart, two saves at the same time | | an upgrade of a database with data |

## Manual checks

### Start and restart

When: a change to AppHost, a migration or the seed data.

1. Run `dotnet run --project src/TaskBoard.AppHost` and open `http://localhost:5080`.
2. Sign in as `alice@example.test` with `Passw0rd!`. The board *Website relaunch* must show eight cards in four lists.
3. Add a card. Stop the AppHost and start it again. The card must still be there.

### Screens

When: a change to the Client.

1. Compare the board and the card dialog with the images in `reference/`.
2. Drag a card inside its list, then to a different list. Each card must stay where you dropped it after a reload.
3. Use only the keyboard. Open the move menu of a card and move the card. The menu must open again after the move.
4. Move a list left with its menu. Open the menu again. It must open.
5. Change a card title in the dialog and press Escape. The dialog must ask before it discards the change.
6. Open one card in two tabs. Save in the first tab, then in the second. The second tab must show a warning and keep its text.
7. Remove a card and select **Undo**. The card must come back to its place.
8. Filter by text and by a label. Only the cards that match must show.
9. As the owner, add `carol@example.test` on the Members screen, then remove that member.
10. Sign out. Open the address of the board. The sign-in page must show.
