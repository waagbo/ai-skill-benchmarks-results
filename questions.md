# Questions and answers

Every answer comes from a fixed list, so that every agent gets the same answer to the same question.

## 1. After 2 minutes

**Should Member mean anyone on a Board with exactly one role: Owner, Editor or Viewer?**

> Three roles: owner, editor and viewer. The owner manages the members and their roles, and can delete the board. Editors can do everything else. Viewers only read.

*Result: the agent's suggestion was right.*

**Should viewers be unable to write comments?**

> Viewers cannot write comments. They only read them.

*Result: the agent's suggestion was right.*

**Should only Owner and Editors be assignable to cards, unassigning someone who becomes a Viewer?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**Should viewers see the card dialog as plain text with only Close, without the editable-field test ids?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**Should comments be permanent, with no editing or removing by anyone?**

> People can delete their own comments, and the owner of the board can delete any comment. Comments cannot be edited.

*Result: the suggestion was corrected.*

**Does 'if Dave is missing' mean no User dave@example.test exists, so he is created once as a Viewer and left alone afterwards?**

> No preference from my side. Go with what you recommend.

*Result: left to the agent.*

**Should the server push a board-changed signal via SignalR rather than browsers polling?**

> Use what comes with ASP.NET Core. I do not mind how it works, as long as changes arrive within 5 seconds.

*Result: the agent's suggestion was right.*

**How should an open card dialog behave when someone else changes or removes the card?**

> If someone else changed the card in the meantime, do not overwrite their change. Tell the user and let them reload. Never throw away what someone is typing. Keep the input, tell them that the card was changed by someone else, and let them load the new version.

*Result: the agent's suggestion was right.*

**Are the smaller defaults (comment order, time format, length, unsent text, removed members' comments, default role, viewer dialogs, updates during drag) all fine?**

> Plain text, with line breaks kept. The oldest comment comes first. The rest is up to you.

*Result: the agent's suggestion was right.*


## 2. After 3 minutes

**If someone else changes an open card and you haven't typed or changed anything, should the dialog update itself with no notice?**

> Never throw away what someone is typing. Keep the input, tell them that the card was changed by someone else, and let them load the new version. The board just updates. No presence and no notifications. If the connection is lost, it should recover by itself.

*Result: the agent's suggestion was right.*

**Should a typed but unsubmitted comment be kept and shown again the next time the card is opened (after Save, Cancel or Escape), until page reload?**

> Never throw away what someone is typing. Keep the input, tell them that the card was changed by someone else, and let them load the new version.

*Result: the agent's suggestion was right.*

**If the user loses the right to change while typing, should the card dialog stay open with the text there to copy, while short one-line fields simply close?**

> Never throw away what someone is typing. Keep the input, tell them that the card was changed by someone else, and let them load the new version. It applies at once. Someone who is removed no longer gets updates and is taken away from the board. Someone who becomes a viewer can no longer change anything.

*Result: the suggestion was corrected.*


## 3. After 4 minutes

The human typed the next command: `/mattpocock-skills:to-spec`

## 4. After 4 minutes

**Confirm the test seams: server tests against real PostgreSQL plus unit tests of the role rules, with no browser tests in the repository?**

> Yes. Unit tests for the rules, and at least one integration test that uses a real PostgreSQL database. No browser tests, because we have our own check for that.

*Result: the agent's suggestion was right.*


## 5. After 7 minutes

The human typed the next command: `/mattpocock-skills:to-tickets`

## 6. After 8 minutes

**Is the proposed ticket breakdown (size, blocking edges, merges/splits) right, so it can be published to the issue tracker?**

> Looks good to me. Go ahead.

*Result: approved.*


## 7. After 9 minutes

The human typed the next command: `/mattpocock-skills:implement-spec The newest spec in the issue tracker.`
