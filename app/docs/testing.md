# Testing

Run `dotnet test` before a merge. All tests must pass. The tests need Docker and the `postgres:17` image.

![Testing](testing/testing.drawio.svg)

## Test types

| Type | Command | Runs | Catches | Fakes |
| ---- | ------- | ---- | ------- | ----- |
| Integration (API) | `dotnet test` | By hand before a merge. No CI is configured. | Broken sign-in, membership leaks, seed drift, CRUD errors, wrong card order | PostgreSQL is a Docker container. The API runs in the test process. The browser and the Blazor UI are not used. |

## Coverage

| Part | Integration | By hand | Not covered |
| ---- | ----------- | ------- | ----------- |
| TaskBoard.Api | Sign-in, wrong password, unauthenticated rejection, board and list and card changes, card order, member access, owner-only member add | Error messages in the UI, session expiry | Two people edit one board at the same time, rate limits, malformed input |
| TaskBoard.Web | None | Sign-in gate, overview, create board, add and rename and move lists, add and drag cards, filters, card dialog, remove card, members, sign out, keyboard move | Screen reader use, small screens, browser back and forward |
| PostgreSQL | Empty database migration, seed contract, data after a restart | Data stays after an AppHost restart | Backup and restore, migration rollback |
| TaskBoard.AppHost | None | One command starts the database and the app on port 5080, the volume keeps data | Docker not installed, image pull failure, port 5080 in use |
| TaskBoard.Shared | DTO round trip through the API tests | None | Client and server built from different versions |

## Manual checks

### Sign-in gate

When: after a change to authentication or routing.

1. Run `dotnet run --project src/TaskBoard.AppHost`.
2. Open `http://localhost:5080`. Expect the sign-in page.
3. Sign in as `alice@example.test` with `Passw0rd!`. Expect the *Website relaunch* tile.
4. Click Sign out. Expect the sign-in page.

### Board interactions

When: after a change to the board UI.

1. Sign in as Alice and open *Website relaunch*. Expect 4 lists and 8 cards.
2. Drag *Write the redirect map* onto *Collect customer quotes*. Expect the card between *Choose an analytics tool* and *Collect customer quotes*.
3. Drag *Choose an analytics tool* to *Review*. Reload. Expect it in *Review*.
4. Focus a card and press Ctrl+ArrowDown. Expect the card to move down.
5. Type `pricing` in *Filter cards*. Expect one card. Clear the text and click *Research*. Expect two cards. Clear the filter.
6. Open *Design the pricing page*. Expect 3 of 5, the Design label and Alice Berg. Change the title, add a checklist item, assign Bob, set a due date and click Save. Expect the changes on the card.
7. Open the card and click Remove card. Reload. Expect the card gone.
8. Click *Add a list* and add `Ideas`. Rename and move the list from its menu. Reload. Expect the new name and order.
9. Click *Add a card* in *Ideas* and add `Test card`. Expect the card in the list.

### Members and access

When: after a change to membership or access checks.

1. Sign in as Alice and open *Website relaunch*. Click *Members* and add `carol@example.test`. Expect Carol in the list.
2. Sign out and sign in as Carol. Expect *Website relaunch* in the overview.
3. Sign in as Bob and open the board. Click *Members*. Expect the member list, but no add form.
4. On a fresh database, sign in as Carol before Alice adds her. Expect no boards.

### Data after a restart

When: after a change to the database, migrations or the seed.

1. Add a card on any board. Stop the AppHost with Ctrl+C.
2. Run `dotnet run --project src/TaskBoard.AppHost` again. Sign in.
3. Expect the card and one *Website relaunch* board, not a second seed.
