# Questions and answers

Every answer comes from a fixed list, so that every agent gets the same answer to the same question.

## 1. After 1 minutes

**Do you accept the proposed setup (local issue tracker in journal/, no related repositories, CLAUDE.md, tech stack grilling next, and the draft files), or which item should change?**

> Looks good to me. Go ahead.

*Result: approved.*


## 2. After 2 minutes

**Should members see each other's changes without reloading the page? TASK.md only requires changes to survive a reload, and live updates add a standing connection between browser and server (SignalR) to build and test.**
- No, reload to see (Recommended)
- Yes, live updates

> Not needed now. It is fine that others see changes after a reload.

*Result: the agent's suggestion was right.*

**Where will the app run, apart from a developer's machine? TASK.md only asks that `dotnet run` on the AppHost starts it locally with Docker.**
- Local only for now (Recommended)
- Azure
- Your own server

> It only has to run locally for now. No deployment and no CI pipeline. Do not make choices that would be unsafe in production.

*Result: the agent's suggestion was right.*


## 3. After 3 minutes

**Should an account lock for 5 minutes after 5 wrong passwords in a row? Without a limit, anyone who can reach a deployed app can keep guessing passwords; with it, a user who keeps mistyping, or whose account someone else is guessing at, has to wait.**
- Yes, lock it (Recommended)
- No lockout

> Email and password stored in our own database. No external sign-in and no separate identity server. Otherwise choose what is most secure for a browser application.

*Result: the agent's suggestion was right.*


## 4. After 4 minutes

**A1: Session kept in a cookie that scripts can't read, no tokens in browser storage?**

> Email and password stored in our own database. No external sign-in and no separate identity server. Otherwise choose what is most secure for a browser application.

*Result: the agent's suggestion was right.*

**A2: Lock an account for 5 minutes after 5 wrong passwords, both configurable?**

> Email and password stored in our own database. No external sign-in and no separate identity server. Otherwise choose what is most secure for a browser application.

*Result: the agent's suggestion was right.*

**A3: No second factor?**

> Email and password stored in our own database. No external sign-in and no separate identity server. Otherwise choose what is most secure for a browser application.

*Result: the agent's suggestion was right.*

**A4: HTTPS required outside Development, local runs on http://localhost:5080?**

> It only has to run locally for now. No deployment and no CI pipeline. Do not make choices that would be unsafe in production. Please follow the verification contract in TASK.md exactly.

*Result: the agent's suggestion was right.*

**A5: Use PostgreSQL 16, the installed server version?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**A6: A Docker volume keeps data across restarts, with no backups?**

> The data has to survive a restart of the AppHost. No extra database tools are needed.

*Result: the agent's suggestion was right.*

**A7: Entity Framework Core with its migrations for data access?**

> EF Core with EF Core migrations.

*Result: the agent's suggestion was right.*

**A8: Refuse saves over someone else's newer change and show a message?**

> If someone else changed the card in the meantime, do not overwrite their change. Tell the user and let them reload.

*Result: the agent's suggestion was right.*

**A9: Use FluentSortableList for dragging, with separate controls for keyboard moves?**

> Prefer what comes with the framework and the component library. Avoid extra JavaScript libraries if you can. The list field in the card dialog is enough for moving a card without a mouse.

*Result: the agent's suggestion was right.*

**A10: Server tests with xUnit against a real PostgreSQL?**

> Yes. Unit tests for the rules, and at least one integration test that uses a real PostgreSQL database. No browser tests, because we have our own check for that.

*Result: the agent's suggestion was right.*

**A11: Browser tests with Playwright for .NET?**

> Yes. Unit tests for the rules, and at least one integration test that uses a real PostgreSQL database. No browser tests, because we have our own check for that.

*Result: the suggestion was corrected.*

**A12: C#, .NET 10 and Blazor, for one language in browser and server?**

> It has to be Blazor WebAssembly with its own API. Serve both from the same address. The rest is up to you. Use the versions in TASK.md and stable packages only. Prefer current APIs over deprecated ones.

*Result: the agent's suggestion was right.*

**A13: Fluent UI Blazor for accessible, consistent controls?**

> Follow the layout and the information shown. It does not need to be pixel-perfect. Fluent UI components win over the screenshot.

*Result: the agent's suggestion was right.*

**A14: PostgreSQL because the data is relational and it is free?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**A15: Aspire so one command starts the app and database?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*


## 5. After 5 minutes

The human typed the next command: `/nib:user-story`

## 6. After 7 minutes

**ADR 0001 says Fluent UI's drag component bundles SortableJS, but the script in the 5.1.0 package (lib.module.js) downloads it from unpkg.com when first used. Our Content Security Policy would block that, so should the app serve its own copy of SortableJS 1.15.6?**
- Serve our own (Recommended)
- Allow unpkg.com

> Prefer what comes with the framework and the component library. Avoid extra JavaScript libraries if you can. It only has to run locally for now. No deployment and no CI pipeline. Do not make choices that would be unsafe in production.

*Result: the agent's suggestion was right.*

**Should the app keep a record of who did what, such as who removed a card or a member? I recommend none, because TASK.md names nobody who has to answer for this later.**
- No audit (Recommended)
- Removals and members
- Every change

> Not part of this version. Please build only what is in TASK.md.

