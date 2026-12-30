The task board is built. `dotnet run --project src/TaskBoard.AppHost` starts everything on http://localhost:5080, seeded as your table describes.

All 91 tests pass from a clean build with no warnings (36 unit, 35 API, 20 browser tests). It also started from an empty home folder and NuGet cache, although the PostgreSQL image was already in Docker, and changes survived a restart.

The architecture overview is in `docs/architecture.md`, with architecture and security diagrams, and the test overview is in `docs/testing.md`. Nothing is committed.

**Fluent UI**
- **One deviation:** the "Reload" link in the crash banner is a plain `<a>`. It only shows when Blazor has failed, so no component can render there.
- **Drag and drop:** it uses `FluentDragContainer` and `FluentDropZone`. I passed over `FluentSortableList` because it downloads a script from unpkg.com while the app runs. A little JavaScript draws the tilted card and keeps keyboard focus on a moved card.

**Choices I made that are yours to change**
- Only the owner adds or removes members, by the email of an existing user.
- "Remove card" acts at once, with no confirmation or undo, because the contract says the button removes the card.
- Without a mouse, each card has a move button with a menu (up, down, to another list).
- Choosing several labels shows cards with any of them. The text filter searches titles and descriptions.
- If someone else saved a card while you had it open, your save is refused rather than merged.
- **There is no sign-up.** Accounts come only from the development data, so outside development nobody can sign in. I would build this next if a real team is going to use it.

**Security points, which I left out of the documents on purpose**
- It runs on plain HTTP, as the contract asks. Anywhere but a developer machine needs HTTPS.
- Signing out removes the cookie from the browser, but a copied cookie still works until it expires.
- The keys that protect the cookie are not encrypted on disk on Linux.
- Any signed-in user can learn whether an email has an account, by creating a board and trying to add it.
- Anyone who knows an email address can keep that account locked with wrong passwords.

The security overview says "none" for audit rules, audit log and traceability: nothing keeps a record of who changed what.

**Not verified**
- The browser tests' own Chromium download, which this sandbox blocks. I pointed them at an installed Chromium with `TASKBOARD_CHROMIUM`.
- Browsers other than Chromium, a real phone (touch was only emulated) and a screen reader.
- How the tilted drag picture looks, since headless screenshots don't show it.

I also pinned `YamlDotNet` to 18.1.2, because Aspire 17.0.2 pulls in a version with a high-severity security advisory. I removed my test database volumes, so your first start gets fresh example data.
