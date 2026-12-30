The task board is built. `dotnet run --project src/TaskBoard.AppHost` starts it on http://localhost:5080, with all the features in TASK.md and your answers on labels, roles and accounts. Nothing is committed yet.

**Checked**
- All 105 tests pass: 39 unit, 40 against a real PostgreSQL and 26 in Chromium.
- A clean copy, with no cached packages or settings, started with that one command, and data survived a restart.
- The board and card dialog match the reference screenshots. The dates differ because they follow today.
- A separate review agent found no high-severity problems. I fixed what it found, except the account lockout below.

I also wrote the architecture overview (`docs/architecture.md`, with architecture and security diagrams), the test overview (`docs/testing.md`, with a diagram) and a short `README.md`.

**Where I deviated from "Fluent UI for every interactive element"**
- The whole card is clickable through a plain element. The keyboard target inside it is a Fluent button.
- The "Reload the page" link in the crash banner is plain HTML, because it has to work when Blazor has failed.

**Choices I made that you might change**
- A new board starts with no labels.
- "Remove card" deletes permanently without asking, because the automated check expects one click.
- "Delete board" is under a "⋯" button next to Members, which only the owner sees. The reference doesn't show it.
- There are no live updates. Others' changes appear after your next change or a reload, and saving over someone's newer card edit is refused.
- A board holds at most 50 lists, 50 labels and 1,000 cards.
- Checklist items can be added, ticked and removed, but not renamed.

**Risks to know about**
- Five wrong passwords lock an account for 5 minutes, so anyone who knows a colleague's email can lock them out.
- A board owner can learn whether an email address has a user. This follows from adding members by email, and I limited how often it can be tried.
- Before any production use you'd need a migration step, a way to create users and a few hosting settings. `README.md` lists them.

**Not tested**
- The browser tests download Chromium on their first run. This sandbox blocks that download, so I used an installed copy.
- Touch dragging was only emulated, and I tried no browser other than Chromium and no screen reader.

**One question:** the app keeps no audit log, so nothing records who changed or deleted something. Do you want one?
