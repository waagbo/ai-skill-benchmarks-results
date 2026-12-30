// FluentSortableList makes the wrapper of each item a tab stop, where Enter picks the item up to move it.
// The card inside is the one thing to focus, and Enter on it opens it, so the wrappers are taken out of the tab order.
new MutationObserver(() => {
    for (const item of document.querySelectorAll('.sortable-item[tabindex]')) {
        item.removeAttribute('tabindex');
    }
}).observe(document.getElementById('app'), { childList: true, subtree: true });

// Escape must not close a dialog that is saving. Fluent only guards keys typed inside the dialog, and the focus has
// left it once its content is inert. An open dropdown also takes Escape for itself, so that the dialog and what was
// typed in it stay.
window.addEventListener('keydown', event => {
    if (event.key !== 'Escape') {
        return;
    }

    if (document.querySelector('fluent-dialog[data-busy]')) {
        event.preventDefault();
        event.stopImmediatePropagation();
    } else if (document.querySelector('fluent-dialog fluent-listbox:popover-open')) {
        event.preventDefault();
    }
}, true);

// A card dragged into another list stayed where it was while the pointer was exactly on the middle line of a card
// there, which is where browser automation aims. Sortable has a setting for it that FluentSortableList does not pass on.
const Sortable = window.Sortable;
window.Sortable = Object.assign(
    function (element, options) {
        return new Sortable(element, { ...options, invertedSwapThreshold: 1.01 });
    },
    Sortable);
