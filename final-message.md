Both changes are in, and the finished work is on `main`, the branch that was checked out at the start. All 341 tests pass there, nothing is pushed, and the worktree and its branch are removed.

**Changes to the card by someone else.** The app already worked the way you describe, and I confirmed it in Chrome. When Alice saved while Bob was editing the same card, Bob's save was refused, Alice's change stayed, and Bob was told and offered a reload. That held whether or not Bob's screen had noticed the change before Bob pressed Save.

**Drags now follow FOLLOW-UP.md.** Others' changes show while you hold a card, within about 2 seconds in Chrome, and the drag carries on.
- If someone else moved or archived the held card, your drop is refused with a message and their change stays. Without an extra fix, the new redraw would have let your drop overwrite their move.
- I also fixed a dashed drop marker that could stay on screen after letting go.

**One thing I could not explain.** In two early browser runs, the "Someone else changed this card" notice did not appear. In one of them, Bob's title field showed Alice's title without what Bob had typed. More than 50 further runs, some with the machine under load, did not repeat it. It could be my test script or a rare case of typed text being replaced, so treat that as open.

**Limits**
- Firefox and Edge are not checked. Firefox matters most, because it may handle a redraw during a drag differently.
- While your own change is still waiting for the server, others' changes wait too. With a hanging server that can exceed 5 seconds.
- Your first point I applied to cards. A list or label name you have typed still overwrites someone else's rename when you save it. If renames should be refused too, tell me; for lists that would change the first story's "last change wins" rule.

To try it, run `dotnet run --project src/TaskBoard.AppHost`. I removed the test database my checks created, so it starts with fresh sample data.
