window.taskBoard = {
    // Waits a frame so an element that was just rendered can take focus.
    focus(id) {
        requestAnimationFrame(() => document.getElementById(id)?.focus());
    },

    // Scrolls a panel that just opened into view, so it does not open below the edge of a dialog.
    reveal(element) {
        requestAnimationFrame(() => element?.scrollIntoView({ block: 'nearest' }));
    }
};

// Tilts the picture that follows the pointer while a card is dragged. The browser takes that picture
// right after this event, so the class can be removed again on the next tick.
document.addEventListener('dragstart', event => {
    const frame = event.target.querySelector?.(':scope > .card-frame');
    if (!frame) {
        return;
    }

    // Firefox only starts a drag that carries data.
    event.dataTransfer?.setData('application/x-task-card', '');
    frame.classList.add('is-lifting');
    setTimeout(() => frame.classList.remove('is-lifting'), 0);
}, true);
