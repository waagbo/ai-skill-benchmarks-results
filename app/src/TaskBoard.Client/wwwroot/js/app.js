// Tilts the card under the pointer while it is dragged. The browser takes its picture of the card
// right after "dragstart", so the class only needs to be there for that moment.
document.addEventListener('dragstart', event => {
    const item = event.target instanceof Element ? event.target.closest('.sortable-item') : null;
    if (item) {
        item.classList.add('lifted');
        setTimeout(() => item.classList.remove('lifted'), 0);
    }
}, true);

// SortableJS ignores a card that enters another list exactly on the middle line of a card there:
// neither half matches. A moving mouse soon leaves that line, but a drag that jumps straight to
// the centre of a card does not. Letting the halves overlap a little closes the gap.
document.addEventListener('dragstart', () => {
    for (const list of document.querySelectorAll('[data-sortable-group]')) {
        window.Sortable?.get(list)?.option('invertedSwapThreshold', 1.05);
    }
}, true);

// Escape closes the innermost thing only. Without this, leaving a one-field form or an open
// drop-down list inside the card dialog would close the dialog too, and lose the unsaved changes.
document.addEventListener('keydown', event => {
    if (event.key !== 'Escape' || !(event.target instanceof Element)) {
        return;
    }

    if (event.target.closest('.inline-form') || event.target.closest('fluent-dropdown')?.open) {
        event.preventDefault();
    }
}, true);

// Enter on a drop-down list opens it, and then the button's default "click" closes it again.
document.addEventListener('keydown', event => {
    if (event.key === 'Enter' && event.target instanceof Element && event.target.closest('fluent-dropdown')) {
        event.preventDefault();
    }
}, true);
