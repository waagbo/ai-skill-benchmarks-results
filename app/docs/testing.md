# Testing

Before a merge, run `dotnet test`. All tests must pass. Docker must run, and no CI service runs the tests.

![Testing](testing/testing.drawio.svg)

## Test types

| Type | Command | Runs | Catches | Fakes |
| ---- | ------- | ---- | ------- | ----- |
| Unit | `dotnet test tests/TaskBoard.UnitTests` | by hand | mistakes in the rules of Shared | nothing |
| Integration | `dotnet test tests/TaskBoard.IntegrationTests` | by hand | access, data, concurrency and database faults through the HTTP API | the network, because the Server runs in the test process |

## Coverage

| Part | Unit | Integration | By hand | Not covered |
| ---- | ---- | ----------- | ------- | ----------- |
| Shared | overdue, checklist progress, filter, initials, text limits, card order | | | |
| Server | | sign-in, access, members, lists, cards, labels, archive, seed, database that does not answer | | a connection that drops during a commit, a lost response |
| Browser app | | | screens, drag and drop, keyboard, dialogs, phone width | no automated test in this repository. The product owner has a separate check. |
| AppHost | | | start with one command, data after a restart | |

## Manual checks

Start the application with `dotnet run --project src/TaskBoard.AppHost`. Open `http://localhost:5080` and sign in as `alice@example.test` with `Passw0rd!`.

### Board and cards

When: a change to the Browser app.

1. Open *Website relaunch*. It must look like `reference/board.png`.
2. Drag a card down in its list, and then into a different list. Reload. The card must stay there.
3. Put the focus on a card and press Shift with each arrow key. The card must move and keep the focus.
4. Filter by text, and then by a label. Only the cards that match must show.
5. Open a card and change each field. Save and reload. All changes must show.
6. Change a title and press Escape. The dialog must ask before it discards the change.
7. Remove a card, open **Archived**, and restore it. The card must come back to its list.
8. Make the window 390 pixels wide. You must reach all controls by scrolling.

### Lists, labels and members

When: a change to these screens.

1. On the overview, click **New board** and give it a name. The board must show on the overview, with you as owner.
2. Add a list, rename it, and move it left and right. Use the list menu two times after a move.
3. In a card, create a label and rename it. The new name must show on the board.
4. Add `carol@example.test` as a member, and then remove that member.
5. Sign in as `bob@example.test`. The **Members** dialog must show no controls to add, remove or delete.

### Database that does not answer

When: a change to how the Server or the Browser app saves.

1. Open a card and change the title.
2. Pause the database with `docker pause <container>`, and click **Save**.
3. The dialog must show an error in less than 20 seconds, and must keep the title that you typed.
4. Run `docker unpause <container>` and click **Save** again. The save must succeed.

### Restart

When: a change to the AppHost or the schema.

1. Change a card. Stop the application and start it again.
2. The change must show.
