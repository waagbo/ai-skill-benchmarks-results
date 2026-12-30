# Nothing is permanently deleted

The product owner requires that nothing is deleted permanently, so removing a card archives it, and deleted boards, removed lists and removed checklist items are kept and marked rather than physically deleted. Only archived cards can be seen and restored in the application. Memberships, assignments and labels on cards are links between things and are simply removed.

## Consequences

Every query for current data must leave out marked rows, and a cascading delete must never be used on boards, lists, cards or checklist items.
