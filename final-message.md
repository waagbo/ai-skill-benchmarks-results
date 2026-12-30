The task board is built and runs with `dotnet run --project src/TaskBoard.AppHost` on http://localhost:5080. All 11 features are in place, and the board and card dialog look close to your reference images.

**Checked**
- All 39 tests pass (`dotnet test`): unit tests for the rules, and API tests against a real PostgreSQL. I removed the board lock and then the membership check, and tests failed both times.
- A clean copy started with an empty database, showed the seed board, and kept its data after a restart.
- In Chrome I drove drag and drop (mouse and simulated touch), keyboard moves, the card dialog, the save conflict, filters, members, board deletion and sign-out. Those scripts are not in the repository, as you asked for no browser tests.
- Not tried: Firefox, Safari, screen readers or a real touch device.

**Your answers, as built**
- **Roles:** only the owner adds and removes members and deletes the board.
- **Labels:** each board has its own, in the five reference colours. New boards start with the five seeded names.
- **Conflicts:** saving, moving to another list or removing a card that someone else has changed is refused, and the dialog asks you to reload.

**Choices I made that you might change**
- **Remove card** acts at once, because your check expects that, and offers **Undo** instead of asking first.
- **Moving without a mouse:** each card has a move menu, shown on hover or keyboard focus.

**Fluent UI**
The one deviation: a whole card is clickable through a plain `div`, because the library's button doesn't suit that much content. The card title inside it is a Fluent button, so the keyboard works. The list dropdown is Fluent's own, not a native `<select>`, so your check has to click it and then click an option.

**Before real use**
- **Sign-out** only clears the cookie in that browser. A copied cookie stays valid for up to seven days. Fixing this means signing a user out on all devices at once; tell me if you want that.
- **HTTPS:** the app listens on HTTP only.
- **Audit log:** there is none, and the architecture document says so.

The architecture overview is in `docs/architecture.md` and the test overview in `docs/testing.md`, each with diagrams. I also added a short `README.md`. Nothing is committed yet.
