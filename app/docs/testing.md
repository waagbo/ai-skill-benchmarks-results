# Testing

Run `dotnet test` before a merge, with Docker running. All tests must pass.

![Testing](testing/testing.drawio.svg)

## Test types

| Type | Command | Runs | Catches | Fakes |
| ---- | ------- | ---- | ------- | ----- |
| Unit | `dotnet test --project tests/TaskBoard.UnitTests` | by hand | wrong rules, such as "overdue" or the place of a dropped card | nothing |
| Component | `dotnet test --project tests/TaskBoard.ComponentTests` | by hand | wrong screens: locked forms and dialogs, failures, conflicts, focus, Esc | the server and the browser, and no JavaScript runs |
| Integration | `dotnet test --project tests/TaskBoard.IntegrationTests` | by hand | wrong access, refusals, sessions, database faults | the clock, and a proxy that breaks the database connection |

## Coverage

| Part | Unit | Component | Integration | By hand | Not covered |
| ---- | ---- | --------- | ----------- | ------- | ----------- |
| Client | | sign-in, overview, board, filter, drag, card dialog, members, archive, failures, focus and Esc | | real browser, keyboard, layout, long names | JavaScript of Fluent UI and `app.js`, CSS, Edge, Firefox, time zones |
| Web | | | sign-in, lockout, sessions, headers, forged changes, access, boards, lists, cards, labels, archive, limits, retries, seed | | HTTPS redirect, guesses across many users, large boards, two Web processes |
| Shared | overdue, date format, initials, filter, drop place | | | | |
| Database | | | migration of an empty database, restart, outage, no answer, half-done save, removal marks | outage under the running app | migration from an older schema, connection lost during a commit, backups ([ADR 0001](adr/0001-tech-stack.md)) |
| AppHost | | | | start, restart, new machine | all automated tests |

## Manual checks

### The app in a browser

When: you change the Client, or the version of Fluent UI Blazor.

1. Run `dotnet run --project src/TaskBoard.AppHost`, and open `http://localhost:5080`.
2. Sign in as `alice@example.test` with the password from `TASK.md`, and open "Website relaunch".
3. Drag a card in its list, to a different list and to an empty list. Each card stays there after a reload.
4. Use only the keyboard: open a card, choose a different list with the arrow keys, and save. The card moves and has the focus.
5. Open a card, open the list field and press Esc. Only the list field closes.
6. Make the window 1024 pixels wide. Only the lists scroll sideways.
7. Do steps 3 to 6 again in Edge and in Firefox.

### Focus and long names

When: you change a form, a dialog, `app.js` or the CSS, or the version of Fluent UI Blazor.

Component tests run no JavaScript, so only a real browser shows where the focus is.

1. Open "Website relaunch" as `alice@example.test`. In the developer tools, set the network to offline.
2. Add a card. A message shows, and the focus is in the field. Press Esc. The form closes.
3. Set the network to online. Open "Members", and enter an email address that no user has.
4. The focus is in the field, and "Close" and Esc close the dialog.
5. Use only the keyboard: open a card, rename a checklist item, and press Enter.
6. The field stays closed, and the focus is on the button that renames that item.
7. Move a list with "Move right" in its menu. The focus is on the menu button of that list.
8. Add a list with a name of 100 characters without spaces, and add a card to it.
9. Open a different card, and choose that list. The list field stays inside the dialog.
10. Remove the card in the long list, and open "Archived cards". The text stays inside the dialog.

### Restart and outage

When: you change the AppHost or the code that uses the database.

1. Start the app, open a board and add a card.
2. Stop the PostgreSQL container with `docker stop`, and add a second card. A message shows with "Try again", and the text stays.
3. Start the container, and press "Try again". The second card shows one time.
4. Stop the app and start it again. Both cards are there.

### A new machine

When: you change the AppHost, the launch settings or a package.

1. Use a machine without a trusted HTTPS development certificate and without the volume `taskboard-postgres-data`.
2. Start the app. It starts without a question about a certificate.
3. Sign in as `alice@example.test`. "Website relaunch" shows four lists and eight cards.
