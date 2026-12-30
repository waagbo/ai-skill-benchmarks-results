# Testing

Before a merge, run `dotnet test`. All tests must pass. The integration tests need Docker.

![Testing](testing/testing.drawio.svg)

## Test types

| Type | Command | Runs | Catches | Fakes |
| ---- | ------- | ---- | ------- | ----- |
| Unit | `dotnet test --project tests/TaskBoard.UnitTests` | before a merge, by hand | mistakes in rules that the client and the server share | nothing |
| Component | `dotnet test --project tests/TaskBoard.ComponentTests` | before a merge, by hand | what a screen shows, sends and keeps, also when a request is slow or fails | the server, the browser, Fluent web components, JavaScript, the clock |
| Integration | `dotnet test --project tests/TaskBoard.IntegrationTests` | before a merge, by hand | mistakes in the API, access, database and AppHost | the clock in session tests, the password hasher in one sign-in test, which counts its work |

## Coverage

| Part | Unit | Component | Integration | By hand | Not covered |
| ---- | ---- | --------- | ----------- | ------- | ----------- |
| Client | | sign-in, overview, board, filter, drag, card dialog, list menu, members, archive, delete, typed input, keyboard focus, Escape during a save, a deleted board, a sign-in in another tab, a request with no answer | | look, keyboard, drag, fields that clear, focus and Escape | Firefox, Edge, focus after a card, member or checklist item goes away |
| Auth | | sign-in screen, end of a session | sign-in, lockout, guesses at the same time, one password check for each refusal, session limits, removal of sessions that are over, sign-out, cookie, anti-forgery token, HTTPS outside Development | | the measured time of a refused sign-in |
| Boards | | | access to each endpoint, lists, cards, drag, a drop that changes nothing, archive, labels, members, a member who comes back, delete, limits, text that the database cannot hold, a save or drag after another change, cards added at the same time | | other changes at the same moment, a change whose answer gets lost |
| Shared | filter, overdue, drop place, the text limit of each field, initials | | | | |
| Database | | | seed data, only Development migrates and seeds, database gone or silent, a change that fails in the middle | data after a restart | a migration on a database with data |
| AppHost | | | starts the database and a web server that signs a user in | start with one command on port 5080 | the data volume |

## Manual checks

### Look and browsers

When: a screen or a style changes, and before a release.

1. Run `dotnet run --project src/TaskBoard.AppHost`. The app must answer on `http://localhost:5080`.
2. Sign in as `alice@example.test` with the password `Passw0rd!`, and open "Website relaunch".
3. Open "Design the pricing page".
4. The board and the dialog must show the layout and information of the screenshots in `reference/`.
5. The description field must be as wide as the title field.
6. Make the window 1440 pixels wide. The label filters must be on the same line as the board name.
7. Make the window 1024 pixels wide. The page and the dialog must not scroll sideways.
8. Do steps 2 to 7 in Chrome, Edge and Firefox.

### Drag and drop

When: the drag code or the Fluent UI version changes.

1. Drag a card onto another card in the same list.
2. Drag a card into another list, and drag a card into an empty list.
3. During each drag, a dashed marker must show where the card will land.
4. Reload the page. The cards must be where you dropped them.
5. Do steps 1 to 4 in Chrome, Edge and Firefox.

### Fields that clear

When: a form or the Fluent UI version changes.

1. Open a card, select "Add an item", and add two items with Enter.
2. Add two labels, one after the other.
3. Add a user in "Members".
4. After each add, the field must be empty.
5. Save the card and open it again. The item texts must be the typed texts.

### Focus and Escape

When: a form, a dialog or the Fluent UI version changes. The component tests fake the parts of the browser that do this.

1. Open a card, and change the title.
2. In the developer tools of the browser, set the network to a slow profile.
3. Select "Save", and press Escape two times while the card saves. The dialog must stay open until the answer.
4. Set the network to offline.
5. Select "Add a card", type a title, and press Enter. The field must keep the title and the focus.
6. Set the network back to online, and select "Cancel".
7. Sign out, and sign in with a wrong password. The email field must have the focus.

### Keyboard

When: a screen changes.

1. Go to a card with Tab and press Enter. The card must open.
2. Go to "List" with Tab. Press Down, press Down again, and press Enter.
3. Go to "Save" and press Enter. The card must be at the bottom of the next list.
4. Open a list menu with Enter, and rename the list.
5. Open a card, type in the title, and press Escape. The dialog must close without a save.

### Data after a restart

When: the AppHost or the database setup changes.

1. Add a card. Stop the AppHost and start it again.
2. The card must still be there.
