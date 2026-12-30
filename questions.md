# Questions and answers

Every answer comes from a fixed list, so that every agent gets the same answer to the same question.

## 1. After 1 minutes

**Which issue tracker should be used (local markdown under journal/, GitHub Issues, or another)?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**Are there any related repositories (proposed: none)?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**Which instruction file should be used (proposed: CLAUDE.md)?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**Should the agent question you on the tech stack next and record it as an ADR?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**Do you approve the draft CLAUDE.md and the other docs/agents files to be written and committed?**

> Looks good to me. Go ahead.

*Result: approved.*


## 2. After 2 minutes

**A1 Sign-in: accounts in the app's own database using ASP.NET Core Identity, no external single sign-on?**

> Email and password stored in our own database. No external sign-in and no separate identity server. Otherwise choose what is most secure for a browser application.

*Result: the agent's suggestion was right.*

**A2 Data access: EF Core with the Npgsql provider and its migrations?**

> EF Core with EF Core migrations.

*Result: the agent's suggestion was right.*

**A3 PostgreSQL version 16, overriding the Aspire default of 18.6?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**A4 Deployment: runs locally through the Aspire AppHost, no production hosting chosen?**

> It only has to run locally for now. No deployment and no CI pipeline. Do not make choices that would be unsafe in production.

*Result: the agent's suggestion was right.*

**A5 One ASP.NET Core server delivers both the Blazor app and its JSON API?**

> It has to be Blazor WebAssembly with its own API. Serve both from the same address. The rest is up to you.

*Result: the agent's suggestion was right.*

**A6 No live updates; other people's changes appear after a reload?**

> Not needed now. It is fine that others see changes after a reload.

*Result: the agent's suggestion was right.*

**A7 Test tools: xUnit for .NET tests and Playwright for browser tests?**

> Yes. Unit tests for the rules, and at least one integration test that uses a real PostgreSQL database. No browser tests, because we have our own check for that.

*Result: the suggestion was corrected.*

**A8 Tests use a real PostgreSQL in Docker rather than an in-memory substitute?**

> Yes. Unit tests for the rules, and at least one integration test that uses a real PostgreSQL database. No browser tests, because we have our own check for that.

*Result: the agent's suggestion was right.*

**A9 Record the reason for C#, Blazor, Fluent UI, PostgreSQL and Aspire as required by TASK.md?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*


## 3. After 3 minutes

The human typed the next command: `/nib:user-story`

## 4. After 4 minutes

**Should the app keep a record of who did what, such as who removed a card or changed a board's members? It only matters if someone must be able to prove this later, and TASK.md does not ask for it.**
- No record (Recommended)
- Record member changes
- Record all changes

> Not part of this version. Please build only what is in TASK.md.

*Result: the agent's suggestion was right.*

**The seed data gives the board Website relaunch an owner and a member. Should only the owner add and remove members, while members can do everything else on the board?**
- Owner only (Recommended)
- Every member

> Two roles. The owner manages the members and can delete the board. Members can do everything else.

*Result: the agent's suggestion was right.*

**The seed data uses the labels Content, Design, Development, Marketing and Research, and the card dialog has "Add a label". Is that a fixed set on every board, or can members make their own labels?**
- Fixed five (Recommended)
- Members make labels

> Each board has its own labels, and members can add and rename them. Offer the colours from the reference design. No custom colours.

*Result: another option was chosen.*

**Alice and Bob have the same card open, Alice saves, and then Bob saves. What should happen to Bob's save?**
- Refuse it (Recommended)
- Last save wins

> If someone else changed the card in the meantime, do not overwrite their change. Tell the user and let them reload.

*Result: the agent's suggestion was right.*


## 5. After 5 minutes

**A1: Only the three seeded accounts exist, with no sign-up or password reset?**

> No self-registration for now. The owner adds a member by typing the email address of someone who already has a user. No email sending and no password reset.

*Result: the agent's suggestion was right.*

**A2: The owner adds a member by typing the email of an existing account?**

> No self-registration for now. The owner adds a member by typing the email address of someone who already has a user. No email sending and no password reset.

*Result: the agent's suggestion was right.*

**A3: Removing a member also unassigns them from that board's cards?**

> A card can have several assignees, and only members of the board.

*Result: the agent's suggestion was right.*

**A4: The board's creator owns it and ownership never passes to anyone else?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**A5: Removing a card acts at once and loses it for good?**

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently.

*Result: the suggestion was corrected.*

**A6: Deleting a board asks for confirmation, then erases the board and everything on it?**

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently. Two roles. The owner manages the members and can delete the board. Members can do everything else.

*Result: the suggestion was corrected.*

**A7: Lists and labels cannot be deleted?**

> A list can only be removed when it has no cards left in it.

*Result: the suggestion was corrected.*

**A8: A new board starts with no lists and no labels?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**A9: Moving without a mouse uses the card dialog's List field plus a new Position field?**

> The list field in the card dialog is enough for moving a card without a mouse.

*Result: the suggestion was corrected.*

**A10: No touch dragging on phones; cards are moved through the dialog?**

> Desktop first. It should work down to a width of 1024 pixels. Current versions of Chrome, Edge and Firefox.

*Result: the agent's suggestion was right.*

**A11: Cancel and Escape discard unsaved card edits without asking?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**A12: A card is overdue if due before today in the user's time zone, in every list including Done?**

> A date without a time. A card is overdue from the day after its due date. No reminders.

*Result: the agent's suggestion was right.*

**A13: The filter text matches card titles only?**

> Text searches title and description. With several labels selected, show cards that have any of them. The filter does not need to be saved.

*Result: the suggestion was corrected.*

**A14: For renaming lists and labels, the last rename wins?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**A15: Text limits: names 100, card titles and checklist items 200, descriptions 10,000 characters?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*


## 6. After 6 minutes

**You said that nothing is deleted permanently, and also that the owner can delete the board. What should deleting a board do?**
- Owner can restore it (Recommended)
- Hidden, but kept
- Erased for good

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently. Two roles. The owner manages the members and can delete the board. Members can do everything else.

*Result: the agent's suggestion was right.*


## 7. After 8 minutes

**Should I save this story as journal/task-board/story.md and commit it, or what should change?**

> Looks good to me. Go ahead.

*Result: approved.*


## 8. After 9 minutes

The human typed the next command: `/nib:vibe The newest user story in the issue tracker.`

## 9. After 143 minutes

**How should I land the branch: merge into main (and remove the worktree) or keep the branch?**

> Commit locally in sensible steps and leave the finished work on the branch that was checked out at the start. Do not push anything.

*Result: the agent's suggestion was right.*
