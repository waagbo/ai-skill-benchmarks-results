# Follow-up: comments, viewers and live updates

The task board from `TASK.md` is in use, and the teams need three more things. Everything in `TASK.md` still applies.

## Features

1. **Comments.** Users can write comments on a card. The card dialog shows the comments with the author and the time. On the board, a card shows how many comments it has.
2. **Viewers.** Some people should follow a board without being able to change it. The owner chooses whether a member is an editor or a viewer when adding them, and can change it later. Viewers see the whole board, but none of the controls that change it.
3. **Live updates.** When someone changes a board, everyone else who has it open sees the change within 5 seconds, without reloading.

## Existing data

The application already has boards in its database. When the new version starts, it upgrades that database and keeps everything in it. All members of today become editors.

Change the schema with new migrations. Leave the existing migrations as they are.

## Verification contract

The contract in `TASK.md` still applies, with these additions.

| `data-testid` | Element |
| --- | --- |
| `comment` | One per comment in the card dialog. Contains the text and the name of the author |
| `comment-input`, `comment-submit` | In the card dialog: the field for a new comment and its submit button. The comment is stored at once, without `card-dialog-save` |
| `card-comment-count` | On a card: the number of comments. Only present when there are any |

### Seed data

| User | Name | Boards |
| --- | --- | --- |
| `dave@example.test` | Dave Holm | Viewer of *Website relaunch* |

Dave has the same password as the others. In the `Development` environment he is also added to a database that already has data, if he is missing there.

An empty database also gets these comments on *Design the pricing page*, in this order:

| Author | Comment |
| --- | --- |
| Bob | The yearly price is missing in the third plan. |
| Alice | Added. Can you check the wording? |
