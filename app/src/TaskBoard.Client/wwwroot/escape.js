// Escape with a FluentSelect's options open must close those only. Left to itself the key would also close the dialog
// around the select, discarding what was typed.
document.addEventListener('keydown', event => {
    if (event.key !== 'Escape') return;
    const dropdown = event.composedPath().find(node => node.localName === 'fluent-dropdown' && node.open);
    if (dropdown) {
        event.preventDefault();
        event.stopPropagation();
        dropdown.open = false;
    }
}, true);
