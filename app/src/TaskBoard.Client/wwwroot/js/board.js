// The two things the board needs from the browser that Blazor and Fluent UI do not give:
// the picture under the pointer while a card is dragged, and focus on a given card.
export function attach(board) {
    const onDragStart = event => {
        const card = event.target.closest?.('.card-slot')?.querySelector('.card');
        if (!card) {
            return;
        }

        // Firefox starts a drag only when it carries data.
        event.dataTransfer.effectAllowed = 'move';
        event.dataTransfer.setData('text/plain', card.dataset.cardTitle);

        const ghost = card.cloneNode(true);
        ghost.removeAttribute('data-testid');
        ghost.classList.add('drag-ghost');
        ghost.style.width = `${card.offsetWidth}px`;
        document.body.appendChild(ghost);
        const box = card.getBoundingClientRect();
        event.dataTransfer.setDragImage(ghost, event.clientX - box.left, event.clientY - box.top);
        // Once the browser has taken the picture.
        setTimeout(() => ghost.remove());
    };

    board.addEventListener('dragstart', onDragStart);

    return {
        focusCard: id => board.querySelector(`[data-card-id="${CSS.escape(id)}"] .card`)?.focus(),
        detach: () => board.removeEventListener('dragstart', onDragStart),
    };
}
