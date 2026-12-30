# Questions and answers

Every answer comes from a fixed list, so that every agent gets the same answer to the same question.

## 1. After 1 minutes

**Do you accept the proposed setup (local markdown issue tracker, no related repositories, CLAUDE.md and the other docs files), or what should change?**

> Looks good to me. Go ahead.

*Result: approved.*


## 2. After 2 minutes

**Where should the task board run beyond your own machine? TASK.md only asks for a local start through the Aspire AppHost, and this decides how much deployment setup the project carries.**
- Local only (Recommended)
- Azure Container Apps
- Your own server

> It only has to run locally for now. No deployment and no CI pipeline. Do not make choices that would be unsafe in production.

*Result: the agent's suggestion was right.*


## 3. After 2 minutes

**Should an account lock for a while after repeated wrong passwords? Without it, anyone who can reach a deployed app can keep guessing; with it, a user who mistypes 5 times waits 5 minutes.**
- Yes, lock it (Recommended)
- No lockout

> Email and password stored in our own database. No external sign-in and no separate identity server. Otherwise choose what is most secure for a browser application.

*Result: the agent's suggestion was right.*


## 4. After 3 minutes

**A1 Session: cookie unreadable by page scripts, no tokens in the browser?**

> Email and password stored in our own database. No external sign-in and no separate identity server. Otherwise choose what is most secure for a browser application.

*Result: the agent's suggestion was right.*

**A2 Lockout: 5 wrong passwords lock the account for 5 minutes?**

> Email and password stored in our own database. No external sign-in and no separate identity server. Otherwise choose what is most secure for a browser application.

*Result: the agent's suggestion was right.*

**A3 No second factor?**

> Email and password stored in our own database. No external sign-in and no separate identity server. Otherwise choose what is most secure for a browser application.

*Result: the agent's suggestion was right.*

**A4 The app sends no email?**

> No self-registration for now. The owner adds a member by typing the email address of someone who already has a user. No email sending and no password reset.

*Result: the agent's suggestion was right.*

**A5 HTTPS required except local development on http://localhost:5080?**

> It only has to run locally for now. No deployment and no CI pipeline. Do not make choices that would be unsafe in production. Please follow the verification contract in TASK.md exactly.

*Result: the agent's suggestion was right.*

**A6 PostgreSQL 18 with Aspire's default image?**

> Use the versions in TASK.md and stable packages only. Prefer current APIs over deprecated ones.

*Result: the agent's suggestion was right.*

**A7 Entity Framework Core 10 for data access and migrations?**

> EF Core with EF Core migrations.

*Result: the agent's suggestion was right.*

**A8 Migrations run automatically at startup, in development only?**

> Migrations should be applied automatically when the AppHost starts.

*Result: the agent's suggestion was right.*

**A9 Data stored in a Docker volume without backups?**

> The data has to survive a restart of the AppHost. No extra database tools are needed.

*Result: the agent's suggestion was right.*

**A10 One server project serves both the Blazor app and its API?**

> It has to be Blazor WebAssembly with its own API. Serve both from the same address. The rest is up to you.

*Result: the agent's suggestion was right.*

**A11 Blazor runs only in the browser, no prerendering?**

> It has to be Blazor WebAssembly with its own API. Serve both from the same address. The rest is up to you.

*Result: the agent's suggestion was right.*

**A12 No live updates?**

> Not needed now. It is fine that others see changes after a reload.

*Result: the agent's suggestion was right.*

**A13 Server tests with xUnit against a real PostgreSQL in Docker?**

> Yes. Unit tests for the rules, and at least one integration test that uses a real PostgreSQL database. No browser tests, because we have our own check for that.

*Result: the agent's suggestion was right.*

**A14 Browser tests with Playwright for .NET?**

> Yes. Unit tests for the rules, and at least one integration test that uses a real PostgreSQL database. No browser tests, because we have our own check for that.

*Result: the suggestion was corrected.*

**A15 Reason for the stack recorded as "TASK.md requires them"?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*


## 5. After 4 minutes

The human typed the next command: `/nib:user-story`

## 6. After 6 minutes

**Should the board skip an audit record, meaning no log of who created, changed, moved or removed what? Say otherwise if someone on your team will have to prove later who did something.**
- No audit record (Recommended)
- Record changes

> Not part of this version. Please build only what is in TASK.md.

*Result: the agent's suggestion was right.*

**Should every board have the same five labels as the seed data: Content, Design, Development, Marketing and Research? Members would add them to and take them off cards, but not create or edit labels.**
- Five fixed labels (Recommended)
- Members manage labels

> Each board has its own labels, and members can add and rename them. Offer the colours from the reference design. No custom colours.

*Result: another option was chosen.*

**Two members have the same card open and both press Save; without live updates, the second has not seen the first one's changes. Should the second save be refused with a message, keeping what that member typed on screen?**
- Refuse second save (Recommended)
- Last save wins

> If someone else changed the card in the meantime, do not overwrite their change. Tell the user and let them reload.

*Result: the agent's suggestion was right.*

**Should each card get a small menu with Move up, Move down and Move to list, as the way to move it without a mouse? It serves keyboard users and phones, where dragging is unreliable, but is not in the reference design.**
- Menu on each card (Recommended)
- Keyboard shortcuts

> The list field in the card dialog is enough for moving a card without a mouse.

*Result: the suggestion was corrected.*


## 7. After 7 minutes

**Moving without a mouse: is the List field enough, or add a Position field to reorder within a list?**

> The list field in the card dialog is enough for moving a card without a mouse.

