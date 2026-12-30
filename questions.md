# Questions and answers

Every answer comes from a fixed list, so that every agent gets the same answer to the same question.

## 1. After 2 minutes

**Q1: Should Viewers only read comments, not write them?**

> Viewers cannot write comments. They only read them.

*Result: the agent's suggestion was right.*

**Q2: Should Viewers be impossible to assign, and should demoting an Editor to Viewer unassign them from all cards?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**Q3: Should a Viewer's card dialog show plain text without the editing test ids and with only a Close button?**

> Three roles: owner, editor and viewer. The owner manages the members and their roles, and can delete the board. Editors can do everything else. Viewers only read.

*Result: the agent's suggestion was right.*

**Q4: Should Viewers see the archived cards list without the Restore button?**

> Removing a card archives it. I want to be able to see archived cards and restore them. Nothing is deleted permanently. Three roles: owner, editor and viewer. The owner manages the members and their roles, and can delete the board. Editors can do everything else. Viewers only read.

*Result: the agent's suggestion was right.*

**Q5: Should comments be impossible to edit or delete, even for the Owner?**

> People can delete their own comments, and the owner of the board can delete any comment. Comments cannot be edited.

*Result: the suggestion was corrected.*

**Q6: Should comments read oldest first, with the input below?**

> Plain text, with line breaks kept. The oldest comment comes first. The rest is up to you.

*Result: the agent's suggestion was right.*

**Q7: When someone else changes an open card, should the user see new comments, keep their typing and get a notice with Reload, while untouched fields just update?**

> Never throw away what someone is typing. Keep the input, tell them that the card was changed by someone else, and let them load the new version.

*Result: the agent's suggestion was right.*

**Q8: Should live updates work by polling every 2 seconds?**

> Use what comes with ASP.NET Core. I do not mind how it works, as long as changes arrive within 5 seconds.

*Result: the agent's suggestion was right.*

**Q9: Should Dave be added as Viewer only when the Dave user is first created, so that removing him survives a restart?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**Q10: Are the smaller defaults on roles, comments, live update scope and losing rights all right?**

> Three roles: owner, editor and viewer. The owner manages the members and their roles, and can delete the board. Editors can do everything else. Viewers only read. Plain text, with line breaks kept. The oldest comment comes first. The rest is up to you. It applies at once. Someone who is removed no longer gets updates and is taken away from the board. Someone who becomes a viewer can no longer change anything.

*Result: the agent's suggestion was right.*


## 2. After 4 minutes

**Q11: Should typed text stay on screen, with a reason shown, when the user can still see the board but can no longer save (made Viewer, list removed), and be lost only when they can no longer see the board (removed, board deleted, signed out)?**

> Never throw away what someone is typing. Keep the input, tell them that the card was changed by someone else, and let them load the new version. It applies at once. Someone who is removed no longer gets updates and is taken away from the board. Someone who becomes a viewer can no longer change anything.

*Result: the agent's suggestion was right.*

**Q12: When Save is pressed with an unposted comment, should the dialog stay open and ask to post or clear it first, with Cancel and Escape still discarding it?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*


## 3. After 4 minutes

The human typed the next command: `/mattpocock-skills:to-spec`

## 4. After 5 minutes

**Are these two test places (server from outside with real PostgreSQL, and shared rules without a database) enough, without browser tests?**

> Yes. Unit tests for the rules, and at least one integration test that uses a real PostgreSQL database. No browser tests, because we have our own check for that.

*Result: the agent's suggestion was right.*


## 5. After 7 minutes

The human typed the next command: `/mattpocock-skills:to-tickets`

## 6. After 8 minutes

**Is the proposed 8-ticket split (size, blocking links, merges or splits) acceptable, so the tickets can be written to the issue folder?**

> Looks good to me. Go ahead.

*Result: approved.*


## 7. After 9 minutes

The human typed the next command: `/mattpocock-skills:implement-spec The newest spec in the issue tracker.`
