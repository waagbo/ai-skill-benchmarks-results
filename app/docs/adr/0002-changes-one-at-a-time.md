# Changes to a board run one at a time, and a repeated change does nothing

Every change to a board first locks the board's row, so changes to one board run one after the other and each is saved whole or not at all. That settles the races between members (a card added to a list that is being removed, two labels with one name, positions renumbered twice) in one place, instead of one guard for each. A small team does not need changes to one board to run side by side.

A change whose answer is lost can be sent again safely: the client chooses the id of each new board, list, card, label and checklist item, a save or move of a card carries a change id, and the other changes say what the result is to be ("this list at place 2"), not what to do ("move it left"). For the same reason the server does not retry a failed database call by itself: a late retry could land after the client has given up and the user has tried again.