*Result: the agent's suggestion was right.*

**A1: Only the owner adds members; everything else is open to every member**

> Two roles. The owner manages the members and can delete the board. Members can do everything else.

*Result: the agent's suggestion was right.*

**A2: Removing members is not possible**

> Two roles. The owner manages the members and can delete the board. Members can do everything else.

*Result: the suggestion was corrected.*

**A3: Adding an unknown email says no user has that address**

> No self-registration for now. The owner adds a member by typing the email address of someone who already has a user. No email sending and no password reset.

*Result: the agent's suggestion was right.*

**A4: Stay signed in for 14 days from last use, even after closing the browser**

> Email and password stored in our own database. No external sign-in and no separate identity server. Otherwise choose what is most secure for a browser application.

*Result: the suggestion was corrected.*

**A5: Removing a card deletes it permanently with no confirmation**

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently.

*Result: the suggestion was corrected.*

**A6: Boards, lists and labels can't be deleted**

> A list can only be removed when it has no cards left in it. Two roles. The owner manages the members and can delete the board. Members can do everything else.

*Result: the suggestion was corrected.*

**A7: A new board starts with no lists and no labels**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**A8: Cancel and Esc in the card dialog discard changes without asking**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**A9: Checklist items can be added, ticked and removed but not renamed**

> One checklist per card. Items can be added, ticked, renamed and removed. No assignees or dates on items.

*Result: the suggestion was corrected.*

**A10: A card is overdue from the day after its due date, in every list**

> A date without a time. A card is overdue from the day after its due date. No reminders.

*Result: the agent's suggestion was right.*

**A11: Text filter searches card titles only**

> Text searches title and description. With several labels selected, show cards that have any of them. The filter does not need to be saved.

*Result: the suggestion was corrected.*

**A12: Reorder lists with Move left/right in the list menu, no dragging**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**A13: On a phone, lists scroll sideways and the card dialog is one column; no touch dragging**

> Desktop first. It should work down to a width of 1024 pixels. Current versions of Chrome, Edge and Firefox.

*Result: the agent's suggestion was right.*

**A14: The no-overwrite rule also covers dragging a card and renaming a list or label**

> If someone else changed the card in the meantime, do not overwrite their change. Tell the user and let them reload.

*Result: the agent's suggestion was right.*

**A15: Character limits for names, titles and descriptions**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*


## 8. After 8 minutes

**You said the owner can delete a board, and that nothing is deleted permanently. Should a deleted board disappear for everyone, while its owner can still see it under "Deleted boards" and restore it?**
- Owner can restore (Recommended)
- No restore screen

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently. Two roles. The owner manages the members and can delete the board. Members can do everything else.

*Result: the agent's suggestion was right.*

**Should removing a checklist item delete it for good, so that "nothing is deleted permanently" covers boards, lists and cards only? An item is just a short text and a tick.**
- Delete the item (Recommended)
- Keep and restore items

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently. One checklist per card. Items can be added, ticked, renamed and removed. No assignees or dates on items.

*Result: another option was chosen.*


## 9. After 9 minutes

**B1: Deleted boards are visible to the owner under 'Deleted boards' and can be restored?**

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently.

*Result: the agent's suggestion was right.*

**B2: Removed checklist items are kept in the database with no on-screen restore?**

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently. One checklist per card. Items can be added, ticked, renamed and removed. No assignees or dates on items.

*Result: the agent's suggestion was right.*

**B3: Every member can view archived cards and restore them to their old list?**

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently. Two roles. The owner manages the members and can delete the board. Members can do everything else.

*Result: the agent's suggestion was right.*

**B4: Lists holding only archived cards can be removed, and those cards are later restored to the first list?**

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently. A list can only be removed when it has no cards left in it.

*Result: the agent's suggestion was right.*

**B5: Removed lists are kept in the database with no restore screen?**

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently. A list can only be removed when it has no cards left in it.

*Result: the agent's suggestion was right.*

**B6: The owner is asked to confirm before deleting a board?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**B7: Sign-in ends after 30 idle minutes, after 8 hours, or on closing the browser?**

> Email and password stored in our own database. No external sign-in and no separate identity server. Otherwise choose what is most secure for a browser application.

*Result: the agent's suggestion was right.*

**B8: Signing out ends the session on the server too?**

> Email and password stored in our own database. No external sign-in and no separate identity server. Otherwise choose what is most secure for a browser application.

*Result: the agent's suggestion was right.*

**B9: Removing a member also unassigns them from the board's cards?**

> A card can have several assignees, and only members of the board.

*Result: the agent's suggestion was right.*

**B10: The owner is the board's creator, exactly one, with no handover?**

> Two roles. The owner manages the members and can delete the board. Members can do everything else.

*Result: the agent's suggestion was right.*

**B11: Labels can't be deleted and boards can't be renamed?**

> Not part of this version. Please build only what is in TASK.md.

*Result: the agent's suggestion was right.*


## 10. After 11 minutes

**Should I post this story as journal/task-board/story.md and commit it on main, or what should change?**

> Looks good to me. Go ahead.

*Result: approved.*


## 11. After 12 minutes

The human typed the next command: `/nib:vibe The newest user story in the issue tracker.`

## 12. After 153 minutes

**How should I land the branch: merge into main (recommended; also mark story done and remove worktree), or leave it for now?**

> Commit locally in sensible steps and leave the finished work on the branch that was checked out at the start. Do not push anything.

*Result: the agent's suggestion was right.*
