// Fluent gives its dialogs no name for screen readers and takes no attribute for the <fluent-dialog> around them.
// A dialog's body says what it is called in data-dialog-name, and this hands that to the element around it.
new MutationObserver(() => {
    for (const body of document.querySelectorAll('[data-dialog-name]')) {
        const dialog = body.closest('fluent-dialog');
        if (dialog && dialog.getAttribute('aria-label') !== body.dataset.dialogName) {
            dialog.setAttribute('aria-label', body.dataset.dialogName);
        }
    }
}).observe(document.body, { childList: true, subtree: true, attributes: true, attributeFilter: ['data-dialog-name'] });
