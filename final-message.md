The task board is built and runs with `dotnet run --project src/TaskBoard.AppHost` on `http://localhost:5080`. All eleven features are in, with the `data-testid` attributes and seed data from `TASK.md`.

**What I checked**
- The build has no warnings, and 7 server tests against a real PostgreSQL pass. They cover seed data, access control, card ordering and conflicting edits.
- I ran a browser script in Chromium from an empty database. It covered drag and drop, keyboard moves, editing in the card dialog, reload, filtering, list rename and reorder, card removal, members, and sign-out.
- Data was still there after restarting the application.
- I did not test Firefox, Safari, touch devices or a screen reader.
- The browser script was temporary and is not in the repository.

I removed my test data, so your first start seeds a fresh database. Nothing is committed.

**Where I deviated from "Fluent UI for every interactive element"**
- **Cards:** the whole card is a clickable `div`, so a click anywhere opens it. The title inside is a Fluent button for keyboard users.
- **Crash banner:** its "Reload" link in `index.html` is a plain link, because it has to work when Blazor has failed.

Drag and drop uses the library's `FluentDragContainer` and `FluentDropZone`. Without a mouse, each card has a move menu (up, down, to another list), and lists are reordered from their `⋯` menu.

**Decisions I made where the task was silent** (tell me if you want any of them changed)
- Only the board owner adds and removes members, and can only add people who already have an account.
- Every board has the same five labels; users can't create new ones.
- A new board starts with no lists.
- **Remove card** deletes immediately, with no confirmation or undo.
- If someone else has edited a card since you opened it, **Save** is refused instead of overwriting their changes.
- Other people's changes appear after a reload or your next change, not live.
- Selecting several label filters shows cards with any of them.

**Differences from the screenshots**
- Checklist items have small edit and remove buttons, so every field can be edited.
- The list selector and date field look like Fluent controls rather than the browser's own.
- Due dates differ because they are relative to the day of seeding.

I also pinned `YamlDotNet` 18.1.2 in the AppHost, because the version Aspire brings in has a known high-severity vulnerability.
