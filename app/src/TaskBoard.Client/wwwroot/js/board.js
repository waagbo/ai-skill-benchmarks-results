// The few things Blazor and the component library cannot do from C#.
window.taskBoard = {
    focusById(id) {
        document.getElementById(id)?.focus();
    },

    focusCard(cardId) {
        document.querySelector(`[data-card-id="${cardId}"]`)?.focus();
    },

    // The dialog service offers no way to give a dialog an accessible name.
    nameDialog(content, name) {
        content.closest('fluent-dialog')?.setAttribute('aria-label', name);
    }
};

// The browser's default drag image is a flat copy; show the card lifted and tilted instead.
document.addEventListener('dragstart', event => {
    const zone = event.target.closest?.('.card-zone');
    const card = zone?.querySelector('.card-tile');
    if (!card || !event.dataTransfer) {
        return;
    }

    // Firefox only starts a drag that carries data.
    event.dataTransfer.setData('text/plain', card.dataset.cardTitle);

    const bounds = card.getBoundingClientRect();
    const margin = 20;
    const image = document.createElement('div');
    image.className = 'drag-image';
    image.style.width = `${bounds.width + 2 * margin}px`;
    image.append(card.cloneNode(true));
    image.querySelector('.card-tile').removeAttribute('data-testid');
    document.body.append(image);
    event.dataTransfer.setDragImage(image, event.clientX - bounds.left + margin, event.clientY - bounds.top + margin);
    setTimeout(() => image.remove());
});

// Keys that move a card must not scroll the page as well. Only the card itself is affected.
document.addEventListener('keydown', event => {
    const zone = event.target;
    if (!zone.classList?.contains('card-zone')) {
        return;
    }

    if (event.key === ' ' || (zone.classList.contains('grabbed') && event.key.startsWith('Arrow'))) {
        event.preventDefault();
    }
});
