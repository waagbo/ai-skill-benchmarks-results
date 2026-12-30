// Esc on an open dropdown closes only the dropdown. Without this it also closes the dialog around it,
// which drops a Card's draft. (Fluent's date picker and popover already keep the key to themselves.)
document.addEventListener('keydown', event => {
    if (event.key === 'Escape' && event.target.closest?.('fluent-dropdown')?.open) {
        event.preventDefault();
    }
}, true);
