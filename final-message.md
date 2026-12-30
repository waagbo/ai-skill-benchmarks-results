The task board is built. `dotnet run --project src/TaskBoard.AppHost` starts everything on `http://localhost:5080`, and the board and card dialog look very close to the reference.

All 11 features and the `data-testid` contract are in place, with your two answers: the owner manages members and can delete the board, and each board has its own labels that members can add and rename.

**Verified on the finished code**
- 19 API tests and 9 browser tests pass, and the build has no warnings.
- A fresh copy with an empty home directory and no cached packages started with that one command. Data was still there after a restart.

**Not verified**
- I only tested in Chrome.
- The tilted card that follows the pointer while dragging (callout 3) doesn't show in automated screenshots, so please try a drag yourself. The dashed drop placeholder does work.
- I haven't tried it with a screen reader.

**Fluent UI deviations**
- The only plain HTML controls are "Reload" and the close button on the crash banner, which has to work when the app itself has failed.
- Dragging uses Fluent's drop zones rather than its sortable list, because the sortable list downloads a script from a public CDN.

**Choices I made that you might change**
- **Remove card** deletes at once, with no confirmation or undo, because the contract says it removes the card.
- Lists and labels can't be deleted, since nothing asked for it. Lists are reordered from their **⋯** menu, not by dragging.
- Other people's changes appear after your next action or a reload. If two people edit the same card, the second save is refused instead of overwriting the first.
- New boards start with the five labels and no lists.
- Ten failed sign-ins block the account for five minutes.
- Two controls aren't in the reference: a **⋯** next to Members (owner only, for deleting the board) and a **Move card** button on each card, for moving without dragging.

**Before real use:** only the development seed creates users, so elsewhere nobody could sign in. You ruled out self-registration, so we'd need another way to create accounts. It also needs HTTPS.

I also pinned `YamlDotNet` to 18.1.2, because the version Aspire pulls in has a known high-severity vulnerability and stopped the build.

The [README](README.md) explains how to run the tests. Nothing is committed yet.
