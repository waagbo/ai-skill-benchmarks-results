# Feature: Task board

Status: ready-for-agent
Category: enhancement

## Problem

A small team has no shared place that shows which work is waiting, under way and done, and who has it.

## Solution

A web task board. The members of a board put cards in lists and move them as the work progresses. It delivers all of `TASK.md`, plus four things the user added: restoring archived cards, deleting a board, removing an empty list, and a warning when two people change the same card.

## Decisions

The structure and security are in `docs/architecture.md`, the stack in ADR 0001, the archive rule in ADR 0002, and the words in `GLOSSARY.md`. `TASK.md` and `reference/` stay the specification of the features, the look, the seed data and the `data-testid` contract.

**Modules**: AppHost, Server, Client, Shared (request types and the pure rules), PostgreSQL.

**Data**

- A board has one Owner, its creator, and any number of Members.
- Lists and cards have a whole-number position. A move renumbers in one transaction, and changes to the order of one board run one at a time.
- A due date is a date without a time.
- A card has a version number.
- Names, titles and checklist items hold at most 200 characters, descriptions 10,000. Both numbers are settings, and the server enforces them.
- Removing a card, list or checklist item, and deleting a board, marks the row as archived.
- An assignment is kept when its member is removed, and is shown only while that user is a member.

**API** (JSON, same origin)

- Opening a card reads it fresh, with its version. One save request carries the whole card and is stored whole or not at all.
- A save or drag that sends an old version is refused (409). The version changes when the card's fields change, when someone moves that card, and when it is archived. It does not change when another card's move renumbers it.
- The warning covers cards only. When two people rename the same list or label, the last rename stays.
- Removing a card does not check the version: the card is archived with the newest content.
- Not signed in: 401, never a redirect. Not a member: 404 for the board and everything in it. A Member who tries an Owner action: 403. An id from another board is refused.
- Every change request, sign-in and sign-out included, needs an ASP.NET Core anti-forgery token.

**Built** (slice 1)

- A sign-in is a database row that sign-out removes. It is not board content, so ADR 0002 does not cover it.
- No foreign key cascades; a loop at the end of `OnModelCreating` sets this for every new table.
- Board routes are mapped on the group of `BoardAccess.MapBoard()`, which answers 404 to a non-member. The client changes data only through `ApiClient.ChangeAsync`.
- `GET /api/boards/{id}` returns the whole board in one snapshot (`BoardReading`), without archived rows and without assignees who are no longer members. `CardTile` is the one card component.

- The client chooses the id of a new board, list or card, so that a retry after a lost reply does not add it twice.
- Changes to order, or to which cards are on a board, go through `BoardChange`. Dialogs inherit `SessionDialog`, which closes them when the session ends.

- A save that changes nothing keeps the version. Parts of the card dialog inherit `CardPart`, edit the `CardDraft`, and are disabled by `Off` (see the header of `CardDialog.razor`).

- Taking a label or assignee off a card deletes the link row. A link is not content, so ADR 0002 does not cover it. Label names are unique on a board, ignoring case.

- Dragging uses the browser's own drag events (`card-drag.js`). Fluent UI's drag components report the source and target zone only, not where the pointer is.
- A move names the card to land after, not an index. Opening a card, removing a list and navigating inside the app wait for moves that are not yet answered. When a move fails, the ones waiting behind it are not sent.

- A filter is kept per board until the page is reloaded. A card dropped back where it shows is not moved, so it cannot jump past hidden cards. A card just added or saved that the filter hides stays hidden, and a line above the lists names it.

- Only the Owner sees members' email addresses. Removing a member asks first. A card save says which members the dialog offered, so a member removed and added again while it was open keeps their assignment.

- While a card is dragged down its own list, it passes another card once the pointer is a quarter of the way into it, and going up in the same way from below, so that a drop on the middle of a card swaps them.

- Archived cards show the last removed first, each with the list it restores to. A restore gives the card a new version, and restoring a card that is back already changes nothing.

