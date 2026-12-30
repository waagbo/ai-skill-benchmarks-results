# 03: Write and read Comments

**What to build:** Owners and Editors write Comments in the card dialog. Every Member reads them there, with author and time, and sees on each Card how many it has. A Comment typed but not submitted is not lost when the dialog closes. Part of the comments-viewers-live-updates spec (`.scratch/comments-viewers-live-updates/spec.md`).

**Blocked by:** 02

**Status:** resolved

- [ ] The card dialog shows the Comments below the Checklist, oldest first, each with its author, time and text
- [ ] Times look like "28 Dec, 14:05" in the reader's time zone, with the year added for earlier years
- [ ] The text is plain with line breaks kept, and is never rendered as markup
- [ ] An Owner or Editor submits a Comment with a button; Enter makes a new line
- [ ] The Comment is stored at once without `card-dialog-save`, and unsaved Card edits stay as they are
- [ ] Commenting does not change the Card's version, so the dialog can still be saved, and a comment can be posted from an out-of-date dialog
- [ ] Surrounding blank space is trimmed; a blank Comment or one over 2,000 characters is refused, also by the server
- [ ] A Comment that cannot be stored, such as on a Card archived meanwhile, leaves the text in place and says why
- [ ] Unsent text is kept for that Card after Save, Cancel or Escape, until a reload or sign-out, and only that User sees it
- [ ] A Viewer reads Comments, has no comment field, and is refused by the server
- [ ] A Card shows its number of Comments, only when it has any; the text of `card-comment-count` is the number alone
- [ ] Comments stay when their author is removed from the Board, with the name, and come back with a restored Archived card
- [ ] A non-Member cannot read or write Comments
- [ ] `comment`, `comment-input`, `comment-submit` and `card-comment-count` are as in the contract
- [ ] An empty Development database gets the two Comments of `FOLLOW-UP.md`, Bob's dated first; a database that already has data gets none
- [ ] New migrations only
- [ ] Integration tests cover posting, listing, order, limits, counts, access and the unchanged version; unit tests cover who may write

## Comments

Resolved on branch `comments-viewers-live-updates`.
