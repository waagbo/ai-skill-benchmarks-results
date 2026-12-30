# Testing

Before a merge, run `dotnet test`: all tests must pass. It needs the .NET 10 SDK and Docker, takes approximately 2.5 minutes, and does not change the development data. No CI runs the tests.

![Testing](testing/testing.drawio.svg)

## Test types

| Type | Command | Runs | Catches | Fakes |
| ---- | ------- | ---- | ------- | ----- |
| Unit | `dotnet test --project tests/TaskBoard.Shared.Tests` | by hand, before a merge | wrong rules in Shared | server answers and board loads, for moves that wait |
| Integration | `dotnet test --project tests/TaskBoard.Api.Tests` | by hand, before a merge | wrong access, storage, headers, setup, races | TLS proxy (a header), passing of time (changed with SQL) |

To run one class, add `--filter-class "*SignInTests"`.

## Coverage

The repository has no component tests and no browser tests. What shows only on a screen is in "By hand".

| Part | Unit | Integration | By hand | Not covered |
| ---- | ---- | ----------- | ------- | ----------- |
| AppHost | | starts the application, a Server restart keeps the data | start on a clean machine | |
| Server | text limits | security headers, errors without internals, database stopped or silent, HTTPS only, limits as settings, no migration in production | | real HTTPS listener and HSTS, load and speed |
| Client | | files load without sign-in | screen states, keyboard, phone width, header, content security policy errors | all other Client code, Firefox, Safari, touch, real screen reader |
| Database | | no delete takes other rows with it | | upgrade of a database that holds data, database down during a Development restart (the Server exits) |
| User | initials | sign-in, sign-out, lockout, guesses at one time, cookie flags, 14 days without use, anti-forgery token | | lockout with more than one server process, a real browser restart |
| Board | who can delete | seed, own boards, create, 404 for others, retries, delete by the Owner only, rows stay after a deletion | "⋯" menu, delete question | change that passed the check before a deletion still lands, create sent again after the Owner deleted the board answers that it was made |
| List | order | add, rename, move, remove only when empty, changes at one time | | one new id sent to two boards at one time (503, not 409) |
| Card | order, moves that wait, filter, overdue, list for a restore | create, save, version conflicts, move, archive, restore, order of archived cards, changes at one time | unsaved text, conflict message, drag, filter, Archived cards dialog | expired session loses typed text, after a conflict a failed save hides the reload offer, second back gesture on a phone, a half-typed date in an empty field does not count as unsaved text |
| Label | | create, rename, one name per board, colours | | list removed during a label change: the dialog changes the chosen list without a message |
| Checklist | progress | add, tick, rename, remove, refused items | | |
| Member | roles | add, remove, Owner only, who sees addresses, removed member loses access | Members dialog | change that passed the check before a removal still lands, Back discards a typed address |
| Assignee | hidden assignments | members only, assignment returns with the member | | |

## Manual checks

The checks use the seeded users `alice@example.test` (Owner), `bob@example.test` (Member) and `carol@example.test` (no board). The password is `Passw0rd!`. The checks expect fresh data. To get it, stop the application, run `docker volume rm taskboard-postgres-data` and start the application again.

### Start on a clean machine

When: the AppHost, the SDK or a package version changes.

1. On a machine with only the .NET 10 SDK and Docker, run `dotnet run --project src/TaskBoard.AppHost`.
2. Open `http://localhost:5080` and sign in as Alice. The board "Website relaunch" must show.

### Screen states, keyboard and phone width

When: a screen changes.

1. Keep the browser console open. It must show no content security policy error during these steps.
2. Sign in as Carol. "You have no boards yet." must show.
3. Create a board and open it. "This board has no lists yet." must show.
4. Sign in as Alice. Run `docker pause $(docker ps -q --filter volume=taskboard-postgres-data)`.
5. Open "Website relaunch". "Loading…" must show, then a failure with "Try again".
6. Run `docker unpause $(docker ps -q --filter volume=taskboard-postgres-data)`, then press "Try again". The board must show.
7. With only the keyboard, add a card, open it, and save it. The focus must always be visible.
8. Make the window 390 px wide. The board must scroll sideways, and each dialog must fit.

### Header

When: the header or the styles change.

1. Open "Website relaunch" as Alice, next to `reference/board.png`. The header must match.

### Card dialog

When: the card dialog changes.

1. As Alice, open a card, type in the title and press Escape. "Discard your unsaved changes?" must show.
2. Press "Keep editing". The typed text must stay.
3. In a private window, sign in as Bob, change the same card and save it.
4. Press Save in the first window. It must say that the card has changed, keep your text and offer to reload.
5. Open a card that has a due date. Type `01` into the month. The day and the year must stay.

### Drag

When: the drag code or the card styles change.

1. On a real desktop, drag a card over a different list. A placeholder must show where the card will land.
2. The dragged card must be tilted, with a shadow and no black surround.
3. Drop the card and reload the page. The card must stay in its new place.
4. Drag a card down onto the middle of the next card. The two cards must change places.

### Filter and members

When: the filter or the Members dialog changes.

1. As Alice, type "blog" in the filter. Only "Move the blog to the new CMS" and "Showing 1 of 8 cards." must show.
2. Clear the text and press "Design". Two cards must show.
3. Open "Members" and add `carol@example.test`. Then remove Carol Dahl. The application must ask first.
4. Sign in as Bob and open "Members". No "Add member", no "Remove" and no email addresses must show.

### Archived cards and board deletion

When: the Archived cards dialog, the board menu or the question before a removal changes.

1. As Alice, open a card and press "Remove card". Open "⋯" next to "Members", then "Archived cards". The card and its list must show.
2. Press "Restore". The card must show at the bottom of its list.
3. Create a board and open it. Open "⋯" and press "Delete board". The application must ask first.
4. Press the Back button of the browser. The question must close.
5. Open the board again and delete it. The list of boards must not show it.
6. Sign in as Bob and open "⋯" on "Website relaunch". It must show "Archived cards" only.
