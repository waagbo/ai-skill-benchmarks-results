# 01: Comments on a Card

**What to build:** A Member who can change the Board writes a Comment in the card dialog. It is stored at once, without saving the Card, and shows with its author and time below the Checklist, oldest first. Each Card on the Board shows how many Comments it has. Part of the comments-viewers-live-updates spec. Deleting Comments is ticket 05, and what a Viewer sees is ticket 04.

**Blocked by:** None (can start immediately)

**Status:** resolved

- [ ] The card dialog lists the Card's Comments oldest first, each with its author's name, its time (like "28 Dec, 14:05", in the reader's local time) and its text
- [ ] Below them a multi-line field and a submit button add a Comment, which is stored at once; Enter starts a new line
- [ ] The text is shown as plain text with line breaks kept; surrounding white space is dropped
- [ ] An empty Comment, one over 5,000 characters, or one on a Card no longer on the Board is refused, and what was typed is kept
- [ ] A Card shows its number of Comments only when it has any
- [ ] `comment`, `comment-input`, `comment-submit` and `card-comment-count` are as the verification contract in `FOLLOW-UP.md` says
- [ ] Save with unposted text in the comment field keeps the dialog open and asks to post or clear it; Cancel and Escape discard it
- [ ] Adding a Comment does not change the Card's version, so a Save from a dialog opened before it is not refused
- [ ] Comments of a removed Member stay, with their name
- [ ] There is no way to edit a Comment
- [ ] Reading a Board gives the number of Comments per Card, not the Comments themselves; non-Members can neither read nor add them
- [ ] The schema changes through a new migration, and the existing migrations are unchanged
- [ ] An empty database in `Development` is seeded with the two Comments from `FOLLOW-UP.md`, Bob's first
- [ ] Interactive elements are Fluent UI components
- [ ] Integration tests against a real PostgreSQL database cover adding, reading, counting, refusals, the unchanged version and the seed

## Comments

Resolved on branch `comments-viewers-live-updates`.
