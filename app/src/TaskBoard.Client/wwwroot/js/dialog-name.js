// Fluent UI 5.1.0 leaves its dialogs without an accessible name: the title is not linked to the dialog, and
// attributes given to the dialog service do not reach the element. Name each one after its title, or after
// data-dialog-name where the content has no title.
new MutationObserver(() => {
    for (const dialog of document.querySelectorAll('fluent-dialog')) {
        const name = dialog.querySelector('[data-dialog-name]')?.dataset.dialogName
            ?? dialog.querySelector('[slot="title"]')?.textContent.trim();
        if (name && dialog.getAttribute('aria-label') !== name) {
            dialog.setAttribute('aria-label', name);
        }
    }
}).observe(document.body, { subtree: true, childList: true, characterData: true, attributeFilter: ['data-dialog-name'] });
