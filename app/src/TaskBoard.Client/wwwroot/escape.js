// Escape with a FluentSelect's options open must close those only. Left to itself the key would also close the dialog
// around the select, discarding what was typed. So too with a question asked over a dialog: the library closes the
// question as the key goes down, and the browser would then go on to close the dialog underneath.
document.addEventListener('keydown', event => {
    if (event.key !== 'Escape') return;
    const dropdown = event.composedPath().find(node => node.localName === 'fluent-dropdown' && node.open);
    if (dropdown) {
        event.preventDefault();
        event.stopPropagation();
        // The options are a popover, which setting the dropdown's "open" would leave showing.
        dropdown.listbox.hidePopover();
        return;
    }
    const openDialogs = [...document.querySelectorAll('fluent-dialog')]
        .filter(dialog => dialog.shadowRoot?.querySelector('dialog')?.open);
    if (openDialogs.length > 1) event.preventDefault();
}, true);
