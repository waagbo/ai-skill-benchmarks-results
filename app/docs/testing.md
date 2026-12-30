# Testing

Before a merge, run `dotnet test`. All tests must pass. The integration tests need Docker.

![Testing](testing/testing.drawio.svg)

## Test types

| Type | Command | Runs | Catches | Fakes |
| ---- | ------- | ---- | ------- | ----- |
| Unit | `dotnet test --project tests/TaskBoard.UnitTests` | before a merge, by hand | mistakes in rules that the client and the server share | nothing |
| Component | `dotnet test --project tests/TaskBoard.ComponentTests` | before a merge, by hand | what a screen shows, sends and keeps, also when a request is slow or fails or others change the board | the server, the browser, Fluent web components, JavaScript, the clock |
| Integration | `dotnet test --project tests/TaskBoard.IntegrationTests` | before a merge, by hand | mistakes in the API, access, database and AppHost | the clock in session and comment tests, the password hasher in one sign-in test, which counts its work |

## Coverage

| Part | Unit | Component | Integration | By hand | Not covered |
| ---- | ---- | --------- | ----------- | ------- | ----------- |
| Client | | sign-in, overview, board, filter, drag, card dialog, list menu, members, roles, comments, viewer screens, archive, delete, typed input, keyboard focus, Escape during a save, a deleted board, a sign-in in another tab, a request with no answer, updates from others, names that others change under an open form, a card that is held while others change the board, Enter in the fields of a new viewer, a server that cannot be reached | | look, keyboard, drag, fields that clear, focus and Escape, two people on one board | Firefox, Edge, `page.js` in automated tests, a tab that the browser slowed down, focus after a card, member or checklist item goes away |
| Auth | | sign-in screen, end of a session, renewal on typing and clicking | sign-in, lockout, guesses at the same time, one password check for each refusal, session limits, requests that do not renew, a request for a different user, removal of sessions that are over, sign-out, cookie, anti-forgery token, HTTPS outside Development | | the measured time of a refused sign-in |
| Boards | | | access to each endpoint, roles, each change by a viewer, a role change while a change waits, lists, cards, drag, a drop that changes nothing, archive, labels, members, a member who comes back, comments, the revision, delete, limits, text that the database cannot hold, a save or drag after another change, cards added at the same time | | other changes at the same moment, a change whose answer gets lost |
| Shared | filter, overdue, drop place, the text limit of each field, initials | | | | |
| Database | | | seed data, upgrade of a database with data, Dave in an existing database, only Development migrates and seeds, servers that start at once, database gone or silent, a change that fails in the middle | data after a restart | an upgrade of a large database |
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
6. In a card, go to "New comment" with Tab, type, go to "Post comment" and press Enter. The comment must show.
7. Delete that comment with Tab and Enter. The app must ask first.

### Data after a restart

When: the AppHost or the database setup changes.

1. Add a card. Stop the AppHost and start it again.
2. The card must still be there.

### Two people on one board

When: the update code, `page.js` or the Fluent UI version changes. The component tests fake the browser.

1. Sign in as `alice@example.test` in one browser, and as `bob@example.test` in a second one. Open "Website relaunch" in both.
2. As Bob, select "Add a card" in "In progress", and type half a title.
3. As Alice, move "In progress" to the left. Within 5 seconds, Bob's list must move. The field must keep the text and the cursor.
4. As Bob, open "Design the pricing page", and type in the title and then delete what you typed.
5. As Alice, change the title, the list and one checklist item of that card, and save. Bob's open card must show all three.
6. As Bob, open the menu of a list. As Alice, move that list. Bob's menu must stay open.
7. As Bob, start to drag a card and hold it. As Alice, add a card. Within 5 seconds, the card must show on Bob's board. Bob's drag must go on, and the drop must work.
8. As Bob, drag a card and hold it. As Alice, move that card to another list. Within 5 seconds, it must move on Bob's board. Drop it on a card. The app must refuse the drop with a message, and the card must stay where Alice put it. Repeat, and let go outside the lists. No dashed marker must stay.
9. As Bob, select "Rename list" in the menu of a list. As Alice, rename that list. Bob's field must show the new name, all selected. Type a name. The field must show only that name. Cancel.
10. As Bob, open a card, and click at the end of the title. As Alice, add words to that title, and save. Bob's cursor must be at the end.
11. As Bob, select "Add a label" in that card, and then the pencil of a label. As Alice, rename that label. Bob's field must show the new name.
12. As Alice, make Bob a viewer. Bob's buttons to change the board must go away within 5 seconds.
13. Stop the AppHost. Each open board must say that it can be out of date. Start it again, and the message must go away.

