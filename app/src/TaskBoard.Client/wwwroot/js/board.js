// Drag and drop for cards. The DOM is only read here (plus a temporary placeholder);
// the move itself is made by .NET, which then renders the new order.
export function attach(board, dotnet) {
    let dragged = null;
    let placeholder = null;

    const finish = () => {
        dragged?.classList.remove('drag-source');
        placeholder?.remove();
        dragged = placeholder = null;
    };

    const onDragStart = e => {
        const card = e.target.closest?.('.card-wrap');
        if (!card) return;
        finish();
        dragged = card;
        e.dataTransfer.effectAllowed = 'move';
        e.dataTransfer.setData('text/plain', card.dataset.cardId);

        // A tilted copy of the card follows the pointer.
        const box = card.getBoundingClientRect();
        const ghost = document.createElement('div');
        ghost.className = 'drag-ghost';
        ghost.style.width = `${box.width}px`;
        ghost.append(card.querySelector('.card').cloneNode(true));
        document.body.append(ghost);
        e.dataTransfer.setDragImage(ghost, e.clientX - box.left + 12, e.clientY - box.top + 12);

        placeholder = document.createElement('div');
        placeholder.className = 'drop-placeholder';
        placeholder.style.height = `${box.height}px`;
        // Changing the source during dragstart would cancel the drag in some browsers.
        setTimeout(() => {
            ghost.remove();
            if (!dragged) return;
            // The placeholder takes the card's place at once, so that nothing shifts under the pointer.
            dragged.before(placeholder);
            dragged.classList.add('drag-source');
        });
    };

    const onDragOver = e => {
        const list = e.target.closest?.('.list');
        if (!dragged || !list) return;
        e.preventDefault();
        if (e.target === placeholder) return;
        const next = [...list.querySelectorAll('.card-wrap')].find(card => {
            if (card === dragged) return false;
            const box = card.getBoundingClientRect();
            return e.clientY < box.top + box.height / 2;
        });
        const cards = list.querySelector('.cards');
        if (next) {
            if (placeholder.nextElementSibling !== next) cards.insertBefore(placeholder, next);
        } else if (cards.lastElementChild !== placeholder) {
            cards.append(placeholder);
        }
    };

    const onDrop = e => {
        const list = e.target.closest?.('.list');
        if (!dragged || !list) return;
        e.preventDefault();
        onDragOver(e);
        let next = placeholder.nextElementSibling;
        while (next && (next === dragged || !next.dataset.cardId)) next = next.nextElementSibling;
        const cardId = dragged.dataset.cardId;
        finish();
        dotnet.invokeMethodAsync('DropCard', cardId, list.dataset.listId, next?.dataset.cardId ?? null);
    };

    // Alt+arrows move the focused card; keep the browser from also going back or scrolling.
    const onKeyDown = e => {
        const onCard = e.target.closest?.('.card');
        if (onCard && ((e.altKey && e.key.startsWith('Arrow')) || e.key === ' ')) e.preventDefault();
    };

    const handlers = { dragstart: onDragStart, dragover: onDragOver, drop: onDrop, dragend: finish, keydown: onKeyDown };
    for (const [name, handler] of Object.entries(handlers)) board.addEventListener(name, handler);

    return {
        detach() {
            finish();
            for (const [name, handler] of Object.entries(handlers)) board.removeEventListener(name, handler);
        }
    };
}

export function focusCard(id) {
    document.querySelector(`.card-wrap[data-card-id="${id}"] .card`)?.focus();
}
