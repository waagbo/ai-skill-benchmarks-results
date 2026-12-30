# Decisions: comments, viewers and live updates

**Superseded by `spec.md` in this folder.** Where the two differ, the spec wins.

Agreed with the product owner while going through `FOLLOW-UP.md`. This is not the spec, and nothing is built yet.
`TASK.md` and `FOLLOW-UP.md` still apply, and terms are in `GLOSSARY.md`. Where this differs from
`.scratch/task-board/spec.md`, this is later: live updates were out of scope there.

## Roles

- The Owner manages Members and their roles, and can delete the Board. Editors do everything else. Viewers only read.
- Today's Members become Editors. A new Member is an Editor unless the Owner chooses Viewer. The Owner's role is fixed.
- A Viewer cannot comment or be an Assignee. Making an Editor a Viewer unassigns them from every Card on the Board,
  Archived cards included, as removing a Member does.
- A role change or removal applies at once.

## What a Viewer sees

- The whole Board, with no control that changes it. They can filter and see the Members.
- The card dialog shows plain text and only a Close button: no `card-dialog-title`, `-description`, `-list`, `-save`
  or `-remove`, and no `comment-input` or `comment-submit`.
- They can see the Archived cards, but not restore them.

The card dialog point is our reading of "Viewers only read". The product owner was shown it and did not correct it.

## Comments

- Plain text with line breaks kept, at most 5,000 characters. Oldest first, with the input below.
- The time shows like "28 Dec, 14:05", in the reader's local time.
- Never edited. An Owner or Editor can delete their own, and the Owner can delete any. A Viewer can delete none.
- Deleting asks for confirmation. A Deleted comment is kept (ADR-0001), and is neither shown nor counted.
- A removed Member's comments stay, with their name.
- Adding or deleting a comment does not change the Card's version, so it never gets a Save refused.
- Save with unposted text in the comment field: the dialog stays open and asks to post or clear it first. Cancel and
  Escape discard it, like other unsaved changes.

## Live updates

- Use SignalR. The product owner asked for what comes with ASP.NET Core, with changes arriving within 5 seconds.
- They cover an open Board and its dialogs, not the board overview.
- A dialog with nothing typed in it updates by itself.
- Never throw away what someone is typing:
  - Card changed by someone else: keep the input, say so, and let them load the new version.
  - They can still see the Board but can no longer save (made a Viewer, Card archived, List removed while they add a
    Card to it): the text stays on screen to be copied, with why it cannot be saved.
  - They can no longer see the Board (removed, Board deleted, signed out): they are taken away at once, get no more
    updates, and the typed text is lost.

## Existing data

- In `Development`, Dave is created only if no Dave User exists. He is then added as Viewer to every Board called
  *Website relaunch* that Alice owns and has not deleted. If there is none, he is on no Board. Once he exists,
  start-up changes nothing for him.
