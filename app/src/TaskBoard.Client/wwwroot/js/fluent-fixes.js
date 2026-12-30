// What Fluent UI Blazor 5.1 cannot be made to do from .NET.

// Two keys that go wrong unless the browser is told not to act on them as well, which .NET cannot decide key by key.
// Escape: an open select closes, and so does the dialog around it. The same for a form of ours that closes itself on
// Escape inside a dialog, which says so with data-own-escape. And a dialog with data-busy must not close at all.
// Enter: a closed select opens, and the click that the browser then makes on it closes it again.
document.addEventListener('keydown', event => {
    const path = event.composedPath();
    const select = path.find(node => node.localName === 'fluent-dropdown');
    // Looked up in the document, because the focus can fall out of a busy dialog when its button is disabled.
    const escape = event.key === 'Escape' && (select?.open || path.some(node => node.dataset?.ownEscape !== undefined)
        || document.querySelector('[data-busy]'));
    const enter = event.key === 'Enter' && select && !select.open;
    if (escape || enter) {
        event.preventDefault();
    }
}, true);

// A dialog has no name for screen readers, and DialogOptions.AdditionalAttributes does not reach its element. The
// dialog's content gives the name with data-dialog-name, and it is set here when the dialog opens.
document.addEventListener('toggle', event => {
    const dialog = event.target;
    const named = dialog.localName === 'fluent-dialog' && dialog.querySelector('[data-dialog-name]');
    if (named) {
        dialog.setAttribute('aria-label', named.dataset.dialogName);
    }
}, true);