- Deleting a board marks the board alone and leaves what is on it. `BoardQueries.MembershipsOf` leaves a deleted board out, so the overview does not show it and its routes answer 404. The Owner lands on the overview. `GET /api/boards/{id}` also says the viewer's role.

**Screens**

- From Save until the answer, a form is locked: it stays open and takes no input.
- Every change goes through one function, which sends it and then loads the screen's data again, also after a failure. Only a drag shows its result before the answer.
- The card dialog does not close on a click outside it. Escape, or leaving or reloading the page, with unsaved changes asks first. Cancel discards at once.
- Creating or renaming a label takes effect at once, because a label belongs to the board. Putting it on the card waits for Save.
- Removing a list and deleting a board ask first. Removing a card is one click.
- "Archived cards" and, for the Owner, "Delete board" are in a "⋯" menu next to Members.
- A question before a removal closes when its page is left, and so do the Members and Archived cards dialogs. While an answer is awaited, the page stays.
- When the answer to a restore or a board deletion is lost, the loaded data tells whether it happened.
- At phone width the board scrolls sideways and dialogs fit. Dragging by touch is not promised.

**Seams**

1. **HTTP API**: integration tests that start the AppHost with `Aspire.Hosting.Testing` against a real, throwaway PostgreSQL.
2. **Rules in Shared** (overdue, filter, where a moved or restored card lands, checklist progress, what a role may do): unit tests with xUnit v3.

The repository has no code yet, so there is no prior art. There are no component or browser tests: what only shows on a screen is checked by hand.

**While building**: the seed grows with the slices, so reset the development database before checking a slice that changes the seed, and tell the user.

## Out of scope

