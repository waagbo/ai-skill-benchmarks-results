# Testing

Run `dotnet test` before a merge. All tests must pass. Docker must run, and no CI pipeline runs the tests.

![Testing](testing/testing.drawio.svg)

## Test types

| Type | Command | Runs | Catches | Fakes |
| ---- | ------- | ---- | ------- | ----- |
| Client | `dotnet test tests/TaskBoard.Client.Tests` | by hand | wrong rules, screen states, locks and requests | the server, the clock, the browser (bUnit) |
| Server | `dotnet test tests/TaskBoard.Server.Tests` | by hand | wrong access, checks, stored data, concurrent changes, database faults | the clock |
| AppHost model | `dotnet test tests/TaskBoard.AppHost.Tests` | by hand | a wrong database version, volume or port | nothing is started |

## Coverage

| Part | Client | Server | AppHost model | By hand | Not covered |
| ---- | ------ | ------ | ------------- | ------- | ----------- |
| Client | sign-in guard, screen states, filter, forms, drags and drags that fail together, card dialog, unreadable dates, members, archive, the request to move the focus back | | | layout, drag and drop, menus, where the focus goes, Escape | no automated test runs `board.js`, Sortable.js or a real browser. An open form goes away with its list if a different user removes the list and the board loads again |
| Server | | sign-in, lockout, equal cost of refusals, sessions, antiforgery, headers, access, limits, stale saves and drags | | | HTTPS redirect, a limit on the number of requests. A second try to add a thing, after a lost answer, adds it two times |
| Shared | overdue, initials, filter | limits | | | |
| Database | | seed, start without it, outage, page reload during an outage, drop or silence during a save, race between two changes | version and volume | data after a restart | an upgrade from an older schema, a full disk |
| AppHost | | | database version, volume, port, wait for the database | start on a clean machine | |

The lockout test uses a lock of 3 seconds, because Identity reads the real clock. A different test makes sure that the setting is 5 minutes.

## Manual checks

Do these checks in Chrome, Edge and Firefox. Start the application with `dotnet run --project src/TaskBoard.AppHost`.

### Start and restart

When: you change the AppHost, the data model or a migration.

1. Sign in as `alice@example.test` with the password `Passw0rd!`, and open *Website relaunch*.
2. Add a card to Backlog, and reload the page. The card must be there.
3. Stop the AppHost, start it again and reload. The card must be there.

### Screens

When: you change markup, styles or the Fluent UI version.

1. In a window of 1440 × 700, compare the board and a card with the images in `reference/`.
2. Look at *Move the blog to the new CMS*. The date, the checklist and the two people must be on one row.
3. Make the window 1024 pixels wide. The lists must scroll sideways, and the page must not.

### Drag and drop, menus and keyboard

When: you change a list, a card, a dialog, `board.js` or the Fluent UI version.

1. Drag a card inside a list, to a different list and into an empty list. A placeholder must show the place.
2. Reload the page. Each card must be where you dropped it.
3. Move a list left, then open its menu again. The menu must open.
4. Move through the board with Tab. Each card must be one stop, and Enter must open it.
5. In the card dialog, open "List" with Space and press Escape. Only the dropdown must close.
6. In the card dialog, open the calendar of "Due date" and press Escape. Only the calendar must close.
7. Set the network to "Slow" in the developer tools, save a card and press Escape. The dialog must stay open.
8. With the keyboard only, add a card. The focus must be on "Add a card" of the same list.
9. Move a list left from its menu. The focus must be on the menu button of that list.
10. Open "Members" and close it with "Close". The focus must be on "Members".
