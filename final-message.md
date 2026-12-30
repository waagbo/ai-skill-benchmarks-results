Step 1 is done. `dotnet run --project src/TaskBoard.AppHost` starts Postgres and the web app on http://localhost:5080, and the solution builds with no warnings. The dashboard login link is printed in the terminal.

**What's in `src/`**
- **AppHost:** PostgreSQL 18.6 with a data volume, plus the server.
- **Server:** connects to the database and serves the Blazor WebAssembly client on the same port.
- **Client:** Fluent UI 5.1 is set up, with only a placeholder page.
- **Shared, Data, ServiceDefaults:** `Data` has just an empty `DbContext`, so the database connection could be tested. There is no model, migrations or test projects yet.

**What I checked**
- With an empty home folder and package cache, to mimic a new machine, the app was healthy after 67 seconds with no prompts.
- A row written to the database was still there after Ctrl+C and a restart.
- The page loads in headless Chrome with no console errors.
- The package audit reports no vulnerable packages.

**Worth knowing**
- Aspire 17 changed how projects are wired up, and `dotnet run` now goes through the Aspire CLI, which it downloads from NuGet itself.
- Aspire 17.0.2 pulls in a `YamlDotNet` version with a high-severity security advisory, so I pinned the fixed 18.1.2.
- On first start you may see a warning that developer certificates aren't fully trusted. The app runs on plain HTTP, and it caused no problem in my runs.

I added `CLAUDE.md` with notes for the later sessions. It includes two questions that affect the data layer:

1. Are labels just the five in the seed data, or can users create their own? I'd keep the fixed five.
2. Can any board member add and remove members, or only the owner? I'd say only the owner.

If you answer now, I'll record it there; otherwise the next session will ask. Nothing is committed yet.

---

Step 2 is done: the data model, the first migration and the seed data are in place. The server now updates the database at startup, and seeds it in `Development` when it is empty.

**Verification**
- All 23 tests pass against PostgreSQL 18.6, the version Aspire starts. They compare the seed data with the table in `TASK.md` and check what the database refuses, such as assigning someone who is not a member of the board.
- The AppHost started on an empty database, the seeded cards matched that table, and the data survived a restart without being seeded again. I removed the test database volume afterwards.

**For the later steps**

Your answers are in `CLAUDE.md`, with the data rules the backend has to follow. Some answers add work beyond `TASK.md` for steps 3 and 4: adding and renaming labels, viewing and restoring archived cards, and deleting a board.

**Choices I made that you might want to change**
- Deleted boards and removed checklist items stay in the database, because you said nothing is deleted permanently. Taking a label or person off a card does delete that link.
- Label names must be unique on a board, so colour is never the only way to tell two labels apart.
- Text fields have length limits, for example 200 characters for a card title. They are all in `src/TaskBoard.Shared/FieldLimits.cs`.
- `TASK.md` gives only checklist counts. The pricing page items come from the screenshot, and I made up the others.
- Users are stored with ASP.NET Core Identity. Sign-in itself is step 3.
- I added `docs/testing.md` with a diagram, although documentation is otherwise step 5.

**One open question**, noted for step 3: should deleted boards and removed checklist items be restorable in the app, like archived cards? The database supports either answer.

Nothing is committed, and the step 1 files were not committed either.

---

Step 3 is done. The API covers sign-in, boards, members, lists, cards (including moving, removing and restoring) and labels. The web page is still the placeholder, since the frontend is step 4.

All 91 tests pass, 68 of them new and run against the real server and PostgreSQL. I also started the AppHost: the seed data matches `TASK.md`, and both the data and a signed-in session survived a restart. Your answers are in `CLAUDE.md`, with notes on the API for step 4.

**Not overwriting other people's changes:** each card now has a version number, added by one new database migration. If someone else changed a card after you opened it, your save is refused. So is dragging a card from a list it has already left. Two cases aren't checked:
- **Removing a card:** the other person's change stays on the archived card, which you can restore.
- **Renaming a list or label:** the last rename wins.

