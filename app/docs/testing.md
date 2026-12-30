# Testing

Before a merge, run `dotnet test --solution TaskBoard.slnx`, and all tests must pass. The command needs the .NET 10 SDK and Docker. Nothing runs the tests automatically.

![Testing](testing/testing.drawio.svg)

## Test types

| Type | Command | Runs | Catches | Fakes |
| ---- | ------- | ---- | ------- | ----- |
| Unit | `dotnet test --project tests/TaskBoard.UnitTests` | By hand, before a merge | Mistakes in the rules for filter, dates, drop and order | Nothing |
| API integration | `dotnet test --project tests/TaskBoard.IntegrationTests` | By hand, before a merge | Access holes, wrong stored data, conflicts between two changes | The Server runs in memory, without AppHost or browser |
| End to end | `dotnet test --project tests/TaskBoard.E2ETests` | By hand, before a merge | Faults between Client, Server and AppHost, missing `data-testid` attributes, browser behaviour | Nothing, but it uses an empty database and a free port |

On the first run, the end-to-end tests tell Playwright to download Chromium. To use a Chromium that is on the machine, set `TASKBOARD_CHROMIUM` to its path.

## Coverage

| Part | Unit | API integration | End to end | By hand | Not covered |
| ---- | ---- | --------------- | ---------- | ------- | ----------- |
| Client | Filter, due dates, drop place, initials, double press | | Sign-in, sign-out, board, filter, lists, cards, mouse drag, keyboard moves, card dialog, members | Look, drag picture, touch drag | Session that ends while the page is open, Server that does not answer, phone layout, screen readers, two people at once, browsers other than Chromium |
| Server | | Sign-in, lockout, cookie, access on each route, ids from another board, request header, limits, moves, conflicts, members, seed data | The same paths through the Client | | Session that ends after 12 hours, lockout that ends after 5 minutes, security headers |
| Contracts | Reorder rules | Field limits | | | |
| Database | | Migration of an empty database, data after a Server restart, two changes at once | Start in a container | Data after an application restart | Migration of a database with data, Database that stops during a request |
| AppHost | | | Start of all parts | First start, restart, stop | |
| Aspire dashboard | | | | | That logs and traces arrive |

## Manual checks

### The look against the reference

When: a change to the board page, the card dialog or the styles.

1. Start the application with an empty data volume.
2. Set the browser window to 1440 x 700 pixels.
3. Sign in as `alice@example.test` and open *Website relaunch*.
4. The board must match `reference/board.png` in layout and colours. The dates differ, because they count from the day of the seed.
5. Open "Design the pricing page". The dialog must match `reference/card.png`.

### Drag with a mouse and with a finger

When: a change to the board page, the card component or the styles, or a new Fluent UI version.

1. Drag a card to another list with the mouse.
2. A tilted copy of the card with a blue border must follow the pointer.
3. A dashed box must stay where the card was, and a blue bar must show where it goes.
4. In the developer tools of the browser, turn on the emulation of a touch device.
5. Press and hold a card, then drag it to another list.
6. The card must move, and the card dialog must not open.

### First start and restart

When: a change to the AppHost, a package version or the .NET SDK.

1. On a machine without the Aspire CLI, run `dotnet run --project src/TaskBoard.AppHost`.
2. Open <http://localhost:5080>. The sign-in page must show.
3. Sign in and add a list to a board.
4. Press Ctrl+C. `docker ps` must show no PostgreSQL container of the application.
5. Start the application again. The list must be there.
