// Drag and drop for cards and lists, and the keyboard handling of cards.
// Only CSS classes are changed here; Blazor owns the elements.

export function attach(dotnet) {
    let drag = null;

    const events = new AbortController();
    const on = (name, handler) => document.addEventListener(name, handler, { signal: events.signal });

    const columns = () => [...document.querySelectorAll('.lists > .list')];

    function clearMarks() {
        for (const element of document.querySelectorAll('.drop-before, .drop-end, .drop-left, .drop-right')) {
            element.classList.remove('drop-before', 'drop-end', 'drop-left', 'drop-right');
        }
        drag?.element.classList.remove('drag-away');
    }

    // A tilted copy of the card follows the pointer.
    function setDragImage(event, card) {
        const box = card.getBoundingClientRect();
        const holder = document.createElement('div');
        holder.className = 'drag-image';
        const copy = card.cloneNode(true);
        copy.removeAttribute('data-testid');
        copy.style.width = `${box.width}px`;
        holder.append(copy);
        document.body.append(holder);
        event.dataTransfer.setDragImage(holder, event.clientX - box.left + 12, event.clientY - box.top + 12);
        setTimeout(() => holder.remove());
    }

    on('dragstart', event => {
        const card = event.target.closest?.('.lists .card');
        const header = event.target.closest?.('.lists .list-header');
        if (!card && !header) {
            return;
        }

        const element = card ?? header.closest('.list');
        drag = card
            ? { type: 'card', element, id: card.dataset.cardId }
            : { type: 'list', element, id: element.dataset.listId };

        event.dataTransfer.effectAllowed = 'move';
        event.dataTransfer.setData('text/plain', card?.dataset.cardTitle ?? element.dataset.listName);

        if (card) {
            setDragImage(event, card);
            card.closest('.lists').style.setProperty('--drag-height', `${card.offsetHeight}px`);
        }

        // After the browser has taken its picture of the element.
        requestAnimationFrame(() => drag?.element.classList.add('drag-source'));
    });

    function overCard(event) {
        const list = event.target.closest?.('.lists > .list');
        if (!list) {
            return;
        }

        event.preventDefault();
        const cards = [...list.querySelectorAll('.card')];
        const before = cards
            .filter(card => card !== drag.element)
            .find(card => {
                const box = card.getBoundingClientRect();
                return event.clientY <= box.top + box.height / 2;
            }) ?? null;

        // "Home" is where the card already is; dropping there changes nothing.
        const next = cards[cards.indexOf(drag.element) + 1] ?? null;
        const home = list.contains(drag.element) && before === next;

        clearMarks();
        if (!home) {
            drag.element.classList.add('drag-away');
            if (before) {
                before.classList.add('drop-before');
            } else {
                list.querySelector('.cards').classList.add('drop-end');
            }
        }

        drag.target = home ? null : { listId: list.dataset.listId, beforeId: before?.dataset.cardId ?? null };
    }

    function overList(event) {
        if (!event.target.closest?.('.lists')) {
            return;
        }

        event.preventDefault();
        const others = columns().filter(list => list !== drag.element);
        let position = others.findIndex(list => {
            const box = list.getBoundingClientRect();
            return event.clientX <= box.left + box.width / 2;
        });
        if (position < 0) {
            position = others.length;
        }

        clearMarks();
        const home = position === columns().indexOf(drag.element);
        if (!home && others.length > 0) {
            if (position < others.length) {
                others[position].classList.add('drop-left');
            } else {
                others.at(-1).classList.add('drop-right');
            }
        }

        drag.target = home ? null : { position };
    }

    const over = event => {
        if (drag) {
            (drag.type === 'card' ? overCard : overList)(event);
        }
    };
    on('dragenter', over);
    on('dragover', over);

    function finish() {
        clearMarks();
        drag?.element.classList.remove('drag-source');
        drag = null;
    }

    on('drop', event => {
        if (!drag) {
            return;
        }

        event.preventDefault();
        const { type, id, target } = drag;
        finish();

        if (target && type === 'card') {
            dotnet.invokeMethodAsync('DropCard', id, target.listId, target.beforeId);
        } else if (target) {
            dotnet.invokeMethodAsync('DropList', id, target.position);
        }
    });

    on('dragend', finish);

    on('keydown', event => {
        const card = event.target.classList?.contains('card') ? event.target : null;
        if (!card) {
            return;
        }

        if (event.altKey && event.key.startsWith('Arrow')) {
            event.preventDefault();
            dotnet.invokeMethodAsync('MoveByKey', card.dataset.cardId, event.key);
        } else if (event.key === 'Enter' || event.key === ' ') {
            event.preventDefault();
            card.click();
        }
    });

    return { dispose: () => events.abort() };
}

export function focusCard(cardId) {
    document.querySelector(`.card[data-card-id="${cardId}"]`)?.focus();
}
