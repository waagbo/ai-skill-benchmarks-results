# User stories

What users can do, what is built, and which tests cover it.

## Visitor

### US-1: Sign in and out

As a user, I want to sign in with email and password, so that only I use my account.

**Status:** implemented

| Criterion | Built | Tests |
| --------- | ----- | ----- |
| Nothing except the sign-in page is available without signing in | yes | Integration: `Without_signing_in_the_api_answers_401` |
| A wrong password or an unknown email address is refused in the same way | yes | Integration: `A_wrong_password_or_unknown_email_is_refused_alike` |
| Sign out ends the session | yes | Integration: `The_session_cookie_is_http_only_and_same_site_and_ends_at_sign_out` |

## Member

### US-2: See and create boards

As a member, I want an overview of my boards, so that I can open one or start a new one.

**Status:** implemented

| Criterion | Built | Tests |
| --------- | ----- | ----- |
| The overview shows only my boards | yes | Integration: `Users_see_only_their_own_boards` |
| Only members can see or change a board | yes | Integration: `Someone_who_is_not_a_member_learns_nothing_and_changes_nothing`, `A_member_edits_content_and_a_stranger_cannot` |
| I can create a board, and I am its owner | yes | by hand: [Lists, labels and members](testing.md#lists-labels-and-members) |

### US-3: Organise lists

As a member, I want lists in an order that I choose, so that the board shows our process.

**Status:** implemented

| Criterion | Built | Tests |
| --------- | ----- | ----- |
| I can add, rename and reorder lists | yes | Integration: `Lists_are_added_renamed_and_reordered` |

### US-4: Add and move cards

As a member, I want to add cards and move them, so that the board shows the progress.

**Status:** implemented

| Criterion | Built | Tests |
| --------- | ----- | ----- |
| I can add a card to each list and move it within and between lists | yes | Integration: `Cards_move_within_and_between_lists` |
| A dropped card takes the place of the card below the pointer | yes | Unit: `A_dropped_card_takes_the_place_of_the_card_it_is_dropped_on`; by hand: [Board and cards](testing.md#board-and-cards) |
| I can move a card without a mouse | yes | by hand: [Board and cards](testing.md#board-and-cards) |
| Changes at the same time lose no card | yes | Integration: `Changes_at_the_same_time_keep_every_card_once` |

### US-5: Edit a card

As a member, I want to see and edit all fields of a card, so that the team knows what to do.

**Status:** implemented

| Criterion | Built | Tests |
| --------- | ----- | ----- |
| The dialog saves title, description, due date, labels, checklist, assignees and list together | yes | Integration: `The_card_dialog_saves_every_field_at_once` |
| A refused save changes nothing | yes | Integration: `A_refused_save_changes_nothing` |
| My save cannot overwrite a newer change | yes | Integration: `A_save_based_on_old_content_is_refused_but_a_move_does_not_make_it_old` |
| The application asks before it discards my edits | yes | by hand: [Board and cards](testing.md#board-and-cards) |

### US-6: Read the board at a glance

As a member, I want cards that show their state, so that I see what needs attention.

**Status:** implemented

| Criterion | Built | Tests |
| --------- | ----- | ----- |
| Cards show labels with a colour and a name | yes | by hand: [Board and cards](testing.md#board-and-cards) |
| Overdue cards stand out and say "overdue" | yes | Unit: `A_card_is_overdue_only_after_its_due_date`; by hand: [Board and cards](testing.md#board-and-cards) |
| Cards show checklist progress and assignees | yes | Unit: `Checklist_progress_counts_done_items`; by hand: [Board and cards](testing.md#board-and-cards) |
| I can filter cards by text and by label | yes | Unit: `Text_filter_searches_title_and_description_ignoring_case`, `Label_filter_keeps_cards_with_any_selected_label`, `Text_and_label_filters_must_both_match` |

### US-7: Remove and restore cards

As a member, I want removed cards to go to an archive, so that a mistake loses nothing.

**Status:** implemented

| Criterion | Built | Tests |
| --------- | ----- | ----- |
| A removed card leaves the board and I can restore it | yes | Integration: `Removing_a_card_archives_it_and_it_can_be_restored` |
| An archived card cannot be changed | yes | Integration: `An_archived_card_cannot_be_saved_or_moved` |

### US-8: Maintain the labels of a board

As a member, I want to add and rename labels, so that they fit our work.

**Status:** implemented

| Criterion | Built | Tests |
| --------- | ----- | ----- |
| I can add and rename labels, with the colours of the design | yes | Integration: `Members_add_and_rename_labels_with_distinct_names` |
| Two labels of one board cannot have the same name | yes | Integration: `Members_add_and_rename_labels_with_distinct_names` |

## Owner

### US-9: Manage a board

As the owner, I want to decide who is a member, so that only the correct people see the board.

**Status:** implemented

| Criterion | Built | Tests |
| --------- | ----- | ----- |
| I add an existing user by email address, and I can remove a member | yes | Integration: `The_owner_adds_and_removes_members_by_email` |
| Members cannot manage members or delete the board | yes | Integration: `A_member_cannot_manage_members_or_delete_the_board` |
| Nobody can remove the owner | yes | Integration: `The_owner_cannot_be_removed` |
| I can delete the board, and it is gone for all members | yes | Integration: `A_deleted_board_is_gone_for_everyone` |
