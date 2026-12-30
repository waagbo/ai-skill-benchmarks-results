// Dragging cards, with the browser's own drag events. .NET can neither fill the drag data, which some browsers
// need before they start a drag, nor measure where the pointer is. So this works out which card is dragged and
// where it would land; .NET (CardDragging) draws that and moves the card.
//
// The page marks the area of the lists with data-drop-area, a list in it with data-list-id and a card in a list
// with data-card-id.
(() => {
    const cardData = 'application/x-task-board-card';
    // Half the gap between two lists, so that there is no dead strip between them.
    const margin = 7;
    // The space around the copy in the picture of a drag, for its tilt and shadow.
    const room = 24;

    // The picture that follows the pointer: a tilted copy of the card with a shadow (app.css). The tilt is on
    // the copy, as the browser ignores it on the element that it takes the picture of. It takes the picture
    // before the next task, and then the element can go.
    const showAsPicture = (event, tile) => {
        const box = tile.getBoundingClientRect();
        const picture = document.createElement('div');
        picture.className = 'board-list drag-picture';
        picture.inert = true;
        picture.setAttribute('aria-hidden', 'true');
        picture.style.width = `${box.width + 2 * room}px`;
        const copy = tile.cloneNode(true);
        [copy, ...copy.querySelectorAll('[id], [data-testid]')].forEach(part => {
            part.removeAttribute('id');
            part.removeAttribute('data-testid');
        });
        picture.append(copy);
        document.body.append(picture);
        event.dataTransfer.setDragImage(picture, event.clientX - box.left + room, event.clientY - box.top + room);
        setTimeout(() => picture.remove());
    };

    window.cardDrag = {
        watch(dragging) {
            let card = null; // The dragged element, while a drag is under way.
            let reported = 'null';

            // How far down a card the pointer has to be for the dragged card to land after it. In the list it is
            // dragged from, a neighbour makes way once the pointer is a quarter into it from the side it comes
            // from, so that dropping on a card moves past it: down as well as up. In another list: the middle.
            const passedAt = other => {
                if (other.closest('[data-list-id]') !== card.closest('[data-list-id]')) {
                    return 0.5;
                }

                return card.compareDocumentPosition(other) & Node.DOCUMENT_POSITION_FOLLOWING ? 0.25 : 0.75;
            };

            // A list takes its whole column, down to the bottom of the area: below the last card, and anywhere
            // in an empty list. The card lands after the last card that the pointer has passed (passedAt). The
            // cards make way as the place moves, and what was passed stays passed where they then are.
            const spotAt = event => {
                const inColumn = element => {
                    const box = element.getBoundingClientRect();
                    return event.clientX >= box.left - margin && event.clientX < box.right + margin;
                };
                const list = event.target.closest?.('[data-list-id]')
                    ?? [...event.target.closest?.('[data-drop-area]')?.querySelectorAll('[data-list-id]') ?? []].find(inColumn);
                if (!list) {
                    return null;
                }

                const above = [...list.querySelectorAll('[data-card-id]')].filter(other => {
                    const box = other.getBoundingClientRect();
                    return other.dataset.cardId !== card.dataset.cardId && event.clientY > box.top + box.height * passedAt(other);
                });
                return { list: list.dataset.listId, after: above.at(-1)?.dataset.cardId ?? null };
            };

            const end = () => {
                if (card) {
                    card = null;
                    dragging.invokeMethodAsync('End');
                }
            };

            const isCardDrag = event => card && event.dataTransfer.types.includes(cardData);

            const onStart = event => {
                // A drag whose end was never heard of ends here.
                end();
                const started = event.target.closest?.('[data-card-id]');
                if (!started) {
                    return;
                }

                event.dataTransfer.setData(cardData, started.dataset.cardId);
                event.dataTransfer.effectAllowed = 'move';
                card = started;
                reported = 'null';
                showAsPicture(event, card.querySelector('.card-tile'));
                // On the element itself: the event does not bubble from one that has left the page.
                card.addEventListener('dragend', end, { once: true });
                dragging.invokeMethodAsync('Start', card.dataset.cardId, card.getBoundingClientRect().height);
            };

            const onOver = event => {
                if (!isCardDrag(event)) {
                    return;
                }

                const spot = spotAt(event);
                if (spot) {
                    event.preventDefault();
                    event.dataTransfer.dropEffect = 'move';
                }

                const now = JSON.stringify(spot);
                if (now !== reported) {
                    reported = now;
                    dragging.invokeMethodAsync('Over', spot?.list ?? null, spot?.after ?? null);
                }
            };

            const onDrop = event => {
                if (!isCardDrag(event)) {
                    return;
                }

                event.preventDefault();
                const spot = spotAt(event);
                if (spot) {
                    dragging.invokeMethodAsync('Drop', spot.list, spot.after);
                }

                end();
            };

            const listeners = { dragstart: onStart, dragenter: onOver, dragover: onOver, drop: onDrop };
            Object.entries(listeners).forEach(([type, listener]) => document.addEventListener(type, listener));
            return {
                stop: () => {
                    // A drag that is still under way has nobody to report to.
                    card = null;
                    Object.entries(listeners).forEach(([type, listener]) => document.removeEventListener(type, listener));
                },
            };
        },
    };
})();
