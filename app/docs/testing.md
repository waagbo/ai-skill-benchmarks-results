# Testing

Run `dotnet test` before a merge, and all tests must pass. Docker must run, and there is no CI pipeline.

![Testing](testing/testing.drawio.svg)

The first end-to-end run downloads Chromium. To use an installed Chromium, set `TASKBOARD_E2E_CHROMIUM` to its path. To test a running application, set `TASKBOARD_E2E_URL`, for example to `http://localhost:5080`. The application must run in Development, and the tests add boards to its database.

## Test types

| Type | Command | Runs | Catches | Fakes |
| ---- | ------- | ---- | ------- | ----- |
| Unit | `dotnet test --project tests/TaskBoard.UnitTests` | by hand | wrong rules for order, filter, dates and text | nothing |
| Integration | `dotnet test --project tests/TaskBoard.IntegrationTests` | by hand | gaps in access, wrong stored data, wrong answers from the API | the network: the test calls the server in memory |
| End-to-end | `dotnet test --project tests/TaskBoard.E2ETests` | by hand | screens that do not work in a browser | nothing, but some tests delay or refuse a request on purpose |

## Coverage

| Part | Unit | Integration | End-to-end | By hand | Not covered |
| ---- | ---- | ----------- | ---------- | ------- | ----------- |
| TaskBoard.Shared | order after a drop, filter, overdue, date text, initials, return address | | | | |
| TaskBoard.Server | | sign-in, sign-out of a copied cookie, lockout, rate limits, CSRF header, security headers, access for each route, lists, cards, labels, members, limits, concurrent moves, seed data, restart, behaviour outside Development | | | database that stops, upgrade from an older schema, two changes at the same time other than card moves and saves |
| TaskBoard.Client | | | sign-in, session end, new board, card dialog, edit conflict, filter, drag with mouse and touch, keyboard moves, list menu, members, delete board, slow and failed saves, script errors | look | server that cannot be reached, browsers other than Chromium, a real touch device, screen readers, narrow screens |
| TaskBoard.AppHost | | | | start, data after restart | all automated tests |
| TaskBoard.ServiceDefaults | | | | | telemetry, health checks |

## Manual checks

### One command starts the application and keeps the data

When: a change to `TaskBoard.AppHost`, a migration or a package version.

1. Run `dotnet run --project src/TaskBoard.AppHost`.
2. Open `http://localhost:5080` and sign in as `alice@example.test` with `Passw0rd!`. The board "Website relaunch" must show.
3. Add a card, stop the application with Ctrl+C, and start it again.
4. The card must still be there.

### The screens look like the reference

When: a change to a screen, to `app.css` or to the Fluent UI version.

1. Start the application and set the browser window to 1440 by 700.
2. Compare the board with `reference/board.png`. Lists, cards and colours must match. Dates differ, because they follow the current day.
3. Open "Design the pricing page" and compare it with `reference/card.png`. The dialog must show "Save" without a scroll.