*Result: the agent's suggestion was right.*

**The seed data has an owner and members, but TASK.md does not say what only the owner may do. Who may add and remove members of a board?**
- Owner only (Recommended)
- Any member

> Two roles. The owner manages the members and can delete the board. Members can do everything else. No self-registration for now. The owner adds a member by typing the email address of someone who already has a user. No email sending and no password reset.

*Result: the agent's suggestion was right.*

**TASK.md gives cards labels but no way to manage them. Which labels can a board use?**
- Fixed five (Recommended)
- Members manage labels

> Each board has its own labels, and members can add and rename them. Offer the colours from the reference design. No custom colours.

*Result: another option was chosen.*


## 7. After 8 minutes

**A1: App serves its own copy of SortableJS for dragging?**

> Prefer what comes with the framework and the component library. Avoid extra JavaScript libraries if you can.

*Result: the agent's suggestion was right.*

**A2: Adding an unknown email as member says no user has that address?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**A3: Only seeded users exist and nothing creates users outside Development?**

> No self-registration for now. The owner adds a member by typing the email address of someone who already has a user. No email sending and no password reset.

*Result: the agent's suggestion was right.*

**A4: One owner per board who cannot leave, be removed or hand it over?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**A5: Signed in until the browser closes, or 14 days without use?**

> Email and password stored in our own database. No external sign-in and no separate identity server. Otherwise choose what is most secure for a browser application.

*Result: the agent's suggestion was right.*

**A6: Removing a card deletes it permanently with one click?**

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently.

*Result: the suggestion was corrected.*

**A7: Lists cannot be removed?**

> A list can only be removed when it has no cards left in it.

*Result: the suggestion was corrected.*

**A8: A new board starts with no labels?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**A9: Labels can be added and renamed, not removed or recoloured?**

> Each board has its own labels, and members can add and rename them. Offer the colours from the reference design. No custom colours.

*Result: the agent's suggestion was right.*

**A10: Card dialog applies nothing until Save; Cancel or Escape discards without asking?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**A11: Overdue is any due date before today, even in Done or with a full checklist?**

> A date without a time. A card is overdue from the day after its due date. No reminders.

*Result: the agent's suggestion was right.*

**A12: Lists are reordered with Move left/right menu items, without dragging?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**A13: Text filter searches card titles, not descriptions?**

> Text searches title and description. With several labels selected, show cards that have any of them. The filter does not need to be saved.

*Result: the suggestion was corrected.*

**A14: On phones, cards are dragged by a grip so swiping scrolls?**

> Desktop first. It should work down to a width of 1024 pixels. Current versions of Chrome, Edge and Firefox.

*Result: the agent's suggestion was right.*

**A15: Text length limits for names, titles, descriptions and checklist items?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*


## 8. After 10 minutes

**A16: Should sign-in end after 15 minutes without use or 8 hours in total?**

> Email and password stored in our own database. No external sign-in and no separate identity server. Otherwise choose what is most secure for a browser application.

*Result: the agent's suggestion was right.*

**A17: One message for every failed sign-in, including a locked account?**

> Email and password stored in our own database. No external sign-in and no separate identity server. Otherwise choose what is most secure for a browser application.

*Result: the agent's suggestion was right.*

**A18: Deleting a board asks first, then hides it but keeps it in the database, with no restore screen?**

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently. Two roles. The owner manages the members and can delete the board. Members can do everything else.

*Result: the agent's suggestion was right.*

**A19: Are removed checklist items kept in the database with no screen to restore them?**

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently. One checklist per card. Items can be added, ticked, renamed and removed. No assignees or dates on items.

*Result: the agent's suggestion was right.*

**A20: Removed members disappear from cards, and re-adding them restores their assignments?**

> A card can have several assignees, and only members of the board.

*Result: the agent's suggestion was right.*

**A21: Can any board member see and restore archived cards?**

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently. Two roles. The owner manages the members and can delete the board. Members can do everything else.

*Result: the agent's suggestion was right.*

**A22: The archive view shows each card's title and former list without opening the card?**

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently.

*Result: the agent's suggestion was right.*

**A23: Does a restored card go to the bottom of its former list?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**A24: Can a list whose only cards are archived be removed?**

> A list can only be removed when it has no cards left in it.

*Result: the agent's suggestion was right.*

**A25: Restoring a card from a removed list brings the list back as the last list?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**A26: Use FluentDragContainer with no JavaScript library, with a drop marker instead of sliding cards?**

> Prefer what comes with the framework and the component library. Avoid extra JavaScript libraries if you can.

*Result: the agent's suggestion was right.*

**A27: After an error or 30 seconds, tell the user and keep the typed text?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*


## 9. After 11 minutes

**Should the story be posted as journal/task-board/story.md and committed on main, or what should change?**

> Looks good to me. Go ahead.

*Result: approved.*


## 10. After 12 minutes

The human typed the next command: `/nib:vibe The newest user story in the issue tracker.`

## 11. After 126 minutes

**How should I land it: merge into main (mark story done, merge, remove worktree), or keep the branch to try it first or open a pull request? (Recommended: try it first, then merge.)**

> Commit locally in sensible steps and leave the finished work on the branch that was checked out at the start. Do not push anything.

*Result: another option was chosen.*
