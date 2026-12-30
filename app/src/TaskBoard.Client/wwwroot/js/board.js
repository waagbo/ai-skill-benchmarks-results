// The few things the app needs that Blazor and Fluent UI have no option for.

// Each card already has a tab stop of its own and a menu for moving it without a mouse,
// so the wrapper the list puts around it should not be a further, unnamed tab stop.
new MutationObserver(() => {
    for (const item of document.querySelectorAll('.sortable-item[tabindex="0"]')) {
        item.removeAttribute('tabindex');
    }
}).observe(document.body, { childList: true, subtree: true });

// Tilt and outline the card for the moment in which the browser photographs it
// for the image that follows the pointer.
document.addEventListener('dragstart', event => {
    const item = event.target.closest?.('.sortable-item');
    if (item) {
        item.classList.add('drag-image');
        requestAnimationFrame(() => item.classList.remove('drag-image'));
    }
}, true);

// Escape in an element marked data-own-escape closes just that element. Preventing the
// default stops the browser from also closing the dialog around it.
document.addEventListener('keydown', event => {
    if (event.key === 'Escape' && event.composedPath().some(node => node.dataset?.ownEscape !== undefined)) {
        event.preventDefault();
    }
}, true);

// The back button may bring a page back from memory as it was, even after signing out.
window.addEventListener('pageshow', event => {
    if (event.persisted) {
        location.reload();
    }
});