Self-registration, password change or reset, and email. An audit record. Live updates. Permanent deletion. Restoring removed lists, checklist items or deleted boards on a screen. Handing over ownership. Renaming a board. Dragging lists. Reordering a card within its list without a mouse (the user's decision, although feature 3 of `TASK.md` asks for it). Removing labels, custom colours, changing a label's colour. Due times and reminders. Assignees or dates on checklist items. Deployment and CI. Browser tests.

## Open questions

None.

## Slices

- [ ] **1. Sign in and see your boards**: one command starts everything, and a user signs in, sees their boards and signs out. *(Built and reviewed. The criteria marked (by hand) wait for the user.)*
  - `dotnet run --project src/TaskBoard.AppHost` starts the database and the application on `http://localhost:5080`, on a machine with only the .NET 10 SDK and Docker (by hand)
  - In `Development`, an empty database gets the schema and the seeded users, board and memberships. A restart neither repeats nor resets them. Outside `Development` nothing is seeded and no migration runs at start.
  - A seeded user signs in and sees one `board-tile` for each of their boards. Carol sees a message that there are no boards.
  - A wrong password and an unknown email address give the same message, and the typed address stays. After 5 failures the account is locked for 5 minutes.
  - Without sign-in, every page shows the sign-in page, and every API call except sign-in answers 401.
  - After `logout`, or when the session ends, the client shows the sign-in page and the API answers 401.
  - A change request without a valid anti-forgery token is refused and changes nothing.
  - The cookie is HttpOnly and SameSite, survives a browser restart and ends after 14 days without use. Outside `Development` it is Secure and the server requires HTTPS.
  - Every response forbids content sniffing, framing and referrers, and a content security policy lets scripts come only from the application. API answers are not cached, and errors show no internals.
  - When the database is down or does not answer, the API answers with an error, the screen says that it failed and offers to try again, sign-in does not claim a wrong password, and everything works again when the database is back.
  - Each screen says when it is loading, empty or failed, and works with the keyboard and at phone width (by hand)
  - Every interactive element is a Fluent UI component where one exists. Deviations are listed in the final message.
  - The header matches `reference/board.png` (by hand)
  - `data-testid`: `login-email`, `login-password`, `login-submit`, `logout`, `board-tile`
  - `dotnet test` runs the unit tests and an integration test against PostgreSQL, also while the application runs, and leaves the development data as it was.
  - No password or other secret is committed.
- [x] **2. See a board**: a member opens a board and sees it as in `reference/board.png`. *(Activating a card with the keyboard opens the dialog from slice 4.)*
  - The seed adds all lists, cards, labels, checklists and assignees of `TASK.md`, with due dates counted from the day of seeding.
  - Lists show in order with their card count. Cards show label names in colour, title, due date, checklist progress and assignees.
  - A card is overdue from the day after its due date, in the viewer's local date, and says "overdue". A finished checklist stands out.
  - A user who is not a member, and an unknown board, get the same 404 with no data.
  - A card can be reached and activated with the keyboard.
  - Text that users typed is shown as text, never as markup.
  - `data-testid`: `board-title`, `list` with `data-list-name`, `card` with `data-card-title`
- [x] **3. Build up a board**: users create boards, lists and cards, and rename, reorder and remove lists.
  - A new board has its creator as Owner, the five labels and no lists.
  - A new list goes last, and a new card goes to the bottom of its list.
  - "Move left" and "Move right" in a list's "⋯" menu reorder lists.
  - A list is removed only when it has no cards that are not archived, after a question. Otherwise the screen says why.
  - A blank or too long name or title is refused, and a failed save keeps the typed text.
  - A board that a reload no longer finds (access lost) shows "not found", not the old content.
  - Two adds at the same time both succeed, in different positions. Removing a list that just got a card is refused. A change to a list that someone else removed says so and keeps the text.
  - `data-testid`: `board-create`, `board-name-input`, `board-create-submit`, `list-add`, `list-name-input`, `list-add-submit`, `card-add`, `card-title-input`, `card-add-submit`
- [x] **4. Edit a card**: the card dialog of `reference/card.png` with title, description, list and due date, plus Remove card.
  - Save stores everything and closes, Cancel stores nothing. A new list puts the card at its bottom. A due date can be set and cleared.
  - "Remove card" takes the card off the board in one click and archives it.
  - When someone else changed, moved or removed the card since it was opened, Save stores nothing, says so, keeps the typed text and offers to reload. So does a Save after the user lost access.
  - A blank title, and a title or description over its maximum length, is refused and the typed text stays.
  - Unsaved changes follow the rules under Screens.
  - `data-testid`: `card-dialog`, `card-dialog-title`, `card-dialog-description`, `card-dialog-list`, `card-dialog-save`, `card-dialog-remove`
- [x] **5. Labels, checklist and assignees**: the rest of the card dialog.
  - A member creates a label with a name and one of the five colours, and renames labels. A name is used once on each board.
  - A blank or too long label name or checklist item is refused and the typed text stays.
  - Checklist items can be added, ticked, renamed and removed. The dialog and the card show the progress.
  - Only members of the board can be assigned.
  - All of it is part of the one save and its warning.
- [ ] **6. Drag cards**: cards move within and between lists by drag, as in `reference/board-annotated.png`. *(Built and reviewed. The criterion marked (by hand) waits for the user.)*
  - The order stays after a reload.
  - A placeholder shows where the card lands (by hand)
  - The card shows in its new place at once. When the server refuses or fails, the board loads again and says so.
  - Moves at the same time never leave two cards in one position.
- [x] **7. Filter**: users narrow the visible cards by text and labels.
  - `filter-text` matches titles and descriptions, ignoring case. With several labels selected, cards with any of them show. Text and labels must both match.
  - List counts show the visible cards. A card dropped in a filtered list lands after the visible card above it, or first.
- [x] **8. Members**: the Owner adds and removes members.
  - The Members button shows the members. The Owner adds one by the email address of an existing user. An unknown address and a present member each get a message.
  - A Member cannot add or remove anyone, and the Owner cannot be removed.
  - A removed member loses access at their next request. Their assignments are hidden, return when they are added again, and survive a save of the card in between.
- [x] **9. Restore cards and delete boards**: nothing is lost by a wrong click on a card.
  - Any member sees the archived cards and restores one. It returns to the bottom of its list, or of the first list when its list was removed. A board with no list asks for one first.
  - The Owner deletes a board after a question. It disappears for everyone and its rows stay. A Member cannot.
