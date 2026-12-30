# Testing

Before a merge, run `dotnet test`. All tests must pass. Docker must run, and port 5080 must be free.

![Testing](testing/testing.drawio.svg)

## Test types

| Type | Command | Runs | Catches | Fakes |
| ---- | ------- | ---- | ------- | ----- |
| Unit | `dotnet test --project tests/TaskBoard.Client.Tests` | by hand | wrong filter, date and move rules in the client | nothing |
| Server integration | `dotnet test --project tests/TaskBoard.Server.Tests` | by hand | access holes, lost or damaged data, wrong seed data | the network, the server runs in the test process |
| Browser | `dotnet test --project tests/TaskBoard.E2E.Tests` | by hand | broken pages, Fluent components and drag and drop, a failed start | nothing, but the database starts empty and is deleted |

The browser tests download their own Chromium. If the machine cannot do that, set `TASKBOARD_E2E_BROWSER` to the path of a Chrome or Chromium.

## Coverage

| Part | Unit | Server integration | Browser | By hand | Not covered |
| ---- | ---- | ------------------ | ------- | ------- | ----------- |
| Web client | filter, overdue and date text, drop and step targets, return path after sign-in | | sign-in and sign-out, boards, lists, cards, card dialog, filter, drag and drop, keyboard moves, members, archive, board deletion, typing with Enter, a late save, a failed sign-out | look against the reference | touch drag, Firefox, Safari, screen readers, small screens, a slow or lost network, two users on one board at the same time |
| Server | | sign-in, lockout, sign-ins at the same time, anti-forgery header, `401` and `404` on every endpoint, owner rights, ids of other boards, moves at the same time, moves onto a card that moved, old card versions, a removed assignee, input limits | session that ends | | very large boards, a lost database connection |
| Database | | migrations on an empty database, seed data, removed items stay | | | a migration from an older schema |
| AppHost | | | start on port 5080 | data after a restart | |

## Manual checks

### Data after a restart

When: you change the AppHost, the database or a migration.

1. Run `dotnet run --project src/TaskBoard.AppHost`.
2. Sign in as `alice@example.test` with the password `Passw0rd!`, and create a board.
3. Stop the AppHost with Ctrl+C, and run the command again.
4. Sign in. The board must be on the overview.

### Look against the reference

When: you change styles or the layout of the board or the card dialog.

1. Start the application, and set the browser window to 1440 by 700.
2. Open *Website relaunch* and compare it with `reference/board.png`.
3. Open *Design the pricing page* and compare it with `reference/card.png`.
4. Colours, sizes and positions must match. The buttons **Archived cards** and **…** are not in the reference.
