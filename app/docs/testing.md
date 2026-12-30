# Testing

Run `dotnet test TaskBoard.slnx` before a merge. All tests must pass. Docker must be running.

The runner can print a `VSTEST_ARTIFACTS_DIRECTORY` warning. This warning does not change the test result.

![Testing](testing/testing.drawio.svg)

## Test types

| Type | Command | Runs | Catches | Fakes |
| ---- | ------- | ---- | ------- | ----- |
| Unit | `dotnet test tests/TaskBoard.Server.Tests --filter Type=Unit` | By hand, before a merge | Filter, date, progress, and password mistakes | Nothing |
| Integration | `dotnet test tests/TaskBoard.Server.Tests --filter Type=Integration` | By hand, before a merge | Access, validation, relational updates, and restart mistakes | Nothing. It uses HTTP and PostgreSQL |

## Coverage

| Part | Unit | Integration | By hand | Not covered |
| ---- | ---- | ----------- | ------- | ----------- |
| Browser client | — | — | Sign-in, boards, dialogs, filters, mouse and keyboard moves, members | Automated browser tests, screen readers, small-screen layout |
| AppHost | — | — | One-command startup, port 5080, database wait | Automated orchestration, container failure recovery |
| Server | Password hashing | Access, membership, validation, list and card changes, restart persistence | Sign-in and sign-out, member dialog | Concurrent edits, database outages, login rate limiting |
| Shared contracts | Text and label filters, overdue dates, progress, date formatting | DTO serialization through API responses | — | Long-text limits |
| PostgreSQL | — | Migrations, seed data, relational updates, host-restart persistence | AppHost restart with saved data | Backup, restore, upgrades, volume loss |

## Manual checks

### Sign-in and board access

When: before a release or after authentication changes

1. Open <http://localhost:5080> in a private browser window. See the sign-in page and no board data.
2. Sign in as `alice@example.test` with `Passw0rd!`. Open Website relaunch. See four lists and eight cards.
3. Sign out and sign in as `carol@example.test`. See no Website relaunch tile.

### Card and list editing

When: after card or list changes

1. Create a sandbox board. Add Backlog and Review lists.
2. Rename Backlog to Ideas and move it after Review. Reload and see the new order.
3. Add a card. Edit its title, description, list, due date, label, checklist, and assignee. Save and reload. See every change.
4. Remove the card. Reload and see that it stays removed.

### Moving and filtering cards

When: after move or filter changes

1. Drag a card within a list and to an empty list. Reload and see the same positions.
2. Use the earlier and later buttons with a keyboard. Reload and see the same order.
3. Filter by text and by the Design label. See only matching cards. Clear the filters and see all cards.
4. Open Move the blog to the new CMS. See `overdue`, `6 of 9`, `AB`, and `BL`.

### Members and persistence

When: after membership or startup changes

1. As Alice, add Bob through Members on a sandbox board.
2. Sign in as Bob and see the board. Carol cannot see it before membership.
3. Stop the AppHost with Ctrl+C. Run `dotnet run --project src/TaskBoard.AppHost`. Sign in and open the board. See the saved cards.
