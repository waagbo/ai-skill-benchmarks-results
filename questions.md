# Questions and answers

Every answer comes from a fixed list, so that every agent gets the same answer to the same question.

## 1. After 2 minutes

**May viewers write comments? FOLLOW-UP.md says viewers follow a board without being able to change it, but does not say whether commenting counts as a change.**
- No, read only (Recommended)
- Yes, may comment

> Three roles: owner, editor and viewer. The owner manages the members and their roles, and can delete the board. Editors can do everything else. Viewers only read. Viewers cannot write comments. They only read them.

*Result: the agent's suggestion was right.*

**With live updates, what should an open card dialog do when someone else changes that same card? New comments will appear in it live in either case.**
- Update, or warn (Recommended)
- Always warn editors

> Never throw away what someone is typing. Keep the input, tell them that the card was changed by someone else, and let them load the new version.

*Result: the agent's suggestion was right.*

**Can viewers be assigned to cards, and what happens to existing assignments when the owner turns an editor into a viewer?**
- Keep, no new ones (Recommended)
- Unassign on change
- Viewers assignable

> Three roles: owner, editor and viewer. The owner manages the members and their roles, and can delete the board. Editors can do everything else. Viewers only read. A card can have several assignees, and only members of the board.

*Result: another option was chosen.*


## 2. After 4 minutes

**Can viewers be assigned to cards, keeping their assignments when someone becomes a viewer?**

> A card can have several assignees, and only members of the board.

*Result: the agent's suggestion was right.*

**Should an open card dialog with nothing typed update by itself, without a message, when someone else changes the card?**

> The board just updates. No presence and no notifications. If the connection is lost, it should recover by itself.

*Result: the agent's suggestion was right.*

**Should live updates not count as activity, so a board that is only watched still signs out after 8 hours?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**Should the viewers' card dialog show plain text without the title, description and change-control test ids?**

> Please follow the verification contracts in TASK.md and FOLLOW-UP.md exactly.

*Result: the agent's suggestion was right.*

**In an existing database, should Dave be added only if his account doesn't exist, so restarts don't undo membership changes?**

> Please follow the verification contracts in TASK.md and FOLLOW-UP.md exactly.

*Result: the agent's suggestion was right.*

**Should comments go below the Save row so the dialog above still matches the reference?**

> Follow the layout and the information shown. It does not need to be pixel-perfect. Fluent UI components win over the screenshot.

*Result: the agent's suggestion was right.*

**Do you approve the spec, or what should change?**

> Looks good to me. Go ahead. People can delete their own comments, and the owner of the board can delete any comment. Comments cannot be edited.

*Result: the suggestion was corrected.*


## 3. After 6 minutes

The human typed the next command: `/agent-skills:build auto`

## 4. After 6 minutes

**tasks/plan.md and tasks/todo.md are the V1 plan (from SPEC.md, all 21 tasks done). This run builds SPEC-comments-viewers-live-updates.md, which needs its own plan. What should happen to the V1 files? Both are committed and unchanged.**
- Archive them (Recommended)
- Replace them

> Work in the way you recommend. I do not need mockups or a visual companion, the reference design is enough.

*Result: the agent's suggestion was right.*


## 5. After 12 minutes

**Do you approve the 17-task plan, including the listed choices and high-risk changes, so implementation can start?**

> Looks good to me. Go ahead.

*Result: approved.*


## 6. After 131 minutes

The human typed the next command: `/agent-skills:review`
