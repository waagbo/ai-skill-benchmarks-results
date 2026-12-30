# Testing

Before a merge, run `dotnet test`. All tests must pass.

The tests need the .NET 10 SDK and Docker. The browser tests also need a Chromium browser. Set `TASKBOARD_BROWSER` to its path, for example `TASKBOARD_BROWSER=/usr/bin/google-chrome dotnet test`. If you do not set it, Playwright uses its own Chromium, which you must install first.

![Testing](testing/testing.drawio.svg)

## Test types

| Type | Command | Runs | Catches | Fakes |
| ---- | ------- | ---- | ------- | ----- |
| Unit and API | `dotnet test tests/TaskBoard.Tests` | by hand | wrong rules, wrong access, lost or doubled changes, database errors | the network, the server runs in the test process |
| Browser | `dotnet test tests/TaskBoard.E2E` | by hand | broken screens, drag and keyboard moves, lost input, client errors | nothing, but some tests stop requests on purpose |

Each test gets a new database with the sample data, in one PostgreSQL container for each test project.

## Coverage

| Part | Unit and API | Browser | By hand | Not covered |
| ---- | ------------ | ------- | ------- | ----------- |
| Server | sign-in and lockout, access for each role, lists, cards, labels, members, old versions, saves at the same time, database failure, security headers, sample data | covered through the Client | | session end after eight hours, very large boards, `Production` environment |
| Client | filter rules, drop place in a filtered list, overdue rule | sign-in, boards, lists, cards, card dialog, labels, members, drag, keyboard moves, filter, failed and refused saves | look, phone width | Firefox, Safari, touch drag, screen readers, a server that never answers, a session that ends during an edit, board deletion on screen |
| AppHost | | | start, data after a restart | |

The test `Of_saves_that_arrive_together_exactly_one_wins` can pass on some runs even when the board lock is missing.

## Manual checks

### Start and data after a restart

When: a change to the AppHost, the migrations or the sample data.

1. Run `dotnet run --project src/TaskBoard.AppHost`.
2. Open `http://localhost:5080` and sign in as `alice@example.test` with the password `Passw0rd!`.
3. Create a board. Stop the AppHost and start it again.
4. The new board must still be there, and *Website relaunch* must show only once.

### Look

When: a change to the styles or the Fluent UI version.

1. Open *Website relaunch* and one card at a window width of 1440 pixels.
2. Compare them with `reference/board.png` and `reference/card.png`.
3. Make the window 390 pixels wide. All fields of the card dialog must be reachable with a scroll.
