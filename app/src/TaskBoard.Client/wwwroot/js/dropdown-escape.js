// Escape with a dropdown open inside a dialog should close only the dropdown. Fluent UI 5.1.0 closes the
// dropdown but leaves the key's default action, which also closes the dialog around it. This runs in the
// capture phase, while the list is still open, and cancels that default action.
window.addEventListener('keydown', event => {
    if (event.key !== 'Escape') {
        return;
    }

    const dropdown = event.composedPath().find(node => node.localName === 'fluent-dropdown');
    if (dropdown?.querySelector('fluent-listbox')?.matches(':popover-open')) {
        event.preventDefault();
    }
}, true);
