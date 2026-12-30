# User stories

What users can do, what is built, and which tests cover it.

## User

### US-1: Sign in and see boards

As a user, I want to sign in and see my boards, so that I can reach my team's work.

**Status:** implemented

| Criterion | Built | Tests |
| --------- | ----- | ----- |
| Anonymous users see only the sign-in page | yes | Integration: `AnonymousRequests_CannotReadBoardsOrProtectedPages`; by hand: [Sign-in and board access](testing.md#sign-in-and-board-access) |
| A wrong password is rejected | yes | Integration: `InvalidPassword_IsRejected`; Unit: `Verify_RejectsAWrongPassword` |
| Users can sign in and sign out | yes | by hand: [Sign-in and board access](testing.md#sign-in-and-board-access) |
| Users see their boards and create a board | yes | Integration: `Member_CanOrganizeListsAndCards`; by hand: [Card and list editing](testing.md#card-and-list-editing) |

## Member

### US-2: Organize lists

As a member, I want to add, rename, and reorder lists, so that the board matches our workflow.

**Status:** implemented

| Criterion | Built | Tests |
| --------- | ----- | ----- |
| Members add lists in a fixed order | yes | Integration: `Member_CanOrganizeListsAndCards`; by hand: [Card and list editing](testing.md#card-and-list-editing) |
| Members rename lists | yes | Integration: `Member_CanOrganizeListsAndCards`; by hand: [Card and list editing](testing.md#card-and-list-editing) |
| Members reorder lists | yes | Integration: `Member_CanOrganizeListsAndCards`; by hand: [Card and list editing](testing.md#card-and-list-editing) |

### US-3: Create and edit cards

As a member, I want to add and edit cards, so that I can record the work.

**Status:** implemented

| Criterion | Built | Tests |
| --------- | ----- | ----- |
| Members add a card to any list | yes | Integration: `Member_CanOrganizeListsAndCards`; by hand: [Card and list editing](testing.md#card-and-list-editing) |
| The dialog edits every card field | yes | Integration: `Member_CanOrganizeListsAndCards`; by hand: [Card and list editing](testing.md#card-and-list-editing) |
| Members remove cards | yes | Integration: `Member_CanOrganizeListsAndCards`; by hand: [Card and list editing](testing.md#card-and-list-editing) |

### US-4: Move cards

As a member, I want to move cards within and between lists, so that their position shows progress.

**Status:** implemented

| Criterion | Built | Tests |
| --------- | ----- | ----- |
| Members drag cards within and between lists | yes | by hand: [Moving and filtering cards](testing.md#moving-and-filtering-cards) |
| Members move cards with keyboard controls and the list select | yes | Integration: `Member_CanOrganizeListsAndCards`; by hand: [Moving and filtering cards](testing.md#moving-and-filtering-cards) |
| The server saves the new position | yes | Integration: `Member_CanOrganizeListsAndCards`; by hand: [Members and persistence](testing.md#members-and-persistence) |

### US-5: Understand card details

As a member, I want to see labels, due dates, checklist progress, and assignees, so that I can judge the work at a glance.

**Status:** implemented

| Criterion | Built | Tests |
| --------- | ----- | ----- |
| Labels show colour and text | yes | by hand: [Moving and filtering cards](testing.md#moving-and-filtering-cards) |
| Due dates appear and overdue cards stand out | yes | Unit: `IsOverdue_OnlyReturnsTrueBeforeToday`, `FormatDueDate_UsesTodayAndShortDate`; by hand: [Moving and filtering cards](testing.md#moving-and-filtering-cards) |
| Cards show checklist progress and assignees | yes | Unit: `ChecklistProgress_CountsDoneAndTotalItems`; by hand: [Moving and filtering cards](testing.md#moving-and-filtering-cards) |

### US-6: Filter cards

As a member, I want to filter cards by text and label, so that I can find relevant work.

**Status:** implemented

| Criterion | Built | Tests |
| --------- | ----- | ----- |
| Text filtering searches titles and descriptions without case sensitivity | yes | Unit: `Matches_IgnoresCaseAndSearchesTitleAndDescription`; by hand: [Moving and filtering cards](testing.md#moving-and-filtering-cards) |
| Label filtering shows only cards with that label | yes | Unit: `Matches_RequiresBothTextAndLabelWhenBothAreSet`; by hand: [Moving and filtering cards](testing.md#moving-and-filtering-cards) |
| Text and label filters work together | yes | Unit: `Matches_RequiresBothTextAndLabelWhenBothAreSet` |

### US-7: Keep work after reloads and restarts

As a member, I want my changes to persist, so that I do not lose work.

**Status:** implemented

| Criterion | Built | Tests |
| --------- | ----- | ----- |
| Changes survive a page reload | yes | by hand: [Card and list editing](testing.md#card-and-list-editing), [Moving and filtering cards](testing.md#moving-and-filtering-cards) |
| Changes survive an AppHost restart | yes | Integration: `Data_SurvivesAServerRestart`; by hand: [Members and persistence](testing.md#members-and-persistence) |

## Owner

### US-8: Manage board members

As an owner, I want to manage board members, so that only my team can see and change the board.

**Status:** implemented

| Criterion | Built | Tests |
| --------- | ----- | ----- |
| Non-members cannot see the board | yes | Integration: `DevelopmentSeed_AllowsMembersAndHidesBoardFromNonMembers`; by hand: [Members and persistence](testing.md#members-and-persistence) |
| The owner adds and removes members | yes | Integration: `OnlyOwner_CanManageMembers`; by hand: [Members and persistence](testing.md#members-and-persistence) |
| Other members cannot manage membership | yes | Integration: `OnlyOwner_CanManageMembers` |
| Only board members can be assignees | yes | Integration: `CardUpdate_RejectsAnAssigneeWhoIsNotAMember` |