**Choices I made that you may want to change:**
- Sign-in uses a browser-session cookie, so closing the browser normally signs you out.
- Five wrong passwords block that user's sign-in for five minutes.
- A restored card goes to the end of the list it was in.
- Two labels on a board can't have names that differ only in capitals.
- Members of a board can see each other's email addresses.

I didn't build renaming or leaving a board, deleting a list, or changing a label's colour, because neither `TASK.md` nor your answers ask for them.

Nothing is committed yet.

---

The frontend is built and connected to the backend: sign-in, the board overview, the board with drag and drop and filtering, the card dialog, and the Members and Archived cards dialogs. The screenshots above are close to the reference.

I started it with `dotnet run --project src/TaskBoard.AppHost` from a clean build. Every `data-testid` in the verification contract works, the seed data matches, and changes survive a restart. All 119 tests pass, including 28 new browser tests in `tests/TaskBoard.Client.Tests`. I removed the database volumes I created, so your first start seeds a fresh one.

**Where it differs from TASK.md**
- **Moving cards by keyboard:** following your answer, the List field is the only way, so a keyboard user can't reorder cards within a list. Dragging works with mouse and touch.
- **Fluent UI:** two elements are plain HTML. One is the "Reload" link in Blazor's crash banner, which shows only when the app itself has failed. The other is the text beside a checkbox, an HTML `<label>`, so that clicking the text ticks the box.

**Choices I made that you might want to change**
- A card is overdue from the day after its due date, even if its checklist is complete.
- "Archived cards" and "Delete board" are in a ⋯ menu next to Members. Labels are added and renamed in the card dialog.
- A new board opens as soon as you create it.

**Not tested:** Firefox, Safari and screen readers. The network here blocked the Firefox and WebKit downloads, so the app has only run in Chrome. The test run now also needs Chrome, or downloads Chromium the first time.

Your answers are recorded in `CLAUDE.md`, and `docs/testing.md` is updated for step 5. Nothing is committed.

---

Step 5 is done. I found real bugs and fixed them, brought the card dialog much closer to the design, and wrote both overviews. All 146 tests pass (there were 119), three runs in a row. The verification contract also checked out against the running app on a fresh database, including after a restart.

**Most important fixes**
- **Lost edits:** pressing Escape could close the card dialog and discard changes without asking.
- **Lost due date:** typing a day or month with a leading zero, such as `05`, emptied the date.
- **Unsafe sign-in link:** a crafted link could send a user to another website after sign-in.
- **Sign-in blocking:** wrong passwords sent all at once got past the five-attempt limit.
- **Screen readers:** most text boxes had no name.
- **Slow connections:** the board could show moves that were never saved, and forms could lose typed text.

I also fixed a number of smaller problems with keyboard focus, dialogs, the 400 px layout and invalid input. Some of my first fixes introduced new bugs; further review caught them, and they are fixed and tested.

**Design:** the board matches the screenshot closely. The card dialog is still slightly taller, because of the standard Fluent control sizes. The `···` board menu and the `×` that clears the due date are not in the screenshots.

**Documents**
- [`docs/architecture.md`](docs/architecture.md), with an architecture diagram and a security diagram
- [`docs/testing.md`](docs/testing.md), updated with the new tests and the remaining gaps

**Where I did not use a Fluent component** (`TASK.md` asks me to say):
- The clickable text beside checkboxes is a plain `<label>`, because `FluentLabel` cannot tick a checkbox.
- The Reload link in the crash banner is a plain `<a>`, because it must work when the app itself has failed.

**What you should know before real use**
- **No users outside development:** only the development seed data creates users, so a real installation would have nobody who can sign in.
- **No HTTPS:** the app runs on plain HTTP on `localhost`.
- **No record of changes:** there is no audit log, and the data does not show who changed what. The architecture overview says "none" for these.
- **Email addresses can be probed:** any signed-in user can create a board and use "Add member" to learn whether an address has a user.
- **Accounts can be blocked by others:** anyone who knows an address can block its sign-in for five minutes with wrong passwords.

**Not checked:** dragging by touch, Firefox, Safari and an actual screen reader.

Nothing is committed; the whole application is still untracked in git, so you may want to commit it now. I removed the database volume my test runs created, so your next start seeds a fresh one.
