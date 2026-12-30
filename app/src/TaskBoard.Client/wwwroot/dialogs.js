// The library names no dialog for assistive technology, though its element passes an aria-label on. Name each dialog
// after its title, or, for one without a title, after what its body says in data-dialog-name.
new MutationObserver(() => {
    for (const dialog of document.querySelectorAll('fluent-dialog')) {
        const name = dialog.querySelector('[data-dialog-name]')?.dataset.dialogName
            ?? dialog.querySelector('[slot="title"]')?.textContent.trim();
        if (name && dialog.getAttribute('aria-label') !== name) dialog.setAttribute('aria-label', name);
    }
}).observe(document.body, { childList: true, subtree: true, attributeFilter: ['data-dialog-name'] });
