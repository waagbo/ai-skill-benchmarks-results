I built the task board with all 11 features from TASK.md. `dotnet run --project src/TaskBoard.AppHost` starts it on `http://localhost:5080`. Nothing is committed yet.

**Checked**
- The 11 API tests pass against a real PostgreSQL, including access control, and the build has no warnings.
- In a real browser I ran drag and drop, keyboard moves, the filters, card editing, archive and restore, members, and board creation and deletion.
- A copy with an empty package cache started with the one command, and data survived a stop and restart.

**Your decisions, as built**
- The owner adds and removes members and can delete the board; members can do everything else.
- "Remove card" archives it. An **Archived cards** button lets you restore it.
- Each board has its own labels in the five reference colours, which members can add and rename.

**Choices I made that you might change**
- **Deleting a board or checklist item** only hides it, since you said nothing is deleted permanently. There is no screen to restore either one.
- **New boards** start with the five reference labels and no lists.
- **Text filter** searches titles and descriptions. Selecting several labels shows cards with any of them.
- **Additions to the reference design:** a **Position** field in the card dialog, the **Archived cards** button and a **Delete board** link.
- **Sign-in** locks an account for five minutes after five wrong passwords.

**Where I didn't use a Fluent UI component**
- **Card tiles** are plain elements that behave as buttons, because the library has no clickable tile that fit.
- **The "Reload" link** on the crash banner is plain HTML, because it has to work when the app itself has failed.

**Limits to know about**
- **No users outside Development:** with no self-registration and seeding only in Development, a production install would have no way to sign in. You'll need a way to create users before deploying.
- **No live updates:** you see other people's changes after your next action or a reload. If two people edit the same card, the second save is rejected rather than overwriting the first.
- **Dropping between cards:** releasing a dragged card in the narrow gap between two cards sends it to the bottom of that list.
- **Not tested:** touch dragging, screen readers and browsers other than Chromium.
- **Browser tests:** the browser checks were temporary scripts and aren't in the repository. Only the API tests are.
