// Escape closes what is on top only. Left to itself the key would also close the dialog underneath, discarding what was
// typed there: under the open options of a FluentSelect, or under a question asked over that dialog.
document.addEventListener('keydown', event => {
    if (event.key !== 'Escape') return;
    const dropdown = event.composedPath().find(node => node.localName === 'fluent-dropdown' && node.open);
    if (dropdown) {
        event.preventDefault();
        event.stopPropagation();
        // Hiding the listbox closes the dropdown. Setting "open" alone would leave the options showing.
        dropdown.listbox.hidePopover();
        return;
    }
    // The library closes a question itself and lets the key go on, so the browser would then close the dialog below.
    const dialogs = document.querySelectorAll('fluent-dialog');
    if (dialogs.length > 1 && event.composedPath().includes(dialogs[dialogs.length - 1])) event.preventDefault();
}, true);
